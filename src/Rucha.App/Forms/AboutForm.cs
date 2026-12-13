using System.Diagnostics;
using System.Reflection;
using Rucha.Engine;

namespace Rucha.App.Forms;

public sealed class AboutForm : Form
{
    public AboutForm()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
        Text = "Rucha Zip 정보";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 260);

        var brand = new Label
        {
            Left = 16,
            Top = 16,
            Width = 380,
            Height = 32,
            Text = "Rucha Zip",
            Font = new Font(Font.FontFamily, 16, FontStyle.Bold),
        };
        var body = new Label
        {
            Left = 16,
            Top = 56,
            Width = 380,
            Height = 140,
            Text =
                $"버전 {ver}\n광고 없음 · MIT\n\n" +
                "압축 엔진: 7-Zip (LGPL)\n" +
                "ALZ/EGG: ESTsoft UnEGG (비상업 배포)\n" +
                "암호화: .renc (Rucha) / .ezc 읽기\n\n" +
                "UnEGG: " + (UnEggArchiveEngine.IsAvailable() ? "사용 가능" : "DLL 없음"),
        };
        var link = new LinkLabel
        {
            Left = 16,
            Top = 200,
            Width = 280,
            Text = "github.com/bossxor/RUCHA_Zip",
        };
        link.LinkClicked += (_, _) =>
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://github.com/bossxor/RUCHA_Zip",
                UseShellExecute = true,
            });
        var ok = new Button { Text = "확인", Left = 320, Top = 196, Width = 80, DialogResult = DialogResult.OK };
        AcceptButton = ok;
        Controls.AddRange([brand, body, link, ok]);
    }
}
