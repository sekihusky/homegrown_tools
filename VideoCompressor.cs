using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Web.Script.Serialization;

public class VideoEngine
{
    public volatile bool Cancelled;
    public static string Tools = AppDomain.CurrentDomain.BaseDirectory;
    public static string Quote(string s) { return "\"" + s + "\""; }
    public static Process Start(string tool, string args)
    {
        var p = new Process();
        p.StartInfo = new ProcessStartInfo(Path.Combine(Tools, tool), args)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        p.Start(); return p;
    }
    public static Dictionary<string, object> Probe(string path)
    {
        const string entries = "format=duration:stream=codec_type,width,height,color_transfer:stream_side_data=rotation";
        using (var p = Start("ffprobe.exe", "-v error -show_entries " + entries + " -of json " + Quote(path)))
        {
            var error = p.StandardError.ReadToEndAsync();
            string json = p.StandardOutput.ReadToEnd(); p.WaitForExit();
            if (p.ExitCode != 0) throw new Exception(L10n.T("無法讀取影片：") + error.Result);
            try { return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); }
            catch (ArgumentException e) { throw new InvalidDataException(L10n.T("無法解析 FFprobe 回傳的影片資訊。"), e); }
        }
    }
    public static double Duration(Dictionary<string, object> data)
    {
        var f = (Dictionary<string, object>)data["format"];
        double d; return f.ContainsKey("duration") && double.TryParse(Convert.ToString(f["duration"]), NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0;
    }
    public string EncoderUsed;
    public static string EncodingOptions(bool h264, int quality, bool speed, string hardware)
    {
        int q = (h264 ? new int[] { 18, 21, 24 } : new int[] { 20, 23, 26 })[quality];
        string encoder = hardware == "cpu" ? (h264 ? "libx264" : "libx265") : (h264 ? "h264_" : "hevc_") + hardware;
        string options = " -c:v " + encoder;
        if (hardware == "cpu") options += " -preset " + (speed ? "veryfast" : "medium") + " -crf " + q;
        else if (hardware == "nvenc") options += " -preset " + (speed ? "p2" : "p6") + " -rc vbr -cq " + q + " -b:v 0";
        else if (hardware == "qsv") options += " -preset " + (speed ? "veryfast" : "medium") + " -global_quality " + q;
        else if (hardware == "amf") options += " -quality " + (speed ? "speed" : "quality") + " -rc cqp -qp_i " + q + " -qp_p " + q;
        else throw new ArgumentException(L10n.T("未知的硬體編碼器。"));
        return options + " -pix_fmt yuv420p" + (h264 ? "" : " -tag:v hvc1");
    }
    public static bool HardwareAvailable(bool h264, string hardware)
    {
        // A real encode checks drivers and devices, not just FFmpeg's compiled encoder list.
        try
        {
            // Small test frames can fall below the encoder's minimum supported dimensions.
            using (var p = Start("ffmpeg.exe", "-hide_banner -nostdin -v error -f lavfi -i color=size=1280x720:rate=30 -frames:v 3" + EncodingOptions(h264, 0, true, hardware) + " -f null -"))
            {
                var stdout = p.StandardOutput.ReadToEndAsync();
                var stderr = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(8000)) { try { p.Kill(); } catch {} p.WaitForExit(); return false; }
                return p.ExitCode == 0;
            }
        }
        catch { return false; }
    }
    public void Compress(string input, string output, int quality, bool h264, bool sample, Action<int> progress)
    { Compress(input, output, quality, h264, sample, false, "cpu", progress); }
    public void Compress(string input, string output, int quality, bool h264, bool sample, bool speed, string hardware, Action<int> progress)
    { Compress(input, output, quality, h264, sample, speed, hardware, 100, progress); }

    public void Compress(string input, string output, int quality, bool h264, bool sample, bool speed, string hardware, int scale, Action<int> progress)
    { Compress(input, output, quality, h264, sample, speed, hardware, scale, null, progress); }

    public long Compress(string input, string output, int quality, bool h264, bool sample, bool speed, string hardware, int scale,
        long? mustBeSmallerThan, Action<int> progress)
    {
        input = Path.GetFullPath(input); output = Path.GetFullPath(output);
        if (!File.Exists(input)) throw new Exception(L10n.T("找不到來源影片。"));
        if (String.Equals(input, output, StringComparison.OrdinalIgnoreCase) || File.Exists(output)) throw new Exception(L10n.T("輸出檔案已存在，請選擇新檔名；不會覆蓋原檔。"));
        if (!String.Equals(Path.GetExtension(output), ".mp4", StringComparison.OrdinalIgnoreCase)) throw new Exception(L10n.T("輸出檔名必須以 .mp4 結尾。"));
        var info = Probe(input);
        var video = FirstVideo(info);
        CheckVideo(video);
        double duration = Duration(info); if (sample) duration = Math.Min(duration, 10);
        double encodedDuration;
        return Encode(input, output, quality, h264, speed, hardware, scale, video, 0, sample ? 10 : 0, duration,
            sample ? null : mustBeSmallerThan, progress, out encodedDuration);
    }

    static Dictionary<string, object> FirstVideo(Dictionary<string, object> info)
    {
        foreach (var item in (System.Collections.IEnumerable)info["streams"])
        {
            var stream = (Dictionary<string, object>)item;
            if (Convert.ToString(stream["codec_type"]) == "video") return stream;
        }
        throw new Exception(L10n.T("檔案沒有影像軌道。"));
    }

    static void CheckVideo(Dictionary<string, object> video)
    {
        string transfer = video.ContainsKey("color_transfer") ? Convert.ToString(video["color_transfer"]) : "";
        if (transfer == "smpte2084" || transfer == "arib-std-b67") throw new Exception(L10n.T("此影片為 HDR；第一版暫不處理，避免改變色彩與亮度。"));
    }

    public static Size ReadResolution(string path) { return VideoSize(FirstVideo(Probe(path))); }

    static Size VideoSize(Dictionary<string, object> video)
    {
        int width = Convert.ToInt32(video["width"]), height = Convert.ToInt32(video["height"]);
        object sideData;
        if (video.TryGetValue("side_data_list", out sideData))
        {
            foreach (Dictionary<string, object> side in (System.Collections.IEnumerable)sideData)
            {
                object rotation;
                if (side.TryGetValue("rotation", out rotation) && Math.Abs(Convert.ToDouble(rotation)) % 180 == 90)
                    return new Size(height, width);
            }
        }
        return new Size(width, height);
    }

    public static Size ScaledSize(Size original, int scale)
    {
        if (scale == 100) return original;
        return new Size(Math.Max(2, original.Width * scale / 200 * 2), Math.Max(2, original.Height * scale / 200 * 2));
    }

    public long Estimate(string input, int quality, bool h264, bool speed, string hardware, int scale, Action<int> progress)
    { return EstimateSizes(input, quality, h264, speed, hardware, new[] { scale }, progress)[0]; }

    public long[] EstimateSizes(string input, int quality, bool h264, bool speed, string hardware, int[] scales, Action<int> progress)
    {
        var info = Probe(input);
        var video = FirstVideo(info);
        CheckVideo(video);
        double duration = Duration(info);
        if (duration <= 0 || double.IsInfinity(duration) || double.IsNaN(duration))
            throw new Exception(L10n.T("無法取得影片片長。"));
        var estimates = new long[scales.Length];
        for (int i = 0; i < scales.Length; i++)
        {
            int completed = i;
            estimates[i] = EstimateSize(input, quality, h264, speed, hardware, scales[i], video, duration,
                n => progress((completed * 100 + n) / scales.Length));
        }
        return estimates;
    }

    long EstimateSize(string input, int quality, bool h264, bool speed, string hardware, int scale,
        Dictionary<string, object> video, double duration, Action<int> progress)
    {
        int count = duration <= 9 ? 1 : 3;
        double sampledSeconds = 0;
        long sampledBytes = 0;
        for (int i = 0; i < count; i++)
        {
            int completed = i;
            double start = count == 1 ? 0 : (i + 0.5) * duration / count - 1.5;
            double length = count == 1 ? duration : 3;
            double encodedDuration;
            sampledBytes += Encode(input, null, quality, h264, speed, hardware, scale, video, start, count == 1 ? 0 : length,
                length, null, n => progress((completed * 100 + n) / count), out encodedDuration);
            sampledSeconds += encodedDuration;
        }
        if (sampledSeconds <= 0) throw new Exception(L10n.T("無法取得試壓片段長度。"));
        if (Cancelled) throw new OperationCanceledException();
        return count == 1 ? sampledBytes : (long)(sampledBytes / sampledSeconds * duration);
    }

    long Encode(string input, string output, int quality, bool h264, bool speed, string hardware, int scale,
        Dictionary<string, object> video, double start, double limit, double duration, long? mustBeSmallerThan,
        Action<int> progress, out double encodedDuration)
    {
        EncoderUsed = hardware == "cpu" ? "CPU" : hardware.ToUpperInvariant();
        string directory = output == null ? Path.GetTempPath() : Path.GetDirectoryName(output);
        string temp = Path.Combine(directory, ".video-compressor-" + Guid.NewGuid().ToString("N") + ".mp4");
        string filter = "";
        if (scale != 100)
        {
            Size size = ScaledSize(VideoSize(video), scale);
            filter = " -vf scale=" + size.Width + ":" + size.Height;
        }
        string args = "-hide_banner -nostdin -n" + (start > 0 ? " -ss " + start.ToString("F6", CultureInfo.InvariantCulture) : "") +
            " -i " + Quote(input) + (limit > 0 ? " -t " + limit.ToString(CultureInfo.InvariantCulture) : "") +
            " -map 0:v:0 -map 0:a? -map_metadata 0 -map_chapters " + (output == null ? "-1" : "0") + filter +
            EncodingOptions(h264, quality, speed, hardware) +
            " -fps_mode passthrough -c:a copy -movflags +faststart -progress pipe:1 -nostats " + Quote(temp);
        try
        {
            if (Cancelled) throw new OperationCanceledException();
            using (var p = Start("ffmpeg.exe", args))
            {
                var errors = new System.Text.StringBuilder();
                p.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) { lock(errors) { if (errors.Length > 12000) errors.Remove(0, 6000); errors.AppendLine(e.Data); } } };
                p.BeginErrorReadLine();
                using (var timer = new System.Threading.Timer(delegate { if (Cancelled) { try { if (!p.HasExited) p.Kill(); } catch {} } }, null, 0, 100))
                {
                    string line;
                    while ((line = p.StandardOutput.ReadLine()) != null)
                    {
                        long us;
                        if (line.StartsWith("out_time_us=") && long.TryParse(line.Substring(12), out us) && duration > 0)
                            progress(Math.Max(0, Math.Min(99, (int)(us / 1000000.0 / duration * 100))));
                    }
                    p.WaitForExit();
                    if (Cancelled) throw new OperationCanceledException();
                    if (p.ExitCode != 0) throw new Exception(L10n.T("壓縮失敗：\r\n") + errors.ToString());
                }
            }
            long bytes = File.Exists(temp) ? new FileInfo(temp).Length : 0;
            if (bytes == 0) throw new Exception(L10n.T("沒有產生有效的輸出檔。"));
            encodedDuration = Duration(Probe(temp));
            if (Cancelled) throw new OperationCanceledException();
            if (output != null && (!mustBeSmallerThan.HasValue || bytes < mustBeSmallerThan.Value))
                File.Move(temp, output);
            progress(100);
            return bytes;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}

public class VideoCompressor : Form
{
    static readonly int[] scales = { 100, 90, 80, 75, 67, 50 };
    static readonly int[] comparisonScales = { 100, 90, 80 };
    readonly ComboBox resolution = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Button estimate = new Button();
    readonly Button compare = new Button();
    readonly CheckBox discardLarger = new CheckBox();
    Label sourceResolution;
    bool hasEstimate;
    protected TextBox source = new TextBox(), destination = new TextBox();
    protected ComboBox quality = new ComboBox(), codec = new ComboBox(), priority = new ComboBox(), acceleration = new ComboBox();
    protected Dictionary<bool, List<string>> available = new Dictionary<bool, List<string>>();
    protected bool detecting = true;
    protected Button choose = new Button(), save = new Button(), run = new Button(), preview = new Button(), cancel = new Button(), folder = new Button();
    protected ProgressBar bar = new ProgressBar(); protected Label status = new Label();
    protected BackgroundWorker worker; protected VideoEngine engine; protected string lastOutput;
    public VideoCompressor() : this(false) {}
    protected VideoCompressor(bool batch)
    {
        Text = batch ? L10n.T("影片減肥 · 資料夾批次壓縮") : L10n.T("影片減肥 · MP4 壓縮工具"); ClientSize = new Size(740, 590); MinimumSize = new Size(756, 629);
        Font = new Font("Microsoft JhengHei UI", 10); BackColor = Color.FromArgb(245, 247, 250);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AddLabel(batch ? L10n.T("影片減肥 · 資料夾版") : L10n.T("影片減肥"), 24, 18, 680, 36).Font = new Font(Font.FontFamily, 21, FontStyle.Bold);
        AddLabel(batch ? L10n.T("依檔名逐支壓縮所選資料夾這一層的影片，其他檔案會跳過。") : L10n.T("盡量維持視覺畫質，減少影片容量。原始影片會保留。"), 26, 63, 680, 28);
        AddLabel(batch ? L10n.T("來源資料夾") : L10n.T("來源 MP4"), 26, 105, 120, 24); source.SetBounds(26, 133, 565, 30); source.ReadOnly = true; Controls.Add(source);
        Setup(choose, batch ? L10n.T("選取資料夾") : L10n.T("選取影片"), 605, 130, 108); choose.Click += delegate { if (batch) { PickDirectory(true); return; } using(var d = new OpenFileDialog { Filter = L10n.T("MP4 影片|*.mp4"), CheckFileExists = true }) if(d.ShowDialog() == DialogResult.OK) { source.Text = d.FileName; destination.Text = Path.Combine(Path.GetDirectoryName(d.FileName), Path.GetFileNameWithoutExtension(d.FileName) + "_compressed.mp4"); } };
        AddLabel(batch ? L10n.T("輸出資料夾") : L10n.T("輸出新檔"), 26, 177, 120, 24); destination.SetBounds(26, 204, 565, 30); Controls.Add(destination);
        Setup(save, L10n.T("另存位置"), 605, 201, 108); save.Click += delegate { if (batch) { PickDirectory(false); return; } using(var d = new SaveFileDialog { Filter = L10n.T("MP4 影片|*.mp4"), FileName = destination.Text, OverwritePrompt = true }) if(d.ShowDialog() == DialogResult.OK) destination.Text = d.FileName; };
        AddLabel(L10n.T("壓縮程度"), 26, 249, 130, 24); quality.SetBounds(26, 278, 220, 30); quality.DropDownStyle = ComboBoxStyle.DropDownList; quality.Items.AddRange(new object[] { L10n.T("畫質優先（建議）"), L10n.T("平衡"), L10n.T("容量優先") }); quality.SelectedIndex = 0; Controls.Add(quality);
        AddLabel(L10n.T("影片編碼"), 268, 249, 180, 24); codec.SetBounds(268, 278, 445, 30); codec.DropDownStyle = ComboBoxStyle.DropDownList; codec.Items.AddRange(new object[] { L10n.T("H.265 · 壓縮效率優先"), L10n.T("H.264 · 播放相容性優先") }); codec.SelectedIndex = 0; Controls.Add(codec);
        AddLabel(batch ? L10n.T("保留解析度、影格時間與音訊。H.265 播放需裝置支援；HDR 暫不支援。") :
            L10n.T("保留影格時間與音訊。H.265 播放需裝置支援；HDR 暫不支援。"), 26, 319, 690, 25);
        AddLabel(L10n.T("處理偏好"), 26, 354, 180, 24); priority.SetBounds(26, 382, 220, 30); priority.DropDownStyle = ComboBoxStyle.DropDownList; priority.Items.AddRange(new object[] { L10n.T("速度優先"), L10n.T("容量優先") }); priority.SelectedIndex = 0; Controls.Add(priority);
        AddLabel(L10n.T("硬體加速（編碼）"), 268, 354, 300, 24); acceleration.SetBounds(268, 382, 445, 30); acceleration.DropDownStyle = ComboBoxStyle.DropDownList; acceleration.Items.Add(L10n.T("偵測中…")); acceleration.SelectedIndex = 0; acceleration.Enabled = false; Controls.Add(acceleration);
        codec.SelectedIndexChanged += delegate { RefreshHardware(); };
        Shown += delegate { DetectHardware(); };
        int actionY = batch ? 446 : 535;
        if (!batch)
        {
            ClientSize = new Size(740, 704); MinimumSize = Size;
            sourceResolution = AddLabel(L10n.T("原始解析度：選取影片後顯示"), 26, 428, 660, 24);
            AddLabel(L10n.T("輸出解析度"), 26, 465, 110, 26);
            resolution.SetBounds(135, 458, 390, 30);
            resolution.Items.Add(L10n.T("保留原始尺寸"));
            resolution.SelectedIndex = 0;
            resolution.Enabled = false;
            Controls.Add(resolution);
            source.TextChanged += delegate { ReadSourceResolution(); };
            Setup(compare, L10n.T("比較三種解析度"), 548, 454, 165);
            compare.Enabled = false;
            compare.Click += delegate { Execute(false, true, true); };
            discardLarger.Text = L10n.T("壓完沒變小就丟棄新檔");
            discardLarger.Checked = true;
            discardLarger.SetBounds(26, 494, 310, 26);
            Controls.Add(discardLarger);
            Setup(estimate, L10n.T("快速預估"), 348, actionY, 110);
            estimate.Enabled = false;
            estimate.Click += delegate { Execute(false, true); };
            foreach (var setting in new[] { quality, codec, priority, acceleration, resolution })
                setting.SelectedIndexChanged += delegate { ClearEstimate(); };
        }
        Setup(run, L10n.T("開始壓縮"), 26, actionY, 140); Setup(preview, batch ? L10n.T("逐支試壓前 10 秒") : L10n.T("試壓前 10 秒"), 180, actionY, 155); Setup(cancel, L10n.T("取消"), batch ? 349 : 468, actionY, batch ? 95 : 70); Setup(folder, L10n.T("開啟輸出位置"), 548, actionY, 165);
        cancel.Enabled = false; folder.Enabled = false;
        run.Click += delegate { Begin(false); }; preview.Click += delegate { Begin(true); }; cancel.Click += delegate { if(engine != null) { engine.Cancelled = true; cancel.Enabled = false; status.Text = L10n.T("正在取消，清理未完成檔案…"); } };
        folder.Click += delegate { if(lastOutput != null) Process.Start("explorer.exe", (batch ? "" : "/select,") + VideoEngine.Quote(lastOutput)); };
        bar.SetBounds(26, actionY + 52, 687, 18); Controls.Add(bar); status.SetBounds(26, actionY + 83, 687, batch ? 48 : 75); status.Text = L10n.T("先試壓並播放比較；實際縮小幅度取決於原始影片。"); Controls.Add(status);
        FormClosing += delegate(object sender, FormClosingEventArgs e) { if(worker != null && worker.IsBusy) { e.Cancel = true; engine.Cancelled = true; status.Text = L10n.T("正在取消，完成後即可關閉。"); } };
    }
    Label AddLabel(string text, int x, int y, int width, int height) { var l = new Label { Text = text }; l.SetBounds(x,y,width,height); Controls.Add(l); return l; }
    void Setup(Button b, string text, int x, int y, int width) { b.Text = text; b.SetBounds(x,y,width,36); Controls.Add(b); }
    protected void Busy(bool busy)
    {
        foreach(Control c in new Control[] { choose,save,run,preview,source,destination,quality,codec,priority,acceleration }) c.Enabled = !busy;
        cancel.Enabled = busy;
        resolution.Enabled = !busy && resolution.Items.Count > 1;
        estimate.Enabled = !busy && !detecting && source.Text.Length > 0;
        compare.Enabled = !detecting && resolution.Enabled;
        discardLarger.Enabled = !busy;
    }

    void ClearEstimate()
    {
        if (!hasEstimate) return;
        hasEstimate = false;
        status.Text = L10n.T("設定已變更，可重新快速預估容量。");
        bar.Value = 0;
    }

    void ReadSourceResolution()
    {
        ClearEstimate();
        string input = source.Text;
        resolution.Items.Clear();
        resolution.Items.Add(L10n.T("保留原始尺寸"));
        resolution.SelectedIndex = 0;
        resolution.Enabled = false;
        compare.Enabled = false;
        estimate.Enabled = !detecting;
        sourceResolution.Text = L10n.T("正在讀取原始解析度…");
        var reader = new BackgroundWorker();
        reader.DoWork += delegate(object sender, DoWorkEventArgs e) { e.Result = VideoEngine.ReadResolution(input); };
        reader.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
        {
            reader.Dispose();
            if (IsDisposed || source.Text != input) return;
            if (e.Error != null) { sourceResolution.Text = L10n.T("無法讀取原始解析度。"); return; }
            Size original = (Size)e.Result;
            sourceResolution.Text = L10n.T("原始解析度：") + FormatResolution(original);
            resolution.Items[0] = L10n.T("保留原始尺寸 · ") + FormatResolution(original);
            for (int i = 1; i < scales.Length; i++)
                resolution.Items.Add(scales[i] + "% · " + FormatResolution(VideoEngine.ScaledSize(original, scales[i])));
            resolution.SelectedIndex = 0;
            resolution.Enabled = worker == null || !worker.IsBusy;
            compare.Enabled = !detecting && resolution.Enabled;
        };
        reader.RunWorkerAsync();
    }

    static string FormatResolution(Size size) { return size.Width + " × " + size.Height; }
    void RefreshHardware()
    {
        if (detecting) return;
        acceleration.Items.Clear();
        acceleration.Items.Add(L10n.T("自動（可用時使用硬體）")); acceleration.Items.Add(L10n.T("CPU 軟體編碼"));
        foreach (string hw in available[codec.SelectedIndex == 1]) acceleration.Items.Add(hw == "nvenc" ? "NVIDIA NVENC" : hw == "qsv" ? "Intel Quick Sync" : "AMD AMF");
        acceleration.SelectedIndex = 0;
    }
    void DetectHardware()
    {
        run.Enabled = preview.Enabled = false; status.Text = L10n.T("正在測試硬體編碼器，請稍候…");
        var detector = new BackgroundWorker();
        detector.DoWork += delegate {
            foreach (bool h264 in new bool[] { false, true }) {
                var list = new List<string>();
                foreach (string hw in new string[] { "nvenc", "qsv", "amf" }) if (VideoEngine.HardwareAvailable(h264, hw)) list.Add(hw);
                available[h264] = list;
            }
        };
        detector.RunWorkerCompleted += delegate {
            detecting = false; RefreshHardware(); acceleration.Enabled = run.Enabled = preview.Enabled = true;
            estimate.Enabled = sourceResolution != null && source.Text.Length > 0;
            compare.Enabled = resolution.Enabled && resolution.Items.Count > 1;
            status.Text = sourceResolution == null ? L10n.T("硬體偵測完成；自動模式無可用硬體時使用 CPU。建議先試壓前 10 秒。") :
                L10n.T("選好輸出解析度後，可快速預估容量或試壓前 10 秒比較畫質。");
        };
        detector.RunWorkerAsync();
    }
    void PickDirectory(bool pickSource)
    {
        using (var dialog = new FolderBrowserDialog { Description = pickSource ? L10n.T("選取影片所在的資料夾") : L10n.T("選取壓縮影片的輸出資料夾"), ShowNewFolderButton = !pickSource })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (pickSource) source.Text = dialog.SelectedPath;
            destination.Text = pickSource ? Path.Combine(dialog.SelectedPath, "壓縮完成") : dialog.SelectedPath;
        }
    }
    protected virtual void Begin(bool sample) { Execute(sample, false); }

    void Execute(bool sample, bool estimating, bool comparing = false)
    {
        if (detecting) return;
        if (!File.Exists(source.Text)) { MessageBox.Show(L10n.T("請先選取 MP4 影片。")); return; }
        string input = source.Text, output = null;
        try { if (!estimating) { output = Path.GetFullPath(destination.Text); if(sample) output = Path.Combine(Path.GetDirectoryName(output), Path.GetFileNameWithoutExtension(output) + "_preview_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".mp4"); } }
        catch(Exception e) { MessageBox.Show(e.Message); return; }
        int q = quality.SelectedIndex; bool h264 = codec.SelectedIndex == 1;
        bool speed = priority.SelectedIndex == 0;
        var devices = available[h264];
        string hardware = acceleration.SelectedIndex == 1 || devices.Count == 0 ? "cpu" : devices[acceleration.SelectedIndex == 0 ? 0 : acceleration.SelectedIndex - 2];
        int scale = scales[Math.Max(0, resolution.SelectedIndex)];
        bool protectSize = !sample && !estimating && discardLarger.Checked;
        long before = 0;
        hasEstimate = false;
        engine = new VideoEngine(); bar.Value = 0; Busy(true);
        status.Text = comparing ? L10n.T("正在用相同片段比較三種解析度…") : estimating ? L10n.T("正在取樣編碼以預估容量…") : L10n.T("正在分析與壓縮，請稍候…");
        worker = new BackgroundWorker { WorkerReportsProgress = true };
        worker.DoWork += delegate(object sender, DoWorkEventArgs e)
        {
            before = new FileInfo(input).Length;
            Action<int> progress = n => worker.ReportProgress(n);
            if (comparing) e.Result = engine.EstimateSizes(input, q, h264, speed, hardware, comparisonScales, progress);
            else if (estimating) e.Result = engine.Estimate(input, q, h264, speed, hardware, scale, progress);
            else e.Result = engine.Compress(input, output, q, h264, sample, speed, hardware, scale,
                protectSize ? (long?)before : null, progress);
        };
        worker.ProgressChanged += delegate(object sender, ProgressChangedEventArgs e) { bar.Value = e.ProgressPercentage; status.Text = engine.EncoderUsed + (estimating ? L10n.T(" · 預估進度 ") : L10n.T(" · 壓縮進度 ")) + e.ProgressPercentage + "%"; };
        worker.RunWorkerCompleted += delegate(object sender, RunWorkerCompletedEventArgs e)
        {
            Busy(false);
            if(e.Error != null) { status.Text = e.Error is OperationCanceledException ? L10n.T("已取消，原檔保留。") : (estimating ? L10n.T("預估失敗，原檔保留。") : L10n.T("壓縮失敗，原檔保留。")); if(!(e.Error is OperationCanceledException)) MessageBox.Show(e.Error.Message, L10n.T("無法完成")); return; }
            if (comparing)
            {
                ShowComparison(before, (long[])e.Result);
                return;
            }
            if (estimating)
            {
                ShowEstimate(before, (long)e.Result);
                return;
            }
            long after = (long)e.Result;
            if (protectSize && after >= before)
            {
                status.Text = L10n.T("原檔 ") + FormatSize(before) + L10n.T(" → 壓縮結果 ") + FormatSize(after) + L10n.T("。容量未縮小，已丟棄新檔。");
                return;
            }
            lastOutput = output; folder.Enabled = true;
            status.Text = engine.EncoderUsed + " · " + (sample ? L10n.T("試壓完成：") + FormatSize(after) + L10n.T("。請播放比較畫質；試壓大小不能直接與整支影片比較。") : L10n.T("完成：") + FormatSize(before) + " → " + FormatSize(after) + (after < before ? L10n.T("，減少 ") + (100.0 * (before-after)/before).ToString("F1") + "%" : L10n.T("。此設定未縮小，可試用其他壓縮程度。")));
        };
        worker.RunWorkerAsync();
    }

    static string EstimateChange(long before, long predicted)
    {
        double difference = 100.0 * (predicted - before) / before;
        if (predicted > before) return L10n.T("約多 ") + FormatSize(predicted - before) + "（" + difference.ToString("F1") + "%）";
        if (predicted < before) return L10n.T("約省 ") + FormatSize(before - predicted) + "（" + (-difference).ToString("F1") + "%）";
        return L10n.T("容量約相同");
    }

    void ShowEstimate(long before, long predicted)
    {
        status.Text = L10n.T("原檔 ") + FormatSize(before) + L10n.T(" → 預估 ") + FormatSize(predicted) + "，" + EstimateChange(before, predicted) +
            L10n.T("\r\n取樣預估，實際容量可能有差異。可調整解析度後重新預估。");
        hasEstimate = true;
    }

    void ShowComparison(long before, long[] estimates)
    {
        status.Text = L10n.T("比較完成。選擇一個解析度即可套用。");
        using (var dialog = new Form { Text = L10n.T("比較三種解析度"), ClientSize = new Size(660, 248),
            StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, Font = Font })
        {
            var detail = new Label { Text = L10n.T("原檔 ") + FormatSize(before) + L10n.T("。使用相同取樣片段，實際容量可能有差異。") };
            detail.SetBounds(16, 16, 628, 30);
            var results = new ListView { View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false,
                HeaderStyle = ColumnHeaderStyle.Nonclickable };
            results.SetBounds(16, 50, 628, 133);
            results.Columns.Add(L10n.T("輸出解析度"), 260);
            results.Columns.Add(L10n.T("預估容量"), 130);
            results.Columns.Add(L10n.T("與原檔相比"), 225);
            for (int i = 0; i < estimates.Length; i++)
            {
                int index = Array.IndexOf(scales, comparisonScales[i]);
                results.Items.Add(new ListViewItem(new[] { resolution.Items[index].ToString(), FormatSize(estimates[i]),
                    EstimateChange(before, estimates[i]) }) { Tag = index });
            }
            var apply = new Button { Text = L10n.T("套用解析度"), DialogResult = DialogResult.OK, Enabled = false };
            apply.SetBounds(400, 197, 118, 36);
            var close = new Button { Text = L10n.T("關閉"), DialogResult = DialogResult.Cancel };
            close.SetBounds(526, 197, 118, 36);
            results.SelectedIndexChanged += delegate { apply.Enabled = results.SelectedItems.Count == 1; };
            int selectedIndex = -1;
            apply.Click += delegate { selectedIndex = results.SelectedIndices[0]; };
            dialog.Controls.AddRange(new Control[] { detail, results, apply, close });
            dialog.AcceptButton = apply;
            dialog.CancelButton = close;
            if (dialog.ShowDialog(this) == DialogResult.OK && selectedIndex >= 0)
            {
                resolution.SelectedIndex = (int)results.Items[selectedIndex].Tag;
                ShowEstimate(before, estimates[selectedIndex]);
                return;
            }
        }
        status.Text = L10n.T("比較完成。可再次開啟比較並套用解析度。");
    }
    protected static string FormatSize(long bytes) { return (bytes/1048576.0).ToString("F1") + " MB"; }
    [STAThread] public static int Main(string[] args)
    {
        if(args.Length >= 3 && args[0] == "--compress") { try { new VideoEngine().Compress(args[1],args[2], args.Length > 3 ? int.Parse(args[3]) : 0, args.Length > 4 && args[4] == "h264", false, delegate(int n) {}); return 0; } catch { return 1; } }
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false); Application.Run(new VideoCompressor()); return 0;
    }
}
