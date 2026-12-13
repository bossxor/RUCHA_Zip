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
    private readonly CompositeArchiveEngine _engine = new();
    private readonly AppSettings _settings;
    private readonly ListView _list;
    private readonly TreeView _tree;
    private readonly SplitContainer _split;
    private readonly Panel _startPanel;
    private readonly ListView _startRecents;
    private readonly StatusStrip _status;
    private readonly ToolStripStatusLabel _statusText;
    private readonly ToolStripDropDownButton _recentsButton;
    private readonly ToolStripComboBox _codePage;
    private readonly ImageList _toolbarIcons;
    private readonly ImageList _listIcons;
    private readonly NotifyIcon? _tray;
    private string? _archivePath;
    private string? _currentFolder;
    private IReadOnlyList<ArchiveEntry> _entries = [];

    public MainForm(string? openPath = null, string? launchMode = null, IReadOnlyList<string>? launchPaths = null)
    {
        _settings = SettingsStore.Load();
        _engine.Configure(zipCodePage: _settings.PreferKoreanZipCodePage ? 949 : null);

        Text = "Rucha Zip";
        Width = 1040;
        Height = 700;
        MinimumSize = new Size(820, 560);
        StartPosition = FormStartPosition.CenterScreen;
        AllowDrop = true;
        Font = AppFonts.Body(9.5f);
        var appIcon = LoadAppIcon();
        if (appIcon is not null)
            Icon = appIcon;

        _toolbarIcons = UiIcons.CreateToolbarList(28);
        _listIcons = UiIcons.CreateListIcons(20);

        var toolbar = new ToolStrip
        {
            ImageList = _toolbarIcons,
            ImageScalingSize = new Size(28, 28),
            GripStyle = ToolStripGripStyle.Hidden,
            Padding = new Padding(8, 6, 8, 6),
            AutoSize = false,
            Height = 52,
            Font = AppFonts.BodySemi(9f),
            ShowItemToolTips = true,
        };
        toolbar.Items.Add(IconButton("열기", UiIcons.Open, OpenArchiveClicked));
        _recentsButton = new ToolStripDropDownButton("최근")
        {
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            ImageIndex = UiIcons.Recent,
            ImageScaling = ToolStripItemImageScaling.SizeToFit,
            AutoSize = false,
            Size = new Size(44, 44),
            ToolTipText = "최근",
        };
        RebuildRecentsMenu();
        toolbar.Items.Add(_recentsButton);
        toolbar.Items.Add(IconButton("풀기", UiIcons.Extract, ExtractClicked));
        toolbar.Items.Add(IconButton("일괄", UiIcons.Batch, BatchExtractClicked));
        toolbar.Items.Add(IconButton("압축", UiIcons.Compress, CompressClicked));
        toolbar.Items.Add(IconButton("추가", UiIcons.Add, AddFilesClicked));
        toolbar.Items.Add(IconButton("삭제", UiIcons.Delete, DeleteEntriesClicked));
        toolbar.Items.Add(IconButton("테스트", UiIcons.Test, TestClicked));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(IconButton("암호화", UiIcons.Encrypt, EncryptClicked));
        toolbar.Items.Add(IconButton("복호화", UiIcons.Decrypt, DecryptClicked));
        toolbar.Items.Add(new ToolStripSeparator());
        _codePage = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 88, ToolTipText = "ZIP 코드페이지" };
        _codePage.Items.AddRange(["UTF-8", "CP949"]);
        _codePage.SelectedIndex = _settings.PreferKoreanZipCodePage ? 1 : 0;
        _codePage.SelectedIndexChanged += async (_, _) => await CodePageChangedAsync();
        toolbar.Items.Add(_codePage);
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(IconButton("설정", UiIcons.Settings, SettingsClicked));
        toolbar.Items.Add(IconButton("정보", UiIcons.About, (_, _) =>
        {
            using var about = new AboutForm();
            ThemeService.Apply(about, _settings.DarkMode);
            about.ShowDialog(this);
        }));

        KeyPreview = true;
        KeyDown += MainForm_KeyDown;

        _tree = new TreeView
        {
            Dock = DockStyle.Fill,
            HideSelection = false,
            ShowLines = true,
            BorderStyle = BorderStyle.None,
            Font = AppFonts.Body(9.5f),
            ImageList = _listIcons,
        };
        _tree.AfterSelect += (_, _) =>
        {
            _currentFolder = _tree.SelectedNode?.Tag as string;
            BindEntries(_entries);
        };

        _list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = true,
            GridLines = false,
            BorderStyle = BorderStyle.None,
            Font = AppFonts.Body(9.5f),
            SmallImageList = _listIcons,
        };
        _list.Columns.Add("이름", 360);
        _list.Columns.Add("원본 크기", 100);
        _list.Columns.Add("압축 크기", 100);
        _list.Columns.Add("수정한 날짜", 140);
        _list.Columns.Add("CRC", 90);
        var listMenu = new ContextMenuStrip();
        var hashItem = new ToolStripMenuItem("선택 항목 SHA-256 (임시 추출)");
        hashItem.Click += async (_, _) => await HashSelectedAsync();
        var previewItem = new ToolStripMenuItem("미리보기");
        previewItem.Click += async (_, _) => await PreviewSelectedAsync();
        var infoItem = new ToolStripMenuItem("포맷 지원 안내");
        infoItem.Click += (_, _) =>
        {
            if (_archivePath is null) return;
            MessageBox.Show(this, FormatCapabilities.Describe(_archivePath), "Rucha Zip");
        };
        listMenu.Items.Add(hashItem);
        listMenu.Items.Add(previewItem);
        listMenu.Items.Add(infoItem);
        _list.ContextMenuStrip = listMenu;
        _list.DoubleClick += async (_, _) =>
        {
            if (_list.SelectedItems.Count == 1 && _list.SelectedItems[0].Tag is ArchiveEntry e && e.IsDirectory)
            {
                SelectTreeFolder(e.Path.TrimEnd('/'));
                return;
            }
            await PreviewSelectedAsync();
        };

        _split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterDistance = 220,
            Panel1MinSize = 120,
            BorderStyle = BorderStyle.None,
        };
        _split.Panel1.Controls.Add(_tree);
        _split.Panel2.Controls.Add(_list);

        _startPanel = BuildStartPanel(out _startRecents);

        _statusText = new ToolStripStatusLabel("준비") { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
        _status = new StatusStrip { Font = AppFonts.Body(9f), Padding = new Padding(8, 2, 8, 2) };
        _status.Items.Add(_statusText);

        Controls.Add(_split);
        Controls.Add(_startPanel);
        Controls.Add(toolbar);
        Controls.Add(_status);

        if (_settings.MinimizeToTray)
        {
            _tray = new NotifyIcon
            {
                Text = "Rucha Zip",
                Visible = true,
                Icon = LoadAppIcon() ?? SystemIcons.Application,
            };
            _tray.DoubleClick += (_, _) =>
            {
                Show();
                WindowState = FormWindowState.Normal;
                Activate();
            };
            Resize += (_, _) =>
            {
                if (WindowState == FormWindowState.Minimized && _settings.MinimizeToTray)
                    Hide();
            };
        }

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
            if (files.Length == 1 && (
                    path.EndsWith(".renc", StringComparison.OrdinalIgnoreCase)
                    || path.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase)
                    || RencFile.IsRenc(path)
                    || EzcFile.IsEzc(path)))
                await DecryptPathsAsync([path]);
            else if (Directory.Exists(path) || files.Length > 1 || !LooksLikeArchive(path))
                await CompressPathsAsync(files);
            else
                await OpenArchiveAsync(path);
        };

        FormClosed += (_, _) => _tray?.Dispose();

        Load += async (_, _) =>
        {
            TempCleaner.CleanupOlderThan(TimeSpan.FromDays(1));
            ThemeService.Apply(this, _settings.DarkMode);
            if (string.IsNullOrWhiteSpace(openPath) && launchMode is null)
                ShowEmptyHint();

            if (launchMode == "--encrypt" && launchPaths is { Count: > 0 })
            {
                await EncryptPathsAsync(launchPaths.ToArray());
                Close();
                return;
            }
            if (launchMode == "--compress" && launchPaths is { Count: > 0 })
            {
                await CompressPathsAsync(launchPaths.ToArray());
                Close();
                return;
            }
            if (launchMode == "--decrypt" && launchPaths is { Count: > 0 })
            {
                await DecryptPathsAsync(launchPaths.ToArray());
                Close();
                return;
            }
            if ((launchMode is "--extract-here" or "--extract-smart")
                && launchPaths is { Count: > 0 })
            {
                foreach (var path in launchPaths)
                {
                    if (Directory.Exists(path))
                    {
                        MessageBox.Show(this, "폴더에는 압축 풀기를 적용할 수 없습니다. 압축 파일을 선택하세요.", "Rucha Zip");
                        continue;
                    }
                    if (!File.Exists(path))
                        continue;
                    await QuickExtractAsync(path, smart: launchMode == "--extract-smart");
                }
                Close();
                return;
            }

            if (string.IsNullOrWhiteSpace(openPath) || !File.Exists(openPath))
                return;
            if (openPath.EndsWith(".renc", StringComparison.OrdinalIgnoreCase) || RencFile.IsRenc(openPath))
                await DecryptPathsAsync([openPath]);
            else if (openPath.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase) || EzcFile.IsEzc(openPath))
                await DecryptPathsAsync([openPath]);
            else
                await OpenArchiveAsync(openPath);
        };
    }

    private ToolStripButton IconButton(string text, int imageIndex, EventHandler onClick)
    {
        var b = new ToolStripButton(text)
        {
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            ImageIndex = imageIndex,
            ImageScaling = ToolStripItemImageScaling.SizeToFit,
            AutoSize = false,
            Size = new Size(44, 44),
            Margin = new Padding(2, 0, 2, 0),
            ToolTipText = text,
        };
        b.Click += onClick;
        return b;
    }

    private Panel BuildStartPanel(out ListView recents)
    {
        var panel = new Panel { Dock = DockStyle.Fill, Visible = false };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(20, 12, 20, 12),
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 62f));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 128f));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 38f));

        var heroHost = new Panel
        {
            Dock = DockStyle.Fill,
            Tag = "hero-skip",
            Margin = new Padding(0, 0, 0, 6),
            Padding = new Padding(0),
        };
        var hero = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            Tag = "hero-skip",
            BackColor = Color.FromArgb(232, 245, 242),
        };
        var heroPath = ResolveAsset("start-hero.jpg");
        if (heroPath is not null)
        {
            try { hero.Image = Image.FromFile(heroPath); }
            catch { /* keep empty */ }
        }

        var brand = new PictureBox
        {
            Size = new Size(56, 56),
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.Transparent,
            Tag = "hero-skip",
        };
        var appPng = ResolveAsset("app.png");
        if (appPng is not null)
        {
            try { brand.Image = Image.FromFile(appPng); }
            catch { /* ignore */ }
        }
        brand.Location = new Point(12, 12);
        heroHost.Controls.Add(hero);
        heroHost.Controls.Add(brand);
        brand.BringToFront();

        var dropHint = new Label
        {
            AutoSize = false,
            Height = 26,
            Dock = DockStyle.Bottom,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = AppFonts.BodySemi(9.5f),
            Text = "끌어다 놓기 · 열기 · 압축",
            Tag = "hero-skip",
            BackColor = Color.FromArgb(180, 15, 158, 140),
            ForeColor = Color.White,
        };
        heroHost.Controls.Add(dropHint);
        dropHint.BringToFront();

        var actions = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 2, 0, 2),
        };
        for (var i = 0; i < 5; i++)
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        actions.Controls.Add(MakeHeroTile("열기", UiIcons.HeroAction(UiIcons.DrawOpen, 56), OpenArchiveClicked), 0, 0);
        actions.Controls.Add(MakeHeroTile("압축", UiIcons.HeroAction(UiIcons.DrawCompress, 56), CompressClicked), 1, 0);
        actions.Controls.Add(MakeHeroTile("풀기", UiIcons.HeroAction(UiIcons.DrawExtract, 56), ExtractClicked), 2, 0);
        actions.Controls.Add(MakeHeroTile("암호화", UiIcons.HeroAction(UiIcons.DrawLock, 56), EncryptClicked), 3, 0);
        actions.Controls.Add(MakeHeroTile("복호화", UiIcons.HeroAction(UiIcons.DrawUnlock, 56), DecryptClicked), 4, 0);
        foreach (Control c in actions.Controls)
            c.Dock = DockStyle.Fill;

        var recentIcons = UiIcons.CreateListIcons(32);
        var recentList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.LargeIcon,
            MultiSelect = false,
            BorderStyle = BorderStyle.None,
            Font = AppFonts.Body(9f),
            LargeImageList = recentIcons,
            ShowItemToolTips = true,
        };
        recentList.DoubleClick += async (_, _) =>
        {
            if (recentList.SelectedItems.Count == 1 && recentList.SelectedItems[0].Tag is string path && File.Exists(path))
                await OpenArchiveAsync(path);
        };
        recents = recentList;

        var recentHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
        var recentLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            Text = "최근",
            Font = AppFonts.Title(11f),
            TextAlign = ContentAlignment.MiddleLeft,
        };
        recentHost.Controls.Add(recentList);
        recentHost.Controls.Add(recentLabel);

        layout.Controls.Add(heroHost, 0, 0);
        layout.Controls.Add(actions, 0, 1);
        layout.Controls.Add(recentHost, 0, 2);
        panel.Controls.Add(layout);
        return panel;
    }

    private static Button MakeHeroTile(string text, Image image, EventHandler onClick)
    {
        var b = new Button
        {
            Text = text,
            Image = image,
            TextImageRelation = TextImageRelation.ImageAboveText,
            FlatStyle = FlatStyle.Flat,
            Font = AppFonts.BodySemi(9f),
            Margin = new Padding(4),
            Tag = "accent-tile",
            Cursor = Cursors.Hand,
            Padding = new Padding(4),
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 245, 242);
        b.Click += onClick;
        return b;
    }

    private static string? ResolveAsset(string fileName)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Assets", fileName),
            Path.Combine(AppContext.BaseDirectory, fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Assets", fileName),
        };
        return candidates.FirstOrDefault(File.Exists);
    }

    private static Icon? LoadAppIcon()
    {
        try
        {
            var path = ResolveAsset("app.ico");
            if (path is null)
                return null;
            return new Icon(path);
        }
        catch
        {
            return null;
        }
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
            Filter = "Archives|*.zip;*.7z;*.rar;*.alz;*.egg;*.tar;*.gz;*.tgz;*.xz;*.iso;*.jar;*.apk;*.001|All|*.*",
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
            _currentFolder = null;
            ShowArchiveView();
            RebuildTree(entries);
            BindEntries(entries);
            Text = $"Rucha Zip — {Path.GetFileName(path)}";
            RememberRecent(path);
            _statusText.Text = $"{entries.Count} 항목 · {FormatCapabilities.Describe(path)}";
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

    private async Task QuickExtractAsync(string archivePath, bool smart)
    {
        var parent = Path.GetDirectoryName(archivePath) ?? Environment.CurrentDirectory;
        var dest = parent;
        if (smart)
        {
            try
            {
                var entries = await _engine.ListAsync(archivePath);
                if (!HasSingleRootFolder(entries))
                    dest = Path.Combine(parent, Path.GetFileNameWithoutExtension(archivePath));
            }
            catch
            {
                dest = Path.Combine(parent, Path.GetFileNameWithoutExtension(archivePath));
            }
        }

        Directory.CreateDirectory(dest);
        using var progress = new ProgressForm(smart ? "알아서 풀기" : "여기에 풀기");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(archivePath));
            await _engine.ExtractAsync(archivePath, new ExtractOptions
            {
                DestinationDirectory = dest,
                Overwrite = _settings.DefaultOverwrite == OverwritePolicy.Ask
                    ? OverwritePolicy.Overwrite
                    : _settings.DefaultOverwrite,
            }, ct);
        });

        if (progress.DialogResult == DialogResult.OK && _settings.OpenFolderAfterExtract)
            Process.Start(new ProcessStartInfo { FileName = dest, UseShellExecute = true });
    }

    private static bool HasSingleRootFolder(IReadOnlyList<ArchiveEntry> entries)
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
        {
            var norm = e.Path.Replace('\\', '/').Trim('/');
            if (string.IsNullOrEmpty(norm))
                continue;
            var slash = norm.IndexOf('/');
            roots.Add(slash < 0 ? norm : norm[..slash]);
            if (roots.Count > 1)
                return false;
        }

        if (roots.Count != 1)
            return false;
        var only = roots.First();
        return entries.Any(e =>
        {
            var norm = e.Path.Replace('\\', '/').Trim('/');
            return e.IsDirectory && string.Equals(norm, only, StringComparison.OrdinalIgnoreCase)
                   || norm.StartsWith(only + "/", StringComparison.OrdinalIgnoreCase);
        });
    }

    private void BindEntries(IReadOnlyList<ArchiveEntry> entries)
    {
        var folder = (_currentFolder ?? "").Replace('\\', '/').Trim('/');
        _list.BeginUpdate();
        _list.Items.Clear();
        foreach (var raw in entries)
        {
            var e = raw;
            var norm = e.Path.Replace('\\', '/').Trim('/');
            string display;
            if (string.IsNullOrEmpty(folder))
            {
                if (norm.Contains('/'))
                {
                    var slash = norm.IndexOf('/');
                    var top = norm[..slash];
                    if (_list.Items.Cast<ListViewItem>().Any(i =>
                            string.Equals(i.Text, top, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    display = top;
                    e = e with { Path = top + "/", IsDirectory = true, Size = 0, CompressedSize = 0 };
                }
                else
                {
                    display = Path.GetFileName(norm);
                }
            }
            else
            {
                if (!norm.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(norm, folder, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (string.Equals(norm, folder, StringComparison.OrdinalIgnoreCase))
                    continue;
                var rest = norm[(folder.Length + 1)..];
                if (rest.Contains('/'))
                {
                    var top = rest[..rest.IndexOf('/')];
                    if (_list.Items.Cast<ListViewItem>().Any(i =>
                            string.Equals(i.Text, top, StringComparison.OrdinalIgnoreCase)))
                        continue;
                    display = top;
                    e = e with { Path = folder + "/" + top + "/", IsDirectory = true, Size = 0, CompressedSize = 0 };
                }
                else
                {
                    display = rest;
                }
            }

            var item = new ListViewItem(display)
            {
                ImageIndex = e.IsDirectory ? UiIcons.ListFolder : UiIcons.ListFile,
                Tag = e,
            };
            item.SubItems.Add(e.IsDirectory ? "" : e.Size.ToString("N0"));
            item.SubItems.Add(e.IsDirectory ? "" : e.CompressedSize.ToString("N0"));
            item.SubItems.Add(e.ModifiedUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "");
            item.SubItems.Add(e.Crc?.ToString("X8") ?? "");
            _list.Items.Add(item);
        }
        _list.EndUpdate();
    }

    private void RebuildTree(IReadOnlyList<ArchiveEntry> entries)
    {
        _tree.BeginUpdate();
        _tree.Nodes.Clear();
        var root = _tree.Nodes.Add("(루트)");
        root.Tag = "";
        root.ImageIndex = UiIcons.ListArchive;
        root.SelectedImageIndex = UiIcons.ListArchive;
        var map = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase) { [""] = root };
        foreach (var e in entries)
        {
            var norm = e.Path.Replace('\\', '/').Trim('/');
            if (string.IsNullOrEmpty(norm)) continue;
            var parts = norm.Split('/');
            var path = "";
            TreeNode parent = root;
            var limit = e.IsDirectory ? parts.Length : parts.Length - 1;
            for (var i = 0; i < limit; i++)
            {
                path = string.IsNullOrEmpty(path) ? parts[i] : path + "/" + parts[i];
                if (!map.TryGetValue(path, out var node))
                {
                    node = parent.Nodes.Add(parts[i]);
                    node.Tag = path;
                    node.ImageIndex = UiIcons.ListFolder;
                    node.SelectedImageIndex = UiIcons.ListFolder;
                    map[path] = node;
                }
                parent = node;
            }
        }
        root.Expand();
        _tree.SelectedNode = root;
        _tree.EndUpdate();
    }

    private void SelectTreeFolder(string folder)
    {
        folder = folder.Replace('\\', '/').Trim('/');
        foreach (TreeNode n in EnumerateNodes(_tree.Nodes))
        {
            if (string.Equals(n.Tag as string, folder, StringComparison.OrdinalIgnoreCase))
            {
                _tree.SelectedNode = n;
                n.EnsureVisible();
                return;
            }
        }
    }

    private static IEnumerable<TreeNode> EnumerateNodes(TreeNodeCollection nodes)
    {
        foreach (TreeNode n in nodes)
        {
            yield return n;
            foreach (var c in EnumerateNodes(n.Nodes))
                yield return c;
        }
    }

    private void ShowArchiveView()
    {
        _startPanel.Visible = false;
        _split.Visible = true;
        _split.BringToFront();
    }

    private async Task CodePageChangedAsync()
    {
        var use949 = _codePage.SelectedIndex == 1;
        _settings.PreferKoreanZipCodePage = use949;
        _engine.Configure(zipCodePage: use949 ? 949 : null);
        SettingsStore.Save(_settings);
        if (_archivePath is not null)
            await OpenArchiveAsync(_archivePath);
    }

    private async void ExtractClicked(object? sender, EventArgs e)
    {
        if (_archivePath is null)
        {
            MessageBox.Show(this, "먼저 압축 파일을 여세요.", "Rucha Zip");
            return;
        }

        using var dlg = new ExtractDialog(
            _archivePath,
            _settings.LastExtractDirectory,
            _settings.OpenFolderAfterExtract,
            _settings.ExtractPresets,
            _settings.DeleteArchiveAfterExtract);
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

        var overwrite = ResolveOverwrite(dest);
        if (overwrite is null)
            return;

        var password = dlg.Password;
        var archive = _archivePath;
        var openAfter = dlg.OpenAfter;
        var deleteAfter = dlg.DeleteArchiveAfter;

        using var progress = new ProgressForm("압축 풀기");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(archive));
            await _engine.ExtractAsync(archive, new ExtractOptions
            {
                DestinationDirectory = dest,
                Password = password,
                Overwrite = overwrite.Value,
                Paths = selected.Count > 0 ? selected : null,
            }, ct);
        });

        if (progress.DialogResult != DialogResult.OK)
            return;

        _settings.LastExtractDirectory = dlg.DestinationDirectory;
        _settings.OpenFolderAfterExtract = openAfter;
        _settings.DeleteArchiveAfterExtract = deleteAfter;
        SettingsStore.Save(_settings);

        if (deleteAfter)
        {
            try { File.Delete(archive); } catch { /* ignore locked */ }
            _archivePath = null;
            _entries = [];
            _list.Items.Clear();
            Text = "Rucha Zip";
        }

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
                CreateSfx = dlg.CreateSfx,
                VolumeSize = dlg.VolumeSize,
            }, ct);
        });

        if (progress.DialogResult != DialogResult.OK)
            return;

        _settings.LastCompressDirectory = Path.GetDirectoryName(dlg.ArchivePath);
        SettingsStore.Save(_settings);
        _statusText.Text = "압축 완료";
        var openTarget = dlg.CreateSfx
            ? Path.ChangeExtension(dlg.ArchivePath, ".exe")
            : dlg.ArchivePath;
        if (File.Exists(openTarget) && !dlg.CreateSfx)
            await OpenArchiveAsync(openTarget);
        else
            MessageBox.Show(this, $"생성됨:\n{openTarget}", "Rucha Zip");
    }

    private void BatchExtractClicked(object? sender, EventArgs e)
    {
        using var dlg = new BatchExtractForm();
        ThemeService.Apply(dlg, _settings.DarkMode);
        dlg.ShowDialog(this);
    }

    private async void AddFilesClicked(object? sender, EventArgs e)
    {
        if (_archivePath is null)
        {
            MessageBox.Show(this, "먼저 압축 파일을 여세요.", "Rucha Zip");
            return;
        }
        if (!FormatCapabilities.SupportsModify(_archivePath))
        {
            MessageBox.Show(this, FormatCapabilities.Describe(_archivePath) + "\n\nZIP/7Z만 추가할 수 있습니다.", "Rucha Zip");
            return;
        }

        using var ofd = new OpenFileDialog { Multiselect = true };
        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        var archive = _archivePath;
        using var progress = new ProgressForm("파일 추가");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            progress.SetStatus(Path.GetFileName(archive));
            await _engine.AddAsync(archive, ofd.FileNames, ct: ct);
        });
        if (progress.DialogResult == DialogResult.OK)
            await OpenArchiveAsync(archive);
    }

    private async void DeleteEntriesClicked(object? sender, EventArgs e)
    {
        if (_archivePath is null)
        {
            MessageBox.Show(this, "먼저 압축 파일을 여세요.", "Rucha Zip");
            return;
        }
        if (!FormatCapabilities.SupportsModify(_archivePath))
        {
            MessageBox.Show(this, "ZIP/7Z만 삭제할 수 있습니다.", "Rucha Zip");
            return;
        }
        if (_list.SelectedItems.Count == 0)
        {
            MessageBox.Show(this, "삭제할 항목을 선택하세요.", "Rucha Zip");
            return;
        }

        var paths = _list.SelectedItems.Cast<ListViewItem>()
            .Select(i => ((ArchiveEntry)i.Tag!).Path)
            .ToList();
        if (MessageBox.Show(this, $"{paths.Count}개 항목을 삭제할까요?", "Rucha Zip",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var archive = _archivePath;
        using var progress = new ProgressForm("항목 삭제");
        progress.Owner = this;
        await progress.RunAsync(async ct =>
        {
            await _engine.DeleteAsync(archive, paths, ct: ct);
        });
        if (progress.DialogResult == DialogResult.OK)
            await OpenArchiveAsync(archive);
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
        ThemeService.Apply(dlg, _settings.DarkMode);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            SettingsStore.Save(_settings);
            _engine.Configure(zipCodePage: _settings.PreferKoreanZipCodePage ? 949 : null);
            ThemeService.Apply(this, _settings.DarkMode);
            RebuildRecentsMenu();
        }
    }

    private void RebuildRecentsMenu()
    {
        _recentsButton.DropDownItems.Clear();
        var any = false;
        foreach (var path in _settings.RecentFiles.Where(File.Exists).Take(12))
        {
            any = true;
            var item = new ToolStripMenuItem(path);
            var captured = path;
            item.Click += async (_, _) => await OpenArchiveAsync(captured);
            _recentsButton.DropDownItems.Add(item);
        }

        if (!any)
            _recentsButton.DropDownItems.Add(new ToolStripMenuItem("(최근 파일 없음)") { Enabled = false });
    }

    private void ShowEmptyHint()
    {
        _split.Visible = false;
        _startPanel.Visible = true;
        _startPanel.BringToFront();
        _startRecents.BeginUpdate();
        _startRecents.Items.Clear();
        var any = false;
        foreach (var path in _settings.RecentFiles.Where(File.Exists).Take(20))
        {
            any = true;
            var item = new ListViewItem(Path.GetFileName(path))
            {
                ImageIndex = UiIcons.ListArchive,
                Tag = path,
                ToolTipText = path,
            };
            _startRecents.Items.Add(item);
        }
        if (!any)
        {
            _startRecents.Items.Add(new ListViewItem("아직 없음")
            {
                ImageIndex = UiIcons.ListArchive,
                Tag = null,
            });
        }
        _startRecents.EndUpdate();
        _statusText.Text = AppFonts.UsedPretendard
            ? "시작 · 아이콘 작업 · F6"
            : $"시작 · 아이콘 작업 · F6 · 글꼴 {AppFonts.ResolvedFamily}";
    }

    private OverwritePolicy? ResolveOverwrite(string dest)
    {
        var policy = _settings.DefaultOverwrite;
        if (policy != OverwritePolicy.Ask)
            return policy;

        var hasExisting = Directory.Exists(dest) &&
                          Directory.EnumerateFileSystemEntries(dest).Any();
        if (!hasExisting)
            return OverwritePolicy.Overwrite;

        using var ask = new OverwriteAskForm(
            "대상 폴더에 파일이 있습니다. 어떻게 할까요?");
        ThemeService.Apply(ask, _settings.DarkMode);
        if (ask.ShowDialog(this) != DialogResult.OK)
            return null;
        return ask.Choice;
    }

    private void MainForm_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control && e.KeyCode == Keys.O) { OpenArchiveClicked(sender, e); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.E) { _ = ExtractClickedSafe(); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.N) { _ = CompressClickedSafe(); e.Handled = true; }
        else if (e.Control && e.KeyCode == Keys.T) { _ = TestClickedSafe(); e.Handled = true; }
        else if (e.KeyCode == Keys.F5) { SettingsClicked(sender, e); e.Handled = true; }
        else if (e.KeyCode == Keys.F6)
        {
            if (_startPanel.Visible && _archivePath is not null)
                ShowArchiveView();
            else
                ShowEmptyHint();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Delete) { _ = DeleteEntriesClickedSafe(); e.Handled = true; }
    }

    private async Task ExtractClickedSafe() { ExtractClicked(null, EventArgs.Empty); await Task.CompletedTask; }
    private async Task CompressClickedSafe() { await CompressPathsAsync(null); }
    private async Task TestClickedSafe() { TestClicked(null, EventArgs.Empty); await Task.CompletedTask; }
    private async Task DeleteEntriesClickedSafe() { DeleteEntriesClicked(null, EventArgs.Empty); await Task.CompletedTask; }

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
            Filter = "Encrypted|*.renc;*.ezc|Rucha|*.renc|EasyCrypt|*.ezc|All|*.*",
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
                string outFile;
                if (path.EndsWith(".ezc", StringComparison.OrdinalIgnoreCase) || EzcFile.IsEzc(path))
                {
                    outFile = await EzcFile.DecryptFileAsync(
                        path,
                        fbd.SelectedPath,
                        password,
                        ct,
                        p => FileNameHelper.UniquePath(p, _settings.RenameStyle));
                }
                else
                {
                    outFile = await RencFile.DecryptFileAsync(
                        path,
                        fbd.SelectedPath,
                        password,
                        ct,
                        p => FileNameHelper.UniquePath(p, _settings.RenameStyle));
                }
                _ = outFile;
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

        var temp = TempCleaner.CreateJobDir("hash");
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

    private async Task PreviewSelectedAsync()
    {
        if (_archivePath is null || _list.SelectedItems.Count == 0)
            return;
        var entry = (ArchiveEntry)_list.SelectedItems[0].Tag!;
        if (entry.IsDirectory)
            return;

        var ext = Path.GetExtension(entry.Path).ToLowerInvariant();
        var isImage = ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp";
        var isText = ext is ".txt" or ".md" or ".log" or ".csv" or ".json" or ".xml" or ".ini" or ".cs" or ".js";
        if (!isImage && !isText)
        {
            MessageBox.Show(this, "미리보기: 이미지 또는 텍스트(.txt/.md/.log/…)만 지원합니다.", "Rucha Zip");
            return;
        }

        var temp = TempCleaner.CreateJobDir("preview");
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

            using var form = new Form
            {
                Text = entry.Path,
                Width = 800,
                Height = 600,
                StartPosition = FormStartPosition.CenterParent,
            };
            if (isImage)
            {
                var pic = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = Image.FromFile(file),
                };
                form.Controls.Add(pic);
                ThemeService.Apply(form, _settings.DarkMode);
                form.ShowDialog(this);
                pic.Image?.Dispose();
            }
            else
            {
                var box = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ScrollBars = ScrollBars.Both,
                    ReadOnly = true,
                    Font = new Font("Consolas", 10f),
                    Text = await File.ReadAllTextAsync(file),
                };
                form.Controls.Add(box);
                ThemeService.Apply(form, _settings.DarkMode);
                form.ShowDialog(this);
            }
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
        RebuildRecentsMenu();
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

