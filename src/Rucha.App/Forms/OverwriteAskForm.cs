using Rucha.Core;

namespace Rucha.App.Forms;

public sealed class OverwriteAskForm : Form
{
    public OverwritePolicy Choice { get; private set; } = OverwritePolicy.Overwrite;

    public OverwriteAskForm(string message)
    {
        Text = "덮어쓰기";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 140);

        Controls.Add(new Label
        {
            Left = 12,
            Top = 12,
            Width = 390,
            Height = 60,
            Text = message,
        });

        var overwrite = new Button { Text = "덮어쓰기", Left = 60, Top = 90, Width = 90 };
        overwrite.Click += (_, _) => { Choice = OverwritePolicy.Overwrite; DialogResult = DialogResult.OK; };
        var skip = new Button { Text = "건너뛰기", Left = 160, Top = 90, Width = 90 };
        skip.Click += (_, _) => { Choice = OverwritePolicy.Skip; DialogResult = DialogResult.OK; };
        var rename = new Button { Text = "이름 변경", Left = 260, Top = 90, Width = 90 };
        rename.Click += (_, _) => { Choice = OverwritePolicy.Rename; DialogResult = DialogResult.OK; };
        var cancel = new Button { Text = "취소", Left = 360, Top = 90, Width = 50, DialogResult = DialogResult.Cancel };
        CancelButton = cancel;
        Controls.AddRange([overwrite, skip, rename, cancel]);
    }
}
