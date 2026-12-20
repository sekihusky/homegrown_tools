using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class CheckIISWindow : Form
{
    private readonly NumericUpDown recentDays;
    private readonly Button scanButton;
    private readonly Button enableButton;
    private readonly Button disableButton;
    private readonly Label status;
    private readonly Label summary;
    private readonly ListBox products;
    private readonly RichTextBox details;

    internal CheckIISWindow(int initialRecentDays)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = L10n.T("IIS 檢查工具");
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Font;
        Font = new Font("Microsoft JhengHei UI", 10F);
        ClientSize = new Size(760, 530);
        MinimumSize = new Size(620, 420);
        BackColor = Color.FromArgb(244, 247, 251);
        ForeColor = Color.FromArgb(26, 42, 65);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(24, 16, 24, 20)
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int row = 0; row < 4; row++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var title = MakeLabel(L10n.T("IIS 檢查工具"));
        title.Font = new Font(Font.FontFamily, 22F, FontStyle.Bold);
        layout.Controls.Add(title, 0, 0);
        layout.Controls.Add(MakeLabel(L10n.T("找出這台電腦上可能使用 IIS 的已安裝軟體。")), 0, 1);

        var toolbar = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            WrapContents = true,
            Margin = new Padding(0, 12, 0, 4)
        };
        scanButton = new Button
        {
            Text = L10n.T("開始檢查"),
            AutoSize = true,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(26, 88, 181),
            ForeColor = Color.White,
            Padding = new Padding(14, 4, 14, 4),
            Margin = new Padding(0, 0, 16, 0)
        };
        scanButton.Click += ScanAsync;
        AcceptButton = scanButton;
        var daysLabel = MakeLabel(L10n.T("日誌查看天數"));
        daysLabel.Margin = new Padding(0, 8, 6, 0);
        recentDays = new NumericUpDown
        {
            AccessibleName = daysLabel.Text,
            Minimum = 1,
            Maximum = 3650,
            Value = initialRecentDays,
            Width = 76,
            Margin = new Padding(0, 6, 0, 0)
        };
        enableButton = new Button { Text = L10n.T("啟用 IIS"), AutoSize = true, Visible = false };
        disableButton = new Button { Text = L10n.T("停用 IIS"), AutoSize = true, Visible = false };
        enableButton.Click += async delegate { await ChangeWebServiceAsync(true); };
        disableButton.Click += async delegate { await ChangeWebServiceAsync(false); };
        toolbar.Controls.AddRange(new Control[] { scanButton, daysLabel, recentDays, enableButton, disableButton });
        layout.Controls.Add(toolbar, 0, 2);

        status = MakeLabel(L10n.T("尚未檢查"));
        status.Font = new Font(Font, FontStyle.Bold);
        status.Margin = new Padding(0, 8, 0, 10);
        layout.Controls.Add(status, 0, 3);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        var overview = new TabPage(L10n.T("可能相關的軟體")) { Padding = new Padding(12), BackColor = Color.White };
        var overviewLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        overviewLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        overviewLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        overviewLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        summary = MakeLabel(L10n.T("按「開始檢查」查看這台電腦的結果。"));
        summary.Margin = new Padding(2, 2, 2, 10);
        overviewLayout.Resize += delegate { summary.MaximumSize = new Size(overviewLayout.ClientSize.Width - 8 > 0 ? overviewLayout.ClientSize.Width - 8 : 0, 0); };
        products = new ListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            HorizontalScrollbar = true,
            IntegralHeight = false,
            AccessibleName = L10n.T("可能相關的已安裝軟體")
        };
        overviewLayout.Controls.Add(summary, 0, 0);
        overviewLayout.Controls.Add(products, 0, 1);
        overview.Controls.Add(overviewLayout);

        var technical = new TabPage(L10n.T("詳細結果")) { Padding = new Padding(12), BackColor = Color.White };
        details = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            DetectUrls = false,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            AccessibleName = L10n.T("IIS 詳細檢查結果"),
            Text = L10n.T("完成檢查後，這裡會顯示站台、部署路徑、服務和日誌等資料。")
        };
        technical.Controls.Add(details);
        tabs.TabPages.AddRange(new[] { overview, technical });
        layout.Controls.Add(tabs, 0, 4);
    }

    private static Label MakeLabel(string text)
    {
        return new Label { Text = text, AutoSize = true, Margin = new Padding(0, 3, 0, 3) };
    }

    private async void ScanAsync(object sender, EventArgs e)
    {
        await ScanAsync();
    }

    private void SetControlsEnabled(bool enabled)
    {
        scanButton.Enabled = enabled;
        recentDays.Enabled = enabled;
        enableButton.Enabled = enabled;
        disableButton.Enabled = enabled;
    }

    private async Task ChangeWebServiceAsync(bool enabled)
    {
        if (!enabled && MessageBox.Show(this,
            L10n.T("停用 IIS 會中斷這台電腦上的 IIS 站台，並禁止服務自動啟動。要繼續嗎？"),
            disableButton.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;

        SetControlsEnabled(false);
        string action = enabled ? enableButton.Text : disableButton.Text;
        status.Text = action + "…";
        bool succeeded = false;
        try
        {
            await Task.Run(() => CheckIIS.SetWebServiceEnabled(enabled));
            succeeded = true;
        }
        catch (Exception ex)
        {
            status.Text = L10n.T("無法變更 IIS 服務狀態");
            MessageBox.Show(this, ex.Message, status.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        await ScanAsync();
        if (succeeded)
            MessageBox.Show(this, L10n.T("IIS 服務狀態已更新。"), action,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private async Task ScanAsync()
    {
        int days = (int)recentDays.Value;
        SetControlsEnabled(false);
        enableButton.Visible = false;
        disableButton.Visible = false;
        status.Text = L10n.T("正在檢查這台電腦…");
        summary.Text = L10n.T("正在讀取 IIS 設定與已安裝軟體的路徑。");
        products.Items.Clear();
        details.Clear();

        try
        {
            InventoryReport report = await Task.Run(() => CheckIIS.RunInventory(days));
            status.Text = L10n.T("IIS 狀態　") + report.IisStatus;
            if (report.IisStatus == L10n.T("已安裝"))
            {
                string serviceStatus;
                switch (report.WebServiceState)
                {
                    case IisWebServiceState.Running:
                        serviceStatus = L10n.T("啟用中");
                        disableButton.Visible = true;
                        break;
                    case IisWebServiceState.Stopped:
                        serviceStatus = L10n.T("停用中");
                        enableButton.Visible = true;
                        break;
                    default:
                        serviceStatus = L10n.T("服務狀態無法確認");
                        break;
                }
                status.Text += " · " + serviceStatus;
            }
            details.Text = report.Details;
            foreach (string product in report.Products)
                products.Items.Add(product);

            if (report.ExitCode != 0)
                summary.Text = L10n.T("檢查未能完成。請查看「詳細結果」。");
            else if (report.IisStatus == L10n.T("未安裝"))
                summary.Text = L10n.T("這台電腦未安裝 IIS 網頁伺服器。");
            else if (!report.SitesChecked)
                summary.Text = L10n.T("無法完成軟體路徑比對。請查看「詳細結果」。");
            else if (report.Products.Count == 0)
                summary.Text = L10n.T("沒有找到安裝路徑吻合的軟體。部分軟體仍可能在特定操作時使用 IIS。");
            else
                summary.Text = string.Format(L10n.T("找到 {0} 套可能使用 IIS 的軟體。這些軟體的安裝路徑與 IIS 部署位置吻合。"), report.Products.Count);
        }
        catch (Exception ex)
        {
            status.Text = L10n.T("檢查未完成");
            summary.Text = L10n.T("無法執行檢查。請查看「詳細結果」。");
            details.Text = ex.Message;
        }
        finally
        {
            SetControlsEnabled(true);
        }
    }
}
