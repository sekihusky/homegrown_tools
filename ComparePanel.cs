using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

internal sealed class ComparePanel : UserControl
{
    readonly TextBox baseline = Editor(false);
    readonly TextBox current = Editor(false);
    readonly TextBox result = Editor(true);
    readonly ComboBox mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    bool hasResponse;

    public ComparePanel()
    {
        Dock = DockStyle.Fill;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Padding = new Padding(8) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

        mode.Items.AddRange(new object[] { L10n.T("純文字"), "JSON" });
        mode.SelectedIndex = 0;
        var compare = new Button { Text = L10n.T("比對"), AutoSize = true };
        compare.Click += delegate { Compare(); };
        var promote = new Button { Text = L10n.T("將右側設為基準"), AutoSize = true };
        promote.Click += delegate { baseline.Text = current.Text; };
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        actions.Controls.AddRange(new Control[] { mode, compare, promote });
        layout.Controls.Add(actions, 0, 0);
        layout.SetColumnSpan(actions, 2);
        layout.Controls.Add(Group("左側基準", baseline), 0, 1);
        layout.Controls.Add(Group("右側內容", current), 1, 1);
        var results = Group("比對結果", result);
        layout.Controls.Add(results, 0, 2);
        layout.SetColumnSpan(results, 2);
        Controls.Add(layout);
        baseline.TextChanged += delegate { result.Clear(); };
        current.TextChanged += delegate { result.Clear(); };
        mode.SelectedIndexChanged += delegate { result.Clear(); };
    }

    public void ReceiveResponse(string text, bool isJson)
    {
        if (!hasResponse)
        {
            baseline.Text = text;
            mode.SelectedIndex = isJson ? 1 : 0;
            hasResponse = true;
            return;
        }

        current.Text = text;
        Compare();
    }

    void Compare()
    {
        try
        {
            string changes = mode.SelectedIndex == 1
                ? ContentComparison.Json(baseline.Text, current.Text)
                : ContentComparison.Text(baseline.Text, current.Text);
            result.Text = changes.Length == 0 ? L10n.T("沒有差異") : changes;
        }
        catch (ArgumentException ex)
        {
            result.Text = ex.Message;
        }
    }

    static TextBox Editor(bool readOnly)
    {
        return new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = readOnly, AcceptsTab = !readOnly,
            ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 10)
        };
    }

    static GroupBox Group(string label, Control editor)
    {
        var group = new GroupBox { Text = L10n.T(label), Dock = DockStyle.Fill };
        group.Controls.Add(editor);
        return group;
    }
}

internal static class ContentComparison
{
    static JavaScriptSerializer Serializer()
    {
        return new JavaScriptSerializer { MaxJsonLength = 24 * 1024 * 1024, RecursionLimit = 128 };
    }

    public static string Json(string left, string right)
    {
        var serializer = Serializer();
        var output = new StringBuilder();
        AppendJsonChanges(serializer, output, "$", Parse(serializer, left, "左側 JSON 無效"), Parse(serializer, right, "右側 JSON 無效"));
        return output.ToString();
    }

    static object Parse(JavaScriptSerializer serializer, string text, string error)
    {
        try
        {
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException();
            return serializer.DeserializeObject(text);
        }
        catch (ArgumentException) { throw new ArgumentException(L10n.T(error)); }
        catch (InvalidOperationException) { throw new ArgumentException(L10n.T(error)); }
    }

    static void AppendJsonChanges(JavaScriptSerializer serializer, StringBuilder output, string path, object left, object right)
    {
        var leftObject = left as IDictionary<string, object>;
        var rightObject = right as IDictionary<string, object>;
        if (leftObject != null && rightObject != null)
        {
            foreach (string key in leftObject.Keys.Union(rightObject.Keys, StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal))
            {
                string child = path + "[" + serializer.Serialize(key) + "]";
                object before, after;
                if (!leftObject.TryGetValue(key, out before))
                    Append(output, "+ ", child, serializer.Serialize(rightObject[key]));
                else if (!rightObject.TryGetValue(key, out after))
                    Append(output, "- ", child, serializer.Serialize(before));
                else
                    AppendJsonChanges(serializer, output, child, before, after);
            }
            return;
        }

        var leftArray = left as IList;
        var rightArray = right as IList;
        if (leftArray != null && rightArray != null)
        {
            int shared = Math.Min(leftArray.Count, rightArray.Count);
            for (int i = 0; i < shared; i++)
                AppendJsonChanges(serializer, output, path + "[" + i + "]", leftArray[i], rightArray[i]);
            for (int i = shared; i < leftArray.Count; i++)
                Append(output, "- ", path + "[" + i + "]", serializer.Serialize(leftArray[i]));
            for (int i = shared; i < rightArray.Count; i++)
                Append(output, "+ ", path + "[" + i + "]", serializer.Serialize(rightArray[i]));
            return;
        }

        string oldValue = serializer.Serialize(left);
        string newValue = serializer.Serialize(right);
        if (!String.Equals(oldValue, newValue, StringComparison.Ordinal))
        {
            Append(output, "- ", path, oldValue);
            Append(output, "+ ", path, newValue);
        }
    }

    public static string Text(string left, string right)
    {
        string[] before = Lines(left), after = Lines(right);
        int start = 0, endBefore = before.Length, endAfter = after.Length;
        while (start < endBefore && start < endAfter && before[start] == after[start]) start++;
        while (endBefore > start && endAfter > start && before[endBefore - 1] == after[endAfter - 1])
        {
            endBefore--;
            endAfter--;
        }

        int rows = endBefore - start, columns = endAfter - start;
        if ((rows + 1L) * (columns + 1L) > 4000000)
            throw new ArgumentException(L10n.T("文字差異範圍過大，請縮短比對內容。"));

        var lengths = new int[rows + 1, columns + 1];
        for (int i = rows - 1; i >= 0; i--)
            for (int j = columns - 1; j >= 0; j--)
                lengths[i, j] = before[start + i] == after[start + j]
                    ? 1 + lengths[i + 1, j + 1]
                    : Math.Max(lengths[i + 1, j], lengths[i, j + 1]);

        var output = new StringBuilder();
        int a = 0, b = 0;
        while (a < rows || b < columns)
        {
            if (a < rows && b < columns && before[start + a] == after[start + b])
            {
                a++;
                b++;
            }
            else if (a < rows && (b == columns || lengths[a + 1, b] >= lengths[a, b + 1]))
            {
                Append(output, "- ", (start + a + 1).ToString(), before[start + a]);
                a++;
            }
            else
            {
                Append(output, "+ ", (start + b + 1).ToString(), after[start + b]);
                b++;
            }
        }
        return output.ToString();
    }

    static string[] Lines(string value)
    {
        return value.Length == 0 ? new string[0] : value.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    static void Append(StringBuilder output, string sign, string location, string value)
    {
        output.Append(sign).Append(location).Append(": ").AppendLine(value);
    }
}
