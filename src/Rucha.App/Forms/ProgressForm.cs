namespace Rucha.App.Forms;

public sealed class ProgressForm : Form
{
    private readonly Label _label;
    private readonly ProgressBar _bar;
    private readonly Button _cancel;
    private CancellationTokenSource? _cts;

    public ProgressForm(string title)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(420, 120);

        _label = new Label { Left = 12, Top = 16, Width = 390, Text = "작업 중…" };
        _bar = new ProgressBar
        {
            Left = 12,
            Top = 48,
            Width = 390,
            Style = ProgressBarStyle.Marquee,
        };
        _cancel = new Button { Text = "중지", Left = 320, Top = 80, Width = 80 };
        _cancel.Click += (_, _) => _cts?.Cancel();

        Controls.Add(_label);
        Controls.Add(_bar);
        Controls.Add(_cancel);
    }

    public async Task RunAsync(Func<CancellationToken, Task> work)
    {
        _cts = new CancellationTokenSource();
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
            Close();
        }
    }

    public void SetStatus(string text) => _label.Text = text;
}
