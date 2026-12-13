using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

internal static class PersonalTodo
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PersonalTodo");
        try
        {
            Directory.CreateDirectory(folder);
            using (var store = new TodoStore(Path.Combine(folder, "todo.sqlite")))
            using (var window = new TodoWindow(store))
                Application.Run(window);
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, L10n.T("無法開啟個人待辦"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}

internal sealed class TodoWindow : Form
{
    private sealed class View
    {
        public readonly string Key, Name;
        public View(string key, string name) { Key = key; Name = name; }
        public override string ToString() { return Name; }
    }

    private readonly TodoStore store;
    private readonly ListBox navigation = new ListBox();
    private readonly ListView tasks = new ListView();
    private readonly TextBox quick = new TextBox { MaxLength = 200 };
    private readonly TextBox search = new TextBox { MaxLength = 200, Width = 200 };
    private readonly Label heading = new Label { AutoSize = true };
    private readonly Label status = new Label { AutoSize = true };
    private readonly Button toggle;
    private readonly Button plan;
    private readonly Button edit;
    private string displayedDay;
    private bool refreshingNavigation;

    public TodoWindow(TodoStore store)
    {
        this.store = store;
        Text = L10n.T("個人待辦");
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(900, 570);
        MinimumSize = new Size(740, 420);
        Font = new Font("Microsoft JhengHei UI", 10);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        AutoScaleMode = AutoScaleMode.Dpi;

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(layout);

        var sidebar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0, 0, 14, 0) };
        sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        navigation.Dock = DockStyle.Fill;
        navigation.IntegralHeight = false;
        sidebar.Controls.Add(navigation, 0, 0);
        sidebar.Controls.Add(MakeButton(L10n.T("建立清單"), NewList), 0, 1);
        sidebar.Controls.Add(MakeButton(L10n.T("匯出備份"), Export), 0, 2);
        sidebar.Controls.Add(MakeButton(L10n.T("還原備份"), Restore), 0, 3);
        layout.Controls.Add(sidebar, 0, 0);

        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        main.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        main.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        main.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        main.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(main, 1, 0);

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heading.Font = new Font(Font.FontFamily, 18, FontStyle.Bold);
        header.Controls.Add(heading, 0, 0);
        header.Controls.Add(new Label { Text = L10n.T("搜尋"), AutoSize = true, Anchor = AnchorStyles.Left }, 1, 0);
        search.AccessibleName = L10n.T("搜尋名稱或備註");
        header.Controls.Add(search, 2, 0);
        main.Controls.Add(header, 0, 0);

        var addBar = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2 };
        addBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        quick.Dock = DockStyle.Fill;
        quick.AccessibleName = L10n.T("新增待辦名稱");
        var add = MakeButton(L10n.T("新增待辦"), AddTask);
        addBar.Controls.Add(quick, 0, 0);
        addBar.Controls.Add(add, 1, 0);
        main.Controls.Add(addBar, 0, 1);

        tasks.Dock = DockStyle.Fill;
        tasks.View = System.Windows.Forms.View.Details;
        tasks.FullRowSelect = true;
        tasks.MultiSelect = false;
        tasks.HideSelection = false;
        tasks.Columns.Add(L10n.T("待辦事項"), 280);
        tasks.Columns.Add(L10n.T("狀態"), 115);
        tasks.Columns.Add(L10n.T("到期日"), 110);
        tasks.Columns.Add(L10n.T("清單"), 110);
        main.Controls.Add(tasks, 0, 2);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        toggle = MakeButton(L10n.T("標為完成"), Toggle);
        plan = MakeButton(L10n.T("排進今天"), Plan);
        edit = MakeButton(L10n.T("編輯"), EditTask);
        actions.Controls.AddRange(new Control[] { toggle, plan, edit });
        main.Controls.Add(actions, 0, 3);
        status.ForeColor = Color.DimGray;
        main.Controls.Add(status, 0, 4);

        navigation.SelectedIndexChanged += delegate
        {
            if (refreshingNavigation) return;
            if (search.Text.Length != 0) search.Clear();
            else Run(RefreshTasks);
        };
        search.TextChanged += delegate { Run(RefreshTasks); };
        tasks.SelectedIndexChanged += delegate { UpdateActions(); };
        tasks.DoubleClick += delegate { Run(EditTask); };
        quick.KeyDown += delegate(object sender, KeyEventArgs args)
        {
            if (args.KeyCode != Keys.Enter) return;
            args.SuppressKeyPress = true;
            Run(AddTask);
        };
        Shown += delegate { quick.Focus(); };
        Activated += delegate
        {
            if (displayedDay != TodoStore.Day(DateTime.Today)) Run(RefreshTasks);
        };
        RefreshNavigation("today");
    }

    private Button MakeButton(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true, Padding = new Padding(6, 2, 6, 2) };
        button.Click += delegate { Run(action); };
        return button;
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, L10n.T("個人待辦"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private View CurrentView { get { return (View)navigation.SelectedItem; } }
    private string[] Selected { get { return tasks.SelectedItems.Count == 0 ? null : (string[])tasks.SelectedItems[0].Tag; } }

    private void RefreshNavigation(string key)
    {
        refreshingNavigation = true;
        try
        {
            navigation.Items.Clear();
            navigation.Items.AddRange(new object[]
            {
                new View("today", L10n.T("今天")), new View("inbox", L10n.T("收件匣")),
                new View("upcoming", L10n.T("即將到期")), new View("all", L10n.T("所有待辦")), new View("done", L10n.T("已完成"))
            });
            foreach (var row in store.Query("SELECT id, name FROM lists ORDER BY name"))
                navigation.Items.Add(new View(row[0], row[1]));
            for (int i = 0; i < navigation.Items.Count; i++)
            {
                if (((View)navigation.Items[i]).Key != key) continue;
                navigation.SelectedIndex = i;
                break;
            }
            if (navigation.SelectedIndex < 0) navigation.SelectedIndex = 0;
            search.Clear();
        }
        finally { refreshingNavigation = false; }
        RefreshTasks();
    }

    private void RefreshTasks()
    {
        if (refreshingNavigation) return;
        View view = CurrentView;
        DateTime date = DateTime.Today;
        displayedDay = TodoStore.Day(date);
        string day = TodoStore.Value(displayedDay);
        string filter = view.Key == "done" ? "completed IS NOT NULL" : "completed IS NULL";
        string term = search.Text.Trim();
        heading.Text = term.Length == 0 ? view.Name : L10n.T("搜尋結果");
        if (term.Length != 0)
        {
            string literal = TodoStore.Value(term);
            filter += " AND (instr(lower(title), lower(" + literal + ")) > 0"
                + " OR instr(lower(notes), lower(" + literal + ")) > 0)";
        }
        else
        {
            switch (view.Key)
            {
                case "today": filter += " AND (planned = " + day + " OR due <= " + day + ")"; break;
                case "inbox": filter += " AND list_id IS NULL"; break;
                case "upcoming": filter += " AND due > " + day + " AND due <= " + TodoStore.Value(TodoStore.Day(date.AddDays(7))); break;
                case "all":
                case "done": break;
                default: filter += " AND list_id = " + TodoStore.Value(view.Key); break;
            }
        }
        string order = view.Key == "done" ? "completed DESC, tasks.id DESC" : "due IS NULL, due, tasks.id DESC";
        var rows = store.Query("SELECT tasks.id,title,notes,list_id,due,planned,completed,lists.name FROM tasks "
            + "LEFT JOIN lists ON list_id=lists.id WHERE " + filter + " ORDER BY " + order);

        tasks.BeginUpdate();
        try
        {
            tasks.Items.Clear();
            foreach (var row in rows)
            {
                string state = row[6] != null ? L10n.T("已完成")
                    : row[4] == displayedDay ? L10n.T("今天到期")
                    : row[4] != null && String.CompareOrdinal(row[4], displayedDay) < 0 ? L10n.T("逾期")
                    : row[5] == displayedDay ? L10n.T("今天安排") : "";
                tasks.Items.Add(new ListViewItem(new[] { row[1], state, row[4] ?? "", row[7] ?? L10n.T("收件匣") }) { Tag = row });
            }
        }
        finally { tasks.EndUpdate(); }
        status.Text = rows.Count == 0 ? L10n.T("沒有待辦。") : String.Format(L10n.T("{0} 筆待辦"), rows.Count);
        UpdateActions();
    }

    private void UpdateActions()
    {
        var row = Selected;
        toggle.Enabled = edit.Enabled = row != null;
        plan.Enabled = row != null && row[6] == null;
        toggle.Text = row != null && row[6] != null ? L10n.T("恢復待辦") : L10n.T("標為完成");
        plan.Text = row != null && row[5] == displayedDay ? L10n.T("移出今天") : L10n.T("排進今天");
    }

    private void AddTask()
    {
        string title = quick.Text.Trim();
        if (title.Length == 0) { quick.Focus(); return; }
        string key = CurrentView.Key;
        long id;
        string list = search.TextLength == 0 && Int64.TryParse(key, out id) ? key : null;
        store.Execute("INSERT INTO tasks(title,list_id) VALUES (" + TodoStore.Value(title) + "," + TodoStore.Value(list) + ")");
        quick.Clear();
        RefreshTasks();
        if (list == null && key != "inbox" && key != "all") status.Text = L10n.T("已新增到收件匣。");
        quick.Focus();
    }

    private void Toggle()
    {
        var row = Selected;
        if (row == null) return;
        string done = row[6] == null ? TodoStore.Day(DateTime.Today) : null;
        store.Execute("UPDATE tasks SET completed=" + TodoStore.Value(done) + " WHERE id=" + TodoStore.Value(row[0]));
        RefreshTasks();
    }

    private void Plan()
    {
        var row = Selected;
        if (row == null || row[6] != null) return;
        string today = TodoStore.Day(DateTime.Today);
        bool remove = row[5] == today;
        store.Execute("UPDATE tasks SET planned=" + TodoStore.Value(remove ? null : today)
            + " WHERE completed IS NULL AND id=" + TodoStore.Value(row[0]));
        RefreshTasks();
        status.Text = remove ? L10n.T("已移出今天。到期日獨立保留。") : L10n.T("已排進今天。");
    }

    private void NewList()
    {
        using (var dialog = MakeDialog(L10n.T("建立清單"), 125))
        {
            var name = new TextBox { MaxLength = 60 };
            AddField(dialog, L10n.T("名稱"), name, 15);
            AddDialogButtons(dialog);
            if (dialog.ShowDialog(this) != DialogResult.OK || name.Text.Trim().Length == 0) return;
            string literal = TodoStore.Value(name.Text.Trim());
            store.Execute("INSERT OR IGNORE INTO lists(name) VALUES (" + literal + ")");
            RefreshNavigation(store.Query("SELECT id FROM lists WHERE name=" + literal)[0][0]);
        }
    }

    private void EditTask()
    {
        var row = Selected;
        if (row == null) return;
        using (var dialog = MakeDialog(L10n.T("編輯待辦"), 290))
        {
            var title = new TextBox { Text = row[1], MaxLength = 200 };
            var notes = new TextBox { Text = row[2], Multiline = true, Height = 75, MaxLength = 4000, ScrollBars = ScrollBars.Vertical };
            var lists = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            lists.Items.Add(new View(null, L10n.T("收件匣")));
            lists.SelectedIndex = 0;
            foreach (var item in store.Query("SELECT id, name FROM lists ORDER BY name"))
            {
                int index = lists.Items.Add(new View(item[0], item[1]));
                if (item[0] == row[3]) lists.SelectedIndex = index;
            }
            var due = new TextBox { Text = row[4] ?? "", MaxLength = 10 };
            AddField(dialog, L10n.T("名稱"), title, 15);
            AddField(dialog, L10n.T("備註"), notes, 54);
            AddField(dialog, L10n.T("清單"), lists, 145);
            AddField(dialog, L10n.T("到期日（YYYY-MM-DD）"), due, 185);
            AddDialogButtons(dialog);
            while (dialog.ShowDialog(this) == DialogResult.OK)
            {
                string deadline = due.Text.Trim();
                DateTime parsed;
                if (title.Text.Trim().Length == 0 ||
                    (deadline.Length != 0 && !DateTime.TryParseExact(deadline, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)))
                {
                    MessageBox.Show(this, L10n.T("請輸入名稱。到期日可留空，或填入 YYYY-MM-DD。"), L10n.T("編輯待辦"));
                    continue;
                }
                var list = (View)lists.SelectedItem;
                store.Execute("UPDATE tasks SET title=" + TodoStore.Value(title.Text.Trim())
                    + ",notes=" + TodoStore.Value(notes.Text) + ",list_id=" + TodoStore.Value(list.Key)
                    + ",due=" + TodoStore.Value(deadline.Length == 0 ? null : deadline) + " WHERE id=" + TodoStore.Value(row[0]));
                RefreshTasks();
                break;
            }
        }
    }

    private Form MakeDialog(string caption, int height)
    {
        return new Form
        {
            Text = caption, ClientSize = new Size(465, height), Font = Font, FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, StartPosition = FormStartPosition.CenterParent
        };
    }

    private static void AddField(Form dialog, string text, Control field, int top)
    {
        dialog.Controls.Add(new Label { Text = text, AutoSize = true, Location = new Point(12, top + 3) });
        field.Location = new Point(190, top);
        field.Width = 260;
        field.AccessibleName = text;
        dialog.Controls.Add(field);
    }

    private static void AddDialogButtons(Form dialog)
    {
        var confirm = new Button { Text = L10n.T("儲存"), DialogResult = DialogResult.OK, Location = new Point(284, dialog.ClientSize.Height - 45), AutoSize = true };
        var cancel = new Button { Text = L10n.T("取消"), DialogResult = DialogResult.Cancel, Location = new Point(371, dialog.ClientSize.Height - 45), AutoSize = true };
        dialog.AcceptButton = confirm;
        dialog.CancelButton = cancel;
        dialog.Controls.Add(confirm);
        dialog.Controls.Add(cancel);
    }

    private void Export()
    {
        using (var dialog = new SaveFileDialog { Filter = L10n.T("SQLite 備份 (*.sqlite)|*.sqlite"), FileName = "personal-todo-" + TodoStore.Day(DateTime.Today) + ".sqlite" })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            store.Export(dialog.FileName);
            status.Text = L10n.T("備份已匯出。");
        }
    }

    private void Restore()
    {
        using (var dialog = new OpenFileDialog { Filter = L10n.T("SQLite 備份 (*.sqlite)|*.sqlite") })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (MessageBox.Show(this, L10n.T("還原會覆蓋現有待辦，程式會先保留一份目前資料的備份。要繼續嗎？"),
                L10n.T("還原備份"), MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            store.Restore(dialog.FileName);
            RefreshNavigation("today");
            status.Text = L10n.T("已還原備份。");
        }
    }
}
