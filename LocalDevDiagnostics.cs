using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class LocalDevDiagnostics : Form
{
    static readonly int[] CommonPorts = { 80, 443, 3000, 3001, 3306, 4200, 5000, 5173, 5432, 6379, 8000, 8080, 8443, 8888, 9000, 27017 };
    readonly DataGridView ports = Table("協定", "本機位址", "連接埠", "PID", "程式");
    readonly DataGridView versions = Table("工具", "版本", "執行檔路徑");
    readonly Button refresh = new Button { AutoSize = true, Text = L10n.T("重新整理") };
    readonly CheckBox allPorts = new CheckBox { AutoSize = true, Text = L10n.T("顯示所有連接埠") };
    readonly Label status = new Label { AutoSize = true, Padding = new Padding(8, 6, 0, 0) };
    PortBinding[] bindings = new PortBinding[0];
    string portError;

    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new LocalDevDiagnostics());
    }

    internal LocalDevDiagnostics()
    {
        Text = L10n.T("本機開發診斷");
        ClientSize = new Size(930, 565);
        MinimumSize = new Size(680, 420);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Microsoft JhengHei UI", 10);
        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        toolbar.Controls.AddRange(new Control[] { refresh, allPorts, status });
        var sections = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(8, 0, 8, 8) };
        sections.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        sections.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        sections.Controls.Add(Section("連接埠占用", ports), 0, 0);
        sections.Controls.Add(Section("開發環境版本", versions), 0, 1);
        ports.Columns[2].ValueType = typeof(int);
        ports.Columns[3].ValueType = typeof(int);
        versions.Columns[2].FillWeight = 180;
        Controls.Add(sections);
        Controls.Add(toolbar);
        Shown += async delegate { await RefreshDiagnostics(); };
        refresh.Click += async delegate { await RefreshDiagnostics(); };
        allPorts.CheckedChanged += delegate { if (refresh.Enabled) ShowPorts(); };
    }

    async Task RefreshDiagnostics()
    {
        refresh.Enabled = false;
        status.Text = L10n.T("正在檢查…");
        var portCheck = Task.Run(() => ReadBindings(Run(Path.Combine(Environment.SystemDirectory, "netstat.exe"), "-ano")));
        var tools = new[] { "PHP", "Node.js", "Git" };
        var commands = new[] { "php.exe", "node.exe", "git.exe" };
        var checks = tools.Select((name, index) => Task.Run(() => ReadVersion(name, commands[index]))).ToArray();

        try
        {
            portError = null;
            bindings = await portCheck;
        }
        catch (Exception ex)
        {
            bindings = new PortBinding[0];
            portError = L10n.T("無法讀取連接埠") + " · " + ex.Message;
        }

        string[][] results = await Task.WhenAll(checks);
        if (IsDisposed || Disposing) return;
        versions.Rows.Clear();
        foreach (string[] row in results) versions.Rows.Add(row);
        refresh.Enabled = true;
        ShowPorts();
    }

    void ShowPorts()
    {
        ports.Rows.Clear();
        var occupied = new HashSet<int>();
        foreach (PortBinding binding in bindings)
        {
            if (!allPorts.Checked && !CommonPorts.Contains(binding.Port)) continue;
            ports.Rows.Add(binding.Protocol, binding.Address, binding.Port, binding.Pid, binding.ProcessName);
            occupied.Add(binding.Port);
        }
        status.Text = portError ?? (allPorts.Checked
            ? String.Format(L10n.T("有 {0} 個連接埠被占用"), occupied.Count)
            : String.Format(L10n.T("常用連接埠有 {0}／{1} 個被占用"), occupied.Count, CommonPorts.Length));
    }

    internal sealed class PortBinding
    {
        public string Protocol, Address, ProcessName;
        public int Port, Pid;
    }

    internal static PortBinding[] ReadBindings(string output)
    {
        var bindings = new List<PortBinding>();
        var names = new Dictionary<int, string>();
        foreach (string line in output.Split('\n'))
        {
            string[] fields = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 4) continue;
            string protocol = fields[0];
            // TCP listeners have a wildcard peer and port zero, independent of state localization.
            bool tcpListener = protocol == "TCP" && fields.Length >= 5
                && (fields[2] == "0.0.0.0:0" || fields[2] == "[::]:0");
            if (!tcpListener && protocol != "UDP") continue;

            string local = fields[1];
            int colon = local.LastIndexOf(':');
            int port, pid;
            if (colon < 0 || !Int32.TryParse(local.Substring(colon + 1), NumberStyles.None, CultureInfo.InvariantCulture, out port)
                || !Int32.TryParse(fields[fields.Length - 1], NumberStyles.None, CultureInfo.InvariantCulture, out pid))
                continue;

            string name;
            if (!names.TryGetValue(pid, out name))
            {
                try { using (var process = Process.GetProcessById(pid)) name = process.ProcessName; }
                catch (ArgumentException) { name = L10n.T("無法取得程式名稱"); }
                catch (InvalidOperationException) { name = L10n.T("無法取得程式名稱"); }
                catch (System.ComponentModel.Win32Exception) { name = L10n.T("無法取得程式名稱"); }
                names.Add(pid, name);
            }

            bindings.Add(new PortBinding { Protocol = protocol, Address = local.Substring(0, colon), Port = port, Pid = pid, ProcessName = name });
        }
        return bindings.OrderBy(binding => binding.Port).ThenBy(binding => binding.Protocol).ToArray();
    }

    static string[] ReadVersion(string name, string executable)
    {
        string path = "";
        try
        {
            foreach (string entry in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                string directory = Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"'));
                if (!Path.IsPathRooted(directory) || directory.Length < 3 ||
                    ((directory[1] != ':' || (directory[2] != Path.DirectorySeparatorChar && directory[2] != Path.AltDirectorySeparatorChar)) && !directory.StartsWith(@"\\", StringComparison.Ordinal))) continue;
                string candidate = Path.Combine(directory, executable);
                if (!File.Exists(candidate)) continue;
                path = candidate;
                break;
            }

            if (path.Length == 0) return new[] { name, L10n.T("PATH 中找不到"), "" };
            string output = Run(path, "--version");
            string version = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return new[] { name, version ?? L10n.T("無法取得版本"), path };
        }
        catch (Exception ex)
        {
            return new[] { name, L10n.T("無法取得版本") + " · " + ex.Message, path };
        }
    }

    static string Run(string executable, string arguments)
    {
        var options = new ProcessStartInfo(executable, arguments)
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        using (var process = Process.Start(options))
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> error = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(8000))
            {
                try { process.Kill(); }
                catch (InvalidOperationException) { }
                throw new TimeoutException(L10n.T("檢查逾時"));
            }
            if (!Task.WaitAll(new Task[] { output, error }, 1000))
                throw new TimeoutException(L10n.T("檢查逾時"));
            if (process.ExitCode != 0)
                throw new InvalidOperationException(String.Format(L10n.T("命令結束代碼 {0}"), process.ExitCode));
            return output.Result;
        }
    }

    static DataGridView Table(params string[] columns)
    {
        var table = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, BackgroundColor = SystemColors.Window
        };
        for (int i = 0; i < columns.Length; i++) table.Columns.Add("column" + i, L10n.T(columns[i]));
        return table;
    }

    static GroupBox Section(string title, Control table)
    {
        var section = new GroupBox { Text = L10n.T(title), Dock = DockStyle.Fill };
        section.Controls.Add(table);
        return section;
    }
}
