using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>
/// A page that is busy for a while: disabled, which shows a spinner on its tab button. Hovering over
/// the spinner offers a stop button (<see cref="ICancellableTab"/>).
/// </summary>
internal sealed class BusyPage : TabPage, IIconTab, ICancellableTab
{
    private static readonly TimeSpan Duration = TimeSpan.FromSeconds(10);

    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(3, 8, 3, 24), Text = "Not started." };
    private CancellationTokenSource? _work;

    public BusyPage()
        : base("Busy")
    {
        var start = ControlsPage.CreateButton("Work for 10 seconds");
        start.Click += async (_, _) => await WorkAsync();

        var nextSpinner = ControlsPage.CreateButton("Next spinner");
        nextSpinner.Click += (_, _) => Spinner.NextSpinner();

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(24),
        };
        layout.Controls.AddRange(
        [
            new Label { Text = "While it works, hover over the spinner on the tab to stop it.", AutoSize = true, Margin = new Padding(3, 0, 3, 8) },
            start,
            _status,
            new Label { Text = "Another animation for the next time:", AutoSize = true, Margin = new Padding(3, 0, 3, 8) },
            nextSpinner,
        ]);
        Controls.Add(layout);
    }

    public string IconGlyph => "";   // stopwatch

    public bool CanCancel => _work is { IsCancellationRequested: false };

    public string CancelText => "Stop working";

    public void Cancel() => _work?.Cancel();

    private async Task WorkAsync()
    {
        using var work = new CancellationTokenSource();
        _work = work;
        SetBusy(true);
        _status.Text = "Working…";

        string result;
        try
        {
            await Task.Delay(Duration, work.Token);
            result = "Finished.";
        }
        catch (OperationCanceledException)
        {
            result = "Stopped.";
        }

        _work = null;
        if (IsDisposed)
            return;   // closed while it worked

        _status.Text = result;
        SetBusy(false);
    }

    private void SetBusy(bool busy)
    {
        Enabled = !busy;
        Parent?.Invalidate();   // the tab button
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Cancel();
        base.Dispose(disposing);
    }
}
