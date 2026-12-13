using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal class PersonalToolForm : Form
{
    protected readonly TableLayoutPanel LayoutPanel = new TableLayoutPanel
    {
        Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(20), AutoScroll = true
    };
    protected readonly Label Status = Caption("");

    protected PersonalToolForm(string title, int width, int height)
    {
        Text = title;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft JhengHei UI", 11);
        BackColor = Color.FromArgb(244, 247, 251);
        ForeColor = Color.FromArgb(29, 49, 75);
        ClientSize = new Size(width, height);
        MinimumSize = Size;
        Controls.Add(LayoutPanel);
        var heading = Caption(title);
        heading.Font = new Font(Font.FontFamily, 20, FontStyle.Bold);
        AddRow(heading);
    }

    protected void AddRow(Control control, bool stretch = false)
    {
        int index = LayoutPanel.RowCount++;
        LayoutPanel.RowStyles.Add(stretch ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        LayoutPanel.Controls.Add(control, 0, index);
    }

    protected static Label Caption(string text)
    {
        return new Label { Text = text, AutoSize = true, UseMnemonic = false, Margin = new Padding(3, 9, 4, 8) };
    }

    protected static FlowLayoutPanel Row(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 4) };
        panel.Controls.AddRange(controls);
        return panel;
    }

    protected static Button ActionButton(string title, EventHandler action)
    {
        var button = new Button { Text = title, AutoSize = true, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(24, 95, 125), ForeColor = Color.White, Padding = new Padding(8, 3, 8, 3) };
        button.FlatAppearance.BorderSize = 0;
        button.Click += action;
        return button;
    }

    protected void CopyText(string value)
    {
        try
        {
            Clipboard.SetText(value);
            Status.Text = L10n.T("已複製到剪貼簿。");
        }
        catch (ExternalException) { Status.Text = L10n.T("剪貼簿忙碌中，請再試一次。"); }
    }
}
