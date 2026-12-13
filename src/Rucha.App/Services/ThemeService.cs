namespace Rucha.App.Services;

public static class ThemeService
{
    public static readonly Color Accent = UiIcons.Teal;
    public static readonly Color AccentWarm = UiIcons.Amber;

    public static void Apply(Form root, bool dark)
    {
        var back = dark ? Color.FromArgb(24, 28, 32) : Color.FromArgb(248, 250, 252);
        var fore = dark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(30, 41, 59);
        var editBack = dark ? Color.FromArgb(36, 42, 48) : Color.White;
        var muted = dark ? Color.FromArgb(51, 58, 66) : Color.FromArgb(233, 239, 248);
        var border = dark ? Color.FromArgb(55, 65, 75) : Color.FromArgb(226, 232, 240);

        void Walk(Control c)
        {
            if (c.Tag is string tag && tag is "hero-skip" or "accent-tile")
            {
                if (tag == "accent-tile")
                {
                    c.BackColor = dark ? Color.FromArgb(40, 48, 54) : Color.White;
                    c.ForeColor = fore;
                }

                foreach (Control child in c.Controls)
                    Walk(child);
                return;
            }

            switch (c)
            {
                case StatusStrip ss:
                    ss.BackColor = dark ? Color.FromArgb(30, 36, 42) : Color.White;
                    ss.ForeColor = fore;
                    break;
                case ToolStrip ts:
                    ts.BackColor = dark ? Color.FromArgb(30, 36, 42) : Color.White;
                    ts.ForeColor = fore;
                    ts.Renderer = new AccentToolStripRenderer(dark);
                    break;
                case TextBox or ListBox or ListView or ComboBox or NumericUpDown or TreeView:
                    c.BackColor = editBack;
                    c.ForeColor = fore;
                    break;
                case Button btn when btn.FlatStyle == FlatStyle.Flat:
                    btn.BackColor = dark ? Color.FromArgb(40, 48, 54) : Color.White;
                    btn.ForeColor = fore;
                    btn.FlatAppearance.BorderColor = border;
                    btn.FlatAppearance.MouseOverBackColor = muted;
                    break;
                case Button:
                    c.BackColor = dark ? Color.FromArgb(60, 60, 60) : SystemColors.Control;
                    c.ForeColor = fore;
                    break;
                case Panel or TableLayoutPanel or FlowLayoutPanel or SplitContainer:
                    c.BackColor = back;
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

    private sealed class AccentToolStripRenderer : ToolStripProfessionalRenderer
    {
        public AccentToolStripRenderer(bool dark)
            : base(new AccentColorTable(dark))
        {
        }
    }

    private sealed class AccentColorTable : ProfessionalColorTable
    {
        private readonly bool _dark;

        public AccentColorTable(bool dark) => _dark = dark;

        public override Color ToolStripGradientBegin => _dark ? Color.FromArgb(30, 36, 42) : Color.White;
        public override Color ToolStripGradientMiddle => ToolStripGradientBegin;
        public override Color ToolStripGradientEnd => ToolStripGradientBegin;
        public override Color ImageMarginGradientBegin => ToolStripGradientBegin;
        public override Color ImageMarginGradientMiddle => ToolStripGradientBegin;
        public override Color ImageMarginGradientEnd => ToolStripGradientBegin;
        public override Color ButtonSelectedHighlight => Color.FromArgb(40, UiIcons.Teal);
        public override Color ButtonSelectedBorder => UiIcons.Teal;
        public override Color ButtonPressedHighlight => Color.FromArgb(70, UiIcons.Teal);
        public override Color ButtonCheckedHighlight => Color.FromArgb(55, UiIcons.Teal);
        public override Color SeparatorDark => _dark ? Color.FromArgb(55, 65, 75) : Color.FromArgb(226, 232, 240);
        public override Color SeparatorLight => SeparatorDark;
    }
}
