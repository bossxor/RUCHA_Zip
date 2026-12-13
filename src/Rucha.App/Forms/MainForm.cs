using System.Diagnostics;
using System.Security.Cryptography;
using Rucha.App.Forms;
using Rucha.App.Services;
using Rucha.Core;
using Rucha.Crypto;
using Rucha.Engine;

namespace Rucha.App;

public sealed class MainForm : Form
{
    private readonly IArchiveEngine _engine = new SevenZipCliEngine();
    private readonly AppSettings _settings;
    private readonly ListView _list;
    private readonly StatusStrip _status;
    private readonly ToolStripStatusLabel _statusText;
    private string? _archivePath;
    private IReadOnlyList<ArchiveEntry> _entries = [];

    public MainForm(string? openPath = null, string? launchMode = null, IReadOnlyList<string>? launchPaths = null)
    {
        _settings = SettingsStore.Load();

        Text = "Rucha Zip";
        Width = 960;
        Height = 640;
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;

        var toolbar = new ToolStrip();
        toolbar.Items.Add(Button("열기", OpenArchiveClicked));
        toolbar.Items.Add(Button("풀기", ExtractClicked));
        toolbar.Items.Add(Button("새로 압축", CompressClicked));
        toolbar.Items.Add(Button("테스트", TestClicked));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(Button("파일 암호화", EncryptClicked));
        toolbar.Items.Add(Button("파일 복호화", DecryptClicked));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(Button("설정", SettingsClicked));

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = true,
            GridLines = true,
        };
        _list.Columns.Add("이름", 360);
        _list.Columns.Add("원본 크기", 100);
        _list.Columns.Add("압축 크기", 100);
        _list.Columns.Add("수정한 날짜", 140);
        _list.Columns.Add("CRC", 90);
        var listMenu = new ContextMenuStrip();
        var hashItem = new ToolStripMenuItem("선택 항목 SHA-256 (임시 추출)");
        hashItem.Click += async (_, _) => await HashSelectedAsync();
        listMenu.Items.Add(hashItem);
        _list.ContextMenuStrip = listMenu;

        _statusText = new ToolStripStatusLabel("준비");
        _status = new StatusStrip();
        _status.Items.Add(_statusText);

        Controls.Add(_list);
        Controls.Add(toolbar);
        Controls.Add(_status);

        DragEnter += (_, e) =>
        {
            if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
                e.Effect = DragDropEffects.Copy;
        };
        DragDrop += async (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0)
                return;
            var path = files[0];
            if (files.Length == 1 && path.EndsWith(".renc", StringComparison.OrdinalIgnoreCase))
                await DecryptPathsAsync([path]);
            else if (Directory.Exists(path) || files.Length > 1 || !LooksLikeArchive(path))
                await CompressPathsAsync(files);
            else
                await OpenArchiveAsync(path);
        };

        Load += async (_, _) =>
        {
            if (launchMode == "--encrypt" && launchPaths is { Count: > 0 })
            {
                await EncryptPathsAsync(launchPaths.ToArray());
                return;
            }
            if (launchMode == "--compress" && launchPaths is { Count: > 0 })
            {
                await CompressPathsAsync(launchPaths.ToArray());
                return;
            }
            if (launchMode == "--decrypt" && launchPaths is { Count: > 0 })
            {
                await DecryptPathsAsync(launchPaths.ToArray());
                return;
            }

            if (string.IsNullOrWhiteSpace(openPath) || !File.Exists(openPath))
                return;
            if (openPath.EndsWith(".renc", StringComparison.OrdinalIgnoreCase) || RencFile.IsRenc(openPath))
                await DecryptPathsAsync([openPath]);
            else if (openPath.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase))
                MessageBox.Show(this, "EasyCrypt .ezc 복호화는 포맷 스파이크(Phase 9a) 후 지원합니다.", "Rucha Zip");
            else
                await OpenArchiveAsync(openPath);
        };
    }

    private static ToolStripButton Button(string text, EventHandler onClick)
    {
        var b = new ToolStripButton(text) { DisplayStyle = ToolStripItemDisplayStyle.Text };
        b.Click += onClick;
        return b;
    }

    private static bool LooksLikeArchive(string path)
    {
        var ext = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
        return FileAssociationCatalog.All.Any(a => a.Extension.Equals(ext, StringComparison.OrdinalIgnoreCase));
    }

    private async void OpenArchiveClicked(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Filter = "Archives|*.zip;*.7z;*.rar;*.tar;*.gz;*.tgz;*.xz;*.iso;*.jar;*.apk;*.001|All|*.*",
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;
        await OpenArchiveAsync(ofd.FileName);
    }

    private async Task OpenArchiveAsync(string path)
    {
        try
        {
            _statusText.Text = "여는 중…";
            UseWaitCursor = true;
            string? password = null;
            IReadOnlyList<ArchiveEntry> entries;
            try
            {
                entries = await _engine.ListAsync(path, password);
            }
            catch (Exception)
            {
                password = PromptPassword("암호가 필요하거나 목록을 읽을 수 없습니다. 암호를 입력하세요.");
                if (password is null)
                    return;
                entries = await _engine.ListAsync(path, password);
            }

            _archivePath = path;
            _entries = entries;
            BindEntries(entries);
            Text = $"Rucha Zip — {Path.GetFileName(path)}";
            RememberRecent(path);
            _statusText.Text = $"{entries.Count} 항목";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Rucha Zip", MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusText.Text = "열기 실패";
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    private void BindEntries(IReadOnlyList<ArchiveEntry> entries)
    {
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var e in entries)
        {
            var item = new ListViewItem(e.Path.Replace('/', '\\'));
            item.SubItems.Add(e.IsDirectory ? "" : e.Size.ToString("N0"));
            item.SubItems.Add(e.IsDirectory ? "" : e.CompressedSize.ToString("N0"));
            item.SubItems.Add(e.ModifiedUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "");
            item.SubItems.Add(e.Crc?.ToString("X8") ?? "");
            item.Tag = e;
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private async void ExtractClicked(object? sender, EventArgs e)
    {
        if (_archivePath is null)
        {
            MessageBox.Show(this, "먼저 압축 파일을 여세요.", "Rucha Zip");
            return;
        }

        using var dlg = new ExtractDialog(_archivePath, _settings.LastExtractDirectory, _settings.OpenFolderAfterExtract);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        var dest = dlg.DestinationDirectory;
        if (dlg.CreateNamedFolder)
            dest = Path.Combine(dest, Path.GetFileNameWithoutExtension(_archivePath));

        var selected = _list.SelectedItems.Cast<ListViewItem>()
            .Select(i => ((ArchiveEntry)i.Tag!).Path)
            .ToList();

        var risky = (selected.Count > 0 ? selected : _entries.Select(e => e.Path))
            .Where(p => p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".js", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".vbs", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".bat", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
            .Take(8)
            .ToList();
        if (risky.Count > 0)
        {
            var preview = string.Join("\n", risky);
            var answer = MessageBox.Show(this,
                $"실행 가능 파일이 포함되어 있습니다.\n계속 풀까요?\n\n{preview}",
                "Rucha Zip", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (answer != DialogResult.Yes)
                return;
        }

        var password = dlg.Password;
        var archive = _archivePath;
        var openAfter = dlg.OpenAfter;

        using var progress = new ProgressForm("압축 풀기");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(archive));
            await _engine.ExtractAsync(archive, new ExtractOptions
            {
                DestinationDirectory = dest,
                Password = password,
                Overwrite = OverwritePolicy.Overwrite,
                Paths = selected.Count > 0 ? selected : null,
            }, ct);
        });

        if (progress.DialogResult != DialogResult.OK)
            return;

        _settings.LastExtractDirectory = dlg.DestinationDirectory;
        _settings.OpenFolderAfterExtract = openAfter;
        SettingsStore.Save(_settings);

        if (openAfter)
            Process.Start(new ProcessStartInfo { FileName = dest, UseShellExecute = true });

        _statusText.Text = "풀기 완료";
    }

    private async void CompressClicked(object? sender, EventArgs e) =>
        await CompressPathsAsync(null);

    private async Task CompressPathsAsync(string[]? paths)
    {
        using var dlg = new CompressDialog(paths, _settings.LastCompressDirectory);
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        using var progress = new ProgressForm("압축하기");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(dlg.ArchivePath));
            await _engine.CompressAsync(dlg.ArchivePath, dlg.SourcePaths, new CompressOptions
            {
                Format = dlg.Format,
                Level = dlg.Level,
                Password = dlg.Password,
            }, ct);
        });

        if (progress.DialogResult != DialogResult.OK)
            return;

        _settings.LastCompressDirectory = Path.GetDirectoryName(dlg.ArchivePath);
        SettingsStore.Save(_settings);
        _statusText.Text = "압축 완료";
        await OpenArchiveAsync(dlg.ArchivePath);
    }

    private async void TestClicked(object? sender, EventArgs e)
    {
        if (_archivePath is null)
        {
            MessageBox.Show(this, "먼저 압축 파일을 여세요.", "Rucha Zip");
            return;
        }

        var archive = _archivePath;
        var password = PromptPassword("테스트에 암호가 필요하면 입력하세요. 없으면 확인만 누르세요.");
        using var progress = new ProgressForm("압축 파일 테스트");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(archive));
            await _engine.TestAsync(archive, string.IsNullOrEmpty(password) ? null : password, ct);
        });

        if (progress.DialogResult == DialogResult.OK)
            MessageBox.Show(this, "압축 파일에 문제점이 없습니다.", "Rucha Zip");
    }

    private void SettingsClicked(object? sender, EventArgs e)
    {
        using var dlg = new SettingsForm(_settings);
        if (dlg.ShowDialog(this) == DialogResult.OK)
            SettingsStore.Save(_settings);
    }

    private async void EncryptClicked(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog { Multiselect = true, Title = "암호화할 파일" };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;
        await EncryptPathsAsync(ofd.FileNames);
    }

    private async void DecryptClicked(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Multiselect = true,
            Title = "복호화할 파일",
            Filter = "Rucha encrypted|*.renc|All|*.*",
        };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;
        await DecryptPathsAsync(ofd.FileNames);
    }

    private async Task EncryptPathsAsync(string[] paths)
    {
        var password = PromptPassword("암호화 암호를 입력하세요.");
        if (string.IsNullOrEmpty(password))
            return;
        using var progress = new ProgressForm("파일 암호화");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            foreach (var path in paths)
            {
                ct.ThrowIfCancellationRequested();
                progress.SetStatus(Path.GetFileName(path));
                var outPath = path + ".renc";
                await RencFile.EncryptFileAsync(path, outPath, password, ct);
            }
        });
        if (progress.DialogResult == DialogResult.OK)
            _statusText.Text = "암호화 완료 (.renc)";
    }

    private async Task DecryptPathsAsync(string[] paths)
    {
        var password = PromptPassword("복호화 암호를 입력하세요.");
        if (string.IsNullOrEmpty(password))
            return;
        using var fbd = new FolderBrowserDialog { Description = "복호화 결과 폴더" };
        if (fbd.ShowDialog(this) != DialogResult.OK)
            return;

        using var progress = new ProgressForm("파일 복호화");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            foreach (var path in paths)
            {
                ct.ThrowIfCancellationRequested();
                progress.SetStatus(Path.GetFileName(path));
                if (path.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase))
                    throw new NotSupportedException(".ezc 복호화는 아직 미구현입니다. Phase 9a 스파이크 필요.");
                await RencFile.DecryptFileAsync(path, fbd.SelectedPath, password, ct);
            }
        });
        if (progress.DialogResult == DialogResult.OK)
        {
            _statusText.Text = "복호화 완료";
            Process.Start(new ProcessStartInfo { FileName = fbd.SelectedPath, UseShellExecute = true });
        }
    }

    private async Task HashSelectedAsync()
    {
        if (_archivePath is null || _list.SelectedItems.Count == 0)
            return;
        var entry = (ArchiveEntry)_list.SelectedItems[0].Tag!;
        if (entry.IsDirectory)
            return;

        var temp = Path.Combine(Path.GetTempPath(), "rucha-hash", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            await _engine.ExtractAsync(_archivePath, new ExtractOptions
            {
                DestinationDirectory = temp,
                Overwrite = OverwritePolicy.Overwrite,
                Paths = [entry.Path],
            });
            var file = Directory.GetFiles(temp, "*", SearchOption.AllDirectories).FirstOrDefault();
            if (file is null)
                return;
            await using var fs = File.OpenRead(file);
            var hash = Convert.ToHexString(await SHA256.HashDataAsync(fs));
            MessageBox.Show(this, $"{entry.Path}\nSHA-256:\n{hash}", "Rucha Zip");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Rucha Zip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            try { Directory.Delete(temp, true); } catch { }
        }
    }

    private void RememberRecent(string path)
    {
        _settings.RecentFiles.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        _settings.RecentFiles.Insert(0, path);
        if (_settings.RecentFiles.Count > 20)
            _settings.RecentFiles.RemoveRange(20, _settings.RecentFiles.Count - 20);
        SettingsStore.Save(_settings);
    }

    private string? PromptPassword(string message)
    {
        using var f = new Form
        {
            Text = "암호",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            ClientSize = new Size(360, 120),
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
        };
        var label = new Label { Left = 12, Top = 12, Width = 330, Height = 40, Text = message };
        var box = new TextBox { Left = 12, Top = 56, Width = 330, UseSystemPasswordChar = true };
        var ok = new Button { Text = "확인", Left = 170, Top = 88, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 260, Top = 88, Width = 80, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange([label, box, ok, cancel]);
        f.AcceptButton = ok;
        f.CancelButton = cancel;
        return f.ShowDialog(this) == DialogResult.OK ? box.Text : null;
    }

}

