using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DiskHealthChecker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal static class StorageQuery
    {
        internal const string Disks = "Disks";
        internal const string Events = "Events";

        internal static string TranslateReport(string report, string section)
        {
            if (L10n.Language == "zh-TW") return report;
            return Regex.Replace(report, @"[^\r\n]+", match =>
            {
                string line = match.Value;
                // Indented event details come directly from Windows.
                if (section == Events && line.StartsWith("  ", StringComparison.Ordinal)) return line;
                Match count = Regex.Match(line, @"^最近 7 天找到 (\d+) 筆符合條件的儲存事件。$");
                if (count.Success)
                    return String.Format(L10n.T("最近 7 天找到 {0} 筆符合條件的儲存事件。"), count.Groups[1].Value);
                string translated = L10n.T(line);
                if (translated != line) return translated;

                // Leave model names and error details untouched.
                Match disk = Regex.Match(line, @"^(實體磁碟|磁碟)( .+?)(  \[.*\])?$");
                if (disk.Success)
                    return L10n.T(disk.Groups[1].Value) + disk.Groups[2].Value +
                        Regex.Replace(disk.Groups[3].Value, @"所在磁碟|含開機檔案", role => L10n.T(role.Value));
                Match error = Regex.Match(line, @"^(\s*(?:Windows )?)([^：]+(?:失敗|無法讀取)[^：]*：)(.*)$");
                if (error.Success)
                    return error.Groups[1].Value + L10n.T(error.Groups[2].Value) + error.Groups[3].Value;
                if (line.StartsWith("  注意：", StringComparison.Ordinal))
                    line = line.Replace("注意：", "注意： ").Replace("、", ", ").Replace("。請", ". 請");
                return Regex.Replace(line, @"（已使用）|[一-鿿][一-鿿，。／：、（）]*", part =>
                    L10n.T(part.Value));
            });
        }

        internal static async Task<string> ReadAsync(string section)
        {
            string script;
            using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Get-DiskHealth.ps1")))
                script = reader.ReadToEnd();

            string command = "& {\n" + script + "\n} -Section " + section;
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
            string powershell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            var start = new ProcessStartInfo(powershell, "-NoLogo -NoProfile -NonInteractive -OutputFormat Text -EncodedCommand " + encoded)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            using (Process process = Process.Start(start))
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> errors = process.StandardError.ReadToEndAsync();
                if (!await Task.Run(() => process.WaitForExit(45000)).ConfigureAwait(false))
                {
                    try { process.Kill(); }
                    catch (InvalidOperationException) { }
                    return L10n.T("查詢逾時，請重新檢查。");
                }
                string report = (await output.ConfigureAwait(false)).TrimEnd();
                report = TranslateReport(report, section);
                string error = (await errors.ConfigureAwait(false)).Trim();
                if (process.ExitCode != 0)
                    return report + (report.Length > 0 ? "\r\n\r\n" : "") + L10n.T("查詢失敗。") + (error.Length > 0 ? "\r\n" + error : "");
                return report.Length > 0 ? report : L10n.T("Windows 未傳回查詢結果。");
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TabControl tabs = new TabControl { Dock = DockStyle.Fill };
        private readonly TextBox disks = CreateReportBox();
        private readonly TextBox events = CreateReportBox();
        private readonly Button scan = new Button { Text = L10n.T("重新檢查"), AutoSize = true };
        private readonly Button copy = new Button { Text = L10n.T("複製報告"), AutoSize = true };
        private readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private DateTime checkedAt;

        internal MainForm()
        {
            Text = L10n.T("硬碟健康檢查");
            ClientSize = new Size(900, 620);
            MinimumSize = new Size(640, 440);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft JhengHei UI", 10);
            BackColor = Color.FromArgb(245, 247, 250);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(20) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            layout.Controls.Add(new Label
            {
                Text = Text, AutoSize = true,
                Font = new Font(Font.FontFamily, 20, FontStyle.Bold)
            }, 0, 0);
            layout.Controls.Add(new Label
            {
                Text = L10n.T("唯讀查詢 Windows 磁碟狀態、可靠性計數器及最近 7 天的儲存事件。"),
                AutoSize = true, Margin = new Padding(3, 6, 3, 10), ForeColor = Color.FromArgb(75, 85, 99)
            }, 0, 1);

            var toolbar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
            scan.Click += async delegate { await ScanAsync(); };
            copy.Click += delegate { CopyReport(); };
            toolbar.Controls.Add(scan);
            toolbar.Controls.Add(copy);
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
                {
                    var elevate = new Button { Text = L10n.T("以系統管理員身分開啟"), AutoSize = true };
                    elevate.Click += delegate { OpenElevated(); };
                    toolbar.Controls.Add(elevate);
                }
            }
            layout.Controls.Add(toolbar, 0, 2);

            AddTab(L10n.T("磁碟狀態"), disks);
            AddTab(L10n.T("儲存事件"), events);
            layout.Controls.Add(tabs, 0, 3);
            layout.Controls.Add(status, 0, 4);
            Controls.Add(layout);
            Shown += async delegate { await ScanAsync(); };
        }

        private static TextBox CreateReportBox()
        {
            return new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BackColor = SystemColors.Window
            };
        }

        private void AddTab(string title, TextBox report)
        {
            report.AccessibleName = title;
            var tab = new TabPage(title) { Padding = new Padding(8) };
            tab.Controls.Add(report);
            tabs.TabPages.Add(tab);
        }

        private async Task ScanAsync()
        {
            scan.Enabled = false;
            copy.Enabled = false;
            status.Text = L10n.T("正在查詢 Windows…");
            disks.Text = events.Text = L10n.T("正在讀取…");
            await Task.WhenAll(UpdateReportAsync(disks, StorageQuery.Disks),
                               UpdateReportAsync(events, StorageQuery.Events));
            if (IsDisposed) return;
            checkedAt = DateTime.Now;
            status.Text = L10n.T("查詢結束於 ") + checkedAt.ToString("yyyy-MM-dd HH:mm:ss");
            copy.Enabled = true;
            scan.Enabled = true;
        }

        private async Task UpdateReportAsync(TextBox report, string section)
        {
            string text;
            try { text = await StorageQuery.ReadAsync(section); }
            catch (Win32Exception ex) { text = L10n.T("無法執行 Windows 查詢：") + ex.Message; }
            catch (IOException ex) { text = L10n.T("無法讀取查詢結果：") + ex.Message; }
            if (IsDisposed) return;
            report.Text = text;
            report.Select(0, 0);
        }

        private void CopyReport()
        {
            try
            {
                Clipboard.SetText(Text + "  " + checkedAt.ToString("yyyy-MM-dd HH:mm:ss") +
                    L10n.T("\r\n\r\n磁碟狀態\r\n") + disks.Text + L10n.T("\r\n\r\n儲存事件\r\n") + events.Text);
                status.Text = L10n.T("已複製磁碟狀態和儲存事件。");
            }
            catch (ExternalException ex) { status.Text = L10n.T("無法使用剪貼簿：") + ex.Message; }
        }

        private void OpenElevated()
        {
            try
            {
                var start = new ProcessStartInfo(Application.ExecutablePath) { Verb = "runas", UseShellExecute = true };
                using (Process.Start(start)) { }
            }
            catch (Win32Exception ex)
            {
                status.Text = ex.NativeErrorCode == 1223 ? L10n.T("已取消系統管理員權限要求。") : L10n.T("無法開啟程式：") + ex.Message;
            }
        }
    }
}
