using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class MediaFormatConverter : Form
{
    static readonly string[] Categories = { "影片", "音訊", "圖片" };
    static readonly string[][] Formats =
    {
        new[] { "MP4", "WEBM", "MKV", "MOV" },
        new[] { "MP3", "WAV", "M4A", "FLAC", "OGG" },
        new[] { "JPG", "PNG", "WEBP", "BMP" }
    };

    readonly TextBox source = new TextBox { Dock = DockStyle.Fill, ReadOnly = true };
    readonly ComboBox category = Selector();
    readonly ComboBox format = Selector();
    readonly Label status = new Label { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Fill };
    readonly Button browse = new Button { AutoSize = true, Text = L10n.T("選擇檔案") };
    readonly Button convert = new Button { AutoSize = true, Text = L10n.T("開始轉換"), Enabled = false };
    readonly Button cancel = new Button { AutoSize = true, Text = L10n.T("取消"), Enabled = false };
    readonly string ffmpeg = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "VideoCompressor", "ffmpeg.exe");
    CancellationTokenSource pending;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MediaFormatConverter());
    }

    internal MediaFormatConverter()
    {
        Text = L10n.T("格式轉換");
        Font = new Font("Microsoft JhengHei UI", 10);
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 245);
        MinimumSize = new Size(575, 285);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 3, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (int i = 0; i < 3; i++) layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));

        layout.Controls.Add(LabelFor("來源檔案"), 0, 0);
        layout.Controls.Add(source, 1, 0);
        layout.Controls.Add(browse, 2, 0);
        layout.Controls.Add(LabelFor("輸出格式"), 0, 1);
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill };
        options.Controls.AddRange(new Control[] { category, format });
        layout.Controls.Add(options, 1, 1);
        layout.SetColumnSpan(options, 2);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill };
        actions.Controls.AddRange(new Control[] { convert, cancel });
        layout.Controls.Add(actions, 1, 2);
        layout.SetColumnSpan(actions, 2);
        layout.Controls.Add(status, 0, 3);
        layout.SetColumnSpan(status, 3);
        layout.Controls.Add(progress, 0, 4);
        layout.SetColumnSpan(progress, 3);
        Controls.Add(layout);

        foreach (string name in Categories) category.Items.Add(L10n.T(name));
        category.SelectedIndexChanged += delegate
        {
            format.Items.Clear();
            format.Items.AddRange(Formats[category.SelectedIndex]);
            format.SelectedIndex = 0;
        };
        category.SelectedIndex = 0;
        status.Text = L10n.T("就緒");
        browse.Click += delegate { Browse(); };
        convert.Click += async delegate { await StartConversion(); };
        cancel.Click += delegate { CancelConversion(); };
        FormClosing += delegate(object sender, FormClosingEventArgs args)
        {
            if (pending == null) return;
            args.Cancel = true;
            CancelConversion();
        };
    }

    static ComboBox Selector()
    {
        return new ComboBox { Width = 125, DropDownStyle = ComboBoxStyle.DropDownList };
    }

    static Label LabelFor(string label)
    {
        return new Label { Text = L10n.T(label), AutoSize = true, Padding = new Padding(0, 6, 8, 0) };
    }

    void Browse()
    {
        using (var dialog = new OpenFileDialog { CheckFileExists = true })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            source.Text = dialog.FileName;
            string ext = Path.GetExtension(source.Text).TrimStart('.').ToUpperInvariant();
            if (Array.IndexOf(new[] { "JPG", "JPEG", "PNG", "WEBP", "BMP", "GIF", "TIFF", "TIF", "AVIF", "HEIC" }, ext) >= 0)
                category.SelectedIndex = 2;
            else if (Array.IndexOf(new[] { "MP3", "WAV", "M4A", "AAC", "FLAC", "OGG", "OPUS", "WMA" }, ext) >= 0)
                category.SelectedIndex = 1;
            else
                category.SelectedIndex = 0;
            status.Text = L10n.T("就緒");
            convert.Enabled = true;
        }
    }

    async Task StartConversion()
    {
        if (pending != null) return;
        if (!File.Exists(ffmpeg))
        {
            status.Text = L10n.T("找不到 FFmpeg，請從工具總覽安裝依賴。");
            return;
        }

        string input = source.Text;
        string extension = format.SelectedItem.ToString().ToLowerInvariant();
        string destination;
        using (var dialog = new SaveFileDialog
        {
            InitialDirectory = Path.GetDirectoryName(input),
            FileName = Path.GetFileNameWithoutExtension(input) + "-converted." + extension,
            DefaultExt = extension, Filter = extension.ToUpperInvariant() + "|*." + extension,
            OverwritePrompt = false
        })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            destination = Path.ChangeExtension(dialog.FileName, extension);
        }
        if (File.Exists(destination))
        {
            status.Text = L10n.T("輸出檔已存在，請選其他檔名。");
            return;
        }

        pending = new CancellationTokenSource();
        SetRunning(true);
        try
        {
            await Task.Run(() => ConvertFile(ffmpeg, input, destination, extension, pending.Token));
            status.Text = L10n.T("轉換完成") + " · " + destination;
        }
        catch (OperationCanceledException)
        {
            status.Text = L10n.T("已取消");
        }
        catch (Exception ex)
        {
            status.Text = L10n.T("轉換失敗");
            MessageBox.Show(this, ex.Message, status.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            pending.Dispose();
            pending = null;
            SetRunning(false);
        }
    }

    void SetRunning(bool running)
    {
        browse.Enabled = category.Enabled = format.Enabled = convert.Enabled = !running;
        cancel.Enabled = running;
        progress.Style = running ? ProgressBarStyle.Marquee : ProgressBarStyle.Blocks;
        if (running) status.Text = L10n.T("正在轉換…");
    }

    void CancelConversion()
    {
        cancel.Enabled = false;
        pending.Cancel();
    }

    internal static string OutputOptions(string extension)
    {
        switch (extension)
        {
            case "mp4": return "-map 0:V:0 -map 0:a:0? -c:v libx264 -pix_fmt yuv420p -vf pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:a aac -movflags +faststart";
            case "mkv":
            case "mov": return "-map 0:V:0 -map 0:a:0? -c:v libx264 -pix_fmt yuv420p -vf pad=ceil(iw/2)*2:ceil(ih/2)*2 -c:a aac";
            case "webm": return "-map 0:V:0 -map 0:a:0? -c:v libvpx-vp9 -b:v 0 -crf 32 -c:a libopus";
            case "mp3": return "-map 0:a:0 -c:a libmp3lame -q:a 2";
            case "wav": return "-map 0:a:0 -c:a pcm_s16le";
            case "m4a": return "-map 0:a:0 -c:a aac -b:a 192k";
            case "flac": return "-map 0:a:0 -c:a flac";
            case "ogg": return "-map 0:a:0 -c:a libvorbis -q:a 5";
            case "jpg": return "-map 0:V:0 -frames:v 1 -update 1 -q:v 2";
            case "webp": return "-map 0:V:0 -frames:v 1 -update 1 -quality 85";
            case "png":
            case "bmp": return "-map 0:V:0 -frames:v 1 -update 1";
            default: throw new ArgumentOutOfRangeException("extension");
        }
    }

    internal static void ConvertFile(string executable, string input, string destination, string extension, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        string temporary = Path.Combine(Path.GetDirectoryName(destination), ".convert-" + Guid.NewGuid().ToString("N") + "." + extension);
        try
        {
            string args = "-hide_banner -loglevel error -nostdin -n -i \"" + input + "\" "
                + OutputOptions(extension) + " \"" + temporary + "\"";
            var options = new ProcessStartInfo(executable, args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true
            };
            using (var process = Process.Start(options))
            using (token.Register(delegate
            {
                try { if (!process.HasExited) process.Kill(); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            }))
            {
                string errors = process.StandardError.ReadToEnd();
                process.WaitForExit();
                token.ThrowIfCancellationRequested();
                if (process.ExitCode != 0 || !File.Exists(temporary))
                    throw new InvalidOperationException(String.IsNullOrWhiteSpace(errors) ? L10n.T("轉換失敗") : errors.Trim());
            }
            File.Move(temporary, destination);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
