using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>The menu and a drop-down in the title bar, and a tab for each part of the library.</summary>
internal sealed class MainForm : TitleBarForm
{
    private readonly DarkModeTabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly MarkdownPage _markdownPage = new();
    private readonly TabNavigator _navigator;
    private int _noteCount;

    public MainForm()
    {
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "TabbedWindow.WinForms example";

        _tabs.TabPages.Add(_markdownPage);
        _tabs.TabPages.Add(new ChatPage());
        _tabs.TabPages.Add(new ControlsPage());
        _tabs.TabPages.Add(new BusyPage());

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        content.Controls.Add(_tabs);
        Controls.Add(content);

        var menu = CreateMenu();
        MainMenuStrip = menu;
        InstallTitleBar(menu);   // after the other controls
        InstallZoomSelector();

        _navigator = new TabNavigator(_tabs);   // Ctrl+Tab
        FormClosed += (_, _) => _navigator.Dispose();

        _tabs.NewTabRequested += (_, _) => AddNote();
        _tabs.TabCloseRequested += (_, e) => CloseTab(e.Page);
    }

    private TitleBarMenuStrip CreateMenu()
    {
        var newTab = new ToolStripMenuItem("New tab", null, (_, _) => AddNote(), Keys.Control | Keys.N);
        var closeTab = new ToolStripMenuItem("Close tab", null, (_, _) =>
        {
            if (_tabs.SelectedTab is { } selected)
                CloseTab(selected);
        }, Keys.Control | Keys.F4);
        var otherMode = new ToolStripMenuItem(AppPalette.Dark ? "Restart in light mode" : "Restart in dark mode", null, (_, _) => RestartInOtherMode());
        var exit = new ToolStripMenuItem("Exit", null, (_, _) => Close());

        var file = new ToolStripMenuItem("File");
        file.DropDownItems.AddRange([newTab, closeTab, new ToolStripSeparator(), otherMode, new ToolStripSeparator(), exit]);

        var menu = new TitleBarMenuStrip();
        menu.Items.Add(file);
        return menu;
    }

    /// <summary>The drop-down at the right of the title bar: the zoom of the markdown view.</summary>
    private void InstallZoomSelector()
    {
        var view = _markdownPage.View;
        var button = TitleBar!.AddRightDropDown(ZoomText(view.Zoom), items =>
        {
            foreach (var zoom in MarkdownZoom.Steps)
            {
                items.Add(new ToolStripMenuItem(ZoomText(zoom), null, (_, _) => view.Zoom = zoom)
                {
                    Checked = zoom == view.Zoom,
                });
            }
        });
        view.ZoomChanged += (_, _) => button.Text = ZoomText(view.Zoom);   // also after Ctrl+mouse wheel
    }

    private static string ZoomText(float zoom) => $"Zoom {Math.Round(zoom * 100)}%";

    private void AddNote()
    {
        var page = new NotePage($"Note {++_noteCount}");
        _tabs.TabPages.Add(page);
        _tabs.SelectedTab = page;
    }

    /// <summary>Closes a tab, but never the last one.</summary>
    private void CloseTab(TabPage page)
    {
        if (_tabs.TabCount <= 1)
            return;

        _navigator.Remove(page);
        if (page == _markdownPage)
            TitleBar!.RightStrip = null;   // its zoom has nothing left to act on
        page.Dispose();
    }

    /// <summary>The colour mode is fixed once the first window exists, so the other one takes a new process.</summary>
    private void RestartInOtherMode()
    {
        Process.Start(Environment.ProcessPath!, AppPalette.Dark ? [Program.LightArgument] : []).Dispose();
        Close();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => _navigator.ProcessKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
}
