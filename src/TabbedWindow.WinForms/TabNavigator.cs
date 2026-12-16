using System;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Keeps the order in which the tabs of a tab control were last seen, most recent first. Ctrl+Tab goes
/// back through it while Ctrl is held (Ctrl+Shift+Tab forwards), as Alt+Tab does with windows; releasing
/// Ctrl makes the tab you stopped at the most recent. Closing the selected tab through
/// <see cref="Remove"/> selects the one seen before it. The form passes its keys on from
/// <c>ProcessCmdKey</c> to <see cref="ProcessKey"/>, and disposes the navigator when it closes.
/// </summary>
public sealed class TabNavigator : IDisposable
{
    private readonly TabControl _tabs;
    private readonly TabHistory _history = new();
    private readonly CtrlReleaseFilter _ctrlRelease;

    /// <summary>Where Ctrl+Tab is in the history while Ctrl is held; -1 when not cycling.</summary>
    private int _cycle = -1;

    /// <summary>Set while the selection changes on our behalf, so it does not count as seeing a tab.</summary>
    private bool _keepHistory;

    public TabNavigator(TabControl tabs)
    {
        _tabs = tabs ?? throw new ArgumentNullException(nameof(tabs));

        foreach (TabPage page in _tabs.TabPages)
            _history.Add(page);
        if (_tabs.SelectedTab is { } selected)
            _history.Touch(selected);

        _tabs.ControlAdded += Tabs_ControlAdded;
        _tabs.ControlRemoved += Tabs_ControlRemoved;
        _tabs.SelectedIndexChanged += Tabs_SelectedIndexChanged;

        _ctrlRelease = new CtrlReleaseFilter(EndCycle);
        Application.AddMessageFilter(_ctrlRelease);
    }

    public void Dispose()
    {
        Application.RemoveMessageFilter(_ctrlRelease);
        _tabs.ControlAdded -= Tabs_ControlAdded;
        _tabs.ControlRemoved -= Tabs_ControlRemoved;
        _tabs.SelectedIndexChanged -= Tabs_SelectedIndexChanged;
    }

    /// <summary>Handles Ctrl+Tab and Ctrl+Shift+Tab; false for every other key.</summary>
    public bool ProcessKey(Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.Tab:
                Cycle(1);
                return true;
            case Keys.Control | Keys.Shift | Keys.Tab:
                Cycle(-1);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Removes <paramref name="page"/> from the tab control, without disposing it; when it was
    /// selected, the tab seen before it is selected instead.
    /// </summary>
    public void Remove(TabPage page)
    {
        var wasSelected = _tabs.SelectedTab == page;

        _keepHistory = true;
        try
        {
            _tabs.TabPages.Remove(page);
        }
        finally
        {
            _keepHistory = false;
        }

        if (wasSelected && _history.Pages.FirstOrDefault() is { } previous)
        {
            _tabs.SelectedTab = previous;
            _history.Touch(previous);
        }
    }

    /// <summary>One step back (+1) or forward (−1) through the history, without changing it yet.</summary>
    private void Cycle(int step)
    {
        var pages = _history.Pages;
        if (pages.Count < 2)
            return;

        if (_cycle < 0)
            _cycle = 0;
        _cycle = ((_cycle + step) % pages.Count + pages.Count) % pages.Count;
        _tabs.SelectedTab = pages[_cycle];
    }

    /// <summary>Ctrl released: the tab Ctrl+Tab stopped at becomes the most recent.</summary>
    private void EndCycle()
    {
        if (_cycle < 0)
            return;

        _cycle = -1;
        if (_tabs.SelectedTab is { } page)
            _history.Touch(page);
    }

    private void Tabs_ControlAdded(object? sender, ControlEventArgs e)
    {
        if (e.Control is TabPage page)
            _history.Add(page);
    }

    private void Tabs_ControlRemoved(object? sender, ControlEventArgs e)
    {
        if (e.Control is TabPage page)
            _history.Remove(page);
    }

    private void Tabs_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_keepHistory && _cycle < 0 && _tabs.SelectedTab is { } page)
            _history.Touch(page);
    }

    /// <summary>Sees a Ctrl key go up anywhere in the application, whichever control has the focus.</summary>
    private sealed class CtrlReleaseFilter(Action released) : IMessageFilter
    {
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYUP = 0x0105;

        public bool PreFilterMessage(ref Message m)
        {
            if ((m.Msg == WM_KEYUP || m.Msg == WM_SYSKEYUP) && (Keys)(int)m.WParam == Keys.ControlKey)
                released();
            return false;
        }
    }
}
