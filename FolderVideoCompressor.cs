using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

public class FolderVideoCompressor : VideoCompressor
{
    static readonly HashSet<string> extensions = new HashSet<string>(
        ".mp4 .m4v .mov .mkv .avi .webm .wmv .flv .mpg .mpeg .ts .mts .m2ts .3gp .ogv .vob .asf .mxf".Split(' '),
        StringComparer.OrdinalIgnoreCase);
    readonly TextBox results = new TextBox();

    public FolderVideoCompressor() : base(true)
    {
        ClientSize = new Size(740, 700);
        MinimumSize = Size;
        results.SetBounds(26, 578, 687, 100);
        results.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        results.ReadOnly = results.Multiline = true;
        results.ScrollBars = ScrollBars.Vertical;
        Controls.Add(results);
    }

    class Batch
    {
        public int Done, Failed, Skipped;
        public long Before, After;
        public string Summary { get { return L10n.T("完成 ") + Done + L10n.T(" 支，失敗 ") + Failed + L10n.T(" 支，跳過 ") + Skipped + L10n.T(" 個其他檔案。"); } }
    }

    static void ProcessFolder(string input, string output, VideoEngine engine, Batch batch,
        int quality, bool h264, bool sample, bool speed, string hardware, Action<int,string,bool> report)
    {
        if (String.IsNullOrWhiteSpace(output)) throw new IOException(L10n.T("請選擇輸出資料夾。"));
        if (String.Equals(Path.GetFullPath(input).TrimEnd('\\'), Path.GetFullPath(output).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            throw new IOException(L10n.T("請指定與來源不同的輸出資料夾。"));

        var files = new List<string>();
        foreach (string file in Directory.EnumerateFiles(input))
        {
            if (engine.Cancelled) throw new OperationCanceledException();
            if (extensions.Contains(Path.GetExtension(file))) files.Add(file);
            else batch.Skipped++;
        }
        if (files.Count == 0) { report(0, L10n.T("此資料夾沒有支援的影片。"), true); return; }
        files.Sort(StringComparer.OrdinalIgnoreCase);
        Directory.CreateDirectory(output);
        for (int i = 0; i < files.Count; i++)
        {
            if (engine.Cancelled) throw new OperationCanceledException();
            string file = files[i];
            string name = Path.GetFileName(file);
            string label = (i + 1) + "/" + files.Count + " · " + name;
            report(i * 100 / files.Count, label, false);
            try
            {
                string stem = Path.Combine(output, Path.GetFileNameWithoutExtension(file) + (sample ? "_preview" : "_compressed"));
                string target = stem + ".mp4";
                for (int suffix = 2; File.Exists(target) || Directory.Exists(target); suffix++)
                    target = stem + "_" + suffix + ".mp4";
                long before = new FileInfo(file).Length;
                engine.Compress(file, target, quality, h264, sample, speed, hardware, delegate(int n) {
                    report((int)((100.0 * i + n) / files.Count), label + " · " + engine.EncoderUsed + " " + n + "%", false);
                });
                batch.Done++;
                batch.Before += before;
                batch.After += new FileInfo(target).Length;
                report((i + 1) * 100 / files.Count, L10n.T("完成 ") + name + " → " + Path.GetFileName(target), true);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                batch.Failed++;
                report((i + 1) * 100 / files.Count, L10n.T("失敗 ") + name + " · " + ex.Message.Trim(), true);
            }
        }
    }

    protected override void Begin(bool sample)
    {
        if (detecting) return;
        string input = source.Text, output = destination.Text;
        if (!Directory.Exists(input)) { MessageBox.Show(L10n.T("請選取來源資料夾。")); return; }
        bool h264 = codec.SelectedIndex == 1, speed = priority.SelectedIndex == 0;
        int q = quality.SelectedIndex;
        var devices = available[h264];
        int selection = acceleration.SelectedIndex;
        string hw = selection == 1 || devices.Count == 0 ? "cpu" : devices[selection == 0 ? 0 : selection - 2];
        var batch = new Batch();
        engine = new VideoEngine();
        worker = new BackgroundWorker { WorkerReportsProgress = true };
        worker.DoWork += delegate {
            ProcessFolder(input, output, engine, batch, q, h264, sample, speed, hw, delegate(int n, string message, bool log) {
                worker.ReportProgress(n, new KeyValuePair<string,bool>(message, log));
            });
        };
        worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) {
            var entry = (KeyValuePair<string,bool>)e.UserState;
            if (entry.Value) results.AppendText(entry.Key + Environment.NewLine);
            else if (!engine.Cancelled) status.Text = entry.Key;
            bar.Value = e.ProgressPercentage;
        };
        worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e) {
            Busy(false);
            folder.Enabled = batch.Done > 0;
            lastOutput = output;
            string end = e.Error == null ? "" : e.Error is OperationCanceledException ? L10n.T("已取消。") : e.Error.Message + " ";
            status.Text = end + batch.Summary;
            if (batch.Done > 0) status.Text += sample ? L10n.T(" 試壓合計 ") + FormatSize(batch.After) : " " + FormatSize(batch.Before) + " → " + FormatSize(batch.After);
        };
        results.Clear();
        Busy(true);
        folder.Enabled = false;
        bar.Value = 0;
        status.Text = L10n.T("正在讀取資料夾…");
        worker.RunWorkerAsync();
    }

    [STAThread] public static new int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--compress-folder")
        {
            var batch = new Batch();
            try {
                ProcessFolder(args[1], args[2], new VideoEngine(), batch, 0, false, false, true, "cpu", delegate {});
                return batch.Failed == 0 ? 0 : 1;
            } catch { return 1; }
        }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new FolderVideoCompressor());
        return 0;
    }
}
