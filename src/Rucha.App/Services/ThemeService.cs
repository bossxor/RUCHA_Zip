namespace Rucha.App.Services;

public static class ThemeService
{
    public static void Apply(Form root, bool dark)
    {
        var back = dark ? Color.FromArgb(32, 32, 32) : SystemColors.Control;
        var fore = dark ? Color.WhiteSmoke : SystemColors.ControlText;
        var editBack = dark ? Color.FromArgb(45, 45, 45) : SystemColors.Window;

        void Walk(Control c)
        {
            switch (c)
            {
                case TextBox or ListBox or ListView or ComboBox or NumericUpDown:
                    c.BackColor = editBack;
                    c.ForeColor = fore;
                    break;
                case Button:
                    c.BackColor = dark ? Color.FromArgb(60, 60, 60) : SystemColors.Control;
                    c.ForeColor = fore;
                    break;
                default:
                    c.BackColor = back;
                    c.ForeColor = fore;
                    break;
            }

            foreach (Control child in c.Controls)
                Walk(child);
        }

        Walk(root);
    }
}
