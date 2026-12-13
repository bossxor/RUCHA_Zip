using Rucha.Core;

namespace Rucha.App.Forms;

public sealed class CompressDialog : Form
{
    private readonly ListBox _files;
    private readonly TextBox _archivePath;
    private readonly ComboBox _format;
    private readonly NumericUpDown _level;
    private readonly TextBox _password;
    private readonly CheckBox _sfx;
    private readonly ComboBox _split;

    public IReadOnlyList<string> SourcePaths => _files.Items.Cast<string>().ToList();
    public string ArchivePath => _archivePath.Text.Trim();
    public ArchiveFormat Format => _format.SelectedIndex == 1 ? ArchiveFormat.SevenZip : ArchiveFormat.Zip;
    public int Level => (int)_level.Value;
    public string? Password => string.IsNullOrWhiteSpace(_password.Text) ? null : _password.Text;
    public bool CreateSfx => _sfx.Checked;
    public string? VolumeSize => _split.SelectedIndex switch
    {
        1 => "25m",
        2 => "100m",
        3 => "700m",
        _ => null,
    };

    public CompressDialog(IEnumerable<string>? initialFiles = null, string? initialDir = null)
    {
        Text = "새로 압축";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 400);

        _files = new ListBox { Left = 12, Top = 12, Width = 440, Height = 160 };
        if (initialFiles is not null)
            foreach (var f in initialFiles)
                _files.Items.Add(f);

        var add = new Button { Left = 460, Top = 12, Width = 80, Text = "추가" };
        add.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Multiselect = true };
            if (ofd.ShowDialog(this) == DialogResult.OK)
                foreach (var f in ofd.FileNames)
                    if (!_files.Items.Contains(f))
                        _files.Items.Add(f);
        };
        var remove = new Button { Left = 460, Top = 48, Width = 80, Text = "제거" };
        remove.Click += (_, _) =>
        {
            var selected = _files.SelectedItems.Cast<object>().ToList();
            foreach (var item in selected)
                _files.Items.Remove(item);
        };

        Controls.Add(new Label { Left = 12, Top = 184, Width = 80, Text = "저장" });
        _archivePath = new TextBox
        {
            Left = 12,
            Top = 208,
            Width = 440,
            Text = Path.Combine(initialDir ?? Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "archive.zip"),
        };

        Controls.Add(new Label { Left = 12, Top = 244, Width = 60, Text = "프로필" });
        var profile = new ComboBox
        {
            Left = 70,
            Top = 240,
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        profile.Items.AddRange(["보통 ZIP", "최대 7Z", "메일용 ZIP"]);
        profile.SelectedIndex = 0;

        Controls.Add(new Label { Left = 220, Top = 244, Width = 40, Text = "형식" });
        _format = new ComboBox
        {
            Left = 260,
            Top = 240,
            Width = 80,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _format.Items.AddRange(["ZIP", "7Z"]);
        _format.SelectedIndex = 0;
        _format.SelectedIndexChanged += (_, _) =>
        {
            var path = _archivePath.Text;
            var ext = _format.SelectedIndex == 1 ? ".7z" : ".zip";
            _archivePath.Text = Path.ChangeExtension(path, ext);
        };

        var browse = new Button { Left = 460, Top = 206, Width = 80, Text = "..." };
        browse.Click += (_, _) =>
        {
            using var sfd = new SaveFileDialog
            {
                Filter = "ZIP (*.zip)|*.zip|7z (*.7z)|*.7z",
                FileName = Path.GetFileName(_archivePath.Text),
            };
            if (sfd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(sfd.FileName))
            {
                var chosen = sfd.FileName;
                _archivePath.Text = chosen;
                var extension = Path.GetExtension(chosen) ?? string.Empty;
                _format.SelectedIndex = extension.Equals(".7z", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            }
        };

        Controls.Add(new Label { Left = 350, Top = 244, Width = 40, Text = "레벨" });
        _level = new NumericUpDown { Left = 390, Top = 240, Width = 50, Minimum = 0, Maximum = 9, Value = 5 };

        Controls.Add(new Label { Left = 12, Top = 276, Width = 50, Text = "암호" });
        _password = new TextBox { Left = 70, Top = 272, Width = 200, UseSystemPasswordChar = true };

        _sfx = new CheckBox { Left = 290, Top = 274, Width = 100, Text = "SFX(.exe)" };
        Controls.Add(new Label { Left = 400, Top = 276, Width = 40, Text = "분할" });
        _split = new ComboBox
        {
            Left = 440,
            Top = 272,
            Width = 100,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        _split.Items.AddRange(["없음", "25MB", "100MB", "700MB"]);
        _split.SelectedIndex = 0;

        profile.SelectedIndexChanged += (_, _) =>
        {
            switch (profile.SelectedIndex)
            {
                case 1: // max 7z
                    _format.SelectedIndex = 1;
                    _level.Value = 9;
                    _split.SelectedIndex = 0;
                    break;
                case 2: // mail zip
                    _format.SelectedIndex = 0;
                    _level.Value = 5;
                    _split.SelectedIndex = 1;
                    break;
                default:
                    _format.SelectedIndex = 0;
                    _level.Value = 5;
                    _split.SelectedIndex = 0;
                    break;
            }
        };
        Controls.Add(profile);

        var ok = new Button { Text = "압축 시작", Left = 360, Top = 350, Width = 100, DialogResult = DialogResult.None };
        ok.Click += (_, _) =>
        {
            if (_files.Items.Count == 0)
            {
                MessageBox.Show(this, "압축할 파일이 없습니다.", "Rucha Zip");
                return;
            }
            if (string.IsNullOrWhiteSpace(_archivePath.Text))
            {
                MessageBox.Show(this, "저장 경로를 지정하세요.", "Rucha Zip");
                return;
            }
            DialogResult = DialogResult.OK;
            Close();
        };
        var cancel = new Button { Text = "취소", Left = 470, Top = 350, Width = 70, DialogResult = DialogResult.Cancel };
        CancelButton = cancel;

        Controls.Add(_files);
        Controls.Add(add);
        Controls.Add(remove);
        Controls.Add(_archivePath);
        Controls.Add(browse);
        Controls.Add(_format);
        Controls.Add(_level);
        Controls.Add(_password);
        Controls.Add(_sfx);
        Controls.Add(_split);
        Controls.Add(ok);
        Controls.Add(cancel);
    }
}
