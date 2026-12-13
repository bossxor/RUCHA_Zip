namespace Rucha.App.Forms;

public sealed class ExtractDialog : Form
{
    private readonly TextBox _folder;
    private readonly CheckBox _namedFolder;
    private readonly CheckBox _openAfter;
    private readonly CheckBox _deleteAfter;
    private readonly TextBox _password;
    private readonly ComboBox _preset;

    public string DestinationDirectory => _folder.Text.Trim();
    public bool CreateNamedFolder => _namedFolder.Checked;
    public bool OpenAfter => _openAfter.Checked;
    public bool DeleteArchiveAfter => _deleteAfter.Checked;
    public string? Password => string.IsNullOrWhiteSpace(_password.Text) ? null : _password.Text;

    public ExtractDialog(
        string archivePath,
        string? initialFolder,
        bool openAfterDefault,
        IReadOnlyList<string>? presets = null,
        bool deleteAfterDefault = false)
    {
        Text = "압축 풀기";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 300);

        Controls.Add(new Label { Left = 12, Top = 12, Width = 100, Text = "프리셋" });
        _preset = new ComboBox
        {
            Left = 70,
            Top = 8,
            Width = 420,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _preset.Items.Add("(직접 선택)");
        if (presets is not null)
        {
            foreach (var p in presets.Where(Directory.Exists))
                _preset.Items.Add(p);
        }
        _preset.SelectedIndex = 0;

        Controls.Add(new Label { Left = 12, Top = 44, Width = 100, Text = "대상 폴더" });
        _folder = new TextBox
        {
            Left = 12,
            Top = 68,
            Width = 400,
            Text = initialFolder ?? Path.GetDirectoryName(archivePath) ?? "",
        };
        var browse = new Button { Left = 420, Top = 66, Width = 80, Text = "..." };
        browse.Click += (_, _) =>
        {
            using var d = new FolderBrowserDialog { SelectedPath = _folder.Text };
            if (d.ShowDialog(this) == DialogResult.OK)
                _folder.Text = d.SelectedPath;
        };

        _preset.SelectedIndexChanged += (_, _) =>
        {
            if (_preset.SelectedIndex > 0 && _preset.SelectedItem is string presetPath)
                _folder.Text = presetPath;
        };

        _namedFolder = new CheckBox
        {
            Left = 12,
            Top = 106,
            Width = 480,
            Text = "대상 폴더 아래 압축 파일명 폴더에 풀기",
            Checked = true,
        };
        _openAfter = new CheckBox
        {
            Left = 12,
            Top = 132,
            Width = 480,
            Text = "완료 후 폴더 열기",
            Checked = openAfterDefault,
        };
        _deleteAfter = new CheckBox
        {
            Left = 12,
            Top = 158,
            Width = 480,
            Text = "풀기 성공 후 원본 압축 파일 삭제",
            Checked = deleteAfterDefault,
        };

        Controls.Add(new Label { Left = 12, Top = 192, Width = 60, Text = "암호" });
        _password = new TextBox
        {
            Left = 70,
            Top = 188,
            Width = 420,
            UseSystemPasswordChar = true,
        };

        var ok = new Button { Text = "풀기", Left = 320, Top = 240, Width = 90, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 420, Top = 240, Width = 80, DialogResult = DialogResult.Cancel };
        AcceptButton = ok;
        CancelButton = cancel;

        Controls.Add(_preset);
        Controls.Add(_folder);
        Controls.Add(browse);
        Controls.Add(_namedFolder);
        Controls.Add(_openAfter);
        Controls.Add(_deleteAfter);
        Controls.Add(_password);
        Controls.Add(ok);
        Controls.Add(cancel);
    }
}
