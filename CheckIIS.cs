using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class CheckIIS
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        int recentDays = 30;
        if (args.Length != 0 &&
            (args.Length != 2 ||
             !string.Equals(args[0], "-RecentDays", StringComparison.OrdinalIgnoreCase) ||
             !int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out recentDays) ||
             recentDays < 1 || recentDays > 3650))
        {
            MessageBox.Show(L10n.T("請輸入 -RecentDays 及 1 到 3650 之間的天數。"), L10n.T("IIS 檢查工具"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 2;
        }

        Application.Run(new CheckIISWindow(recentDays));
        return 0;
    }

    internal static InventoryReport RunInventory(int recentDays)
    {
        string script;
        using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("Check-IIS.ps1"))
        using (StreamReader reader = new StreamReader(resource))
        {
            script = reader.ReadToEnd();
        }

        string encodedScript = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        string command = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; " +
            "$ProgressPreference = 'SilentlyContinue'; " +
            "& ([scriptblock]::Create([Text.Encoding]::Unicode.GetString(" +
            "[Convert]::FromBase64String('" + encodedScript + "')))) -RecentDays " +
            recentDays.ToString(CultureInfo.InvariantCulture) + " -DesktopReport";
        return RunPowerShell(command);
    }

    internal static void SetWebServiceEnabled(bool enabled)
    {
        string command = "[Console]::OutputEncoding = [Text.Encoding]::UTF8; " +
            "$ErrorActionPreference = 'Stop'; " +
            "try { " +
            "$service = Get-Service -Name W3SVC; " +
            "$startup = $service.StartType; " +
            "try { " +
            (enabled
                ? "Set-Service -Name W3SVC -StartupType Automatic; Start-Service -Name W3SVC; "
                : "Set-Service -Name W3SVC -StartupType Disabled; Stop-Service -Name W3SVC; ") +
            "} catch { Set-Service -Name W3SVC -StartupType $startup; throw }; " +
            "} catch { [Console]::Error.WriteLine($_.ToString()); exit 1 }";
        InventoryReport result = RunPowerShell(command);
        if (result.ExitCode != 0)
            throw new InvalidOperationException(result.Details);
    }

    private static InventoryReport RunPowerShell(string command)
    {
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string systemDirectory = Environment.Is64BitOperatingSystem && !Environment.Is64BitProcess
            ? "Sysnative"
            : "System32";
        var startInfo = new ProcessStartInfo
        {
            FileName = Path.Combine(windows, systemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            Arguments = "-NoLogo -NoProfile -NonInteractive -Command \"" + command + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using (Process process = Process.Start(startInfo))
        {
            Task<string> output = process.StandardOutput.ReadToEndAsync();
            Task<string> errors = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            return new InventoryReport(output.Result, errors.Result, process.ExitCode);
        }
    }
}

internal enum IisWebServiceState
{
    Unknown,
    Running,
    Stopped
}

internal sealed class InventoryReport
{
    internal readonly SortedSet<string> Products = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
    internal readonly string Details;
    internal readonly int ExitCode;
    internal readonly bool SitesChecked;
    internal readonly IisWebServiceState WebServiceState;
    internal readonly string IisStatus = L10n.T("無法確認");

    internal InventoryReport(string output, string errors, int exitCode)
    {
        const string productPrefix = "CHECK_IIS_PRODUCT ";
        const string servicePrefix = "CHECK_IIS_WEB_SERVICE ";
        var details = new StringBuilder();
        ExitCode = exitCode;
        using (var reader = new StringReader(output))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith(productPrefix, StringComparison.Ordinal))
                {
                    Products.Add(Encoding.UTF8.GetString(Convert.FromBase64String(line.Substring(productPrefix.Length))));
                    continue;
                }
                if (line == "CHECK_IIS_SITES_COMPLETE")
                {
                    SitesChecked = true;
                    continue;
                }
                if (line.StartsWith(servicePrefix, StringComparison.Ordinal))
                {
                    switch (line.Substring(servicePrefix.Length))
                    {
                        case "Running":
                            WebServiceState = IisWebServiceState.Running;
                            break;
                        case "Stopped":
                            WebServiceState = IisWebServiceState.Stopped;
                            break;
                    }
                    continue;
                }
                if (line == "IIS Web Server: installed")
                    IisStatus = L10n.T("已安裝");
                else if (line == "IIS Web Server: not installed (Windows feature disabled or absent)")
                    IisStatus = L10n.T("未安裝");

                details.AppendLine(line);
            }
        }
        if (!string.IsNullOrWhiteSpace(errors))
            details.AppendLine(errors.Trim());
        Details = details.ToString().Trim();
    }
}
