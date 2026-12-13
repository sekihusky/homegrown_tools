using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class Hop
{
    public int Number;
    public string Address = "", Rtt = "", Node = "", Link = "";
    public int? Loss;
}

internal sealed class Route
{
    internal readonly SortedDictionary<int, Hop> Hops = new SortedDictionary<int, Hop>();
    readonly bool full;
    readonly IPAddress target;
    string link = "";
    static readonly Regex Row = new Regex(@"^\s*(\d{1,2})\s+(.+?)\s*$");
    static readonly Regex Ratio = new Regex(@"(\d+)\s*/\s*(\d+)\s*=\s*(\d+)\s*[%％]");
    static readonly Regex Time = new Regex(@"([<＜]?\s*\d+)\s*(?:ms|毫秒|ミリ秒|밀리초)", RegexOptions.IgnoreCase);

    internal Route(IPAddress target, bool full) { this.target = target; this.full = full; }

    internal static string Host(string input)
    {
        string host = input.Trim();
        Uri uri;
        if (Uri.TryCreate(host, UriKind.Absolute, out uri) &&
            (uri.Scheme == "http" || uri.Scheme == "https")) host = uri.DnsSafeHost;
        IPAddress ip;
        if (IPAddress.TryParse(host, out ip)) return ip.ToString();
        if (Uri.CheckHostName(host) != UriHostNameType.Dns || host.StartsWith("-"))
            throw new ArgumentException(L10n.T("請輸入有效的主機名稱、IP 或 HTTP(S) 網址。"));
        return new IdnMapping().GetAscii(host);
    }

    // Parse numbers and addresses, independent of the command's translated headings.
    internal bool Read(string line)
    {
        MatchCollection loss = Ratio.Matches(line);
        if (full && loss.Count == 1 && line.TrimEnd().EndsWith("|"))
        {
            link = loss[0].Groups[3].Value + "%";
            return false;
        }
        Match row = Row.Match(line);
        if (!row.Success) return false;
        int index = int.Parse(row.Groups[1].Value);
        string body = row.Groups[2].Value;
        string last = Regex.Match(body, @"\S+$").Value;
        IPAddress ip;
        bool address = (last.Contains(".") || last.Contains(":")) && IPAddress.TryParse(last, out ip);
        if (!address && !body.Contains("*") && loss.Count == 0) return false;
        Hop hop;
        if (!Hops.TryGetValue(index, out hop)) Hops[index] = hop = new Hop { Number = index };
        if (address) hop.Address = last;
        if (full && index > 0 && link.Length > 0) { hop.Link = link; link = ""; }
        MatchCollection times = Time.Matches(body);
        if (times.Count > 0)
            hop.Rtt = String.Join(" / ", times.Cast<Match>().Select(t => t.Groups[1].Value.Replace(" ", "")));
        if (full && loss.Count > 0)
        {
            hop.Loss = int.Parse(loss[0].Groups[3].Value);
            if (loss.Count > 1) hop.Node = loss[1].Groups[3].Value + "%";
        }
        return true;
    }

    internal string Summary()
    {
        if (Hops.Count == 0) return L10n.T("沒有可解析的節點，請查看原始輸出。");
        Hop end = Hops.Values.Last();
        IPAddress actual;
        if (end.Number == 0 || !IPAddress.TryParse(end.Address, out actual) || !actual.Equals(target))
            return L10n.T("未確認抵達目標，可能是 ICMP 受限或路徑中斷。");
        if (!full) return L10n.T("已抵達目標。完整診斷可測量封包遺失率。");
        if (!end.Loss.HasValue) return L10n.T("已抵達目標，但未取得完整統計。請查看原始輸出。");
        if (end.Loss == 0) return Hops.Values.Any(h => h.Loss > 0 || h.Address == "")
            ? L10n.T("目標未測得丟包。中間節點可能限制 ICMP 回應。")
            : L10n.T("本次測試未測得目標丟包。");
        int first = end.Number;
        while (first > 1 && Hops.ContainsKey(first - 1) && Hops[first - 1].Loss > 0 && Hops[first - 1].Loss < 100) first--;
        return String.Format(L10n.T("目標丟包 {0}%。第 {1} 跳起連續測得丟包，請重測確認。"), end.Loss, first);
    }

    internal static async Task<int> Probe(IPAddress ip, bool full, int count, int timeout,
        Action<string> receive, CancellationToken token)
    {
        string args = full ? "-n -q " + count : "-d";
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, full ? "pathping.exe" : "tracert.exe"),
            args + " -w " + timeout + " " + ip)
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage)
        };
        token.ThrowIfCancellationRequested();
        using (var process = Process.Start(start))
        using (token.Register(delegate {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        }))
        {
            var errors = process.StandardError.ReadToEndAsync();
            string line;
            while ((line = await process.StandardOutput.ReadLineAsync()) != null)
            {
                token.ThrowIfCancellationRequested();
                receive(line);
            }
            string error = await errors;
            if (error.Length > 0) receive(error);
            await Task.Run(() => process.WaitForExit());
            token.ThrowIfCancellationRequested();
            return process.ExitCode;
        }
    }
}

internal sealed class PathDiagnostics : Form
{
    readonly TextBox target = new TextBox();
    readonly RadioButton fast = new RadioButton { Text = L10n.T("快速追蹤"), AutoSize = true, Checked = true };
    readonly RadioButton full = new RadioButton { Text = L10n.T("完整診斷"), AutoSize = true };
    readonly NumericUpDown count = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 20, Width = 70, Enabled = false };
    readonly NumericUpDown timeout = new NumericUpDown { Minimum = 100, Maximum = 5000, Value = 1000, Increment = 100, Width = 88 };
    readonly Button start = ActionButton(L10n.T("開始診斷"));
    readonly Button stop = ActionButton(L10n.T("停止"));
    readonly Button copy = ActionButton(L10n.T("複製結果"));
    readonly Button export = ActionButton(L10n.T("匯出 CSV"));
    readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
    readonly DataGridView grid = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
        AllowUserToDeleteRows = false, RowHeadersVisible = false, BackgroundColor = Color.White,
        BorderStyle = BorderStyle.None, CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
        GridColor = Color.FromArgb(228, 234, 242), SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EnableHeadersVisualStyles = false };
    readonly TextBox raw = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, WordWrap = false,
        ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 10), BackColor = Color.White };
    readonly Label status = Caption("");
    readonly ProgressBar progress = new ProgressBar { Dock = DockStyle.Fill, Height = 6 };
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer { Interval = 500 };
    readonly Stopwatch elapsed = new Stopwatch();
    static readonly Color Ink = Color.FromArgb(31, 49, 78);
    CancellationTokenSource active;
    Route route;
    string running = "";

    static Button ActionButton(string text)
    {
        return new Button { Text = text, AutoSize = true, Padding = new Padding(9, 4, 9, 4),
            FlatStyle = FlatStyle.Flat, BackColor = Color.White };
    }
    static Label Caption(string text)
    {
        return new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 6, 6, 6) };
    }

    internal PathDiagnostics()
    {
        Text = L10n.T("網路路徑診斷");
        Font = new Font("Microsoft JhengHei UI", 10);
        BackColor = Color.FromArgb(244, 247, 251);
        ForeColor = Ink;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1030, 660);
        MinimumSize = SizeFromClientSize(new Size(830, 520));
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(19), ColumnCount = 1, RowCount = 8 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 8; i++) panel.RowStyles.Add(i == 5 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        var heading = Caption(Text);
        heading.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        panel.Controls.Add(heading, 0, 0);
        var address = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 1 };
        foreach (int n in new[] { 0, 1, 0, 0 }) address.ColumnStyles.Add(n == 1 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
        target.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        target.AccessibleName = L10n.T("目標");
        start.BackColor = Color.FromArgb(26, 92, 181);
        start.ForeColor = Color.White;
        address.Controls.Add(Caption(L10n.T("目標")), 0, 0);
        address.Controls.Add(target, 1, 0);
        address.Controls.Add(start, 2, 0);
        address.Controls.Add(stop, 3, 0);
        panel.Controls.Add(address, 0, 1);
        var options = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        options.Controls.AddRange(new Control[] { fast, full, Caption(L10n.T("每跳次數")), count, Caption(L10n.T("逾時 (ms)")), timeout });
        panel.Controls.Add(options, 0, 2);
        status.Text = L10n.T("輸入主機名稱、IP 或網址。完整診斷可能需要數分鐘。");
        panel.Controls.Add(status, 0, 3);
        panel.Controls.Add(progress, 0, 4);
        var map = new TabPage(L10n.T("路徑圖"));
        map.Controls.Add(grid);
        var log = new TabPage(L10n.T("原始輸出"));
        log.Controls.Add(raw);
        tabs.TabPages.AddRange(new[] { map, log });
        panel.Controls.Add(tabs, 0, 5);
        panel.Controls.Add(Caption(L10n.T("中間節點可能限制 ICMP。請比對後續節點與目標，勿單憑丟包率判定故障。")), 0, 6);
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        actions.Controls.AddRange(new Control[] { copy, export });
        panel.Controls.Add(actions, 0, 7);
        Controls.Add(panel);
        grid.RowTemplate.MinimumHeight = 35;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersHeight = 42;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Ink;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(218, 234, 255);
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.Alignment = grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        string[] names = { L10n.T("跳數"), "IP", "RTT (ms)", L10n.T("累計丟包"), L10n.T("節點丟包"), L10n.T("鏈路丟包"), L10n.T("狀態") };
        int[] widths = { 68, 153, 115, 91, 91, 91, 113 };
        for (int i = 0; i < names.Length; i++)
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = names[i], FillWeight = widths[i],
                MinimumWidth = widths[i], SortMode = DataGridViewColumnSortMode.NotSortable });
        grid.CellPainting += PaintPath;
        full.CheckedChanged += delegate { count.Enabled = full.Checked && active == null; };
        start.Click += async delegate { await Run(); };
        stop.Click += delegate { if (active != null) active.Cancel(); };
        copy.Click += delegate { Save(true); };
        export.Click += delegate { Save(false); };
        FormClosing += delegate(object sender, FormClosingEventArgs e) {
            if (active != null) { active.Cancel(); e.Cancel = true; closeAfterStop = true; }
        };
        clock.Tick += delegate { status.Text = running + "   " + elapsed.Elapsed.ToString(@"mm\:ss"); };
        FormClosed += delegate { clock.Dispose(); };
        stop.Enabled = copy.Enabled = export.Enabled = false;
        AcceptButton = start;
        ActiveControl = target;
    }

    bool closeAfterStop;

    void PaintPath(object sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex != 0 || e.RowIndex < 0) return;
        e.PaintBackground(e.CellBounds, true);
        var box = e.CellBounds;
        int x = box.Left + 18, y = box.Top + box.Height / 2;
        using (var pen = new Pen(Color.Silver, 2))
        {
            if (e.RowIndex > 0) e.Graphics.DrawLine(pen, x, box.Top, x, y);
            if (e.RowIndex < grid.RowCount - 1) e.Graphics.DrawLine(pen, x, y, x, box.Bottom);
        }
        using (var dot = new SolidBrush(grid.Rows[e.RowIndex].Cells[6].Style.ForeColor))
            e.Graphics.FillEllipse(dot, x - 6, y - 6, 12, 12);
        e.PaintContent(box);
        e.Handled = true;
    }

    void Render()
    {
        grid.Rows.Clear();
        foreach (Hop hop in route.Hops.Values)
        {
            bool missing = hop.Address.Length == 0 || hop.Loss == 100;
            bool loss = hop.Loss > 0;
            string state = hop.Number == 0 ? L10n.T("本機端") : missing ? L10n.T("未回應") :
                loss ? L10n.T("測得丟包") : hop.Rtt.Length == 0 ? L10n.T("已識別") : L10n.T("有回應");
            int i = grid.Rows.Add(hop.Number, hop.Address, hop.Rtt,
                hop.Loss.HasValue ? hop.Loss + "%" : "", hop.Node, hop.Link, state);
            var cell = grid.Rows[i].Cells[6];
            cell.Style.ForeColor = missing ? Color.DimGray : loss ? Color.DarkRed :
                hop.Rtt.Length == 0 ? Color.RoyalBlue : Color.Teal;
        }
        grid.ClearSelection();
    }

    async Task Run()
    {
        if (active != null) return;
        string host;
        try { host = Route.Host(target.Text); }
        catch (ArgumentException ex) { status.Text = ex.Message; target.Focus(); return; }
        active = new CancellationTokenSource();
        var token = active.Token;
        bool detailed = full.Checked;
        target.Enabled = fast.Enabled = full.Enabled = start.Enabled = timeout.Enabled = count.Enabled = copy.Enabled = export.Enabled = false;
        stop.Enabled = true;
        grid.Rows.Clear();
        raw.Clear();
        tabs.SelectedIndex = 0;
        for (int i = 3; i <= 5; i++) grid.Columns[i].Visible = detailed;
        progress.Style = ProgressBarStyle.Marquee;
        running = status.Text = L10n.T("正在解析主機…");
        elapsed.Restart();
        clock.Start();
        try
        {
            IPAddress ip;
            if (!IPAddress.TryParse(host, out ip))
            {
                var lookup = Dns.GetHostAddressesAsync(host);
                if (await Task.WhenAny(lookup, Task.Delay(15000, token)) != lookup)
                {
                    token.ThrowIfCancellationRequested();
                    throw new TimeoutException(L10n.T("主機解析逾時。"));
                }
                var ips = await lookup;
                ip = ips.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork) ?? ips.FirstOrDefault();
                if (ip == null) throw new SocketException((int)SocketError.HostNotFound);
            }
            route = new Route(ip, detailed);
            running = status.Text = (detailed ? "pathping" : "tracert") + "   " + ip;
            int code = await Route.Probe(ip, detailed, (int)count.Value, (int)timeout.Value, line => {
                raw.AppendText(line + Environment.NewLine);
                if (route.Read(line)) Render();
            }, token);
            status.Text = code == 0 ? route.Summary() : String.Format(L10n.T("診斷失敗（代碼 {0}），請查看原始輸出。"), code);
            if (code != 0 || grid.RowCount == 0) tabs.SelectedIndex = 1;
        }
        catch (OperationCanceledException) { status.Text = L10n.T("已停止"); }
        catch (Exception ex) { status.Text = L10n.T("診斷失敗：") + ex.Message; }
        finally
        {
            clock.Stop();
            elapsed.Stop();
            progress.Style = ProgressBarStyle.Blocks;
            stop.Enabled = false;
            target.Enabled = fast.Enabled = full.Enabled = start.Enabled = timeout.Enabled = true;
            count.Enabled = detailed;
            copy.Enabled = raw.TextLength > 0;
            export.Enabled = grid.RowCount > 0;
            active.Dispose();
            active = null;
            if (closeAfterStop) BeginInvoke(new Action(Close));
        }
    }

    static string Quote(object value)
    {
        return "\"" + Convert.ToString(value).Replace("\"", "\"\"") + "\"";
    }

    string Csv()
    {
        var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToArray();
        var text = new StringBuilder();
        text.AppendLine(String.Join(",", columns.Select(c => Quote(c.HeaderText))));
        foreach (DataGridViewRow row in grid.Rows)
            text.AppendLine(String.Join(",", columns.Select(c => Quote(row.Cells[c.Index].Value))));
        return text.ToString();
    }

    void Save(bool clipboard)
    {
        try
        {
            if (clipboard)
            {
                Clipboard.SetText(status.Text + Environment.NewLine + raw.Text);
                return;
            }
            using (var dialog = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "route-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv" })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    File.WriteAllText(dialog.FileName, Csv(), new UTF8Encoding(true));
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new PathDiagnostics());
    }
}
