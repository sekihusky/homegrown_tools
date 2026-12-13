using System;
using System.Linq;
using System.Security.Cryptography;
using System.Windows.Forms;

internal sealed class PasswordGenerator : PersonalToolForm
{
    private readonly NumericUpDown length = new NumericUpDown { Minimum = 4, Maximum = 256, Value = 20, Width = 85 };
    private readonly TextBox result = new TextBox { Dock = DockStyle.Fill, ReadOnly = true, Multiline = true,
        ScrollBars = ScrollBars.Vertical, AccessibleName = L10n.T("密碼") };
    private readonly CheckBox[] choices;
    private readonly Button copy;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.Run(new PasswordGenerator());
    }

    private PasswordGenerator() : base(L10n.T("密碼產生器"), 600, 390)
    {
        choices = new[] {
            Choice(L10n.T("大寫"), "ABCDEFGHIJKLMNOPQRSTUVWXYZ"),
            Choice(L10n.T("小寫"), "abcdefghijklmnopqrstuvwxyz"),
            Choice(L10n.T("數字"), "0123456789"),
            Choice(L10n.T("符號"), "!@#$%^&*()-_=+[]{}:,.?/")
        };
        AddRow(Row(Caption(L10n.T("密碼長度")), length));
        AddRow(Row(choices));
        result.Font = new System.Drawing.Font("Consolas", 14);
        result.BackColor = System.Drawing.Color.White;
        AddRow(result, true);
        copy = ActionButton(L10n.T("複製密碼"), delegate { CopyText(result.Text); });
        AddRow(Row(ActionButton(L10n.T("重新產生"), Generate), copy));
        AddRow(Status);
        length.ValueChanged += Generate;
        Shown += Generate;
    }

    private CheckBox Choice(string title, string characters)
    {
        var box = new CheckBox { Text = title, Tag = characters, Checked = true, AutoSize = true };
        box.CheckedChanged += Generate;
        return box;
    }

    private void Generate(object sender, EventArgs args)
    {
        var groups = choices.Where(box => box.Checked).Select(box => (string)box.Tag).ToArray();
        copy.Enabled = groups.Length > 0;
        result.Clear();
        Status.Text = copy.Enabled ? "" : L10n.T("請至少選一種字元。");
        if (!copy.Enabled) return;
        string alphabet = String.Concat(groups);
        var password = new char[(int)length.Value];
        using (var random = RandomNumberGenerator.Create())
        {
            var buffer = new byte[256];
            int offset = buffer.Length;
            // Discard incomplete ranges and retry whole passwords missing a selected group.
            do
            {
                for (int i = 0; i < password.Length; )
                {
                    if (offset == buffer.Length)
                    {
                        random.GetBytes(buffer);
                        offset = 0;
                    }
                    int sample = buffer[offset++];
                    if (sample < 256 - 256 % alphabet.Length)
                        password[i++] = alphabet[sample % alphabet.Length];
                }
            } while (groups.Any(group => !password.Any(character => group.IndexOf(character) >= 0)));
        }
        result.Text = new string(password);
    }
}
