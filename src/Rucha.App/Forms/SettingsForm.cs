using Rucha.App.Services;
using Rucha.Core;

namespace Rucha.App.Forms;

public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly Dictionary<string, CheckBox> _checks = new(StringComparer.OrdinalIgnoreCase);
    private readonly CheckBox _openAfter;
    private readonly CheckBox _dark;
    private readonly ComboBox _rename;
    private readonly ComboBox _overwrite;
    private readonly TextBox _presets;
    private readonly CheckBox _koreanCp;
    private readonly CheckBox _deleteAfter;
    private readonly CheckBox _tray;

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;
        Text = "환경 설정";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 600);
        MinimizeBox = false;
        MaximizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(BuildGeneralPage());
        tabs.TabPages.Add(BuildAssociationPage());
        Controls.Add(tabs);

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        var ok = new Button { Text = "확인", Left = 520, Top = 10, Width = 80, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "취소", Left = 610, Top = 10, Width = 80, DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) => ApplyToSettings();
        bottom.Controls.Add(ok);
        bottom.Controls.Add(cancel);
        Controls.Add(bottom);
        AcceptButton = ok;
        CancelButton = cancel;

        _openAfter = (CheckBox)tabs.TabPages[0].Controls.Find("openAfter", true)[0];
        _dark = (CheckBox)tabs.TabPages[0].Controls.Find("darkMode", true)[0];
        _rename = (ComboBox)tabs.TabPages[0].Controls.Find("renameStyle", true)[0];
        _overwrite = (ComboBox)tabs.TabPages[0].Controls.Find("overwrite", true)[0];
        _presets = (TextBox)tabs.TabPages[0].Controls.Find("presets", true)[0];
        _koreanCp = (CheckBox)tabs.TabPages[0].Controls.Find("koreanCp", true)[0];
        _deleteAfter = (CheckBox)tabs.TabPages[0].Controls.Find("deleteAfter", true)[0];
        _tray = (CheckBox)tabs.TabPages[0].Controls.Find("tray", true)[0];
    }

    private TabPage BuildGeneralPage()
    {
        var page = new TabPage("일반 설정");
        var openAfter = new CheckBox
        {
            Name = "openAfter",
            Left = 16,
            Top = 16,
            Width = 400,
            Text = "압축 풀기 완료 후 대상 폴더 열기",
            Checked = _settings.OpenFolderAfterExtract,
        };
        var dark = new CheckBox
        {
            Name = "darkMode",
            Left = 16,
            Top = 48,
            Width = 400,
            Text = "다크 모드",
            Checked = _settings.DarkMode,
        };
        page.Controls.Add(new Label { Left = 16, Top = 88, Width = 120, Text = "이름 충돌" });
        var rename = new ComboBox
        {
            Name = "renameStyle",
            Left = 140,
            Top = 84,
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        rename.Items.AddRange(["name (2).ext", "name_yyyyMMdd.ext"]);
        rename.SelectedIndex = Math.Clamp(_settings.RenameStyle, 0, 1);

        page.Controls.Add(new Label { Left = 16, Top = 124, Width = 120, Text = "덮어쓰기 기본" });
        var overwrite = new ComboBox
        {
            Name = "overwrite",
            Left = 140,
            Top = 120,
            Width = 220,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        overwrite.Items.AddRange(["묻기", "덮어쓰기", "건너뛰기", "이름 변경"]);
        overwrite.SelectedIndex = _settings.DefaultOverwrite switch
        {
            OverwritePolicy.Overwrite => 1,
            OverwritePolicy.Skip => 2,
            OverwritePolicy.Rename => 3,
            _ => 0,
        };

        var koreanCp = new CheckBox
        {
            Name = "koreanCp",
            Left = 16,
            Top = 156,
            Width = 480,
            Text = "ZIP 한글 경로에 CP949 사용 (레거시 아카이브)",
            Checked = _settings.PreferKoreanZipCodePage,
        };
        var deleteAfter = new CheckBox
        {
            Name = "deleteAfter",
            Left = 16,
            Top = 184,
            Width = 480,
            Text = "풀기 성공 후 원본 삭제 (기본값)",
            Checked = _settings.DeleteArchiveAfterExtract,
        };
        var tray = new CheckBox
        {
            Name = "tray",
            Left = 16,
            Top = 212,
            Width = 480,
            Text = "최소화 시 트레이로 (다시 시작 후 적용)",
            Checked = _settings.MinimizeToTray,
        };

        page.Controls.Add(new Label
        {
            Left = 16,
            Top = 244,
            Width = 480,
            Text = "풀기 프리셋 폴더 (한 줄에 하나)",
        });
        var presets = new TextBox
        {
            Name = "presets",
            Left = 16,
            Top = 268,
            Width = 480,
            Height = 72,
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Text = string.Join(Environment.NewLine, _settings.ExtractPresets),
        };

        var clean = new Button { Left = 16, Top = 356, Width = 200, Text = "임시 폴더 청소" };
        clean.Click += (_, _) =>
        {
            TempCleaner.CleanupOlderThan(TimeSpan.FromHours(1));
            MessageBox.Show(this, "1시간 이상 된 임시 폴더를 정리했습니다.", "Rucha Zip");
        };

        var update = new Button { Left = 230, Top = 356, Width = 220, Text = "업데이트 확인 (수동)" };
        update.Click += async (_, _) =>
        {
            try
            {
                var tag = await UpdateChecker.CheckLatestTagAsync();
                MessageBox.Show(this,
                    tag is null ? "릴리스 정보를 찾지 못했습니다." : $"최신 GitHub 태그: {tag}\n(자동 확인은 기본 OFF)",
                    "Rucha Zip");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "확인 실패: " + ex.Message, "Rucha Zip");
            }
        };

        var portable = new Button { Left = 16, Top = 396, Width = 280, Text = "휴대용 모드 켜기 (portable.flag)" };
        portable.Click += (_, _) =>
        {
            var flag = Path.Combine(AppContext.BaseDirectory, "portable.flag");
            File.WriteAllText(flag, "1");
            MessageBox.Show(this,
                "exe 옆 settings.json을 사용합니다.\n지금 설정을 한 번 저장하세요.",
                "Rucha Zip");
        };

        page.Controls.Add(openAfter);
        page.Controls.Add(dark);
        page.Controls.Add(rename);
        page.Controls.Add(overwrite);
        page.Controls.Add(koreanCp);
        page.Controls.Add(deleteAfter);
        page.Controls.Add(tray);
        page.Controls.Add(presets);
        page.Controls.Add(clean);
        page.Controls.Add(update);
        page.Controls.Add(portable);
        return page;
    }

    private TabPage BuildAssociationPage()
    {
        var page = new TabPage("파일 연결");
        var title = new Label
        {
            Left = 12,
            Top = 8,
            Width = 300,
            Text = "파일 연결 확장자 목록",
            Font = new Font(Font, FontStyle.Bold),
        };
        var winLink = new LinkLabel
        {
            Left = 420,
            Top = 8,
            Width = 200,
            Text = "Windows 기본 프로그램 설정",
            TextAlign = ContentAlignment.MiddleRight,
        };
        winLink.LinkClicked += (_, _) => WindowsDefaults.OpenDefaultAppsSettings();

        var scroll = new Panel
        {
            Left = 12,
            Top = 36,
            Width = 520,
            Height = 360,
            AutoScroll = true,
            BorderStyle = BorderStyle.FixedSingle,
        };

        var y = 8;
        foreach (var group in FileAssociationCatalog.ByGroup())
        {
            scroll.Controls.Add(new Label
            {
                Left = 8,
                Top = y,
                Width = 480,
                Text = group.Key,
                Font = new Font(Font, FontStyle.Bold),
            });
            y += 24;
            var col = 0;
            foreach (var item in group)
            {
                var cb = new CheckBox
                {
                    Left = 8 + col * 120,
                    Top = y,
                    Width = 110,
                    Text = item.Extension.ToUpperInvariant(),
                    Checked = _settings.AssociatedExtensions.Contains(item.Extension),
                };
                _checks[item.Extension] = cb;
                scroll.Controls.Add(cb);
                col++;
                if (col == 4)
                {
                    col = 0;
                    y += 26;
                }
            }
            if (col != 0)
                y += 26;
            y += 8;
        }

        var essential = new Button { Left = 550, Top = 36, Width = 140, Text = "필수 파일 선택" };
        essential.Click += (_, _) =>
        {
            foreach (var kv in _checks)
                kv.Value.Checked = FileAssociationCatalog.EssentialExtensions.Contains(kv.Key);
        };
        var all = new Button { Left = 550, Top = 72, Width = 140, Text = "전부 선택" };
        all.Click += (_, _) => { foreach (var cb in _checks.Values) cb.Checked = true; };
        var none = new Button { Left = 550, Top = 108, Width = 140, Text = "선택 안 함" };
        none.Click += (_, _) => { foreach (var cb in _checks.Values) cb.Checked = false; };
        var apply = new Button { Left = 550, Top = 160, Width = 140, Text = "지금 적용" };
        apply.Click += (_, _) =>
        {
            ApplyToSettings();
            var exe = Application.ExecutablePath;
            AssociationService.Apply(_settings.AssociatedExtensions, exe);
            ShellMenuService.Register(exe);
            SettingsStore.Save(_settings);
            MessageBox.Show(this,
                "연결·탐색기 메뉴를 등록했습니다.\nWindows 10/11에서는 'Windows 기본 프로그램 설정'에서 Rucha를 기본으로 지정해야 할 수 있습니다.",
                "Rucha Zip");
        };
        var repair = new Button { Left = 550, Top = 196, Width = 140, Text = "연결 복구" };
        repair.Click += (_, _) =>
        {
            ApplyToSettings();
            AssociationService.Repair(_settings.AssociatedExtensions, Application.ExecutablePath);
            SettingsStore.Save(_settings);
            MessageBox.Show(this, "선택 확장자·탐색기 메뉴를 다시 등록했습니다.", "Rucha Zip");
        };

        page.Controls.Add(title);
        page.Controls.Add(winLink);
        page.Controls.Add(scroll);
        page.Controls.Add(essential);
        page.Controls.Add(all);
        page.Controls.Add(none);
        page.Controls.Add(apply);
        page.Controls.Add(repair);
        return page;
    }

    private void ApplyToSettings()
    {
        _settings.OpenFolderAfterExtract = _openAfter.Checked;
        _settings.DarkMode = _dark.Checked;
        _settings.RenameStyle = _rename.SelectedIndex;
        _settings.PreferKoreanZipCodePage = _koreanCp.Checked;
        _settings.DeleteArchiveAfterExtract = _deleteAfter.Checked;
        _settings.MinimizeToTray = _tray.Checked;
        _settings.DefaultOverwrite = _overwrite.SelectedIndex switch
        {
            1 => OverwritePolicy.Overwrite,
            2 => OverwritePolicy.Skip,
            3 => OverwritePolicy.Rename,
            _ => OverwritePolicy.Ask,
        };
        _settings.AssociatedExtensions = _checks
            .Where(kv => kv.Value.Checked)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        _settings.ExtractPresets = _presets.Text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
