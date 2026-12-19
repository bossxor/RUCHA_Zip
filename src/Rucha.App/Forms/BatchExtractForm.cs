using Rucha.Core;
using Rucha.Engine;

namespace Rucha.App.Forms;

public sealed class BatchExtractForm : Form
{
    private readonly ListBox _archives = new()
    {
        Dock = DockStyle.Fill,
        SelectionMode = SelectionMode.MultiExtended,
    };
    private readonly TextBox _dest = new();
    private readonly IArchiveEngine _engine = new CompositeArchiveEngine();

    public BatchExtractForm()
    {
        Text = "일괄 풀기";
        Width = 560;
        Height = 420;
        StartPosition = FormStartPosition.CenterParent;

        var top = new Panel { Dock = DockStyle.Top, Height = 80 };
        var add = new Button { Text = "추가", Left = 12, Top = 12, Width = 80 };
        add.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Multiselect = true, Filter = "Archives|*.zip;*.7z;*.rar;*.alz;*.egg;*.tar;*.gz;*.tgz;*.xz;*.iso|All|*.*" };
            if (ofd.ShowDialog(this) == DialogResult.OK)
                foreach (var f in ofd.FileNames)
                    if (!_archives.Items.Contains(f))
                        _archives.Items.Add(f);
        };
        var remove = new Button { Text = "제거", Left = 100, Top = 12, Width = 80 };
        remove.Click += (_, _) =>
        {
            foreach (var item in _archives.SelectedItems.Cast<object>().ToList())
                _archives.Items.Remove(item);
        };
        top.Controls.Add(new Label { Left = 12, Top = 48, Width = 60, Text = "대상" });
        _dest.Left = 70;
        _dest.Top = 44;
        _dest.Width = 360;
        _dest.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        var browse = new Button { Left = 440, Top = 42, Width = 80, Text = "..." };
        browse.Click += (_, _) =>
        {
            using var fbd = new FolderBrowserDialog { SelectedPath = _dest.Text };
            if (fbd.ShowDialog(this) == DialogResult.OK)
                _dest.Text = fbd.SelectedPath;
        };
        top.Controls.Add(add);
        top.Controls.Add(remove);
        top.Controls.Add(_dest);
        top.Controls.Add(browse);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        var run = new Button { Text = "순차 풀기 시작", Left = 320, Top = 10, Width = 120 };
        run.Click += async (_, _) =>
        {
            // The progress window is modeless: do not start the same queue a second time.
            if (!run.Enabled) return;
            run.Enabled = false;
            try
            {
                await RunAsync();
            }
            finally
            {
                if (!run.IsDisposed) run.Enabled = true;
            }
        };
        var close = new Button { Text = "닫기", Left = 450, Top = 10, Width = 70, DialogResult = DialogResult.Cancel };
        bottom.Controls.Add(run);
        bottom.Controls.Add(close);

        Controls.Add(_archives);
        Controls.Add(top);
        Controls.Add(bottom);
    }

    private async Task RunAsync()
    {
        if (_archives.Items.Count == 0)
        {
            MessageBox.Show(this, "아카이브를 추가하세요.", "Rucha Zip");
            return;
        }

        var destRoot = _dest.Text.Trim();
        if (string.IsNullOrWhiteSpace(destRoot))
        {
            MessageBox.Show(this, "대상 폴더를 선택하세요.", "Rucha Zip");
            return;
        }

        var jobs = new List<(string Archive, string Destination)>();
        try
        {
            destRoot = Path.GetFullPath(destRoot);
            Directory.CreateDirectory(destRoot);
            var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string archive in _archives.Items)
            {
                var name = Path.GetFileNameWithoutExtension(archive).TrimEnd(' ', '.');
                if (string.IsNullOrEmpty(name)) name = "archive";
                var destination = Path.Combine(destRoot, name);
                for (var index = 2; !reserved.Add(destination) ||
                    Directory.Exists(destination) || File.Exists(destination); index++)
                    destination = Path.Combine(destRoot, $"{name} ({index})");
                jobs.Add((archive, destination));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(this, $"대상 폴더를 사용할 수 없습니다.\n{ex.Message}", "Rucha Zip");
            return;
        }
        using var progress = new ProgressForm("일괄 풀기");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            foreach (var (archive, dest) in jobs)
            {
                ct.ThrowIfCancellationRequested();
                progress.SetStatus(Path.GetFileName(archive));
                Directory.CreateDirectory(dest);
                await _engine.ExtractAsync(archive, new ExtractOptions
                {
                    DestinationDirectory = dest,
                    Overwrite = OverwritePolicy.Rename,
                }, ct);
            }
        });

        if (progress.DialogResult == DialogResult.OK)
            MessageBox.Show(this, "일괄 풀기 완료", "Rucha Zip");
    }
}
