using System;
using System.Globalization;
using System.Windows.Forms;

internal abstract class ConversionForm : PersonalToolForm
{
    protected readonly TextBox Amount = new TextBox { Width = 240, Text = "1", AccessibleName = L10n.T("輸入數值") };
    protected readonly ComboBox From = Selector(L10n.T("來源"));
    protected readonly ComboBox To = Selector(L10n.T("目標"));
    protected readonly TextBox Result = new TextBox { Width = 350, ReadOnly = true, AccessibleName = L10n.T("換算結果") };
    private readonly Button copy;

    protected ConversionForm(string name) : base(name, 640, 430)
    {
        copy = ActionButton(L10n.T("複製結果"), delegate { CopyText(Result.Text); });
    }

    protected static ComboBox Selector(string name)
    {
        return new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 235, AccessibleName = name };
    }

    protected void AddConversionFields()
    {
        AddRow(Row(Caption(L10n.T("數值")), Amount));
        AddRow(Row(From, ActionButton(L10n.T("互換"), delegate {
            int index = From.SelectedIndex;
            From.SelectedIndex = To.SelectedIndex;
            To.SelectedIndex = index;
        }), To));
        AddRow(Row(Caption(L10n.T("結果")), Result, copy));
        AddRow(Status);
        Amount.TextChanged += Recalculate;
        From.SelectedIndexChanged += Recalculate;
        To.SelectedIndexChanged += Recalculate;
        Recalculate(null, EventArgs.Empty);
    }

    protected void SetOptions(object[] options, int source, int target)
    {
        From.Items.Clear();
        To.Items.Clear();
        From.Items.AddRange(options);
        To.Items.AddRange(options);
        From.SelectedIndex = source;
        To.SelectedIndex = target;
    }

    protected void Recalculate(object sender, EventArgs args)
    {
        Result.Clear();
        copy.Enabled = false;
        Status.Text = "";
        if (From.SelectedIndex < 0 || To.SelectedIndex < 0) return;
        decimal input;
        if (!Decimal.TryParse(Amount.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out input))
        {
            Status.Text = L10n.T("請輸入有效數值，省略千分位符號。");
            return;
        }
        try
        {
            Result.Text = Calculate(input);
            copy.Enabled = Result.TextLength > 0;
        }
        catch (OverflowException) { Status.Text = L10n.T("數值超出可換算範圍。"); }
    }

    protected abstract string Calculate(decimal input);
}
