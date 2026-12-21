using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

/// <summary>Window placement and title, theme, settings, recent files and the single instance.</summary>
[Apartment(ApartmentState.STA)]
public class ApplicationTests
{
    private static readonly Rectangle[] Screens = [new(0, 0, 1920, 1040), new(1920, 0, 1280, 984)];
    private string _directory = null!;

    [SetUp]
    public void SetUp() => _directory = Directory.CreateTempSubdirectory("TabbedWindowTests").FullName;

    [TearDown]
    public void TearDown() => Directory.Delete(_directory, recursive: true);

    [TestCase(100, 100, true)]
    [TestCase(3100, 100, true)]     // exactly 100 pixels on the second screen
    [TestCase(3101, 100, false)]
    [TestCase(-700, 100, true)]
    [TestCase(-701, 100, false)]
    [TestCase(100, 1025, true)]     // exactly 15 pixels above the taskbar
    [TestCase(100, 1026, false)]
    [TestCase(100, -40, false)]
    public void WindowPlacement_NeedsAReachableTitleBar(int x, int y, bool expected)
        => Assert.That(WindowPlacement.IsReachable(new Rectangle(x, y, 800, 32), new Size(100, 15), Screens), Is.EqualTo(expected));

    [TestCase(FormWindowState.Normal, false, false)]
    [TestCase(FormWindowState.Maximized, false, true)]
    [TestCase(FormWindowState.Minimized, false, false)]
    [TestCase(FormWindowState.Minimized, true, true)]
    public void WindowPlacement_MinimizedComesBackAsBefore(FormWindowState state, bool wasMaximized, bool expected)
        => Assert.That(new WindowPlacement(0, 0, 100, 100, state, wasMaximized).OpensMaximized, Is.EqualTo(expected));

    [Test]
    public void WindowTitle_FollowsTheSelectedTab()
    {
        using var form = new TitleBarForm();
        var tabs = new DarkModeTabControl();
        var first = new TabPage("One");
        var second = new TabPage("Two");
        tabs.TabPages.AddRange([first, second]);
        form.Controls.Add(tabs);
        _ = form.Handle;
        _ = tabs.Handle;

        form.FollowSelectedTab(tabs, "App");
        Assert.That(form.Text, Is.EqualTo("One - App"));

        tabs.SelectedTab = second;
        Assert.That(form.Text, Is.EqualTo("Two - App"));

        second.Text = "Renamed";
        Assert.That(form.Text, Is.EqualTo("Renamed - App"));

        first.Text = "Not selected";
        Assert.That(form.Text, Is.EqualTo("Renamed - App"));
    }

    [Test]
    public void EmbeddedResource_Missing_NamesTheResource()
        => Assert.That(() => HelpTabPage.LoadMarkdown(typeof(ApplicationTests).Assembly, "Nope.md"),
            Throws.ArgumentException.With.Message.Contains("Nope.md"));

    [Test]
    public void ThemeMenu_SavesAndNotifiesOnlyAChange()
    {
        var saved = new List<AppTheme>();
        var notified = 0;
        using var menu = ThemeMenu.Create(AppTheme.Dark, saved.Add, () => notified++);
        var items = menu.DropDownItems.Cast<ToolStripMenuItem>().ToArray();

        items[2].PerformClick();
        Assert.That(saved, Is.Empty);

        items[1].PerformClick();
        Assert.That(saved, Is.EqualTo(new[] { AppTheme.Light }));
        Assert.That(notified, Is.EqualTo(1));
        Assert.That(items.Select(item => item.Checked), Is.EqualTo(new[] { false, true, false }));
    }

    [Test]
    public void Settings_WithoutAFile_AreTheDefaults()
    {
        var store = CreateStore();

        Assert.That(store.Load().Theme, Is.EqualTo(AppTheme.System));
        Assert.That(store.ReadError, Is.Null);
        Assert.That(File.Exists(store.FilePath), Is.False);
    }

    [Test]
    public void Settings_AreCopies_AndEnumsAreText()
    {
        var store = CreateStore();
        var settings = store.Load();
        settings.Theme = AppTheme.Dark;
        settings.Names.Add("one");
        settings.Placement = new WindowPlacement(1, 2, 3, 4, FormWindowState.Maximized, true);
        Assert.That(store.Load().Theme, Is.EqualTo(AppTheme.System));

        store.Save(settings);
        settings.Names.Add("two");

        Assert.That(store.Load().Names, Is.EqualTo(new[] { "one" }));
        Assert.That(File.ReadAllText(store.FilePath), Does.Contain("\"Dark\""));
        var again = CreateStore().Load();
        Assert.That(again.Theme, Is.EqualTo(AppTheme.Dark));
        Assert.That(again.Placement, Is.EqualTo(settings.Placement));
    }

    [TestCase("{ broken")]
    [TestCase("null")]
    [TestCase("{ \"Theme\": \"Purple\" }")]
    public void Settings_Unreadable_GiveTheDefaultsAndKeepTheFile(string content)
    {
        var store = CreateStore();
        File.WriteAllText(store.FilePath, content);

        Assert.That(store.Load().Theme, Is.EqualTo(AppTheme.System));
        Assert.That(store.ReadError, Is.Not.Null);
        Assert.That(File.ReadAllText(store.FilePath), Is.EqualTo(content));

        store.Save(new Settings());
        Assert.That(store.ReadError, Is.Null);
    }

    [Test]
    public void RecentFiles_KeepsTheLastTen_WithoutDuplicates()
    {
        var files = new RecentFiles();
        for (var number = 1; number <= 12; number++)
            files.Add($@"C:\files\{number}.txt");
        files.Add(@"c:\FILES\5.txt");

        Assert.That(files.Paths, Has.Count.EqualTo(10));
        Assert.That(files.Paths[0], Is.EqualTo(@"c:\FILES\5.txt"));
        Assert.That(files.Paths[1], Is.EqualTo(@"C:\files\12.txt"));
        Assert.That(files.Paths, Has.None.EqualTo(@"C:\files\5.txt"));
    }

    [TestCase(0, @"C:\a\R&D.txt", "&1 R&&D.txt")]
    [TestCase(8, @"C:\a\b.txt", "&9 b.txt")]
    [TestCase(9, @"C:\a\b.txt", "10 b.txt")]
    [TestCase(0, @"C:\", @"&1 C:\")]
    public void RecentFilesMenu_ItemText(int index, string path, string expected)
        => Assert.That(RecentFilesMenu.ItemText(index, path), Is.EqualTo(expected));

    [Test]
    public void RecentFilesMenu_OpensAFile_AndAsksAboutAMissingOne()
    {
        var existing = Path.Combine(_directory, "a.txt");
        var missing = Path.Combine(_directory, "b.txt");
        File.WriteAllText(existing, "");
        var files = new RecentFiles([existing, missing]);
        var opened = new List<string>();
        var asked = new List<string>();
        using var menu = RecentFilesMenu.Create(files, opened.Add, path =>
        {
            asked.Add(path);
            return true;
        });
        Assert.That(((ToolStripMenuItem)menu.DropDownItems[0]).ToolTipText, Is.EqualTo(existing));

        menu.DropDownItems[0].PerformClick();
        menu.DropDownItems[1].PerformClick();

        Assert.That(opened, Is.EqualTo(new[] { existing }));
        Assert.That(asked, Is.EqualTo(new[] { missing }));
        Assert.That(files.Paths, Is.EqualTo(new[] { existing }));

        menu.DropDownItems[^1].PerformClick();   // clear the list
        Assert.That(files.Paths, Is.Empty);
        Assert.That(menu.Enabled, Is.False);
    }

    [Test]
    public void SingleInstance_SecondStartFails_UntilTheFirstEnds()
    {
        var id = $"Test-{Guid.NewGuid()}";

        Assert.That(SingleInstance.TryStart(id, [], out var first), Is.True);
        using (first)
        {
            Assert.That(SingleInstance.TryStart(id, ["a b", "c"], out var second), Is.False);
            Assert.That(second, Is.Null);
        }

        Assert.That(SingleInstance.TryStart(id, [], out var third), Is.True);
        third!.Dispose();
    }

    [TestCase(1, 3)]
    [TestCase(999, 3)]
    [TestCase(1000, 4)]
    public void ScintillaTheme_LineNumberDigits(int lines, int expected)
        => Assert.That(ScintillaTheme.LineNumberDigits(lines), Is.EqualTo(expected));

    private JsonSettingsStore<Settings> CreateStore() => new(new FileInfo(Path.Combine(_directory, "settings.json")));

    public sealed class Settings
    {
        public AppTheme Theme { get; set; }
        public List<string> Names { get; set; } = [];
        public WindowPlacement? Placement { get; set; }
    }
}
