using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class ToolLauncher : Form
{
    private sealed class Tool
    {
        public string Name;
        public string Category;
        public string Description;
        public string Executable;
        public string Documentation;
        public string HelpResource;
        public string[] Dependencies;
        public string SetupScript;

        public int CountMissingDependencies()
        {
            int missing = 0;
            foreach (string dependency in Dependencies)
                if (!File.Exists(dependency))
                    missing++;
            return missing;
        }
    }

    private static readonly Regex CatalogRow = new Regex(
        @"^\|\s*(?<name>[^|]+?)\s*\|\s*(?<description>[^|]+?)\s*\|\s*\[[^\]]+\]\((?:release/(?<exe>[^)]+\.exe)|(?<cmd>Start-[a-z0-9-]+\.cmd|tools/(?:[a-z0-9-]+/)+[a-z0-9-]+\.cmd))\)\s*\|\s*\[[^\]]+\]\((?<docs>docs/[^)]+\.md)\)\s*\|(?:\s*(?:—|\[(?<deps>[^|\]]+)\]\((?<script>build-[a-z0-9-]+\.ps1)\))\s*\|)?(?:\s*(?<category>[^|]*)\|)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Color Background = Color.FromArgb(19, 26, 39);
    private static readonly Color Surface = Color.FromArgb(31, 42, 60);
    private static readonly Color TextColor = Color.FromArgb(245, 248, 254);
    private static readonly Color Muted = Color.FromArgb(183, 197, 216);
    private static readonly Color Accent = Color.FromArgb(128, 227, 201);
    private static readonly Color Attention = Color.FromArgb(255, 211, 139);
    private static readonly Color DisabledButton = Color.FromArgb(120, 138, 161);
    private readonly FlowLayoutPanel grid = new FlowLayoutPanel();
    private readonly TableLayoutPanel menu = new TableLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly TextBox search = new TextBox { AccessibleName = L10n.T("搜尋全部工具"), Width = 200, BorderStyle = BorderStyle.None, BackColor = Surface, ForeColor = TextColor };
    private readonly Label empty = new Label { Dock = DockStyle.Fill, Text = L10n.T("找不到符合的工具，請換個關鍵字。"), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted, Visible = false };
    private readonly Label heading = new Label();
    private readonly Button back = new Button();
    private Button selectedCategory;
    private readonly List<ToolCard> cards = new List<ToolCard>();
    private static readonly string currentExecutable = Assembly.GetExecutingAssembly().Location;
    private readonly string release = Path.GetDirectoryName(currentExecutable);
    private readonly string root;
    private Tool installing;
    private readonly ComboBox language = new ComboBox
    {
        AccessibleName = "Language", DropDownStyle = ComboBoxStyle.DropDownList, Width = 160,
        Margin = new Padding(10, 6, 0, 0)
    };
    private bool reloadLanguage;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool reload;
        do
        {
            using (var launcher = new ToolLauncher())
            {
                Application.Run(launcher);
                reload = launcher.reloadLanguage;
            }
        } while (reload);
    }

    private ToolLauncher()
    {
        root = Path.GetFullPath(Path.Combine(release, ".."));
        Text = L10n.T("工具總覽");
        Icon = Icon.ExtractAssociatedIcon(currentExecutable);
        Font = SystemFonts.MessageBoxFont;
        AutoScaleMode = AutoScaleMode.Font;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1150, 678);
        MinimumSize = SizeFromClientSize(new Size(450, 430));
        BackColor = Background;
        ForeColor = TextColor;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22, 20, 14, 12), ColumnCount = 1, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var header = new FlowLayoutPanel { Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 16) };
        back.Text = L10n.T("←  返回主選單");
        back.Padding = new Padding(7, 2, 7, 2);
        back.BackColor = Surface;
        back.FlatAppearance.BorderSize = 0;
        back.AutoSize = true;
        back.FlatStyle = FlatStyle.Flat;
        back.ForeColor = Accent;
        back.Margin = new Padding(0, 3, 16, 0);
        back.Visible = false;
        back.Click += delegate { ReturnHome(); };
        heading.Text = Text;
        heading.UseMnemonic = false;
        heading.Font = new Font(Font.FontFamily, 20, FontStyle.Bold);
        heading.AutoSize = true;
        header.Controls.Add(back);
        header.Controls.Add(heading);
        var finder = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Surface,
            Margin = new Padding(6, 4, 0, 0), Padding = new Padding(8, 5, 8, 5), WrapContents = false
        };
        finder.Controls.Add(new Label { Text = L10n.T("搜尋全部"), AutoSize = true, ForeColor = Accent, Margin = new Padding(0, 3, 9, 0) });
        finder.Controls.Add(search);
        header.Controls.Add(finder);
        language.Items.AddRange(new object[] { L10n.T("自動偵測"), "繁體中文", "简体中文", "English", "日本語", "한국어" });
        language.SelectedIndex = Array.IndexOf(L10n.Choices, L10n.Preference);
        language.SelectionChangeCommitted += ChangeLanguage;
        header.Controls.Add(language);
        search.TextChanged += delegate
        {
            string term = search.Text.Trim();
            if (term.Length == 0)
                ShowMenu();
            else
                ShowCards(L10n.T("搜尋結果"), tool => Matches(tool, term));
        };
        // Include wrapped rows when the language or the available width changes.
        language.LocationChanged += delegate
        {
            int height = 40;
            foreach (Control child in header.Controls)
                height = Math.Max(height, child.Bottom + child.Margin.Bottom);
            if (header.Height != height) header.Height = height;
        };
        layout.Controls.Add(header, 0, 0);

        grid.Dock = DockStyle.Fill;
        grid.Margin = Padding.Empty;
        grid.AutoScroll = true;
        grid.AccessibleName = L10n.T("工具卡片");
        grid.SizeChanged += delegate { ResizeCards(); };
        var body = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        grid.Visible = false;
        body.Controls.Add(grid);
        body.Controls.Add(menu);
        body.Controls.Add(empty);
        layout.Controls.Add(body, 0, 1);
        Controls.Add(layout);
        Activated += delegate { RefreshCards(); };

        grid.SuspendLayout();
        foreach (Tool tool in LoadCatalog())
        {
            var card = new ToolCard(tool, Font, Icon);
            card.Primary.Click += async delegate
            {
                if (card.NeedsSetup)
                    await InstallTool(tool);
                else
                    OpenTool(tool);
            };
            card.Help.Click += delegate { ShowHelp(tool); };
            if (card.DependencyDetails != null)
                card.DependencyDetails.LinkClicked += delegate { ShowDependencies(tool); };
            cards.Add(card);
            grid.Controls.Add(card);
        }
        ResizeCards();
        grid.ResumeLayout();
        AddCategory(L10n.T("開發工具"), "\uE943", L10n.T("API 測試、命令提示字元、工具箱與本機診斷"), Accent);
        AddCategory(L10n.T("網站與網域"), "\uE774", L10n.T("HTTP、SSL、DNS 與全球網址測試"), Color.FromArgb(140, 195, 255));
        AddCategory(L10n.T("網路管理"), "\uE701", L10n.T("網路修復、Port、區網掃描與 Hosts"), Color.FromArgb(208, 178, 255));
        AddCategory(L10n.T("系統維護"), "\uE90F", L10n.T("硬體檢查、磁碟清理、SSH 與 IIS"), Attention);
        AddCategory(L10n.T("多媒體工具"), "\uE714", L10n.T("圖片壓縮、影片壓縮與剪輯"), Color.FromArgb(255, 161, 188));
        AddCategory(L10n.T("個人應用"), "\uE8FD", L10n.T("待辦、密碼、批次改名與單位、貨幣換算"), Color.FromArgb(170, 226, 145));
        menu.SizeChanged += delegate { ArrangeMenu(); };
        ArrangeMenu();
        RefreshCards();
    }

    private void ChangeLanguage(object sender, EventArgs e)
    {
        string choice = L10n.Choices[language.SelectedIndex];
        if (choice == L10n.Preference) return;
        try
        {
            L10n.Save(choice);
            reloadLanguage = true;
            Close();
        }
        catch (IOException ex) { ReportLanguageError(ex); }
        catch (UnauthorizedAccessException ex) { ReportLanguageError(ex); }
    }

    private void ReportLanguageError(Exception ex)
    {
        language.SelectedIndex = Array.IndexOf(L10n.Choices, L10n.Preference);
        MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void ArrangeMenu()
    {
        int columns = menu.Width < 44 * Font.Height ? 2 : 3;
        if (menu.ColumnCount == columns) return;
        menu.SuspendLayout();
        menu.ColumnCount = columns;
        menu.RowCount = menu.Controls.Count / columns;
        menu.ColumnStyles.Clear();
        menu.RowStyles.Clear();
        for (int i = 0; i < columns; i++)
            menu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 1));
        for (int i = 0; i < menu.RowCount; i++)
            menu.RowStyles.Add(new RowStyle(SizeType.Percent, 1));
        menu.ResumeLayout();
    }

    private void AddCategory(string name, string glyph, string summary, Color color)
    {
        int count = cards.FindAll(card => card.Tool.Category == name).Count;
        var button = new Button
        {
            AccessibleName = name, AccessibleDescription = count + L10n.T(" 個工具　") + summary, Dock = DockStyle.Fill,
            FlatStyle = FlatStyle.Flat, BackColor = Surface, Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 12), TabIndex = menu.Controls.Count
        };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(42, 57, 79);
        button.Paint += delegate(object sender, PaintEventArgs e)
        {
            int unit = button.Font.Height;
            bool compact = button.Height < 10 * unit || button.Width < 17 * unit;
            int middle = button.Height / 2;
            int width = button.Width;
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix |
                TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis;
            using (var titleFont = new Font(Font.FontFamily, compact ? 12 : 16, FontStyle.Bold))
            using (var subtitleFont = new Font(Font.FontFamily, 10))
            {
                int titleY = compact ? middle - 2 * unit : middle;
                TextRenderer.DrawText(e.Graphics, name, titleFont, new Rectangle(0, titleY, width, 2 * unit), TextColor, flags);
                if (!compact)
                {
                    int diameter = 4 * unit;
                    var disc = new Rectangle((width - diameter) / 2, middle - 5 * unit, diameter, diameter);
                    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (var tint = new SolidBrush(Color.FromArgb(28, color)))
                    using (var iconFont = new Font("Segoe MDL2 Assets", 23))
                    {
                        e.Graphics.FillEllipse(tint, disc);
                        TextRenderer.DrawText(e.Graphics, glyph, iconFont, disc, color, flags | TextFormatFlags.NoPadding);
                    }
                    TextRenderer.DrawText(e.Graphics, summary, subtitleFont,
                        new Rectangle(8, middle + 2 * unit, width - 16, 3 * unit), Muted,
                        TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                }
                int countY = compact ? middle : unit;
                int countX = compact ? 0 : width - 7 * unit;
                TextRenderer.DrawText(e.Graphics, count + L10n.T(" 個工具"), Font,
                    new Rectangle(countX, countY, width - countX, 2 * unit), color, flags);
            }
        };
        button.Click += delegate
        {
            selectedCategory = button;
            ShowCards(name, tool => tool.Category == name);
            back.Focus();
        };
        menu.Controls.Add(button);
    }

    private static bool Matches(Tool tool, string term)
    {
        return tool.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
            tool.Description.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
            tool.Category.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0 ||
            Path.GetFileName(tool.Executable).IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void ShowCards(string title, Predicate<Tool> matches)
    {
        menu.Hide();
        heading.Text = title;
        back.Show();
        bool any = false;
        grid.SuspendLayout();
        foreach (ToolCard card in cards)
        {
            bool match = matches(card.Tool);
            card.Visible = match;
            any |= match;
        }
        grid.ResumeLayout();
        grid.Visible = any;
        empty.Visible = !any;
        grid.AutoScrollPosition = Point.Empty;
    }

    private void ReturnHome()
    {
        if (search.TextLength > 0)
            search.Clear();
        else
            ShowMenu();
    }

    private void ShowMenu()
    {
        grid.Hide();
        empty.Hide();
        back.Hide();
        heading.Text = Text;
        menu.Show();
        if (!search.Focused && selectedCategory != null) selectedCategory.Focus();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            search.Focus();
            search.SelectAll();
            return true;
        }
        if (keyData != Keys.Escape || menu.Visible)
            return base.ProcessCmdKey(ref msg, keyData);
        ReturnHome();
        return true;
    }

    private sealed class ToolCard : Panel
    {
        public readonly Tool Tool;
        public readonly Button Primary = CreateButton();
        public readonly Button Help = CreateButton();
        public readonly LinkLabel DependencyDetails;
        public bool NeedsSetup { get; private set; }

        private readonly Label status = new Label();
        private readonly ToolTip toolTip = new ToolTip();
        private readonly Bitmap artwork;
        private readonly Font titleFont;

        public ToolCard(Tool tool, Font font, Icon fallback)
        {
            Tool = tool;
            AccessibleName = tool.Name;
            Height = 238;
            Margin = new Padding(0, 0, 12, 12);
            Padding = new Padding(13);
            BackColor = Surface;

            var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 23));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            status.Dock = DockStyle.Fill;
            content.Controls.Add(status, 0, 0);

            var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            artwork = LoadArtwork(tool.Executable, fallback);
            header.Controls.Add(new PictureBox { Size = new Size(34, 34), SizeMode = PictureBoxSizeMode.Zoom, Image = artwork }, 0, 0);
            titleFont = new Font(font.FontFamily, 11, FontStyle.Bold);
            var title = new Label { Text = tool.Name, UseMnemonic = false, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = titleFont };
            header.Controls.Add(title, 1, 0);
            content.Controls.Add(header, 0, 1);
            toolTip.SetToolTip(title, tool.Name);

            var description = new Label { Text = tool.Description, UseMnemonic = false, AutoEllipsis = true, Dock = DockStyle.Fill, ForeColor = Muted };
            toolTip.SetToolTip(description, tool.Description);
            content.Controls.Add(description, 0, 2);
            toolTip.SetToolTip(description, tool.Description);

            if (tool.Dependencies.Length > 0)
            {
                DependencyDetails = new LinkLabel
                {
                    Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft,
                    ActiveLinkColor = TextColor, DisabledLinkColor = Muted
                };
                content.Controls.Add(DependencyDetails, 0, 3);
                toolTip.SetToolTip(DependencyDetails, L10n.T("查看每個依賴檔案的狀態"));
            }

            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
            Primary.Margin = new Padding(0, 0, 7, 0);
            Help.Text = L10n.T("使用說明");
            Help.ForeColor = TextColor;
            actions.Controls.Add(Primary, 0, 0);
            actions.Controls.Add(Help, 1, 0);
            content.Controls.Add(actions, 0, 4);
            Controls.Add(content);
        }

        public void RefreshState(Tool installing)
        {
            int missing = Tool.CountMissingDependencies();
            bool executableExists = File.Exists(Tool.Executable);
            bool ready = executableExists && missing == 0;
            bool busy = Tool == installing;
            NeedsSetup = !ready && File.Exists(Tool.SetupScript);
            status.Text = busy ? L10n.T("安裝中…") : ready ? L10n.T("可開啟") : executableExists ? L10n.T("尚未就緒") : L10n.T("缺少執行檔");
            status.ForeColor = ready && !busy ? Accent : Attention;
            Primary.Text = busy ? L10n.T("安裝中…") : NeedsSetup ? L10n.T("安裝依賴") : missing > 0 ? L10n.T("無安裝腳本") : L10n.T("開啟工具");
            Primary.Enabled = !busy && (ready || (NeedsSetup && installing == null));
            Primary.BackColor = Primary.Enabled ? Accent : DisabledButton;
            Primary.ForeColor = Background;
            Help.Enabled = File.Exists(Tool.Documentation) || Assembly.GetExecutingAssembly().GetManifestResourceInfo(Tool.HelpResource) != null;
            Help.BackColor = Help.Enabled ? Background : DisabledButton;
            if (DependencyDetails != null)
            {
                DependencyDetails.Text = busy ? L10n.T("依賴安裝中…") : missing > 0
                    ? String.Format(L10n.T("缺少 {0}/{1} 項依賴"), missing, Tool.Dependencies.Length)
                    : String.Format(L10n.T("依賴已備妥 {0}/{0}"), Tool.Dependencies.Length);
                DependencyDetails.LinkColor = missing > 0 ? Attention : Accent;
                DependencyDetails.Enabled = !busy;
            }
        }

        private static Button CreateButton()
        {
            var button = new Button { Dock = DockStyle.Fill, Margin = Padding.Empty, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false };
            button.FlatAppearance.BorderColor = Muted;
            return button;
        }

        private static Bitmap LoadArtwork(string path, Icon fallback)
        {
            try
            {
                if (File.Exists(path))
                    using (Icon icon = Icon.ExtractAssociatedIcon(path))
                        if (icon != null)
                            return icon.ToBitmap();
            }
            catch (ArgumentException) { }
            catch (Win32Exception) { }
            return fallback.ToBitmap();
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                artwork.Dispose();
                titleFont.Dispose();
                toolTip.Dispose();
            }
        }
    }

    private List<Tool> LoadCatalog()
    {
        string readme = Path.Combine(root, "README.md");
        if (String.Equals(new DirectoryInfo(release).Name, "release", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                using (var reader = File.OpenText(readme))
                {
                    List<Tool> catalog = ReadCatalog(reader);
                    if (catalog.Count > 0)
                        return catalog;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("ToolCatalog.md")))
            return ReadCatalog(reader);
    }

    private List<Tool> ReadCatalog(TextReader reader)
    {
        var catalog = new List<Tool>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { currentExecutable };
        string line;
        while ((line = reader.ReadLine()) != null && line.Trim() != "## 工具列表") { }
        while ((line = reader.ReadLine()) != null && !line.StartsWith("## ", StringComparison.Ordinal))
        {
            Match row = CatalogRow.Match(line.Trim());
            if (!row.Success)
                continue;

            string executable = row.Groups["cmd"].Success
                ? ResolvePath(root, row.Groups["cmd"].Value)
                : ResolvePath(release, row.Groups["exe"].Value);
            string documentation = ResolvePath(Path.Combine(root, "docs"), row.Groups["docs"].Value.Substring(5));
            if (executable == null || documentation == null || !seen.Add(executable))
                continue;

            var dependencies = new List<string>();
            foreach (string name in row.Groups["deps"].Value.Split(','))
            {
                string dependency = name.Trim().Trim('\u0060');
                if (dependency.Length == 0)
                    continue;
                string path = ResolvePath(Path.GetDirectoryName(executable), dependency);
                if (path != null)
                    dependencies.Add(path);
            }
            string category = row.Groups["category"].Value.Trim();
            switch (category)
            {
                case "開發工具": case "網站與網域": case "網路管理":
                case "系統維護": case "多媒體工具": case "個人應用":
                    break;
                case "開發者用": category = "開發工具"; break;
                case "MIS維護用": category = "系統維護"; break;
                default: category = "個人應用"; break;
            }
            catalog.Add(new Tool
            {
                Category = L10n.T(category),
                Name = L10n.T(row.Groups["name"].Value),
                Description = L10n.T(row.Groups["description"].Value),
                Executable = executable,
                Documentation = documentation,
                HelpResource = row.Groups["docs"].Value,
                Dependencies = dependencies.ToArray(),
                SetupScript = row.Groups["script"].Success ? ResolvePath(root, row.Groups["script"].Value) : null
            });
        }
        return catalog;
    }

    private static string ResolvePath(string directory, string relative)
    {
        if (relative.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || relative.Contains(":") || Path.IsPathRooted(relative))
            return null;
        string prefix = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        try
        {
            string fullPath = Path.GetFullPath(Path.Combine(prefix, relative));
            return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? fullPath : null;
        }
        catch (ArgumentException) { return null; }
        catch (NotSupportedException) { return null; }
        catch (PathTooLongException) { return null; }
    }

    private void ResizeCards()
    {
        if (cards.Count == 0)
            return;
        int width = grid.Width - SystemInformation.VerticalScrollBarWidth;
        int columns = Math.Max(1, Math.Min(4, width / 292));
        grid.SuspendLayout();
        foreach (ToolCard card in cards)
            card.Width = Math.Max(1, width / columns - card.Margin.Horizontal);
        grid.ResumeLayout();
    }

    private void RefreshCards()
    {
        language.Enabled = installing == null;
        foreach (ToolCard card in cards)
            card.RefreshState(installing);
    }

    private async Task InstallTool(Tool tool)
    {
        if (installing != null || !File.Exists(tool.SetupScript))
            return;
        installing = tool;
        RefreshCards();
        try
        {
            string powershell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");
            var start = new ProcessStartInfo(powershell, "-NoProfile -ExecutionPolicy Bypass -File \"" + tool.SetupScript + "\"")
            {
                WorkingDirectory = root,
                UseShellExecute = true
            };
            using (Process process = Process.Start(start))
            {
                await Task.Run(() => process.WaitForExit());
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(L10n.T("安裝腳本執行失敗，結束碼 ") + process.ExitCode + L10n.T("。請參閱使用說明。"));
            }
            if (tool.CountMissingDependencies() > 0 || !File.Exists(tool.Executable))
                throw new InvalidOperationException(L10n.T("腳本已結束，但仍缺少執行檔或依賴。"));
        }
        catch (Win32Exception ex)
        {
            if (!IsDisposed)
                MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (InvalidOperationException ex)
        {
            if (!IsDisposed)
                MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            installing = null;
            if (!IsDisposed)
                RefreshCards();
        }
    }

    private void ShowDependencies(Tool tool)
    {
        RefreshCards();
        using (var list = new ListView
        {
            View = View.Details, HeaderStyle = ColumnHeaderStyle.Nonclickable, FullRowSelect = true,
            MultiSelect = false, BackColor = Surface, ForeColor = TextColor, BorderStyle = BorderStyle.None,
            ShowItemToolTips = true, AccessibleName = L10n.T("依賴檔案狀態")
        })
        {
            list.Columns.Add(L10n.T("狀態"), 112);
            list.Columns.Add(L10n.T("所需檔案"));
            list.ClientSizeChanged += delegate
            {
                list.Columns[1].Width = Math.Max(60, list.ClientSize.Width - list.Columns[0].Width - SystemInformation.VerticalScrollBarWidth);
            };
            string directory = Path.GetDirectoryName(tool.Executable) + Path.DirectorySeparatorChar;
            foreach (string dependency in tool.Dependencies)
            {
                bool exists = File.Exists(dependency);
                var item = new ListViewItem(exists ? L10n.T("已備妥") : L10n.T("未找到")) { UseItemStyleForSubItems = false, ToolTipText = dependency };
                item.SubItems[0].ForeColor = exists ? Accent : Attention;
                item.SubItems.Add(dependency.Substring(directory.Length));
                list.Items.Add(item);
            }
            ShowDetailDialog(tool.Name + L10n.T("｜依賴狀態"), list, new Size(580, 300));
        }
    }

    private void ShowHelp(Tool tool)
    {
        string document;
        try
        {
            if (File.Exists(tool.Documentation))
                document = File.ReadAllText(tool.Documentation);
            else
            {
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(tool.HelpResource))
                {
                    if (stream == null)
                        throw new FileNotFoundException(L10n.T("找不到使用說明。"));
                    using (var reader = new StreamReader(stream))
                        document = reader.ReadToEnd();
                }
            }
        }
        catch (IOException ex)
        {
            MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        catch (UnauthorizedAccessException ex)
        {
            MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using (var bodyFont = new Font(Font.FontFamily, 11))
        using (var headingFont = new Font(Font.FontFamily, 13, FontStyle.Bold))
        using (var codeFont = new Font(FontFamily.GenericMonospace, 10))
        {
            var body = new RichTextBox
            {
                Dock = DockStyle.Fill, Margin = Padding.Empty, BorderStyle = BorderStyle.None,
                BackColor = Surface, ForeColor = TextColor, Font = bodyFont, DetectUrls = false,
                ReadOnly = true, ScrollBars = RichTextBoxScrollBars.Vertical, AccessibleName = L10n.T("使用說明內容")
            };
            bool code = false;
            using (var reader = new StringReader(document))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.TrimStart().StartsWith("\u0060\u0060\u0060", StringComparison.Ordinal))
                    {
                        code = !code;
                        continue;
                    }
                    if (!code) line = L10n.T(line);
                    bool heading = !code && Regex.IsMatch(line, "^#{1,6} ");
                    if (heading)
                        line = line.TrimStart('#', ' ');
                    if (!code)
                    {
                        line = Regex.Replace(line, @"\[(?<label>[^\]]+)\]\((?<url>https?://[^)]+)\)", "\u0024{label} (\u0024{url})");
                        line = Regex.Replace(line, @"\[([^\]]+)\]\([^)]+\)", "\u00241").Replace("\u0060", "").Replace("**", "");
                        line = Regex.Replace(line, @"^(\s*)[-*] ", "\u00241• ");
                    }
                    body.SelectionFont = heading ? headingFont : code ? codeFont : bodyFont;
                    body.SelectionColor = heading || code ? Accent : TextColor;
                    body.SelectionIndent = 12;
                    body.SelectionRightIndent = 12;
                    body.AppendText(line + Environment.NewLine);
                }
            }
            body.Select(0, 0);
            body.ScrollToCaret();
            ShowDetailDialog(tool.Name + L10n.T("｜使用說明"), body, new Size(720, 560));
        }
    }

    private void ShowDetailDialog(string title, Control body, Size preferredSize)
    {
        Rectangle area = Screen.FromControl(this).WorkingArea;
        using (var dialog = new Form
        {
            Text = title, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
            Icon = Icon, BackColor = Background, Font = Font,
            ClientSize = new Size(Math.Min(preferredSize.Width, area.Width - 60), Math.Min(preferredSize.Height, area.Height - 80)),
            MinimumSize = new Size(340, 240)
        })
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(16), ColumnCount = 1, RowCount = 2 };
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            body.Dock = DockStyle.Fill;
            body.Margin = Padding.Empty;
            layout.Controls.Add(body, 0, 0);
            var close = new Button
            {
                Text = L10n.T("關閉"), DialogResult = DialogResult.Cancel, Anchor = AnchorStyles.Right,
                Size = new Size(92, 34), Margin = new Padding(0, 12, 0, 0),
                FlatStyle = FlatStyle.Flat, BackColor = Accent, ForeColor = Background
            };
            layout.Controls.Add(close, 0, 1);
            dialog.Controls.Add(layout);
            dialog.CancelButton = close;
            dialog.ShowDialog(this);
        }
    }

    private void OpenTool(Tool tool)
    {
        if (tool == installing || tool.CountMissingDependencies() > 0)
            return;
        string path = tool.Executable;
        try
        {
            if (!File.Exists(path))
                throw new FileNotFoundException(L10n.T("找不到執行檔，請確認工具已放在發行目錄中。"));
            Process.Start(new ProcessStartInfo(path) { WorkingDirectory = Path.GetDirectoryName(path), UseShellExecute = true });
        }
        catch (Win32Exception ex)
        {
            MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (FileNotFoundException ex)
        {
            MessageBox.Show(this, ex.Message, tool.Name, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        RefreshCards();
    }
}
