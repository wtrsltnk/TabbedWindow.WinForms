using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// TabControl whose tab strip is laid out and painted by this class in dark mode, and in light mode with
/// <see cref="DrawTabsInLightMode"/>: one row of tab
/// buttons with a ✕ each, a ＋ button, and — when the tabs do not fit — scroll arrows and mouse-wheel
/// scrolling, like the tab strip of a browser. In both modes the tabs can be dragged to reorder them, and a double-click
/// on a tab that allows it (<see cref="IRenamableTab"/>) renames it in place. The native control only keeps the pages and the
/// selection; its own tab buttons are never shown or hit. Otherwise, in light mode, it falls back
/// to the default behaviour.
/// </summary>
public sealed class DarkModeTabControl : TabControl
{
    // Same colours as the window chrome (AppPalette), so the strip matches it.
    private static readonly Color StripBack = AppPalette.WindowBack;
    private static readonly Color TabBack = AppPalette.Hover;
    // Light: the selected tab is white, as the native tab pages are.
    private static readonly Color TabSelected = AppPalette.Dark ? AppPalette.ButtonBack : Color.White;
    private static readonly Color TabFore = AppPalette.WindowFore;
    private static readonly Color ButtonHot = AppPalette.ButtonPressed;
    // Inactive tabs slightly dimmed, so the active tab stands out.
    private static readonly Color TabInactiveFore = AppPalette.Dark ? Color.FromArgb(185, 185, 185) : Color.FromArgb(96, 96, 96);

    /// <summary>The disc of the stop button: a muted red, softer than the window's close button.</summary>
    private static readonly Color CancelBack = Color.FromArgb(176, 62, 62);

    /// <summary>Whether this class paints the tab strip: always in dark mode, in light mode on request.</summary>
    private bool CustomStrip => AppPalette.Dark || _drawTabsInLightMode;

    // Layout sizes in pixels at 96 dpi.
    private const int DesignStripMargin = 8;      // left of the first tab, right of the ＋ when scrolling
    private const int DesignTabGap = 3;           // between tab buttons and the other buttons
    private const int DesignCloseArea = 36;       // after the text: room for the ✕
    private const int DefaultMinTabWidth = 160;
    private const int DesignTabVerticalPadding = 4;
    private const int DesignArrowWidth = 28;
    private const int DesignArrowScrollStep = 120;
    private const int DesignWheelScrollStep = 60;  // per notch

    private const float DefaultHeaderFontIncrease = 1.5f;

    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const string AddGlyph = "";
    private const string CloseGlyph = "";
    private const string LeftGlyph = "";
    private const string RightGlyph = "";
    /// <summary>Time between two frames of the spinner on a busy tab.</summary>
    private const int SpinnerInterval = 80;
    /// <summary>How long the mouse rests on a tab before its tooltip appears.</summary>
    private const int ToolTipDelay = 600;

    /// <summary>Runs while a tab is busy and moves its spinner on.</summary>
    private readonly System.Windows.Forms.Timer _spinnerTimer = new() { Interval = SpinnerInterval };
    private int _spinnerFrame;

    private Font? _headerFont;
    private Font? _glyphFont;
    private Font? _smallGlyphFont;

    /// <summary>Horizontal scroll position of the tab row, in pixels.</summary>
    private int _scroll;
    private Hit _hot = Hit.None;
    private readonly ToolTip _tips = new();
    private readonly System.Windows.Forms.Timer _tipTimer = new() { Interval = ToolTipDelay };

    /// <summary>The tabs in the order they were last seen, for <see cref="TabCloseSelection.Previous"/>.</summary>
    private readonly TabHistory _history = new();
    /// <summary>Tabs that are being asked whether they may close.</summary>
    private readonly HashSet<TabPage> _closing = [];

    private bool _drawTabsInLightMode;
    private bool _multilineBefore;
    private bool _showNewTabButton = true;
    private bool _showCloseButtons = true;
    private bool _allowCloseLastTab;
    private int _minTabWidth = DefaultMinTabWidth;
    private int? _tabPadding;
    private float _headerFontIncrease = DefaultHeaderFontIncrease;
    private int _headerHeight;

    /// <summary>Raised when the user clicks the ＋ button (dark mode, or <see cref="DrawTabsInLightMode"/>).</summary>
    public event EventHandler? NewTabRequested;

    /// <summary>
    /// Raised when the user clicks the ✕ on a tab button (dark mode, or <see cref="DrawTabsInLightMode"/>) or clicks a tab with the middle
    /// mouse button, also when the tabs show no ✕. The control does not remove the page itself, unless
    /// <see cref="CloseTabsAutomatically"/> is set.
    /// </summary>
    public event EventHandler<TabCloseRequestedEventArgs>? TabCloseRequested;

    /// <summary>
    /// Raised after <see cref="CloseTabAsync(TabPage)"/> has removed a tab, just before the page is disposed.
    /// Not raised for a page the application removes itself.
    /// </summary>
    public event EventHandler<TabClosedEventArgs>? TabClosed;

    /// <summary>Raised when <see cref="HeaderHeight"/> has changed, for example with the font or the DPI.</summary>
    public event EventHandler? HeaderHeightChanged;

    /// <summary>
    /// Whether the control paints the tab strip itself in light mode too, in light colours, as it always
    /// does in dark mode: with the ✕, the ＋, icons, spinners and the settings of the strip. Off by
    /// default: then Windows paints the tabs in light mode.
    /// </summary>
    [DefaultValue(false)]
    public bool DrawTabsInLightMode
    {
        get => _drawTabsInLightMode;
        set
        {
            if (_drawTabsInLightMode == value)
                return;

            var before = CustomStrip;
            _drawTabsInLightMode = value;
            if (CustomStrip != before)
                SwitchStrip();
        }
    }

    /// <summary>From the native strip to our own or back; the handle is created anew, with or without UserPaint.</summary>
    private void SwitchStrip()
    {
        EndRename(commit: false);
        EndDrag();
        HideTip();
        _hot = Hit.None;
        _scroll = 0;

        if (CustomStrip)
        {
            _multilineBefore = Multiline;
            Multiline = true;   // see the constructor
        }
        else
        {
            Multiline = _multilineBefore;
        }

        if (IsHandleCreated)
            RecreateHandle();
        UpdateHeaderHeight();
        Invalidate();
    }

    /// <summary>Whether there is a ＋ button after the tabs (dark mode, or <see cref="DrawTabsInLightMode"/>).</summary>
    [DefaultValue(true)]
    public bool ShowNewTabButton
    {
        get => _showNewTabButton;
        set
        {
            _showNewTabButton = value;
            RefreshStrip();
        }
    }

    /// <summary>Whether the tabs have a ✕ (dark mode, or <see cref="DrawTabsInLightMode"/>). The middle mouse button works without it too.</summary>
    [DefaultValue(true)]
    public bool ShowCloseButtons
    {
        get => _showCloseButtons;
        set
        {
            _showCloseButtons = value;
            RefreshStrip();
        }
    }

    /// <summary>
    /// Whether the last remaining tab has a ✕ as well, and <see cref="CloseTabsAutomatically"/> may close it.
    /// </summary>
    [DefaultValue(false)]
    public bool AllowCloseLastTab
    {
        get => _allowCloseLastTab;
        set
        {
            _allowCloseLastTab = value;
            RefreshStrip();
        }
    }

    /// <summary>
    /// Whether the control closes a tab itself, with <see cref="CloseTabAsync(TabPage)"/>, after raising
    /// <see cref="TabCloseRequested"/>.
    /// </summary>
    [DefaultValue(false)]
    public bool CloseTabsAutomatically { get; set; }

    /// <summary>
    /// Whether the user can drag the tabs to change their order, in both modes. Clicking, the middle
    /// mouse button and renaming work either way.
    /// </summary>
    [DefaultValue(true)]
    public bool AllowReorder { get; set; } = true;

    /// <summary>
    /// The tab to select when the selected one is removed, in whatever way. A <see cref="TabNavigator"/>
    /// has its own order for the pages removed through it.
    /// </summary>
    [DefaultValue(TabCloseSelection.First)]
    public TabCloseSelection SelectAfterClose { get; set; }

    /// <summary>The minimum width of a tab button, in pixels at 96 dpi (dark mode, or <see cref="DrawTabsInLightMode"/>).</summary>
    [DefaultValue(DefaultMinTabWidth)]
    public int MinTabWidth
    {
        get => _minTabWidth;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            _minTabWidth = value;
            RefreshStrip();
        }
    }

    /// <summary>
    /// The space on each side of the text of a tab, in pixels at 96 dpi (dark mode, or <see cref="DrawTabsInLightMode"/>). The icon and
    /// the ✕ then only take extra room on tabs that have them. With null, the default, every tab reserves
    /// room for both. Only visible on tabs wider than <see cref="MinTabWidth"/>.
    /// </summary>
    [DefaultValue(null)]
    public int? TabPadding
    {
        get => _tabPadding;
        set
        {
            if (value is { } padding)
                ArgumentOutOfRangeException.ThrowIfNegative(padding, nameof(value));
            _tabPadding = value;
            RefreshStrip();
        }
    }

    /// <summary>
    /// How many points larger the font of the tab buttons is than the font of the window; negative for a
    /// smaller font.
    /// </summary>
    [DefaultValue(DefaultHeaderFontIncrease)]
    public float HeaderFontIncrease
    {
        get => _headerFontIncrease;
        set
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_headerFontIncrease == value)
                return;
            _headerFontIncrease = value;
            ApplyFonts();
            RefreshStrip();
        }
    }

    /// <summary>The height of the tab strip in pixels: the pages start below it.</summary>
    [Browsable(false)]
    public int HeaderHeight => CustomStrip || !IsHandleCreated ? StripHeight : DisplayRectangle.Top;

    public DarkModeTabControl()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        _spinnerTimer.Tick += (_, _) => AdvanceSpinner();
        _tipTimer.Tick += (_, _) => ShowTabTip();
        _headerHeight = HeaderHeight;

        // The native buttons are never shown in dark mode, but on a single row the native control
        // adds its own (light) scroll arrows once they overflow. On multiple rows it never does.
        if (CustomStrip)
            Multiline = true;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            // In dark mode this class shows the tooltips; the native ones belong to the hidden buttons.
            var parameters = base.CreateParams;
            if (CustomStrip)
                parameters.Style &= ~TCS_TOOLTIPS;
            return parameters;
        }
    }

    protected override Control.ControlCollection CreateControlsInstance() => new PageCollection(this);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (SelectedTab is { } selected)
            _history.Touch(selected);
        // UserPaint only when we paint the strip; otherwise the native, theme-correct painting is left alone.
        SetStyle(ControlStyles.UserPaint, CustomStrip);
        if (AppPalette.Dark)
        {
            foreach (TabPage page in TabPages)
                ApplyPageTheme(page);
        }
        UpdateHeaderHeight();
    }

    /// <summary>
    /// The tab headers use <see cref="Control.Font"/>, which is set slightly larger than the font of
    /// the window (<see cref="HeaderFontIncrease"/>). The tab pages explicitly get the window font, so their content does not grow along.
    /// </summary>
    private void ApplyFonts()
    {
        var content = Parent?.Font ?? DefaultFont;
        foreach (TabPage page in TabPages)
            page.Font = content;

        var previous = _headerFont;
        _headerFont = new Font(content.FontFamily, Math.Max(1f, content.SizeInPoints + HeaderFontIncrease), content.Style, GraphicsUnit.Point);
        Font = _headerFont;
        previous?.Dispose();

        _glyphFont?.Dispose();
        _glyphFont = new Font(GlyphFontFamily, content.SizeInPoints, FontStyle.Regular, GraphicsUnit.Point);

        _smallGlyphFont?.Dispose();
        _smallGlyphFont = new Font(GlyphFontFamily, content.SizeInPoints * 0.7f, FontStyle.Regular, GraphicsUnit.Point);
    }

    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);
        ApplyFonts();
    }

    protected override void OnParentFontChanged(EventArgs e)
    {
        base.OnParentFontChanged(e);
        ApplyFonts();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateHeaderHeight();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateHeaderHeight();
    }

    private void UpdateHeaderHeight()
    {
        var height = HeaderHeight;
        if (_headerHeight == height)
            return;
        _headerHeight = height;
        HeaderHeightChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _spinnerTimer.Dispose();
            _tipTimer.Dispose();
            _tips.Dispose();
            _headerFont?.Dispose();
            _glyphFont?.Dispose();
            _smallGlyphFont?.Dispose();
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        // A tab moved by dragging is removed and inserted again; to the outside it never left.
        if (!_moving)
            base.OnControlAdded(e);
        if (e.Control is TabPage added)
        {
            added.Font = Parent?.Font ?? DefaultFont;
            added.TextChanged += Page_Changed;
            added.EnabledChanged += Page_Changed;
            if (!_moving)
                _history.Add(added);
        }
        // Only once the handle exists: the designer sets UseVisualStyleBackColor after Controls.Add.
        if (AppPalette.Dark && IsHandleCreated && e.Control is TabPage page)
            ApplyPageTheme(page);
        if (CustomStrip)
            Invalidate();
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        if (!_moving)
        {
            base.OnControlRemoved(e);
            if (e.Control == _renamePage)
                EndRename(commit: false);
        }
        if (e.Control is TabPage removed)
        {
            removed.TextChanged -= Page_Changed;
            removed.EnabledChanged -= Page_Changed;
            if (!_moving)
                _history.Remove(removed);
        }
        HideTip();
        _hot = Hit.None;
        if (CustomStrip)
            Invalidate();
    }

    /// <summary>
    /// With <c>UseVisualStyleBackColor</c> Windows paints the content of a tab page in the light
    /// theme colour, even in dark mode; that shows as a border around the content.
    /// </summary>
    private static void ApplyPageTheme(TabPage page)
    {
        page.UseVisualStyleBackColor = false;
        page.BackColor = TabSelected;   // one surface with the selected tab button
        page.ForeColor = TabFore;
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        // First: a handler of the event may close a tab.
        if (SelectedTab is { } selected)
            _history.Touch(selected);
        base.OnSelectedIndexChanged(e);
        EndRename(commit: true);
        if (CustomStrip)
        {
            ScrollIntoView(SelectedIndex);
            Invalidate();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        EndRename(commit: true);
        if (CustomStrip)
        {
            ScrollIntoView(SelectedIndex);
            Invalidate();
        }
        UpdateHeaderHeight();   // in light mode the native tabs can take another row
    }

    private void Page_Changed(object? sender, EventArgs e) => InvalidateTab((TabPage)sender!);

    /// <summary>
    /// Paints the tab button of <paramref name="page"/> again. Call it when its <see cref="IIconTab.IconGlyph"/>
    /// or <see cref="IBusyTab.IsBusy"/> has changed; the control follows the text and
    /// <see cref="Control.Enabled"/> of a page by itself.
    /// </summary>
    public void InvalidateTab(TabPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        // The whole strip: a button that changes width moves the ones after it.
        if (CustomStrip && page.Parent == this)
            InvalidateStrip();
    }

    private void InvalidateStrip() => Invalidate(new Rectangle(0, 0, ClientSize.Width, StripHeight));

    /// <summary>After a change of the layout: keeps the selected tab in view and paints again.</summary>
    private void RefreshStrip()
    {
        if (!CustomStrip)
            return;
        EndRename(commit: true);
        ScrollIntoView(SelectedIndex);
        InvalidateStrip();
    }

    // ---------------------------------------------------------------- adding and closing

    /// <summary>
    /// Adds a tab at the end. Without <paramref name="select"/> the selection stays as it is and no
    /// selection event is raised, also for the first tab, which a tab control would select by itself:
    /// then nothing is selected until the application selects a tab. (A control that is not on the
    /// screen yet still selects its first tab when it appears.)
    /// </summary>
    public void AddTab(TabPage page, bool select = true)
    {
        ArgumentNullException.ThrowIfNull(page);

        var hadSelection = SelectedIndex >= 0;
        TabPages.Add(page);
        if (select)
        {
            SelectedTab = page;
        }
        else if (!hadSelection && IsHandleCreated && SelectedTab is { } first)
        {
            // Through the native control, as setting SelectedIndex raises the events.
            _ = SendMessage(Handle, TCM_SETCURSEL, -1, 0);
            first.Visible = false;
        }
    }

    /// <summary>
    /// Closes a tab: asks the page first if it is an <see cref="ICloseableTab"/>, then removes it, raises
    /// <see cref="TabClosed"/> and disposes the page. Returns false when the page refuses, is pinned
    /// (<see cref="IPinnedTab"/>), is already being asked, or is not in this control (any more).
    /// </summary>
    public Task<bool> CloseTabAsync(TabPage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return CloseTabAsync(page, keepLast: false);
    }

    private async Task<bool> CloseTabAsync(TabPage page, bool keepLast)
    {
        if (!CanClose() || !_closing.Add(page))
            return false;

        try
        {
            if (page is ICloseableTab closeable && !await closeable.RequestCloseAsync())
                return false;
            // While it was asked, the window or other tabs may have closed.
            if (!CanClose())
                return false;
            TabPages.Remove(page);
        }
        finally
        {
            _closing.Remove(page);
        }

        try
        {
            TabClosed?.Invoke(this, new TabClosedEventArgs(page));
        }
        finally
        {
            page.Dispose();
        }
        return true;

        bool CanClose() => !IsDisposed && page.Parent == this && page is not IPinnedTab && !(keepLast && TabCount <= 1);
    }

    /// <summary>The user wants to close a tab, with its ✕ or the middle mouse button.</summary>
    private async void RequestClose(TabPage page)
    {
        if (page is IPinnedTab)
            return;
        TabCloseRequested?.Invoke(this, new TabCloseRequestedEventArgs(page));
        if (CloseTabsAutomatically)
            await CloseTabAsync(page, keepLast: !AllowCloseLastTab);
    }

    /// <summary>The tab to select when the selected <paramref name="page"/> goes; null leaves it to the native control.</summary>
    private TabPage? SuccessorOf(TabPage page)
    {
        var index = TabPages.IndexOf(page);
        return SelectAfterClose switch
        {
            TabCloseSelection.Neighbour when index + 1 < TabCount => TabPages[index + 1],
            TabCloseSelection.Neighbour when index > 0 => TabPages[index - 1],
            TabCloseSelection.Previous => _history.Pages.FirstOrDefault(other => other != page),
            _ => null,
        };
    }

    /// <summary>
    /// Selects the successor of the selected tab before that tab is removed, so that no other tab is
    /// selected in between. Every way to remove a page ends up here, also disposing it.
    /// </summary>
    private sealed class PageCollection(DarkModeTabControl owner) : TabControl.ControlCollection(owner)
    {
        private readonly DarkModeTabControl _owner = owner;

        public override void Remove(Control? value)
        {
            if (value is TabPage page && !_owner._moving && _owner.IsHandleCreated && _owner.SelectedTab == page
                && _owner.SuccessorOf(page) is { } successor)
            {
                _owner.SelectedTab = successor;
            }
            base.Remove(value);
        }
    }

    // ---------------------------------------------------------------- layout

    private int StripHeight => Font.Height + 2 * LogicalToDeviceUnits(DesignTabVerticalPadding);

    private enum Part { None, Tab, Close, Add, ScrollLeft, ScrollRight, Cancel }

    private readonly record struct Hit(Part Part, int Index)
    {
        public static readonly Hit None = new(Part.None, -1);
    }

    /// <summary>Where everything in the strip is, for the current tabs, size and scroll position.</summary>
    private sealed record StripLayout(
        Rectangle Viewport,
        Rectangle[] Tabs,
        int[] Starts,
        Rectangle Add,
        Rectangle ScrollLeft,
        Rectangle ScrollRight,
        int MaxScroll,
        bool ShowsClose)
    {
        public bool Overflows => !ScrollLeft.IsEmpty;
    }

    /// <summary>
    /// Lays out the strip. When all tabs fit, the ＋ follows the last tab. Otherwise the row gets a
    /// ‹ arrow on the left, a › arrow and the ＋ on the right, and the tabs scroll in between.
    /// Clamps the scroll position to the new layout.
    /// </summary>
    private StripLayout ComputeLayout()
    {
        var height = StripHeight;
        var gap = LogicalToDeviceUnits(DesignTabGap);
        var margin = LogicalToDeviceUnits(DesignStripMargin);
        var showsClose = ShowCloseButtons && (TabCount > 1 || AllowCloseLastTab);

        var widths = new int[TabCount];
        var starts = new int[TabCount];
        var total = 0;
        for (int i = 0; i < TabCount; i++)
        {
            var text = TextRenderer.MeasureText(TabPages[i].Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            var (before, after) = TextMargins(TabPages[i], height, HasClose(TabPages[i], showsClose));
            widths[i] = Math.Max(LogicalToDeviceUnits(MinTabWidth), before + text + after);
            starts[i] = total;
            total += widths[i] + (i < TabCount - 1 ? gap : 0);
        }

        var addWidth = ShowNewTabButton ? height : 0;   // the ＋ button is square
        var addGap = ShowNewTabButton ? gap : 0;
        var left = margin + gap;

        Rectangle viewport, add, scrollLeft = Rectangle.Empty, scrollRight = Rectangle.Empty;
        if (left + total + addGap + addWidth + margin <= ClientSize.Width)
        {
            viewport = new Rectangle(left, 0, total, height);
            add = new Rectangle(left + total + (TabCount > 0 ? gap : 0), 0, addWidth, height);
        }
        else
        {
            var arrow = LogicalToDeviceUnits(DesignArrowWidth);
            scrollLeft = new Rectangle(left, 0, arrow, height);
            add = new Rectangle(ClientSize.Width - margin - addWidth, 0, addWidth, height);
            scrollRight = new Rectangle(add.Left - addGap - arrow, 0, arrow, height);
            var viewLeft = scrollLeft.Right + gap;
            viewport = new Rectangle(viewLeft, 0, Math.Max(0, scrollRight.Left - gap - viewLeft), height);
        }

        var maxScroll = Math.Max(0, total - viewport.Width);
        _scroll = Math.Clamp(_scroll, 0, maxScroll);

        var tabs = new Rectangle[TabCount];
        for (int i = 0; i < TabCount; i++)
            tabs[i] = new Rectangle(viewport.Left - _scroll + starts[i], 0, widths[i], height);

        return new StripLayout(viewport, tabs, starts, add, scrollLeft, scrollRight, maxScroll, showsClose);
    }

    /// <summary>
    /// The ✕ of a tab button: a square of the full button height, flush with its right edge, so its
    /// hover background has no visible margin.
    /// </summary>
    private static Rectangle CloseBounds(Rectangle tab)
        => new(tab.Right - tab.Height, tab.Top, tab.Height, tab.Height);

    /// <summary>The room before and after the text of a tab button, with the icon and the ✕ in it.</summary>
    private (int Before, int After) TextMargins(TabPage page, int height, bool showsClose)
    {
        if (TabPadding is not { } design)
            return (height, page is IPinnedTab ? height : LogicalToDeviceUnits(DesignCloseArea));

        var padding = LogicalToDeviceUnits(design);
        // A page that can be busy keeps room for its spinner, so its tab does not change width all the time.
        var hasIcon = IsBusy(page) || page is IIconTab { IconGlyph.Length: > 0 } or IBusyTab or ICancellableTab;
        return (padding + (hasIcon ? height : 0), padding + (showsClose ? height : 0));
    }

    /// <summary>Whether the tab button of <paramref name="page"/> has a ✕, when the strip shows them.</summary>
    private static bool HasClose(TabPage page, bool showsClose) => showsClose && page is not IPinnedTab;

    /// <summary>Area for the text of a tab button: after the icon square, before the ✕ area.</summary>
    private Rectangle TextBounds(TabPage page, Rectangle tab, bool showsClose)
    {
        if (!showsClose && TabPadding is null)
            return tab;   // centred in the whole button
        var (before, after) = TextMargins(page, tab.Height, showsClose);
        return new Rectangle(tab.Left + before, tab.Top, Math.Max(0, tab.Width - before - after), tab.Height);
    }

    /// <summary>Where the tab button at <paramref name="index"/> is, in both modes.</summary>
    internal Rectangle TabBounds(int index) => CustomStrip ? ComputeLayout().Tabs[index] : GetTabRect(index);

    /// <summary>The square at the far left of a tab button: the icon of the tab, or the spinner while it is busy.</summary>
    private static Rectangle IconBounds(Rectangle tab) => new(tab.Left, tab.Top, tab.Height, tab.Height);

    /// <summary>
    /// The stop button over a busy tab's spinner: a red disc with a white cross, drawn rather than
    /// taken from a font, so it reads as "stop" at every size.
    /// </summary>
    private void PaintCancel(Graphics g, Rectangle square)
    {
        var diameter = square.Height * 0.62f;
        var disc = new RectangleF(square.Left + (square.Width - diameter) / 2f, square.Top + (square.Height - diameter) / 2f, diameter, diameter);
        var arm = diameter * 0.2f;   // half the length of a stroke of the cross
        var centre = new PointF(disc.Left + diameter / 2f, disc.Top + diameter / 2f);

        var smoothing = g.SmoothingMode;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var red = new SolidBrush(CancelBack))
            g.FillEllipse(red, disc);
        using (var white = new Pen(Color.White, Math.Max(1.5f, LogicalToDeviceUnits(2) * 0.8f)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
        {
            g.DrawLine(white, centre.X - arm, centre.Y - arm, centre.X + arm, centre.Y + arm);
            g.DrawLine(white, centre.X - arm, centre.Y + arm, centre.X + arm, centre.Y - arm);
        }
        g.SmoothingMode = smoothing;
    }

    /// <summary>A disabled page is busy, e.g. a query that runs, and so is one that says so.</summary>
    private static bool IsBusy(TabPage page) => !page.Enabled || page is IBusyTab { IsBusy: true };

    /// <summary>Whether the tab at <paramref name="index"/> is busy with something it can stop.</summary>
    private bool IsCancellable(int index)
        => IsBusy(TabPages[index]) && TabPages[index] is ICancellableTab { CanCancel: true };

    private Hit HitTest(Point point)
    {
        if (point.Y < 0 || point.Y >= StripHeight)
            return Hit.None;

        var layout = ComputeLayout();
        if (layout.ScrollLeft.Contains(point))
            return new Hit(Part.ScrollLeft, -1);
        if (layout.ScrollRight.Contains(point))
            return new Hit(Part.ScrollRight, -1);
        if (layout.Add.Contains(point))
            return new Hit(Part.Add, -1);
        if (!layout.Viewport.Contains(point))
            return Hit.None;

        for (int i = 0; i < layout.Tabs.Length; i++)
        {
            if (!layout.Tabs[i].Contains(point))
                continue;
            if (IsCancellable(i) && IconBounds(layout.Tabs[i]).Contains(point))
                return new Hit(Part.Cancel, i);
            return HasClose(TabPages[i], layout.ShowsClose) && CloseBounds(layout.Tabs[i]).Contains(point)
                ? new Hit(Part.Close, i)
                : new Hit(Part.Tab, i);
        }
        return Hit.None;
    }

    // ---------------------------------------------------------------- scrolling

    private void ScrollBy(int delta)
    {
        EndRename(commit: true);
        HideTip();
        var before = _scroll;
        _scroll += delta;
        ComputeLayout();   // clamps
        if (_scroll != before)
            Invalidate();
    }

    /// <summary>Scrolls just enough to show the whole tab button at <paramref name="index"/>.</summary>
    private void ScrollIntoView(int index)
    {
        var layout = ComputeLayout();
        if (index < 0 || index >= layout.Tabs.Length || !layout.Overflows)
            return;

        var start = layout.Starts[index];
        var end = start + layout.Tabs[index].Width;
        if (start < _scroll)
            _scroll = start;
        else if (end > _scroll + layout.Viewport.Width)
            _scroll = end - layout.Viewport.Width;
    }

    // ---------------------------------------------------------------- input

    private const int TCS_TOOLTIPS = 0x4000;
    private const int TCM_SETCURSEL = 0x130C;
    private const int TCM_ADJUSTRECT = 0x1328;
    private const int WM_NCHITTEST = 0x0084;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_MBUTTONDOWN = 0x0207;
    private const int WM_MBUTTONUP = 0x0208;
    private const int WM_MBUTTONDBLCLK = 0x0209;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int WM_MOUSEHWHEEL = 0x020E;
    private const int WHEEL_DELTA = 120;
    private static readonly IntPtr HTCLIENT = new(1);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    protected override void WndProc(ref Message m)
    {
        if (!CustomStrip)
        {
            base.WndProc(ref m);
            return;
        }

        switch (m.Msg)
        {
            // wParam 0: from window rectangle to content rectangle (DisplayRectangle). The pages
            // start directly below our own strip and use the full width.
            case TCM_ADJUSTRECT when m.WParam == IntPtr.Zero:
            {
                var rect = Marshal.PtrToStructure<RECT>(m.LParam);
                rect.Top += StripHeight;
                Marshal.StructureToPtr(rect, m.LParam, false);
                return;
            }

            // The native control never gets a press in the strip: its own (hidden) buttons are
            // elsewhere, and it would select the wrong tab.
            case WM_LBUTTONDOWN when PointFromLParam(m.LParam).Y < StripHeight:
                OnStripClick(HitTest(PointFromLParam(m.LParam)));
                return;

            case WM_LBUTTONDBLCLK when PointFromLParam(m.LParam).Y < StripHeight:
            {
                var hit = HitTest(PointFromLParam(m.LParam));
                if (hit.Part == Part.Tab)
                {
                    EndDrag();
                    BeginRename(hit.Index);
                }
                else
                {
                    OnStripClick(hit);
                }
                return;
            }

            // Middle click on a tab closes it, on release, like in a browser.
            case WM_MBUTTONDOWN or WM_MBUTTONDBLCLK when PointFromLParam(m.LParam).Y < StripHeight:
                return;

            case WM_MBUTTONUP when PointFromLParam(m.LParam).Y < StripHeight:
            {
                var hit = HitTest(PointFromLParam(m.LParam));
                HideTip();
                if (hit.Part is Part.Tab or Part.Close or Part.Cancel)
                    RequestClose(TabPages[hit.Index]);
                return;
            }

            case WM_MOUSEWHEEL or WM_MOUSEHWHEEL when PointToClient(PointFromLParam(m.LParam)).Y < StripHeight:
            {
                var delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
                var step = LogicalToDeviceUnits(DesignWheelScrollStep) * delta / WHEEL_DELTA;
                // Wheel up scrolls left; tilting right (positive horizontal delta) scrolls right.
                ScrollBy(m.Msg == WM_MOUSEWHEEL ? -step : step);
                m.Result = IntPtr.Zero;
                return;
            }
        }

        base.WndProc(ref m);

        // The native tab control answers HTTRANSPARENT where it has no button of its own, which
        // would send clicks to the parent. The whole strip is ours.
        if (m.Msg == WM_NCHITTEST && PointToClient(PointFromLParam(m.LParam)).Y < StripHeight)
            m.Result = HTCLIENT;
    }

    private void OnStripClick(Hit hit)
    {
        EndRename(commit: true);
        HideTip();
        switch (hit.Part)
        {
            case Part.Tab:
                SelectedIndex = hit.Index;
                BeginDrag(hit.Index);
                break;
            case Part.Close:
                RequestClose(TabPages[hit.Index]);
                break;
            case Part.Cancel when TabPages[hit.Index] is ICancellableTab cancellable:
                cancellable.Cancel();
                break;
            case Part.Add:
                NewTabRequested?.Invoke(this, EventArgs.Empty);
                break;
            case Part.ScrollLeft:
                ScrollBy(-LogicalToDeviceUnits(DesignArrowScrollStep));
                break;
            case Part.ScrollRight:
                ScrollBy(LogicalToDeviceUnits(DesignArrowScrollStep));
                break;
        }
    }

    private static Point PointFromLParam(IntPtr lParam)
    {
        long value = lParam.ToInt64();
        return new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (e.Button == MouseButtons.Left)
            DragTo(e.Location);
        if (CustomStrip)
            SetHot(_dragging ? Hit.None : HitTest(e.Location));
    }

    // ---------------------------------------------------------------- reordering by dragging

    /// <summary>The tab under the mouse since the left button went down on it; null when not dragging.</summary>
    private TabPage? _dragPage;
    private Point _dragStart;
    /// <summary>Where in the dragged tab button the mouse grabbed it, from its left edge.</summary>
    private int _dragGrab;
    /// <summary>The mouse position while dragging, horizontally.</summary>
    private int _dragX;
    /// <summary>Whether the mouse has moved far enough to count as a drag rather than a click.</summary>
    private bool _dragging;
    /// <summary>Set while a tab changes place, so that it is not reported as removed and added.</summary>
    private bool _moving;

    /// <summary>Light mode: the native control has selected the tab; dragging may start from it.</summary>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (CustomStrip || e.Button != MouseButtons.Left)
            return;
        EndRename(commit: true);
        for (int i = 0; i < TabCount; i++)
        {
            if (GetTabRect(i).Contains(e.Location))
            {
                BeginDrag(i);
                return;
            }
        }
    }

    /// <summary>Light mode: a double-click on a tab renames it (dark mode handles WM_LBUTTONDBLCLK itself).</summary>
    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (CustomStrip || e.Button != MouseButtons.Left)
            return;
        for (int i = 0; i < TabCount; i++)
        {
            if (GetTabRect(i).Contains(e.Location))
            {
                EndDrag();
                BeginRename(i);
                return;
            }
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
            EndDrag();

        // Light mode: the middle button closes a tab (dark mode handles WM_MBUTTONUP itself).
        if (CustomStrip || e.Button != MouseButtons.Middle)
            return;
        for (int i = 0; i < TabCount; i++)
        {
            if (GetTabRect(i).Contains(e.Location))
            {
                RequestClose(TabPages[i]);
                return;
            }
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            EndDrag();
    }

    private void BeginDrag(int index) => BeginDrag(index, PointToClient(MousePosition));

    /// <summary>The left button went down on a tab, at <paramref name="start"/>; it may become a drag.</summary>
    internal void BeginDrag(int index, Point start)
    {
        if (TabCount < 2 || !AllowReorder)
            return;
        // Capture first: taking it can report a capture change, which would end the drag again.
        Capture = true;
        _dragPage = TabPages[index];
        _dragStart = start;
        _dragGrab = CustomStrip ? _dragStart.X - ComputeLayout().Tabs[index].Left : 0;
        _dragging = false;
    }

    private void EndDrag()
    {
        var wasDragging = _dragPage != null;
        var wasMoving = _dragging;
        _dragPage = null;
        _dragging = false;
        if (wasMoving)
        {
            Cursor = Cursors.Default;
            Invalidate();
        }
        if (wasDragging && Capture)
            Capture = false;
    }

    /// <summary>
    /// Moves the dragged tab past each neighbour whose middle the mouse has crossed, so the tabs
    /// make way while dragging, as in a browser. Measured against the middle of the neighbour, a
    /// tab that has just moved never jumps back, whatever the widths.
    /// </summary>
    internal void DragTo(Point e)
    {
        if (_dragPage == null)
            return;

        if (!_dragging)
        {
            var size = SystemInformation.DragSize;
            if (Math.Abs(e.X - _dragStart.X) < size.Width && Math.Abs(e.Y - _dragStart.Y) < size.Height)
                return;
            _dragging = true;
            // The dark strip shows the tab under the mouse; the native strip can only show the cursor.
            if (!CustomStrip)
                Cursor = Cursors.SizeWE;
        }
        _dragX = e.X;

        var index = TabPages.IndexOf(_dragPage);
        if (index < 0)
        {
            EndDrag();
            return;
        }

        var moved = false;
        while (index + 1 < TabCount && e.X > Middle(index + 1))
        {
            MoveNeighbour(index + 1, index);
            index++;
            moved = true;
        }
        while (index > 0 && e.X < Middle(index - 1))
        {
            MoveNeighbour(index - 1, index);
            index--;
            moved = true;
        }

        if (CustomStrip)
        {
            if (moved)
                ScrollIntoView(index);
            // The dragged tab follows the mouse on every move, not only when it changes place.
            InvalidateStrip();
        }
    }

    private int Middle(int index)
    {
        var bounds = TabBounds(index);
        return bounds.Left + bounds.Width / 2;
    }

    /// <summary>
    /// Moves the tab at <paramref name="from"/> to <paramref name="to"/>. Only ever used for a
    /// neighbour of the dragged tab, never for the selected tab itself: removing the selected tab
    /// would select another one for a moment, and move the focus away from it.
    /// </summary>
    private void MoveNeighbour(int from, int to)
    {
        var page = TabPages[from];
        _moving = true;
        try
        {
            TabPages.RemoveAt(from);
            TabPages.Insert(to, page);
        }
        finally
        {
            _moving = false;
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (CustomStrip)
            SetHot(Hit.None);
    }

    private void SetHot(Hit hit)
    {
        if (_hot == hit)
            return;

        // From the text of a tab to its ✕ is still the same tab: its tooltip stays.
        var sameTab = _hot.Index == hit.Index && _hot.Part is Part.Tab or Part.Close && hit.Part is Part.Tab or Part.Close;
        _hot = hit;
        InvalidateStrip();
        if (sameTab)
            return;

        // Tooltips are shown by hand: one set on the whole control only appears when the mouse enters
        // the control, and here it is inside already.
        HideTip();
        if (hit.Part == Part.Cancel && TabPages[hit.Index] is ICancellableTab cancellable)
        {
            // The stop button of a busy tab explains itself at once, just below it.
            ShowTip(cancellable.CancelText, hit.Index);
        }
        else if (ShowToolTips && hit.Part is Part.Tab or Part.Close)
        {
            _tipTimer.Start();
        }
    }

    /// <summary>The mouse has rested on a tab: shows its <see cref="TabPage.ToolTipText"/>.</summary>
    private void ShowTabTip()
    {
        _tipTimer.Stop();
        if (_hot.Part is Part.Tab or Part.Close && _hot.Index < TabCount && TabPages[_hot.Index].ToolTipText is { Length: > 0 } text)
            ShowTip(text, _hot.Index);
    }

    private void ShowTip(string text, int index)
    {
        var layout = ComputeLayout();
        var tab = layout.Tabs[index];
        _tips.Show(text, this, Math.Max(tab.Left, layout.Viewport.Left), tab.Bottom + LogicalToDeviceUnits(2));
    }

    private void HideTip()
    {
        _tipTimer.Stop();
        if (IsHandleCreated)
            _tips.Hide(this);
    }

    // ---------------------------------------------------------------- renaming

    /// <summary>The tab being renamed and the box over its title; null when not renaming.</summary>
    private TabPage? _renamePage;
    private TextBox? _renameBox;

    /// <summary>
    /// Puts a text box over the title of the tab at <paramref name="index"/>. Enter or leaving the box
    /// keeps the new name, Escape the old one. The box lives on the parent: a tab control only takes
    /// tab pages as children.
    /// </summary>
    private void BeginRename(int index)
    {
        EndRename(commit: true);
        if (Parent is null || index < 0 || index >= TabCount || TabPages[index] is not IRenamableTab)
            return;

        SelectedIndex = index;
        var page = TabPages[index];
        var tab = TabBounds(index);
        var text = CustomStrip ? TextBounds(page, tab, HasClose(page, ComputeLayout().ShowsClose)) : Rectangle.Inflate(tab, -LogicalToDeviceUnits(4), 0);

        var box = new TextBox
        {
            Text = page.Text,
            Font = Font,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
        };
        if (AppPalette.Dark)
        {
            box.BackColor = AppPalette.ListBack;
            box.ForeColor = AppPalette.ListFore;
        }
        var top = text.Top + (text.Height - box.Height) / 2;
        box.Bounds = new Rectangle(Parent.PointToClient(PointToScreen(new Point(text.Left, top))), new Size(Math.Max(text.Width, LogicalToDeviceUnits(60)), box.Height));

        // Enter and Escape would otherwise go to the form as dialog keys.
        box.PreviewKeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Enter or Keys.Escape)
                e.IsInputKey = true;
        };
        box.KeyDown += (_, e) =>
        {
            if (e.KeyCode is not (Keys.Enter or Keys.Escape))
                return;
            e.SuppressKeyPress = true;
            EndRename(commit: e.KeyCode == Keys.Enter);
        };
        box.LostFocus += (_, _) => EndRename(commit: true);

        _renamePage = page;
        _renameBox = box;
        Parent.Controls.Add(box);
        box.BringToFront();
        box.Focus();
        box.SelectAll();
    }

    /// <summary>Removes the rename box; with <paramref name="commit"/> a non-empty new name is kept.</summary>
    private void EndRename(bool commit)
    {
        if (_renameBox is not { } box || _renamePage is not { } page)
            return;

        // Cleared first: removing the box loses its focus, which comes back here.
        _renameBox = null;
        _renamePage = null;

        var name = box.Text.Trim();
        if (commit && name.Length > 0 && name != page.Text)
        {
            page.Text = name;
            if (CustomStrip)
                ScrollIntoView(TabPages.IndexOf(page));
            Invalidate();
        }

        var hadFocus = box.Focused;
        box.Parent?.Controls.Remove(box);
        box.Dispose();
        // Back to the content of the tab, as before the double-click.
        if (hadFocus && page.Parent == this && SelectedTab == page)
            page.SelectNextControl(null, forward: true, tabStopOnly: true, nested: true, wrap: true);
    }

    // ---------------------------------------------------------------- painting

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!CustomStrip)
        {
            base.OnPaint(e);
            return;
        }

        var g = e.Graphics;
        g.Clear(StripBack);

        var layout = ComputeLayout();

        var state = g.Save();
        g.SetClip(layout.Viewport);
        var dragged = _dragging && _dragPage != null ? TabPages.IndexOf(_dragPage) : -1;
        for (int i = 0; i < layout.Tabs.Length; i++)
        {
            if (i == dragged)
                PaintDropSlot(g, layout.Tabs[i]);
            else
                PaintTab(g, layout, i, layout.Tabs[i]);
        }
        // The dragged tab last, on top of the others, under the mouse but within the strip.
        if (dragged >= 0)
        {
            var slot = layout.Tabs[dragged];
            var left = Math.Clamp(_dragX - _dragGrab, layout.Viewport.Left, Math.Max(layout.Viewport.Left, layout.Viewport.Right - slot.Width));
            var floating = slot with { X = left };
            PaintTab(g, layout, dragged, floating);
            using var outline = new Pen(AppPalette.MutedFore);
            g.DrawRectangle(outline, floating.X, floating.Y, floating.Width - 1, floating.Height - 1);
        }
        g.Restore(state);

        if (ShowNewTabButton)
            PaintButton(g, layout.Add, AddGlyph, _glyphFont, Part.Add, enabled: true);
        if (layout.Overflows)
        {
            PaintButton(g, layout.ScrollLeft, LeftGlyph, _smallGlyphFont, Part.ScrollLeft, enabled: _scroll > 0);
            PaintButton(g, layout.ScrollRight, RightGlyph, _smallGlyphFont, Part.ScrollRight, enabled: _scroll < layout.MaxScroll);
        }
    }

    /// <summary>The current frame of the busy spinner: one character of <see cref="Spinner.Current"/>.</summary>
    private string SpinnerFrame()
    {
        var frames = Spinner.Current;
        return frames[_spinnerFrame % frames.Length].ToString();
    }

    /// <summary>Next frame, redrawing only the strip; stops when no tab is busy any more.</summary>
    private void AdvanceSpinner()
    {
        var busy = false;
        foreach (TabPage page in TabPages)
            busy |= IsBusy(page);

        if (!busy)
            _spinnerTimer.Stop();   // painted once more below, without the spinner

        _spinnerFrame = (_spinnerFrame + 1) % 1_000_000;
        InvalidateStrip();
    }

    /// <summary>The place where the dragged tab lands when released: an empty, outlined slot.</summary>
    private static void PaintDropSlot(Graphics g, Rectangle slot)
    {
        using var outline = new Pen(AppPalette.Border);
        g.DrawRectangle(outline, slot.X, slot.Y, slot.Width - 1, slot.Height - 1);
    }

    /// <summary>
    /// TextRenderer ignores the clip of the Graphics unless told otherwise; the text of a tab that is
    /// scrolled partly out of view would then show behind and next to the arrows.
    /// </summary>
    private const TextFormatFlags TabTextFlags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter
        | TextFormatFlags.PreserveGraphicsClipping;

    private void PaintTab(Graphics g, StripLayout layout, int index, Rectangle rect)
    {
        bool selected = index == SelectedIndex;

        using (var bg = new SolidBrush(selected ? TabSelected : TabBack))
            g.FillRectangle(bg, rect);

        // A busy page: dimmed text and a spinner in a square at the far left of the button, the
        // mirror image of the ✖ at the far right.
        var page = TabPages[index];
        var busy = IsBusy(page);
        if (busy)
        {
            _spinnerTimer.Start();
            var spinner = IconBounds(rect);
            if (_hot == new Hit(Part.Cancel, index))
            {
                // Under the mouse, a tab that can stop shows its stop button instead.
                using (var hover = new SolidBrush(ButtonHot))
                    g.FillRectangle(hover, spinner);
                PaintCancel(g, spinner);
            }
            else
            {
                TextRenderer.DrawText(g, SpinnerFrame(), Font, spinner, AppPalette.MutedFore,
                    TabTextFlags | TextFormatFlags.NoPadding);
            }
        }
        else if (page is IIconTab { IconGlyph: { Length: > 0 } icon })
        {
            TextRenderer.DrawText(g, icon, _glyphFont ?? Font, IconBounds(rect), selected ? TabFore : TabInactiveFore,
                TabTextFlags | TextFormatFlags.NoPadding);
        }
        // With a padding of its own the button is exactly as wide as measured, without room for the
        // margin that TextRenderer adds.
        var closes = HasClose(page, layout.ShowsClose);
        TextRenderer.DrawText(g, page.Text, Font, TextBounds(page, rect, closes),
            busy ? AppPalette.MutedFore : selected ? TabFore : TabInactiveFore,
            TabTextFlags | TextFormatFlags.EndEllipsis
            | (TabPadding is null ? TextFormatFlags.Default : TextFormatFlags.NoPadding));

        if (!closes)
            return;

        var close = CloseBounds(rect);
        bool hot = _hot == new Hit(Part.Close, index);
        if (hot)
        {
            using var hover = new SolidBrush(ButtonHot);
            g.FillRectangle(hover, close);
        }

        TextRenderer.DrawText(g, CloseGlyph, _smallGlyphFont ?? Font, close, selected || hot ? TabFore : TabInactiveFore,
            TabTextFlags | TextFormatFlags.NoPadding);
    }

    private void PaintButton(Graphics g, Rectangle bounds, string glyph, Font? font, Part part, bool enabled)
    {
        bool hot = enabled && _hot.Part == part;
        using (var bg = new SolidBrush(hot ? ButtonHot : TabBack))
            g.FillRectangle(bg, bounds);

        TextRenderer.DrawText(g, glyph, font ?? Font, bounds, enabled ? TabFore : AppPalette.MutedFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

/// <summary>Data for <see cref="DarkModeTabControl.TabCloseRequested"/>: the tab the user wants to close.</summary>
public sealed class TabCloseRequestedEventArgs(TabPage page) : EventArgs
{
    public TabPage Page { get; } = page;
}

/// <summary>Data for <see cref="DarkModeTabControl.TabClosed"/>: the tab that was closed; it is disposed after the event.</summary>
public sealed class TabClosedEventArgs(TabPage page) : EventArgs
{
    public TabPage Page { get; } = page;
}

/// <summary>Which tab a <see cref="DarkModeTabControl"/> selects when the selected one is removed.</summary>
public enum TabCloseSelection
{
    /// <summary>The first tab, as a standard <see cref="TabControl"/> does.</summary>
    First,

    /// <summary>The tab to the right, or the one to the left of the last tab.</summary>
    Neighbour,

    /// <summary>The tab that was selected before it.</summary>
    Previous,
}

/// <summary>A tab page that may refuse to close, for example after asking the user; see <see cref="DarkModeTabControl.CloseTabAsync(TabPage)"/>.</summary>
public interface ICloseableTab
{
    /// <summary>Whether the tab may close now. Called on the UI thread.</summary>
    Task<bool> RequestCloseAsync();
}

/// <summary>
/// A tab page the user cannot close, such as an overview or start page: its tab button has no ✕, the
/// middle mouse button does nothing on it, and <see cref="DarkModeTabControl.CloseTabAsync(TabPage)"/>
/// refuses it. The application can still remove it from <see cref="TabControl.TabPages"/>.
/// </summary>
public interface IPinnedTab
{
}

/// <summary>A tab page whose title the user may change by double-clicking its tab button.</summary>
public interface IRenamableTab
{
}

/// <summary>A tab page with an icon at the left of its tab button (dark mode, or <see cref="DarkModeTabControl.DrawTabsInLightMode"/>); while the page is busy, the spinner takes its place.</summary>
public interface IIconTab
{
    /// <summary>A character of the font Segoe MDL2 Assets.</summary>
    string IconGlyph { get; }
}

/// <summary>
/// A tab page that can be busy while its content stays usable: its tab button then shows a spinner and
/// dimmed text (dark mode, or <see cref="DarkModeTabControl.DrawTabsInLightMode"/>), as for a page with <c>Enabled = false</c>.
/// </summary>
public interface IBusyTab
{
    /// <summary>Whether the page is busy; call <see cref="DarkModeTabControl.InvalidateTab"/> when it changes.</summary>
    bool IsBusy { get; }
}

/// <summary>A tab page that can stop what keeps it busy; its tab button then offers a stop button over the spinner.</summary>
public interface ICancellableTab
{
    /// <summary>Whether there is something to stop right now.</summary>
    bool CanCancel { get; }

    /// <summary>The tooltip of the stop button.</summary>
    string CancelText { get; }

    void Cancel();
}
