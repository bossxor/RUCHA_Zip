namespace Rucha.App.Forms;

public sealed class ExtractDialog : Form
{
    private readonly TextBox _folder;
    private readonly CheckBox _namedFolder;
    private readonly CheckBox _openAfter;
    private readonly TextBox _password;

    public string DestinationDirectory => _folder.Text.Trim();
    public bool CreateNamedFolder => _namedFolder.Checked;
    public bool OpenAfter => _openAfter.Checked;
    public string? Password => string.IsNullOrWhiteSpace(_password.Text) ? null : _password.Text;

    public ExtractDialog(string archivePath, string? initialFolder, bool openAfterDefault)
    {
        Text = "압축 풀기";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 220);

        Controls.Add(new Label { Left = 12, Top = 16, Width = 100, Text = "대상 폴더" });
        _folder = new TextBox
        {
            Left = 12,
            Top = 40,
            Width = 400,
            Text = initialFolder ?? Path.GetDirectoryName(archivePath) ?? "",
        };
        var browse = new Button { Left = 420, Top = 38, Width = 80, Text = "..." };
        browse.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { SelectedPath = _folder.Text };
            if (d.ShowDialog(this) == DialogResult.OK)
                _folder.Text = d.SelectedPath;
        };

        _namedFolder = new CheckBox
        {
            Left = 12,
            Top = 78,
            Width = 480,
            Text = "대상 폴더 아래 압축 파일명 폴더에 풀기",
            Checked = true,
        };
        _openAfter = new CheckBox
        {
            Left = 12,
            Top = 104,
            Width = 480,
            Text = "완료 후 폴더 열기",
            Checked = openAfterDefault,
        };

        Controls.Add(new Label { Left = 12, Top = 136, Width = 60, Text = "암호" });
        _password = new TextBox
        {
            Left = 70,
            Top = 132,
            Width = 420,
            UseSystemPasswordChar = true,
        };

        var ok = new Button { Text = "풀기", Left = 320, Top = 175, Width = 90, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 420, Top = 175, Width = 80, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;

        Controls.Add(_folder);
        Controls.Add(browse);
        Controls.Add(_namedFolder);
        Controls.Add(_openAfter);
        Controls.Add(_password);
        Controls.Add(ok);
        Controls.Add(cancel);
    }
}
