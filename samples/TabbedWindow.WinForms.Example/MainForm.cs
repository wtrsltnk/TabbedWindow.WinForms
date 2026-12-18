using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>The menu and a drop-down in the title bar, and a tab for each part of the library.</summary>
internal sealed class MainForm : TitleBarForm
{
    private readonly DarkModeTabControl _tabs = new()
    {
        Dock = DockStyle.Fill,
        CloseTabsAutomatically = true,   // asks the page first: see NotePage
        SelectAfterClose = TabCloseSelection.Previous,
        ShowToolTips = true,
        DrawTabsInLightMode = true,   // the same tab strip in light mode
    };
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
        TitleBar!.ShowSettingsButton = true;
        TitleBar.SettingsRequested += (_, _) => MessageBox.Show(this, "An app opens its settings here.", "Settings");

        _navigator = new TabNavigator(_tabs);   // Ctrl+Tab
        FormClosed += (_, _) => _navigator.Dispose();

        _tabs.NewTabRequested += (_, _) => AddNote();
        _tabs.TabClosed += (_, e) =>
        {
            if (e.Page == _markdownPage)
                TitleBar!.RightStrip = null;   // its zoom has nothing left to act on
        };
    }

    private TitleBarMenuStrip CreateMenu()
    {
        var newTab = new ToolStripMenuItem("New tab", null, (_, _) => AddNote(), Keys.Control | Keys.N);
        var closeTab = new ToolStripMenuItem("Close tab", null, async (_, _) =>
        {
            if (_tabs.SelectedTab is { } selected && (_tabs.TabCount > 1 || _tabs.AllowCloseLastTab))
                await _tabs.CloseTabAsync(selected);
        }, Keys.Control | Keys.F4);
        var otherMode = new ToolStripMenuItem(AppPalette.Dark ? "Restart in light mode" : "Restart in dark mode", null, (_, _) => RestartInOtherMode());
        var exit = new ToolStripMenuItem("Exit", null, (_, _) => Close());

        var file = new ToolStripMenuItem("File");
        file.DropDownItems.AddRange([newTab, closeTab, new ToolStripSeparator(), otherMode, new ToolStripSeparator(), exit]);

        var menu = new TitleBarMenuStrip();
        menu.Items.Add(file);
        menu.Items.Add(CreateTabsMenu());
        menu.Items.Add(CreateMarkdownMenu());
        return menu;
    }

    /// <summary>The settings of the tab strip; in light mode most of them need the own tab strip.</summary>
    private ToolStripMenuItem CreateTabsMenu()
    {
        var tabs = new ToolStripMenuItem("Tabs");
        if (!AppPalette.Dark)
            AddOption("Own tab strip in light mode", true, on => _tabs.DrawTabsInLightMode = on);
        AddOption("New tab button", true, on => _tabs.ShowNewTabButton = on);
        AddOption("Drag tabs to reorder", true, on => _tabs.AllowReorder = on);
        AddOption("Close buttons", true, on => _tabs.ShowCloseButtons = on);
        AddOption("Allow closing the last tab", false, on => _tabs.AllowCloseLastTab = on);
        AddOption("Select the neighbour after closing", false, on => _tabs.SelectAfterClose = on ? TabCloseSelection.Neighbour : TabCloseSelection.Previous);
        AddOption("Tabs as wide as their text", false, on =>
        {
            _tabs.MinTabWidth = on ? 0 : 160;
            _tabs.TabPadding = on ? 12 : null;
        });
        AddOption("Small tab font", false, on => _tabs.HeaderFontIncrease = on ? -1f : 1.5f);
        return tabs;

        void AddOption(string text, bool on, Action<bool> apply)
        {
            var item = new ToolStripMenuItem(text) { CheckOnClick = true, Checked = on };
            item.CheckedChanged += (_, _) => apply(item.Checked);
            tabs.DropDownItems.Add(item);
        }
    }

    private ToolStripMenuItem CreateMarkdownMenu()
    {
        var view = _markdownPage.View;
        var fluid = new ToolStripMenuItem("Full width") { CheckOnClick = true, Checked = view.Fluid };
        fluid.CheckedChanged += (_, _) => view.Fluid = fluid.Checked;

        var markdown = new ToolStripMenuItem("Markdown");
        markdown.DropDownItems.Add(fluid);
        return markdown;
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
        _tabs.AddTab(page);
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
