using System;
using System.Collections.Generic;
using System.Drawing;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HardwareSpecs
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

    internal sealed class MainForm : Form
    {
        private readonly Button scan = new Button { Text = L10n.T("重新偵測"), AutoSize = true };
        private readonly Button copy = new Button { Text = L10n.T("複製規格"), AutoSize = true, Enabled = false };
        private readonly RichTextBox report = new RichTextBox
        {
            Dock = DockStyle.Fill, ReadOnly = true, BackColor = SystemColors.Window,
            DetectUrls = false, AccessibleName = L10n.T("硬體規格清單")
        };
        private readonly Label status = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
        private readonly Font sectionFont;

        internal MainForm()
        {
            Text = L10n.T("硬體規格偵測");
            ClientSize = new Size(850, 650);
            MinimumSize = new Size(550, 400);
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Microsoft JhengHei UI", 10);
            sectionFont = new Font(Font, FontStyle.Bold);
            BackColor = Color.FromArgb(245, 247, 250);
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(20) };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.Controls.Add(new Label
            {
                Text = Text, AutoSize = true, Font = new Font(Font.FontFamily, 20, FontStyle.Bold)
            }, 0, 0);

            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = new Padding(0, 8, 0, 8) };
            toolbar.Controls.Add(scan);
            toolbar.Controls.Add(copy);
            layout.Controls.Add(toolbar, 0, 1);
            layout.Controls.Add(report, 0, 2);
            layout.Controls.Add(status, 0, 3);
            Controls.Add(layout);
            Shown += async delegate { await ScanAsync(); };
            scan.Click += async delegate { await ScanAsync(); };
            copy.Click += delegate { CopyReport(); };
        }

        private async Task ScanAsync()
        {
            scan.Enabled = copy.Enabled = false;
            status.Text = L10n.T("正在讀取 Windows 硬體資料…");
            report.Clear();
            IList<HardwareSection> sections = await Task.Run(() => HardwareInventory.Read());
            if (IsDisposed) return;

            foreach (HardwareSection section in sections)
            {
                report.SelectionFont = sectionFont;
                report.SelectionColor = Color.FromArgb(22, 71, 83);
                report.AppendText(section.Title + "\n");
                report.SelectionFont = Font;
                report.SelectionColor = SystemColors.WindowText;
                report.AppendText(section.Details + "\n\n");
            }
            report.Select(0, 0);
            report.ScrollToCaret();
            status.Text = L10n.T("偵測結束於 ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            scan.Enabled = copy.Enabled = true;
        }

        private void CopyReport()
        {
            try
            {
                string details = report.Text.TrimEnd().Replace("\n", Environment.NewLine);
                Clipboard.SetText(Text + "\r\n\r\n" + details);
                status.Text = L10n.T("已複製硬體規格。");
            }
            catch (ExternalException ex) { status.Text = L10n.T("無法使用剪貼簿：") + ex.Message; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) sectionFont.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class HardwareSection
    {
        internal readonly string Title;
        internal readonly string Details;

        internal HardwareSection(string title, string details)
        {
            Title = title;
            Details = details;
        }
    }

    internal static class HardwareInventory
    {
        private const string Cim = @"root\cimv2";
        private const string Storage = @"root\Microsoft\Windows\Storage";
        private static readonly string Missing = L10n.T("未提供");
        private const double GiB = 1073741824.0;

        private static readonly HashSet<string> FirmwarePlaceholders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "", "Default string", "To Be Filled By O.E.M.", "Not Specified", "Unknown"
        };

        private static readonly Dictionary<uint, string> MemoryTypes = new Dictionary<uint, string>
        {
            { 20, "DDR" }, { 21, "DDR2" }, { 22, "DDR2 FB-DIMM" }, { 24, "DDR3" },
            { 26, "DDR4" }, { 27, "LPDDR" }, { 28, "LPDDR2" }, { 29, "LPDDR3" },
            { 30, "LPDDR4" }, { 34, "DDR5" }, { 35, "LPDDR5" }
        };

        private static readonly Dictionary<uint, string> MediaTypes = new Dictionary<uint, string>
        {
            { 3, "HDD" }, { 4, "SSD" }, { 5, "SCM" }
        };

        private static readonly Dictionary<uint, string> BusTypes = new Dictionary<uint, string>
        {
            { 1, "SCSI" }, { 2, "ATAPI" }, { 3, "ATA" }, { 4, "IEEE 1394" }, { 5, "SSA" },
            { 6, "Fibre Channel" }, { 7, "USB" }, { 8, "RAID" }, { 9, "iSCSI" },
            { 10, "SAS" }, { 11, "SATA" }, { 12, "SD" }, { 13, "MMC" }, { 14, "Virtual" },
            { 15, "File-backed virtual" }, { 16, "Storage Spaces" }, { 17, "NVMe" }, { 18, "SCM" },
            { 19, "UFS" }
        };

        internal static IList<HardwareSection> Read()
        {
            return new[]
            {
                new HardwareSection(L10n.T("處理器（CPU）"), Query(Cim, "Win32_Processor",
                    "Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, SocketDesignation",
                    cpu => String.Format(L10n.T("{0}\n  核心：{1}　邏輯處理器：{2}　SMBIOS 回報時脈：{3}　插槽：{4}"),
                        Text(cpu["Name"]), Number(cpu["NumberOfCores"], ""), Number(cpu["NumberOfLogicalProcessors"], ""),
                        Number(cpu["MaxClockSpeed"], " MHz"), Text(cpu["SocketDesignation"])))),
                new HardwareSection(L10n.T("記憶體（RAM）"), Memory()),
                new HardwareSection(L10n.T("顯示卡（GPU）"), Graphics()),
                new HardwareSection(L10n.T("主機板"), Query(Cim, "Win32_BaseBoard", "Manufacturer, Product, Version",
                    board => String.Format(L10n.T("廠牌：{0}　型號：{1}　版本：{2}"), Text(board["Manufacturer"]),
                        Text(board["Product"]), Text(board["Version"])))),
                new HardwareSection("BIOS", Query(Cim, "Win32_BIOS", "Manufacturer, SMBIOSBIOSVersion",
                    bios => String.Format(L10n.T("廠牌：{0}　BIOS 版本：{1}"), Text(bios["Manufacturer"]), Text(bios["SMBIOSBIOSVersion"])))),
                new HardwareSection(L10n.T("實體磁碟"), Disks())
            };
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetPhysicallyInstalledSystemMemory(out ulong totalMemoryInKilobytes);

        private static string Memory()
        {
            ulong installedKiB;
            string total = GetPhysicallyInstalledSystemMemory(out installedKiB) && installedKiB > 0
                ? (installedKiB / 1048576.0).ToString("0.##") + " GiB" : Missing;
            string modules = Query(Cim, "Win32_PhysicalMemory",
                "DeviceLocator, Capacity, SMBIOSMemoryType, ConfiguredClockSpeed, Manufacturer, PartNumber",
                memory => String.Format(L10n.T("{0}　{1}　{2}　設定速度：{3}\n  廠牌：{4}　料號：{5}"),
                    Text(memory["DeviceLocator"]), Capacity(memory["Capacity"], GiB, "GiB"),
                    Code(memory["SMBIOSMemoryType"], MemoryTypes), Number(memory["ConfiguredClockSpeed"], " MT/s"),
                    Text(memory["Manufacturer"]), Text(memory["PartNumber"])));
            return L10n.T("已安裝容量：") + total + "\n\n" + modules;
        }

        private static string Graphics()
        {
            string adapters = Dxgi.Read();
            if (!String.IsNullOrEmpty(adapters)) return adapters;

            return Query(Cim, "Win32_VideoController", "Name, DriverVersion",
                gpu => String.Format(L10n.T("{0}\n  驅動程式版本：{1}　專用顯示記憶體：{2}"),
                    Text(gpu["Name"]), Text(gpu["DriverVersion"]), Missing));
        }

        private static string Disks()
        {
            string primaryError;
            string physical = Query(Storage, "MSFT_PhysicalDisk", "FriendlyName, Model, Size, MediaType, BusType, FirmwareVersion",
                disk => String.Format(L10n.T("{0}\n  容量：{1}　媒體：{2}　介面：{3}　韌體：{4}"),
                    String.IsNullOrWhiteSpace(Convert.ToString(disk["Model"])) ? Text(disk["FriendlyName"]) : Text(disk["Model"]),
                    Capacity(disk["Size"], 1e9, "GB"),
                    Code(disk["MediaType"], MediaTypes), Code(disk["BusType"], BusTypes), Text(disk["FirmwareVersion"])),
                out primaryError);
            if (physical != null) return physical;

            string fallbackError;
            string fallback = Query(Cim, "Win32_DiskDrive", "Model, Size, FirmwareRevision",
                disk => String.Format(L10n.T("{0}\n  容量：{1}　韌體：{2}"),
                    Text(disk["Model"]), Capacity(disk["Size"], 1e9, "GB"), Text(disk["FirmwareRevision"])),
                out fallbackError);
            if (fallback != null) return fallback + L10n.T("\n\n目前僅能讀取磁碟基本資料。");
            return fallbackError ?? primaryError ?? L10n.T("Windows 未回報實體磁碟。");
        }

        private static string Query(string scope, string type, string fields, Func<ManagementBaseObject, string> format)
        {
            string error;
            return Query(scope, type, fields, format, out error) ?? error ?? L10n.T("Windows 未回報資料。");
        }

        private static string Query(string scope, string type, string fields, Func<ManagementBaseObject, string> format, out string error)
        {
            var rows = new List<string>();
            error = null;
            try
            {
                var options = new EnumerationOptions { ReturnImmediately = true, Timeout = TimeSpan.FromSeconds(8), Rewindable = false };
                var query = new ObjectQuery("SELECT " + fields + " FROM " + type);
                using (var searcher = new ManagementObjectSearcher(new ManagementScope(scope), query, options))
                using (ManagementObjectCollection entries = searcher.Get())
                    foreach (ManagementBaseObject entry in entries)
                        using (entry) rows.Add(format(entry));
            }
            catch (ManagementException ex) { error = L10n.T("無法讀取：") + ex.Message; }
            catch (COMException ex) { error = L10n.T("無法讀取：") + ex.Message; }
            catch (UnauthorizedAccessException ex) { error = L10n.T("無法讀取：") + ex.Message; }
            catch (SecurityException ex) { error = L10n.T("無法讀取：") + ex.Message; }

            if (rows.Count == 0) return null;
            if (error != null) rows.Add(L10n.T("部分資料") + error);
            return String.Join("\n\n", rows);
        }

        private static string Text(object value)
        {
            string text = Convert.ToString(value).Trim();
            return FirmwarePlaceholders.Contains(text) ? Missing : text;
        }

        private static string Number(object value, string unit)
        {
            return Convert.ToUInt64(value) == 0 ? Missing : value + unit;
        }

        private static string Code(object value, Dictionary<uint, string> codes)
        {
            string label;
            return codes.TryGetValue(Convert.ToUInt32(value), out label) ? label : Missing;
        }

        internal static string Capacity(object value, double unitSize, string unit)
        {
            ulong bytes = Convert.ToUInt64(value);
            return bytes == 0 ? Missing : (bytes / unitSize).ToString("0.##") + " " + unit;
        }
    }

    internal static class Dxgi
    {
        private const int NotFound = unchecked((int)0x887A0002);
        private const uint SoftwareAdapter = 2;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct AdapterDescription
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            internal string Description;
            internal uint VendorId, DeviceId, SubSystemId, Revision;
            internal UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
            internal uint LuidLow;
            internal int LuidHigh;
            internal uint Flags;
        }

        [DllImport("dxgi.dll", ExactSpelling = true)]
        private static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr factory);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumAdapters1(IntPtr factory, uint index, out IntPtr adapter);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDesc1(IntPtr adapter, out AdapterDescription description);

        internal static string Read()
        {
            var factoryId = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
            IntPtr factory;
            if (CreateDXGIFactory1(ref factoryId, out factory) < 0) return null;

            var rows = new List<string>();
            try
            {
                // Slots include the inherited IUnknown, IDXGIObject and IDXGIFactory methods.
                var enumerate = (EnumAdapters1)Marshal.GetDelegateForFunctionPointer(Method(factory, 12), typeof(EnumAdapters1));
                for (uint index = 0; ; index++)
                {
                    IntPtr adapter;
                    int result = enumerate(factory, index, out adapter);
                    if (result == NotFound) break;
                    if (result < 0) return null;
                    try
                    {
                        var describe = (GetDesc1)Marshal.GetDelegateForFunctionPointer(Method(adapter, 10), typeof(GetDesc1));
                        AdapterDescription description;
                        if (describe(adapter, out description) < 0) return null;
                        if ((description.Flags & SoftwareAdapter) != 0) continue;
                        rows.Add(String.Format(L10n.T("{0}\n  專用顯示記憶體：{1}　可共用的系統記憶體：{2}"),
                            description.Description.Trim(),
                            VideoMemory(description.DedicatedVideoMemory.ToUInt64()),
                            VideoMemory(description.SharedSystemMemory.ToUInt64())));
                    }
                    finally { Marshal.Release(adapter); }
                }
            }
            finally { Marshal.Release(factory); }
            return rows.Count == 0 ? null : String.Join("\n\n", rows);
        }

        private static IntPtr Method(IntPtr instance, int slot)
        {
            return Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size);
        }

        private static string VideoMemory(ulong bytes)
        {
            const double MiB = 1048576.0;
            const double GiB = 1073741824.0;
            if (bytes == 0) return "0 MiB";
            return bytes >= GiB ? HardwareInventory.Capacity(bytes, GiB, "GiB")
                                : HardwareInventory.Capacity(bytes, MiB, "MiB");
        }
    }
}
