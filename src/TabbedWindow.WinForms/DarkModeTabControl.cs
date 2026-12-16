using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// TabControl whose tab strip is laid out and painted by this class in dark mode: one row of tab
/// buttons with a ✕ each, a ＋ button, and — when the tabs do not fit — scroll arrows and mouse-wheel
/// scrolling, like the tab strip of a browser. In both modes the tabs can be dragged to reorder them, and a double-click
/// on a tab that allows it (<see cref="IRenamableTab"/>) renames it in place. The native control only keeps the pages and the
/// selection; its own tab buttons are never shown or hit. In light mode it falls back to the
/// default behaviour.
/// </summary>
public sealed class DarkModeTabControl : TabControl
{
    // Same colours as the window chrome (AppPalette), so the strip matches it.
    private static readonly Color StripBack = AppPalette.WindowBack;
    private static readonly Color TabBack = AppPalette.Hover;
    private static readonly Color TabSelected = AppPalette.ButtonBack;
    private static readonly Color TabFore = AppPalette.WindowFore;
    private static readonly Color ButtonHot = AppPalette.ButtonPressed;
    // Inactive tabs slightly dimmed, so the active tab stands out.
    private static readonly Color TabInactiveFore = Color.FromArgb(185, 185, 185);

    /// <summary>The disc of the stop button: a muted red, softer than the window's close button.</summary>
    private static readonly Color CancelBack = Color.FromArgb(176, 62, 62);

    private static bool DarkMode => AppPalette.Dark;

    // Layout sizes in pixels at 96 dpi.
    private const int DesignStripMargin = 8;      // left of the first tab, right of the ＋ when scrolling
    private const int DesignTabGap = 3;           // between tab buttons and the other buttons
    private const int DesignCloseArea = 36;       // after the text: room for the ✕
    private const int DesignMinTabWidth = 160;     // a tab button is never narrower than this
    private const int DesignTabVerticalPadding = 4;
    private const int DesignArrowWidth = 28;
    private const int DesignArrowScrollStep = 120;
    private const int DesignWheelScrollStep = 60;  // per notch

    /// <summary>How many points larger the tab headers are than the content of the tab pages.</summary>
    private const float HeaderFontIncrease = 1.5f;

    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const string AddGlyph = "";
    private const string CloseGlyph = "";
    private const string LeftGlyph = "";
    private const string RightGlyph = "";
    /// <summary>Time between two frames of the spinner on a busy tab.</summary>
    private const int SpinnerInterval = 80;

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

    /// <summary>Raised when the user clicks the ＋ button (dark mode only).</summary>
    public event EventHandler? NewTabRequested;

    /// <summary>
    /// Raised when the user clicks the ✕ on a tab button (dark mode only). The control does not
    /// remove the page itself. The last remaining tab shows no ✕.
    /// </summary>
    public event EventHandler<TabCloseRequestedEventArgs>? TabCloseRequested;

    public DarkModeTabControl()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        _spinnerTimer.Tick += (_, _) => AdvanceSpinner();

        // The native buttons are never shown in dark mode, but on a single row the native control
        // adds its own (light) scroll arrows once they overflow. On multiple rows it never does.
        if (DarkMode)
            Multiline = true;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // UserPaint only in dark mode: then we paint the header area; in light mode the native,
        // theme-correct painting is left alone.
        if (DarkMode)
        {
            SetStyle(ControlStyles.UserPaint, true);
            foreach (TabPage page in TabPages)
                ApplyPageTheme(page);
        }
    }

    /// <summary>
    /// The tab headers use <see cref="Control.Font"/>, which is set slightly larger than the font of
    /// the window. The tab pages explicitly get the window font, so their content does not grow along.
    /// </summary>
    private void ApplyFonts()
    {
        var content = Parent?.Font ?? DefaultFont;
        foreach (TabPage page in TabPages)
            page.Font = content;

        var previous = _headerFont;
        _headerFont = new Font(content.FontFamily, content.SizeInPoints + HeaderFontIncrease, content.Style, GraphicsUnit.Point);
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

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _spinnerTimer.Dispose();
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
            added.Font = Parent?.Font ?? DefaultFont;
        // Only once the handle exists: the designer sets UseVisualStyleBackColor after Controls.Add.
        if (DarkMode && IsHandleCreated && e.Control is TabPage page)
            ApplyPageTheme(page);
        if (DarkMode)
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
        _hot = Hit.None;
        if (DarkMode)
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
        base.OnSelectedIndexChanged(e);
        EndRename(commit: true);
        if (DarkMode)
        {
            ScrollIntoView(SelectedIndex);
            Invalidate();
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        EndRename(commit: true);
        if (DarkMode)
        {
            ScrollIntoView(SelectedIndex);
            Invalidate();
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
        var showsClose = TabCount > 1;

        var widths = new int[TabCount];
        var starts = new int[TabCount];
        var total = 0;
        for (int i = 0; i < TabCount; i++)
        {
            var text = TextRenderer.MeasureText(TabPages[i].Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            widths[i] = Math.Max(
                LogicalToDeviceUnits(DesignMinTabWidth),
                height + text + LogicalToDeviceUnits(DesignCloseArea));
            starts[i] = total;
            total += widths[i] + (i < TabCount - 1 ? gap : 0);
        }

        var addWidth = height;   // the ＋ button is square
        var left = margin + gap;

        Rectangle viewport, add, scrollLeft = Rectangle.Empty, scrollRight = Rectangle.Empty;
        if (left + total + gap + addWidth + margin <= ClientSize.Width)
        {
            viewport = new Rectangle(left, 0, total, height);
            add = new Rectangle(left + total + (TabCount > 0 ? gap : 0), 0, addWidth, height);
        }
        else
        {
            var arrow = LogicalToDeviceUnits(DesignArrowWidth);
            scrollLeft = new Rectangle(left, 0, arrow, height);
            add = new Rectangle(ClientSize.Width - margin - addWidth, 0, addWidth, height);
            scrollRight = new Rectangle(add.Left - gap - arrow, 0, arrow, height);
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

    /// <summary>Area for the text of a tab button: after the icon square, before the ✕ area.</summary>
    private Rectangle TextBounds(Rectangle tab, bool showsClose)
    {
        var textLeft = tab.Height;   // past the square of the icon or spinner
        var closeArea = LogicalToDeviceUnits(DesignCloseArea);
        if (!showsClose)
            return tab;   // centred in the whole button
        return new Rectangle(tab.Left + textLeft, tab.Top, Math.Max(0, tab.Width - textLeft - closeArea), tab.Height);
    }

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

    /// <summary>Whether the tab at <paramref name="index"/> is busy with something it can stop.</summary>
    private bool IsCancellable(int index)
        => TabPages[index] is { Enabled: false } and ICancellableTab { CanCancel: true };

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
            return layout.ShowsClose && CloseBounds(layout.Tabs[i]).Contains(point)
                ? new Hit(Part.Close, i)
                : new Hit(Part.Tab, i);
        }
        return Hit.None;
    }

    // ---------------------------------------------------------------- scrolling

    private void ScrollBy(int delta)
    {
        EndRename(commit: true);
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

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    protected override void WndProc(ref Message m)
    {
        if (!DarkMode)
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
                if (hit.Part is Part.Tab or Part.Close)
                    TabCloseRequested?.Invoke(this, new TabCloseRequestedEventArgs(TabPages[hit.Index]));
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
        switch (hit.Part)
        {
            case Part.Tab:
                SelectedIndex = hit.Index;
                BeginDrag(hit.Index);
                break;
            case Part.Close:
                TabCloseRequested?.Invoke(this, new TabCloseRequestedEventArgs(TabPages[hit.Index]));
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
        DragTo(e);
        if (DarkMode)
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
        if (DarkMode || e.Button != MouseButtons.Left)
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
        if (DarkMode || e.Button != MouseButtons.Left)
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
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            EndDrag();
    }

    private void BeginDrag(int index)
    {
        if (TabCount < 2)
            return;
        // Capture first: taking it can report a capture change, which would end the drag again.
        Capture = true;
        _dragPage = TabPages[index];
        _dragStart = PointToClient(MousePosition);
        _dragGrab = DarkMode ? _dragStart.X - ComputeLayout().Tabs[index].Left : 0;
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
    private void DragTo(MouseEventArgs e)
    {
        if (_dragPage == null || e.Button != MouseButtons.Left)
            return;

        if (!_dragging)
        {
            var size = SystemInformation.DragSize;
            if (Math.Abs(e.X - _dragStart.X) < size.Width && Math.Abs(e.Y - _dragStart.Y) < size.Height)
                return;
            _dragging = true;
            // The dark strip shows the tab under the mouse; the native strip can only show the cursor.
            if (!DarkMode)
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

        if (DarkMode)
        {
            if (moved)
                ScrollIntoView(index);
            // The dragged tab follows the mouse on every move, not only when it changes place.
            Invalidate(new Rectangle(0, 0, ClientSize.Width, StripHeight));
        }
    }

    private int Middle(int index)
    {
        var bounds = DarkMode ? ComputeLayout().Tabs[index] : GetTabRect(index);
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
        if (DarkMode)
            SetHot(Hit.None);
    }

    private void SetHot(Hit hit)
    {
        if (_hot == hit)
            return;

        _hot = hit;
        Invalidate(new Rectangle(0, 0, ClientSize.Width, StripHeight));

        // The stop button of a busy tab explains itself, just below it. Shown by hand: a tooltip set on
        // the whole control only appears when the mouse enters the control, and here it is inside already.
        if (hit.Part == Part.Cancel && TabPages[hit.Index] is ICancellableTab cancellable)
        {
            var button = IconBounds(ComputeLayout().Tabs[hit.Index]);
            _tips.Show(cancellable.CancelText, this, button.Left, button.Bottom + LogicalToDeviceUnits(2));
        }
        else
        {
            _tips.Hide(this);
        }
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
        var tab = DarkMode ? ComputeLayout().Tabs[index] : GetTabRect(index);
        var text = DarkMode ? TextBounds(tab, ComputeLayout().ShowsClose) : Rectangle.Inflate(tab, -LogicalToDeviceUnits(4), 0);

        var box = new TextBox
        {
            Text = page.Text,
            Font = Font,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign = HorizontalAlignment.Center,
        };
        if (DarkMode)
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
            if (DarkMode)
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
        if (!DarkMode)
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
            busy |= !page.Enabled;

        if (!busy)
        {
            _spinnerTimer.Stop();
            return;
        }

        _spinnerFrame = (_spinnerFrame + 1) % 1_000_000;
        Invalidate(new Rectangle(0, 0, ClientSize.Width, StripHeight));
    }

    /// <summary>The place where the dragged tab lands when released: an empty, outlined slot.</summary>
    private static void PaintDropSlot(Graphics g, Rectangle slot)
    {
        using var outline = new Pen(AppPalette.Border);
        g.DrawRectangle(outline, slot.X, slot.Y, slot.Width - 1, slot.Height - 1);
    }

    private void PaintTab(Graphics g, StripLayout layout, int index, Rectangle rect)
    {
        bool selected = index == SelectedIndex;

        using (var bg = new SolidBrush(selected ? TabSelected : TabBack))
            g.FillRectangle(bg, rect);

        // A disabled page is busy, e.g. a query that runs: dimmed text and a spinner in a square at
        // the far left of the button, the mirror image of the ✖ at the far right.
        var page = TabPages[index];
        if (!page.Enabled)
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
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
        }
        else if (page is IIconTab { IconGlyph: { Length: > 0 } icon })
        {
            TextRenderer.DrawText(g, icon, _glyphFont ?? Font, IconBounds(rect), selected ? TabFore : TabInactiveFore,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        TextRenderer.DrawText(g, page.Text, Font, TextBounds(rect, layout.ShowsClose),
            !page.Enabled ? AppPalette.MutedFore : selected ? TabFore : TabInactiveFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        if (!layout.ShowsClose)
            return;

        var close = CloseBounds(rect);
        bool hot = _hot == new Hit(Part.Close, index);
        if (hot)
        {
            using var hover = new SolidBrush(ButtonHot);
            g.FillRectangle(hover, close);
        }

        TextRenderer.DrawText(g, CloseGlyph, _smallGlyphFont ?? Font, close, selected || hot ? TabFore : TabInactiveFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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

/// <summary>Data for <see cref="DarkModeTabControl.TabCloseRequested"/>: the tab whose ✕ was clicked.</summary>
public sealed class TabCloseRequestedEventArgs(TabPage page) : EventArgs
{
    public TabPage Page { get; } = page;
}

/// <summary>A tab page whose title the user may change by double-clicking its tab button.</summary>
public interface IRenamableTab
{
}

/// <summary>A tab page with an icon at the left of its tab button (dark mode only); while the page is busy, the spinner takes its place.</summary>
public interface IIconTab
{
    /// <summary>A character of the font Segoe MDL2 Assets.</summary>
    string IconGlyph { get; }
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
