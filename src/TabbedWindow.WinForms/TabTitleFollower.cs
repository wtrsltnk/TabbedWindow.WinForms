using System;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>Keeps the title of a form at "tab - app".</summary>
internal sealed class TabTitleFollower : IDisposable
{
    private readonly Form _form;
    private readonly DarkModeTabControl _tabs;
    private readonly string _appName;
    private TabPage? _page;

    public TabTitleFollower(Form form, DarkModeTabControl tabs, string appName)
    {
        _form = form;
        _tabs = tabs;
        _appName = appName;
        tabs.SelectedIndexChanged += Tabs_Changed;
        tabs.HandleCreated += Tabs_ChangedLater;
        tabs.ControlAdded += Tabs_ChangedLater;
        tabs.ControlRemoved += Tabs_ChangedLater;
        Update();
    }

    public void Dispose()
    {
        _tabs.SelectedIndexChanged -= Tabs_Changed;
        _tabs.HandleCreated -= Tabs_ChangedLater;
        _tabs.ControlAdded -= Tabs_ChangedLater;
        _tabs.ControlRemoved -= Tabs_ChangedLater;
        Follow(null);
    }

    private void Tabs_Changed(object? sender, EventArgs e) => Update();

    /// <summary>During these events the tab control has not updated its selection yet.</summary>
    private void Tabs_ChangedLater(object? sender, EventArgs e)
    {
        if (_tabs.IsHandleCreated && !_tabs.Disposing)
            _tabs.BeginInvoke(Update);
        else
            Update();
    }

    private void Page_TextChanged(object? sender, EventArgs e) => Update();

    internal void Update()
    {
        if (_form.IsDisposed || _form.Disposing || _tabs.IsDisposed || _tabs.Disposing)
            return;

        // Without a handle nothing is selected yet; the first tab will be.
        var page = _tabs.SelectedTab ?? (!_tabs.IsHandleCreated && _tabs.TabCount > 0 ? _tabs.TabPages[0] : null);
        Follow(page);
        _form.Text = page == null ? _appName : $"{page.Text} - {_appName}";
    }

    private void Follow(TabPage? page)
    {
        if (_page == page)
            return;
        if (_page != null)
            _page.TextChanged -= Page_TextChanged;
        _page = page;
        if (page != null)
            page.TextChanged += Page_TextChanged;
    }
}
