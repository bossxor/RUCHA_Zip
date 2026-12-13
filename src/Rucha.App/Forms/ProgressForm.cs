using System.Diagnostics;
using Rucha.Engine;

namespace Rucha.App.Forms;

public sealed class ProgressForm : Form
{
    private readonly Label _label;
    private readonly Label _elapsed;
    private readonly ProgressBar _bar;
    private readonly Button _pause;
    private readonly Button _cancel;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _watch = new();
    private CancellationTokenSource? _cts;
    private bool _paused;

    public ProgressForm(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 140);

        _label = new Label { Left = 12, Top = 12, Width = 410, Text = "작업 중…" };
        _elapsed = new Label { Left = 12, Top = 36, Width = 410, Text = "경과 0초" };
        _bar = new ProgressBar
        {
            Left = 12,
            Top = 60,
            Width = 410,
            Style = ProgressBarStyle.Marquee,
        };
        _pause = new Button { Text = "일시정지", Left = 220, Top = 100, Width = 90 };
        _pause.Click += (_, _) => TogglePause();
        _cancel = new Button { Text = "중지", Left = 320, Top = 100, Width = 80 };
        _cancel.Click += (_, _) =>
        {
            if (_paused)
                TogglePause();
            _cts?.Cancel();
        };

        _timer = new System.Windows.Forms.Timer { Interval = 250 };
        _timer.Tick += (_, _) =>
            _elapsed.Text = _paused
                ? $"일시정지 · 경과 {_watch.Elapsed:mm\\:ss}"
                : $"경과 {_watch.Elapsed:mm\\:ss}";

        Controls.Add(_label);
        Controls.Add(_elapsed);
        Controls.Add(_bar);
        Controls.Add(_pause);
        Controls.Add(_cancel);
    }

    public async Task RunAsync(Func<CancellationToken, Task> work)
    {
        _cts = new CancellationTokenSource();
        _watch.Restart();
        _timer.Start();
        Show();
        try
        {
            await work(_cts.Token);
            DialogResult = DialogResult.OK;
        }
        catch (OperationCanceledException)
        {
            DialogResult = DialogResult.Cancel;
            _label.Text = "취소됨";
        }
        catch (Exception ex)
        {
            DialogResult = DialogResult.Abort;
            MessageBox.Show(this, ex.Message, "Rucha Zip", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (_paused)
                TogglePause();
            _timer.Stop();
            _watch.Stop();
            Close();
        }
    }

    public void SetStatus(string text) => _label.Text = text;

    private void TogglePause()
    {
        _paused = !_paused;
        if (_paused)
        {
            ProcessControl.SuspendCurrent();
            _pause.Text = "계속";
            _bar.Style = ProgressBarStyle.Blocks;
        }
        else
        {
            ProcessControl.ResumeCurrent();
            _pause.Text = "일시정지";
            _bar.Style = ProgressBarStyle.Marquee;
        }
    }
}
