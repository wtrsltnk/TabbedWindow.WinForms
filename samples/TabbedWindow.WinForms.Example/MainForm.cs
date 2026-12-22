using System;
using System.Drawing;
using System.IO;
using System.Linq;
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
    private readonly JsonSettingsStore<ExampleSettings> _store;
    private readonly RecentFiles _recentFiles;
    private int _noteCount;

    public MainForm(JsonSettingsStore<ExampleSettings> store, SingleInstance instance)
    {
        _store = store;
        var settings = store.Load();
        _recentFiles = new RecentFiles(settings.RecentFiles);
        _recentFiles.Changed += (_, _) => Save(changed => changed.RecentFiles = [.. _recentFiles.Paths]);

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 700);
        StartPosition = FormStartPosition.CenterScreen;
        LoadIconFromResource(typeof(MainForm).Assembly, "TabbedWindow.WinForms.Example.App.ico");
        RestoreWindowPlacement(settings.Placement);   // waits until the window has loaded

        _tabs.TabPages.Add(_markdownPage);
        _tabs.TabPages.Add(new ChatPage());
        _tabs.TabPages.Add(new ControlsPage());
        _tabs.TabPages.Add(new ListsPage());
        _tabs.TabPages.Add(new EditorPage());
        _tabs.TabPages.Add(new BusyPage());
        _tabs.TabPages.Add(new HelpTabPage(HelpTabPage.LoadMarkdown(typeof(MainForm).Assembly, "TabbedWindow.WinForms.Example.Help.md")));
        FollowSelectedTab(_tabs, "TabbedWindow.WinForms example");

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        content.Controls.Add(_tabs);
        Controls.Add(content);

        var menu = CreateMenu();
        MainMenuStrip = menu;
        InstallTitleBar(menu);   // after the other controls
        InstallZoomSelector();
        TitleBar!.ShowSettingsButton = true;
        TitleBar.SettingsRequested += (_, _) => ThemedMessageBox.Show(this, $"An app opens its settings here. They are in:\n{_store.FilePath}", "Settings", MessageBoxButtons.OK, MessageBoxIcon.Information);

        _navigator = new TabNavigator(_tabs);   // Ctrl+Tab
        FormClosed += (_, _) => _navigator.Dispose();

        // A second start of the app ends up here, with its arguments.
        instance.ArgumentsReceived += (_, e) => OpenFiles(e.Arguments, e.WorkingDirectory);
        instance.Attach(this);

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
        var open = new ToolStripMenuItem("Open…", null, (_, _) => ChooseFile(), Keys.Control | Keys.O);
        var recent = RecentFilesMenu.Create(_recentFiles, OpenFile);
        var theme = ThemeMenu.Create(_store.Load().Theme, chosen => Save(settings => settings.Theme = chosen));
        var fail = new ToolStripMenuItem("Throw an exception", null, (_, _) => throw new InvalidOperationException("This error was not handled."));
        var exit = new ToolStripMenuItem("Exit", null, (_, _) => Close());

        var file = new ToolStripMenuItem("File");
        file.DropDownItems.AddRange([newTab, open, recent, closeTab, new ToolStripSeparator(), theme, fail, new ToolStripSeparator(), exit]);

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

    private void ChooseFile()
    {
        using var dialog = new OpenFileDialog { Filter = "Text|*.txt;*.md;*.cs;*.json|Images|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff;*.ico|All files|*.*" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            OpenFile(dialog.FileName);
    }

    private void OpenFiles(string[] paths, string directory)
    {
        foreach (var path in paths.Select(path => Path.Combine(directory, path)).Where(File.Exists))
            OpenFile(path);
    }

    private void OpenFile(string path)
    {
        if (ImagePage.IsImage(path))
        {
            _tabs.AddTab(new ImagePage(path));
            _recentFiles.Add(path);
            return;
        }

        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ThemedMessageBox.Show(this, e.Message, "Open", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        _tabs.AddTab(new NotePage(Path.GetFileName(path), text));
        _recentFiles.Add(path);
    }

    private void Save(Action<ExampleSettings> change)
    {
        var settings = _store.Load();
        change(settings);
        try
        {
            _store.Save(settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ThemedMessageBox.Show(this, e.Message, "Settings", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
            Save(settings => settings.Placement = CaptureWindowPlacement());
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => _navigator.ProcessKey(keyData) || base.ProcessCmdKey(ref msg, keyData);
}
