using Rucha.App.Services;
using Rucha.Core;

namespace Rucha.App.Forms;

public sealed class SettingsForm : Form
{
    private readonly AppSettings _settings;
    private readonly Dictionary<string, CheckBox> _checks = new(StringComparer.OrdinalIgnoreCase);
    private readonly CheckBox _openAfter;

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;
        Text = "환경 설정";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 520);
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
        page.Controls.Add(openAfter);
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

        page.Controls.Add(title);
        page.Controls.Add(winLink);
        page.Controls.Add(scroll);
        page.Controls.Add(essential);
        page.Controls.Add(all);
        page.Controls.Add(none);
        page.Controls.Add(apply);
        return page;
    }

    private void ApplyToSettings()
    {
        _settings.OpenFolderAfterExtract = _openAfter.Checked;
        _settings.AssociatedExtensions = _checks
            .Where(kv => kv.Value.Checked)
            .Select(kv => kv.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
