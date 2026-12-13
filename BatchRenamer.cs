using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

internal sealed class BatchRenamer : PersonalToolForm
{
    private readonly TextBox prefix = Field(L10n.T("前綴"));
    private readonly TextBox suffix = Field(L10n.T("後綴"));
    private readonly TextBox find = Field(L10n.T("尋找"));
    private readonly TextBox replace = Field(L10n.T("取代"));
    private readonly CheckBox number = new CheckBox { Text = L10n.T("結尾加流水號"), AutoSize = true };
    private readonly NumericUpDown start = new NumericUpDown { Width = 90, Maximum = 999999, Value = 1 };
    private readonly ListView preview = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true,
        ShowItemToolTips = true, HideSelection = false };
    private readonly List<string> files = new List<string>();
    private readonly Button apply;

    private sealed class Change
    {
        public string Source;
        public string Target;
    }

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new BatchRenamer());
    }

    private static TextBox Field(string label)
    {
        return new TextBox { AccessibleName = label, Width = 165 };
    }

    private BatchRenamer() : base(L10n.T("檔案批次改名"), 930, 620)
    {
        AddRow(Row(ActionButton(L10n.T("加入檔案"), PickFiles), ActionButton(L10n.T("移除選取"), delegate {
            foreach (ListViewItem item in preview.SelectedItems) files.Remove((string)item.Tag);
            RefreshPreview();
        }), ActionButton(L10n.T("清空清單"), delegate { files.Clear(); RefreshPreview(); })));
        AddRow(Row(Caption(L10n.T("尋找")), find, Caption(L10n.T("取代為")), replace, Caption(L10n.T("保留副檔名，區分大小寫"))));
        AddRow(Row(Caption(L10n.T("前綴")), prefix, Caption(L10n.T("後綴")), suffix, number, Caption(L10n.T("起始值")), start));
        preview.Columns.Add(L10n.T("原始檔名"), 240);
        preview.Columns.Add(L10n.T("預覽新檔名"), 255);
        preview.Columns.Add(L10n.T("狀態"), 125);
        preview.Columns.Add(L10n.T("所在資料夾"), 245);
        AddRow(preview, true);
        apply = ActionButton(L10n.T("執行改名"), Apply);
        AddRow(Row(apply, Status));
        foreach (var field in new[] { prefix, suffix, find, replace })
            field.TextChanged += delegate { RefreshPreview(); };
        number.CheckedChanged += delegate { RefreshPreview(); };
        start.ValueChanged += delegate { RefreshPreview(); };
        RefreshPreview();
    }

    private void PickFiles(object sender, EventArgs args)
    {
        using (var dialog = new OpenFileDialog { Multiselect = true, DereferenceLinks = false, Title = L10n.T("選取要改名的檔案") })
        {
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var seen = new HashSet<string>(files, StringComparer.OrdinalIgnoreCase);
            foreach (string path in dialog.FileNames)
                if (seen.Add(path)) files.Add(path);
            RefreshPreview();
        }
    }

    private static bool ValidName(string name)
    {
        return name.Length > 0 && name.Length <= 255 && name.TrimEnd(' ', '.') == name &&
            name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
            !Regex.IsMatch(name, @"^(CON|PRN|AUX|NUL|COM[1-9¹²³]|LPT[1-9¹²³]|CONIN\$|CONOUT\$) *(?:\.|$)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private List<Change> RefreshPreview()
    {
        start.Enabled = number.Checked;
        var targets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var changes = new List<Change>();
        int blocked = 0;
        preview.BeginUpdate();
        try
        {
            preview.Items.Clear();
            for (int i = 0; i < files.Count; i++)
            {
                string path = files[i];
                string folder = Path.GetDirectoryName(path);
                string original = Path.GetFileName(path);
                int dot = original.LastIndexOf('.');
                string stem = dot > 0 ? original.Substring(0, dot) : original;
                string extension = dot > 0 ? original.Substring(dot) : "";
                if (find.TextLength > 0) stem = stem.Replace(find.Text, replace.Text);
                string digits = number.Checked ? ((int)start.Value + i).ToString("D3") : "";
                string newStem = prefix.Text + stem + suffix.Text + digits;
                string name = newStem + extension;
                string target = Path.Combine(folder, ValidName(name) ? name : original);
                string issue = null;
                if (!File.Exists(path)) issue = L10n.T("原檔不存在");
                else if (String.IsNullOrWhiteSpace(newStem) || !ValidName(name)) issue = L10n.T("檔名無效");
                else if (target.Length >= 260) issue = L10n.T("路徑過長");
                else if (!targets.Add(target)) issue = L10n.T("新檔名重複");
                else if (path != target && (File.Exists(target) || Directory.Exists(target))) issue = L10n.T("名稱已占用");
                if (issue != null) blocked++;
                else if (path != target) changes.Add(new Change { Source = path, Target = target });
                var row = new ListViewItem(new[] { original, name, issue ?? (path == target ? L10n.T("略過") : L10n.T("可改名")), folder });
                row.Tag = path;
                row.ToolTipText = path + Environment.NewLine + name;
                if (issue != null) row.ForeColor = Color.Firebrick;
                preview.Items.Add(row);
            }
        }
        finally { preview.EndUpdate(); }
        apply.Enabled = blocked == 0 && changes.Count > 0;
        Status.Text = String.Format(L10n.T("共 {0} 個檔案，預計改名 {1} 個，需處理 {2} 個。"), files.Count, changes.Count, blocked);
        return changes;
    }

    private void Apply(object sender, EventArgs args)
    {
        var changes = RefreshPreview();
        if (!apply.Enabled) return;
        if (MessageBox.Show(this, String.Format(L10n.T("依照預覽變更 {0} 個檔名？"), changes.Count), Text,
            MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        string error = MoveFiles(changes);
        if (error == null) files.Clear();
        RefreshPreview();
        if (error == null) Status.Text = String.Format(L10n.T("已完成 {0} 個檔案改名。"), changes.Count);
        else MessageBox.Show(this, error, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static string MoveFiles(List<Change> changes)
    {
        var completed = new Stack<Change>();
        foreach (Change change in changes)
        {
            string error = TryMove(change.Source, change.Target);
            if (error == null)
            {
                completed.Push(change);
                continue;
            }
            var errors = new List<string> { L10n.T("改名失敗，已嘗試復原先前的變更。"), change.Source, error };
            foreach (Change prior in completed)
            {
                string restoreError = TryMove(prior.Target, prior.Source);
                if (restoreError != null) errors.Add(L10n.T("無法復原 ") + prior.Target + " → " + prior.Source + "　" + restoreError);
            }
            return String.Join(Environment.NewLine, errors);
        }
        return null;
    }

    private static string TryMove(string source, string target)
    {
        try { File.Move(source, target); return null; }
        catch (IOException ex) { return ex.Message; }
        catch (UnauthorizedAccessException ex) { return ex.Message; }
        catch (System.Security.SecurityException ex) { return ex.Message; }
    }
}
