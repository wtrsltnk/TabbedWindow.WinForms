using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

/// <summary>The palette reads the colour mode once, so it is set before any test.</summary>
[SetUpFixture]
public class DarkModeSetUp
{
    [OneTimeSetUp]
    public void UseDarkMode() => Application.SetColorMode(SystemColorMode.Dark);
}

/// <summary>On a form that is never shown.</summary>
[Apartment(ApartmentState.STA)]
public class DarkModeTabControlTests
{
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_MBUTTONUP = 0x0208;

    private Form _form = null!;
    private DarkModeTabControl _tabs = null!;

    [SetUp]
    public void SetUp()
    {
        _form = new Form { ClientSize = new Size(1200, 400) };
        _tabs = new DarkModeTabControl { Dock = DockStyle.Fill };
        _form.Controls.Add(_tabs);
        _ = _form.Handle;
        _ = _tabs.Handle;
    }

    [TearDown]
    public void TearDown()
    {
        _tabs.Dispose();
        _form.Dispose();
    }

    private TabPage[] AddPages(params string[] titles)
    {
        var pages = titles.Select(title => new TabPage(title)).ToArray();
        _tabs.TabPages.AddRange(pages);
        return pages;
    }

    private static void RequireDarkMode() => Assume.That(AppPalette.Dark, Is.True);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    private void Send(int message, Point point)
        => SendMessage(_tabs.Handle, message, 0, (point.Y << 16) | point.X);

    private void MiddleClick(int index)
    {
        var tab = _tabs.TabBounds(index);
        Send(WM_MBUTTONUP, new Point(tab.Left + tab.Width / 2, tab.Height / 2));
    }

    private void ClickClose(int index)
    {
        var tab = _tabs.TabBounds(index);
        Send(WM_LBUTTONDOWN, new Point(tab.Right - tab.Height / 2, tab.Height / 2));
    }

    [Test]
    public void MiddleClick_RequestsClose_AlsoWithoutCloseButtons()
    {
        RequireDarkMode();
        var pages = AddPages("a", "b");
        _tabs.ShowCloseButtons = false;
        var requested = new List<TabPage>();
        _tabs.TabCloseRequested += (_, e) => requested.Add(e.Page);

        MiddleClick(1);

        Assert.That(requested, Is.EqualTo(new[] { pages[1] }));
        Assert.That(_tabs.TabCount, Is.EqualTo(2));
    }

    [TestCase(true, false, 2, 1)]
    [TestCase(false, false, 2, 0)]
    [TestCase(true, false, 1, 0)]
    [TestCase(true, true, 1, 1)]
    [TestCase(false, true, 1, 0)]
    public void CloseButton_DependsOnTheProperties(bool show, bool allowLast, int count, int expected)
    {
        RequireDarkMode();
        AddPages("a", "b").Skip(count).ToList().ForEach(page => page.Dispose());
        _tabs.ShowCloseButtons = show;
        _tabs.AllowCloseLastTab = allowLast;
        var requests = 0;
        _tabs.TabCloseRequested += (_, _) => requests++;

        ClickClose(0);

        Assert.That(requests, Is.EqualTo(expected));
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void NewTabButton_IsOptional(bool show, int expected)
    {
        RequireDarkMode();
        AddPages("a");
        _tabs.ShowNewTabButton = show;
        var requests = 0;
        _tabs.NewTabRequested += (_, _) => requests++;

        var tab = _tabs.TabBounds(0);
        Send(WM_LBUTTONDOWN, new Point(tab.Right + tab.Height / 2, tab.Height / 2));

        Assert.That(requests, Is.EqualTo(expected));
    }

    [Test]
    public void CloseTabsAutomatically_KeepsTheLastTab_UnlessAllowed()
    {
        RequireDarkMode();
        AddPages("a", "b");
        _tabs.CloseTabsAutomatically = true;

        MiddleClick(0);
        MiddleClick(0);
        Assert.That(_tabs.TabCount, Is.EqualTo(1));

        _tabs.AllowCloseLastTab = true;
        MiddleClick(0);
        Assert.That(_tabs.TabCount, Is.Zero);
    }

    [Test]
    public async Task CloseTab_RaisesTabClosed_BeforeDisposing()
    {
        var pages = AddPages("a", "b");
        var events = new List<string>();
        pages[0].Disposed += (_, _) => events.Add("disposed");
        _tabs.TabClosed += (_, e) => events.Add($"closed {e.Page.Text}, {_tabs.TabCount} left");

        Assert.That(await _tabs.CloseTabAsync(pages[0]), Is.True);

        Assert.That(events, Is.EqualTo(new[] { "closed a, 1 left", "disposed" }));
        Assert.That(await _tabs.CloseTabAsync(pages[0]), Is.False);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void CloseTab_WaitsForTheAnswerOfThePage(bool answer)
    {
        var page = new CloseablePage();
        _tabs.TabPages.Add(page);
        AddPages("b");

        var closing = _tabs.CloseTabAsync(page);
        var second = _tabs.CloseTabAsync(page);
        Assert.That(second.IsCompletedSuccessfully && !second.Result, Is.True);
        Assert.That(closing.IsCompleted, Is.False);
        Assert.That(_tabs.TabPages.Contains(page), Is.True);

        page.Answer.SetResult(answer);
        Application.DoEvents();   // the rest runs through the message loop

        Assert.That(closing.IsCompletedSuccessfully && closing.Result == answer, Is.True);
        Assert.That(page.Requests, Is.EqualTo(1));
        Assert.That(_tabs.TabPages.Contains(page), Is.EqualTo(!answer));
        Assert.That(page.IsDisposed, Is.EqualTo(answer));
    }

    [TestCase(TabCloseSelection.First, "a")]
    [TestCase(TabCloseSelection.Neighbour, "d")]
    [TestCase(TabCloseSelection.Previous, "b")]
    public void SelectAfterClose_WhenTheSelectedTabIsRemoved(TabCloseSelection select, string expected)
    {
        var pages = AddPages("a", "b", "c", "d");
        _tabs.SelectAfterClose = select;
        _tabs.SelectedTab = pages[1];
        _tabs.SelectedTab = pages[2];
        var selections = new List<string?>();
        _tabs.SelectedIndexChanged += (_, _) => selections.Add(_tabs.SelectedTab?.Text);

        _tabs.TabPages.Remove(pages[2]);

        Assert.That(_tabs.SelectedTab!.Text, Is.EqualTo(expected));
        Assert.That(selections, Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void SelectAfterClose_Neighbour_OfTheLastTab_IsTheOneBefore()
    {
        var pages = AddPages("a", "b", "c");
        _tabs.SelectAfterClose = TabCloseSelection.Neighbour;
        _tabs.SelectedTab = pages[2];

        pages[2].Dispose();

        Assert.That(_tabs.SelectedTab, Is.SameAs(pages[1]));
    }

    [Test]
    public void RemovingAnotherTab_KeepsTheSelection()
    {
        var pages = AddPages("a", "b", "c");
        _tabs.SelectAfterClose = TabCloseSelection.Previous;
        _tabs.SelectedTab = pages[2];

        _tabs.TabPages.Remove(pages[0]);

        Assert.That(_tabs.SelectedTab, Is.SameAs(pages[2]));
    }

    [Test]
    public void AddTab_WithoutSelecting_RaisesNoEvent()
    {
        var changes = 0;
        _tabs.SelectedIndexChanged += (_, _) => changes++;
        _tabs.Selecting += (_, _) => changes++;
        TabPage a = new("a"), b = new("b");

        _tabs.AddTab(a, select: false);
        _tabs.AddTab(b, select: false);

        Assert.That(changes, Is.Zero);
        Assert.That(_tabs.SelectedTab, Is.Null);

        _tabs.SelectedIndexChanged += (_, _) => Assert.That(_tabs.SelectedTab, Is.SameAs(b));
        _tabs.SelectedTab = b;
        Assert.That(changes, Is.GreaterThan(0));

        _tabs.AddTab(new TabPage("c"), select: false);
        Assert.That(_tabs.SelectedTab, Is.SameAs(b));
    }

    [Test]
    public void AddTab_SelectsByDefault()
    {
        AddPages("a");
        var page = new TabPage("b");

        _tabs.AddTab(page);

        Assert.That(_tabs.SelectedTab, Is.SameAs(page));
    }

    [Test]
    public void TabWidth_FollowsTheTextAndPadding()
    {
        RequireDarkMode();
        AddPages("a", "a much longer title that does not fit the minimum width");
        Assert.That(_tabs.TabBounds(0).Width, Is.EqualTo(_tabs.LogicalToDeviceUnits(160)));

        _tabs.MinTabWidth = 0;
        _tabs.TabPadding = 28;
        _tabs.ShowCloseButtons = false;

        var text = TextRenderer.MeasureText("a", _tabs.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        Assert.That(_tabs.TabBounds(0).Width, Is.EqualTo(text + 2 * _tabs.LogicalToDeviceUnits(28)));
        Assert.That(_tabs.TabBounds(1).Width, Is.GreaterThan(_tabs.TabBounds(0).Width));
    }

    [Test]
    public void HeaderFontIncrease_ChangesTheHeaderHeight_AndMovesThePages()
    {
        RequireDarkMode();
        var page = AddPages("a")[0];
        var before = _tabs.HeaderHeight;
        Assert.That(page.Top, Is.EqualTo(before));
        var changes = 0;
        _tabs.HeaderHeightChanged += (_, _) => changes++;

        _tabs.HeaderFontIncrease = 10;

        Assert.That(_tabs.Font.SizeInPoints, Is.EqualTo(_form.Font.SizeInPoints + 10).Within(0.01));
        Assert.That(_tabs.HeaderHeight, Is.GreaterThan(before));
        Assert.That(changes, Is.EqualTo(1));
        Assert.That(page.Top, Is.EqualTo(_tabs.HeaderHeight));
    }

    [Test]
    public void BusyTab_StopsFromItsTabButton_WhileThePageStaysEnabled()
    {
        RequireDarkMode();
        var page = new BusyPage { IsBusy = true };
        _tabs.TabPages.Add(page);
        var tab = _tabs.TabBounds(0);
        var icon = new Point(tab.Left + tab.Height / 2, tab.Height / 2);

        Send(WM_LBUTTONDOWN, icon);
        Assert.That(page.Cancelled, Is.EqualTo(1));
        Assert.That(page.Enabled, Is.True);

        page.IsBusy = false;
        Send(WM_LBUTTONDOWN, icon);
        Assert.That(page.Cancelled, Is.EqualTo(1));
    }

    [Test]
    public void PinnedTab_HasNoCloseButton_AndDoesNotClose()
    {
        RequireDarkMode();
        var pinned = new PinnedPage { Text = "pinned" };
        _tabs.TabPages.Add(pinned);
        AddPages("b");
        _tabs.CloseTabsAutomatically = true;
        var requested = new List<TabPage>();
        _tabs.TabCloseRequested += (_, e) => requested.Add(e.Page);

        ClickClose(0);
        MiddleClick(0);
        Assert.That(requested, Is.Empty);
        Assert.That(_tabs.TabCount, Is.EqualTo(2));
        Assert.That(_tabs.CloseTabAsync(pinned).Result, Is.False);

        ClickClose(1);
        Assert.That(requested, Has.Count.EqualTo(1));
        Assert.That(_tabs.TabPages.Cast<TabPage>(), Is.EqualTo(new[] { pinned }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Dragging_ReordersTheTabs_OnlyWhenAllowed(bool allow)
    {
        var pages = AddPages("a", "b", "c");
        _tabs.AllowReorder = allow;
        var first = _tabs.TabBounds(0);
        var y = first.Top + first.Height / 2;

        _tabs.BeginDrag(0, new Point(first.Left + 10, y));
        _tabs.DragTo(new Point(_tabs.TabBounds(2).Right - 5, y));

        var expected = allow ? new[] { pages[1], pages[2], pages[0] } : pages;
        Assert.That(_tabs.TabPages.Cast<TabPage>(), Is.EqualTo(expected));
    }

    private sealed class PinnedPage : TabPage, IPinnedTab
    {
    }

    private sealed class CloseablePage : TabPage, ICloseableTab
    {
        public TaskCompletionSource<bool> Answer { get; } = new();
        public int Requests { get; private set; }

        public Task<bool> RequestCloseAsync()
        {
            Requests++;
            return Answer.Task;
        }
    }

    private sealed class BusyPage : TabPage, IBusyTab, ICancellableTab
    {
        [System.ComponentModel.DefaultValue(false)]
        public bool IsBusy { get; set; }
        public int Cancelled { get; private set; }
        public bool CanCancel => true;
        public string CancelText => "Stop";
        public void Cancel() => Cancelled++;
    }
}
