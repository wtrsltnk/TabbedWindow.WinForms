using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Read-only view of markdown text, drawn with GDI: selectable text, tables, YAML front matter and
/// zoom with Ctrl+mouse wheel. Follows the dark or light mode of the app. Links and images are left
/// to the app: see <see cref="LinkClicked"/> and <see cref="ImageRequested"/>.
/// </summary>
public sealed class MarkdownView : Control
{
    private const string DefaultCodeFontFamily = "Cascadia Mono";
    private const int FallbackWheelLines = 3;
    private const int DragThreshold = 5;
    private const int AutoScrollInterval = 50;
    private const int MaxAutoScrollStep = 40;

    private const int MaxCachedLayouts = 4;

    private readonly VScrollBar _verticalScroll = new();
    private readonly HScrollBar _horizontalScroll = new();
    private readonly Dictionary<string, Image> _images = new(StringComparer.Ordinal);
    private readonly HashSet<string> _imagesWithoutBitmap = new(StringComparer.Ordinal);
    private readonly IMarkdownParser _parser = new MarkdownParser();
    private readonly ITextMeasurer _measurer = new TextRendererMeasurer();

    private readonly Dictionary<int, MarkdownLayoutResult> _layoutsByWidth = new();

    private MarkdownDocument _document = new MarkdownDocument(Array.Empty<MarkdownBlock>());
    private MarkdownLayoutResult _layout = new MarkdownLayoutResult(
        Array.Empty<LineBox>(),
        Array.Empty<Rectangle>(),
        Array.Empty<TableBox>(),
        Array.Empty<Rectangle>(),
        string.Empty,
        Size.Empty);

    private MarkdownFonts? _fonts;
    private MarkdownViewColors _colors = AppPalette.Dark ? MarkdownViewColors.Dark : MarkdownViewColors.Light;
    private MarkdownViewMetrics _metrics = MarkdownViewMetrics.Default;
    private MarkdownSelection _selection;
    private string _markdown = string.Empty;
    private string _codeFontFamily = DefaultCodeFontFamily;
    private float _zoom = MarkdownZoom.Default;
    private bool _fluid = true;
    private bool _layoutDirty = true;
    private bool _updatingScrollBars;

    private readonly Timer _autoScrollTimer = new Timer { Interval = AutoScrollInterval };

    private bool _selecting;
    private bool _selectingWords;
    private int _wordDownIndex;
    private Point _mouseDownAt;
    private Point _lastMousePosition;
    private string? _pressedLinkTarget;

    private ToolStripMenuItem _copyItem;
    private ToolStripMenuItem _selectAllItem;
    private ToolStripMenuItem _copyLinkItem;
    private ToolStripSeparator _linkSeparator;
    private string? _contextLinkTarget;

    public MarkdownView()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw
            | ControlStyles.Selectable,
            true);

        TabStop = true;
        BackColor = _colors.Background;
        Cursor = Cursors.IBeam;

        _verticalScroll.Visible = false;
        _verticalScroll.ValueChanged += OnScrollValueChanged;
        _horizontalScroll.Visible = false;
        _horizontalScroll.ValueChanged += OnScrollValueChanged;
        Controls.Add(_verticalScroll);
        Controls.Add(_horizontalScroll);

        _autoScrollTimer.Tick += OnAutoScrollTick;
        ContextMenuStrip = BuildContextMenu();
    }

    public event EventHandler<MarkdownLinkEventArgs>? LinkClicked;

    public event EventHandler<MarkdownImageEventArgs>? ImageRequested;

    public event EventHandler? ZoomChanged;

    [DefaultValue("")]
    public string Markdown
    {
        get => _markdown;
        set
        {
            _markdown = value ?? string.Empty;
            _document = _parser.Parse(_markdown);
            _images.Clear();
            _imagesWithoutBitmap.Clear();
            _selection = default;
            _verticalScroll.Value = 0;
            _horizontalScroll.Value = 0;
            _layoutsByWidth.Clear();
            InvalidateLayout();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MarkdownViewColors Colors
    {
        get => _colors;
        set
        {
            _colors = value ?? throw new ArgumentNullException(nameof(value));
            BackColor = _colors.Background;
            Invalidate();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MarkdownViewMetrics Metrics
    {
        get => _metrics;
        set
        {
            _metrics = value ?? throw new ArgumentNullException(nameof(value));
            RebuildFonts();
        }
    }

    [DefaultValue(DefaultCodeFontFamily)]
    public string CodeFontFamily
    {
        get => _codeFontFamily;
        set
        {
            _codeFontFamily = string.IsNullOrWhiteSpace(value) ? DefaultCodeFontFamily : value;
            RebuildFonts();
        }
    }

    /// <summary>
    /// Whether the text uses the full width of the view. Off, it gets no wider than
    /// <see cref="MarkdownViewMetrics.ContainerWidth"/> and stands in the middle, so its lines stay
    /// readable in a wide window: "container-fluid" and "container" in Bootstrap. The scroll bar stays
    /// at the edge of the view either way.
    /// </summary>
    [DefaultValue(true)]
    public bool Fluid
    {
        get => _fluid;
        set
        {
            if (_fluid == value)
            {
                return;
            }

            _fluid = value;
            InvalidateLayout();
        }
    }

    [DefaultValue(MarkdownZoom.Default)]
    public float Zoom
    {
        get => _zoom;
        set
        {
            float zoom = MarkdownZoom.Clamp(value);
            if (zoom == _zoom)
            {
                return;
            }

            _zoom = zoom;
            RebuildFonts();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string SelectedText => _selection.TextOf(_layout.Text);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool HasSelection => !_selection.IsEmpty;

    public void SelectAll()
    {
        EnsureLayout();
        _selection = new MarkdownSelection(0, _layout.Text.Length);
        Invalidate();
    }

    public void ClearSelection()
    {
        _selection = default;
        Invalidate();
    }

    public void CopySelection() => CopyToClipboard(SelectedText);

    /// <summary>Shows the end of the text, e.g. after adding to a chat; setting <see cref="Markdown"/> goes to the top.</summary>
    public void ScrollToEnd()
    {
        EnsureLayout();
        ScrollBy(_verticalScroll, int.MaxValue / 2);
    }

    public Size MeasureContent(int viewportWidth)
    {
        EnsureFonts();
        return Compute(viewportWidth, ScaledMetrics).ContentSize;
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Size ContentSize
    {
        get
        {
            EnsureLayout();
            return _layout.ContentSize;
        }
    }

    public int MeasureHeightWithoutScrollBars(int viewportWidth)
    {
        Size content = MeasureContent(viewportWidth);

        return content.Width > viewportWidth
            ? content.Height + _horizontalScroll.Height
            : content.Height;
    }

    public override Size GetPreferredSize(Size proposedSize)
    {
        int width = proposedSize.Width > 0 && proposedSize.Width < int.MaxValue
            ? proposedSize.Width
            : ClientSize.Width;

        return MeasureContent(width);
    }

    private MarkdownViewMetrics ScaledMetrics => _metrics.Scale(DeviceDpi / 96f * _zoom);

    private Rectangle Viewport => new Rectangle(
        0,
        0,
        Math.Max(0, ClientSize.Width - (_verticalScroll.Visible ? _verticalScroll.Width : 0)),
        Math.Max(0, ClientSize.Height - (_horizontalScroll.Visible ? _horizontalScroll.Height : 0)));

    /// <summary>The point of the content at the top left of the view; left of the content when that stands in the middle.</summary>
    private Point ScrollOffset => new Point(
        _horizontalScroll.Visible ? _horizontalScroll.Value : -ContentLeft,
        _verticalScroll.Visible ? _verticalScroll.Value : 0);

    /// <summary>The space left of a container; content that is wider than it, such as a long line of code, takes from that space.</summary>
    internal int ContentLeft => _fluid
        ? 0
        : Math.Max(0, (Viewport.Width - Math.Max(ScaledMetrics.ContainerWidth, _layout.ContentSize.Width)) / 2);

    protected override void OnPaint(PaintEventArgs e)
    {
        EnsureLayout();

        Rectangle area = Rectangle.Intersect(Viewport, e.ClipRectangle);
        if (area.IsEmpty)
        {
            return;
        }

        MarkdownPainter.Paint(
            e.Graphics, _layout, EnsureFonts(), _measurer, _colors, ScaledMetrics,
            _selection, ScrollOffset, area, GetImage);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        InvalidateLayout();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        InvalidateLayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        RebuildFonts();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        RebuildFonts();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        EnsureLayout();

        if ((ModifierKeys & Keys.Control) != 0)
        {
            ZoomAt(e.Location, Math.Sign(e.Delta));
            return;
        }

        ScrollBar bar = (ModifierKeys & Keys.Shift) != 0 ? _horizontalScroll : _verticalScroll;
        if (!bar.Visible)
        {
            return;
        }

        int lines = SystemInformation.MouseWheelScrollLines;
        if (lines <= 0)
        {
            lines = FallbackWheelLines;
        }

        ScrollBy(bar, -Math.Sign(e.Delta) * lines * _measurer.LineHeight(Font));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        EnsureLayout();

        if (e.Button == MouseButtons.Right)
        {
            Point rightClick = ToDocument(e.Location);
            _contextLinkTarget = LinkAt(rightClick);

            int at = MarkdownHitTest.IndexAt(_layout, EnsureFonts(), _measurer, rightClick);
            if (at < _selection.Start || at >= _selection.End)
            {
                ClearSelection();
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Point document = ToDocument(e.Location);
        int index = MarkdownHitTest.IndexAt(_layout, EnsureFonts(), _measurer, document);

        _mouseDownAt = e.Location;
        _lastMousePosition = e.Location;
        _pressedLinkTarget = LinkAt(document);
        _selecting = true;
        _selectingWords = e.Clicks >= 2;
        _wordDownIndex = index;

        _selection = _selectingWords
            ? MarkdownSelection.WordAt(_layout.Text, index)
            : new MarkdownSelection(index, index);

        Capture = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _lastMousePosition = e.Location;

        if (!_selecting)
        {
            Cursor = LinkAt(ToDocument(e.Location)) != null ? Cursors.Hand : Cursors.IBeam;
            return;
        }

        MoveCaretTo(e.Location);

        _autoScrollTimer.Enabled = !Viewport.Contains(e.Location);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        _autoScrollTimer.Enabled = false;
        Capture = false;
        _selecting = false;
        _selectingWords = false;

        bool moved = Math.Abs(e.X - _mouseDownAt.X) > DragThreshold
            || Math.Abs(e.Y - _mouseDownAt.Y) > DragThreshold;

        if (!moved && _pressedLinkTarget != null
            && string.Equals(_pressedLinkTarget, LinkAt(ToDocument(e.Location)), StringComparison.Ordinal))
        {
            LinkClicked?.Invoke(this, new MarkdownLinkEventArgs(_pressedLinkTarget));
        }

        _pressedLinkTarget = null;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.C:
            case Keys.Control | Keys.Insert:
                CopySelection();
                return true;

            case Keys.Control | Keys.A:
                SelectAll();
                return true;

            case Keys.Control | Keys.D0:
            case Keys.Control | Keys.NumPad0:
                Zoom = MarkdownZoom.Default;
                return true;

            default:
                return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    protected override bool IsInputKey(Keys keyData)
    {
        switch (keyData & Keys.KeyCode)
        {
            case Keys.Up:
            case Keys.Down:
            case Keys.Left:
            case Keys.Right:
            case Keys.PageUp:
            case Keys.PageDown:
            case Keys.Home:
            case Keys.End:
                return true;

            default:
                return base.IsInputKey(keyData);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        EnsureLayout();

        int line = _measurer.LineHeight(Font);
        int page = Math.Max(line, Viewport.Height);

        switch (e.KeyCode)
        {
            case Keys.Up:
                ScrollBy(_verticalScroll, -line);
                break;

            case Keys.Down:
                ScrollBy(_verticalScroll, line);
                break;

            case Keys.PageUp:
                ScrollBy(_verticalScroll, -page);
                break;

            case Keys.PageDown:
                ScrollBy(_verticalScroll, page);
                break;

            case Keys.Left:
                ScrollBy(_horizontalScroll, -line);
                break;

            case Keys.Right:
                ScrollBy(_horizontalScroll, line);
                break;

            case Keys.Home:
                ScrollBy(_horizontalScroll, int.MinValue / 2);
                if (e.Control)
                {
                    ScrollBy(_verticalScroll, int.MinValue / 2);
                }

                break;

            case Keys.End:
                if (e.Control)
                {
                    ScrollBy(_verticalScroll, int.MaxValue / 2);
                }

                break;

            default:
                return;
        }

        e.Handled = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _copyItem?.Dispose();
            _selectAllItem?.Dispose();
            _copyLinkItem?.Dispose();
            _linkSeparator?.Dispose();
            ContextMenuStrip?.Dispose();
            ContextMenuStrip = null;
            _verticalScroll.Dispose();
            _horizontalScroll.Dispose();
            _autoScrollTimer.Tick -= OnAutoScrollTick;
            _autoScrollTimer.Dispose();
            _fonts?.Dispose();
            _fonts = null;
        }

        base.Dispose(disposing);
    }

    private void OnScrollValueChanged(object? sender, EventArgs e)
    {
        if (!_updatingScrollBars)
        {
            Invalidate();
        }
    }

    private void InvalidateLayout()
    {
        _layoutDirty = true;
        if (IsHandleCreated)
        {
            EnsureLayout();
        }

        Invalidate();
    }

    private void RebuildFonts()
    {
        _fonts?.Dispose();
        _fonts = null;

        _layoutsByWidth.Clear();
        InvalidateLayout();
    }

    private MarkdownFonts EnsureFonts()
        => _fonts ??= new MarkdownFonts(Font, ScaledMetrics, _codeFontFamily, _zoom);

    private void EnsureLayout()
    {
        if (!_layoutDirty)
        {
            return;
        }

        EnsureFonts();
        MarkdownViewMetrics metrics = ScaledMetrics;

        MarkdownLayoutResult layout = Compute(ClientSize.Width, metrics);
        bool vertical = layout.ContentSize.Height > ClientSize.Height;
        if (vertical)
        {
            layout = Compute(ClientSize.Width - _verticalScroll.Width, metrics);
        }

        bool horizontal = layout.ContentSize.Width
            > ClientSize.Width - (vertical ? _verticalScroll.Width : 0);

        if (horizontal && !vertical
            && layout.ContentSize.Height > ClientSize.Height - _horizontalScroll.Height)
        {
            vertical = true;
            layout = Compute(ClientSize.Width - _verticalScroll.Width, metrics);
        }

        _layout = layout;
        _layoutDirty = false;
        UpdateScrollBars(vertical, horizontal);
    }

    private MarkdownLayoutResult Compute(int width, MarkdownViewMetrics metrics)
    {
        width = Math.Max(1, _fluid ? width : Math.Min(width, metrics.ContainerWidth));

        if (_layoutsByWidth.TryGetValue(width, out var cached))
        {
            return cached;
        }

        if (_layoutsByWidth.Count >= MaxCachedLayouts)
        {
            _layoutsByWidth.Clear();
        }

        MarkdownLayoutResult layout = MarkdownLayout.Compute(
            _document, width, EnsureFonts(), _measurer, metrics, GetImageSize);

        _layoutsByWidth[width] = layout;

        return layout;
    }

    private void UpdateScrollBars(bool vertical, bool horizontal)
    {
        _updatingScrollBars = true;
        try
        {
            int barWidth = _verticalScroll.Width;
            int barHeight = _horizontalScroll.Height;
            int viewWidth = Math.Max(0, ClientSize.Width - (vertical ? barWidth : 0));
            int viewHeight = Math.Max(0, ClientSize.Height - (horizontal ? barHeight : 0));

            _verticalScroll.Bounds = new Rectangle(ClientSize.Width - barWidth, 0, barWidth, viewHeight);
            _horizontalScroll.Bounds = new Rectangle(0, ClientSize.Height - barHeight, viewWidth, barHeight);
            _verticalScroll.Visible = vertical;
            _horizontalScroll.Visible = horizontal;

            Configure(_verticalScroll, _layout.ContentSize.Height, viewHeight);
            Configure(_horizontalScroll, _layout.ContentSize.Width, viewWidth);
        }
        finally
        {
            _updatingScrollBars = false;
        }
    }

    private static void Configure(ScrollBar bar, int contentSize, int viewSize)
    {
        int view = Math.Max(1, viewSize);
        bar.LargeChange = view;
        bar.SmallChange = Math.Max(1, view / 10);
        bar.Maximum = Math.Max(0, contentSize - 1);
        bar.Value = Math.Min(bar.Value, Math.Max(0, contentSize - view));
    }

    private void ZoomAt(Point client, int direction)
    {
        float target = MarkdownZoom.Step(_zoom, direction);
        if (target == _zoom)
        {
            return;
        }

        int documentY = client.Y + ScrollOffset.Y;
        int heightBefore = _layout.ContentSize.Height;

        Zoom = target;
        EnsureLayout();

        double growth = heightBefore > 0 ? _layout.ContentSize.Height / (double)heightBefore : 1.0;
        SetScroll(_verticalScroll, (int)Math.Round(documentY * growth) - client.Y);
        Invalidate();
    }

    private static void ScrollBy(ScrollBar bar, int delta) => SetScroll(bar, bar.Value + delta);

    private static void SetScroll(ScrollBar bar, int value)
    {
        int highest = Math.Max(bar.Minimum, bar.Maximum - bar.LargeChange + 1);
        bar.Value = Math.Clamp(value, bar.Minimum, highest);
    }

    [MemberNotNull(nameof(_copyItem), nameof(_selectAllItem), nameof(_copyLinkItem), nameof(_linkSeparator))]
    private ContextMenuStrip BuildContextMenu()
    {
        _copyItem = new ToolStripMenuItem("Copy") { ShortcutKeyDisplayString = "Ctrl+C" };
        _copyItem.Click += (sender, e) => CopySelection();

        _selectAllItem = new ToolStripMenuItem("Select all") { ShortcutKeyDisplayString = "Ctrl+A" };
        _selectAllItem.Click += (sender, e) => SelectAll();

        _copyLinkItem = new ToolStripMenuItem("Copy link address");
        _copyLinkItem.Click += (sender, e) => CopyToClipboard(_contextLinkTarget);

        _linkSeparator = new ToolStripSeparator();

        var menu = new ContextMenuStrip { Renderer = new AppMenuRenderer() };
        menu.Items.AddRange(new ToolStripItem[] { _copyItem, _selectAllItem, _linkSeparator, _copyLinkItem });
        menu.Opening += OnContextMenuOpening;
        return menu;
    }

    private void OnContextMenuOpening(object? sender, CancelEventArgs e)
    {
        _copyItem.Enabled = HasSelection;
        _selectAllItem.Enabled = _layout.Text.Length > 0;

        bool onLink = _contextLinkTarget != null;
        _copyLinkItem.Visible = onLink;
        _linkSeparator.Visible = onLink;
    }

    private static void CopyToClipboard(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Clipboard.SetDataObject(
            new DataObject(DataFormats.UnicodeText, text), copy: true, retryTimes: 10, retryDelay: 100);
    }

    private Point ToDocument(Point client)
    {
        Point scroll = ScrollOffset;
        return new Point(client.X + scroll.X, client.Y + scroll.Y);
    }

    private string? LinkAt(Point document) => MarkdownHitTest.RunAt(_layout, document)?.LinkTarget;

    private void MoveCaretTo(Point client)
    {
        int index = MarkdownHitTest.IndexAt(_layout, EnsureFonts(), _measurer, ToDocument(client));

        _selection = _selectingWords
            ? new MarkdownSelection(_wordDownIndex, index).ExtendToWords(_layout.Text)
            : new MarkdownSelection(_selection.Anchor, index);

        Invalidate();
    }

    private void OnAutoScrollTick(object? sender, EventArgs e)
    {
        Rectangle viewport = Viewport;
        int dy = Overshoot(_lastMousePosition.Y, viewport.Top, viewport.Bottom);
        int dx = Overshoot(_lastMousePosition.X, viewport.Left, viewport.Right);

        if (dy != 0)
        {
            ScrollBy(_verticalScroll, Math.Clamp(dy, -MaxAutoScrollStep, MaxAutoScrollStep));
        }

        if (dx != 0)
        {
            ScrollBy(_horizontalScroll, Math.Clamp(dx, -MaxAutoScrollStep, MaxAutoScrollStep));
        }

        MoveCaretTo(_lastMousePosition);
    }

    private static int Overshoot(int value, int low, int high)
    {
        if (value < low)
        {
            return value - low;
        }

        return value > high ? value - high : 0;
    }

    private Image? GetImage(string src)
    {
        if (string.IsNullOrEmpty(src) || _imagesWithoutBitmap.Contains(src))
        {
            return null;
        }

        if (_images.TryGetValue(src, out var cached))
        {
            return cached;
        }

        var args = new MarkdownImageEventArgs(src);
        ImageRequested?.Invoke(this, args);

        if (args.Image == null)
        {
            _imagesWithoutBitmap.Add(src);
            return null;
        }

        _images[src] = args.Image;
        return args.Image;
    }

    private Size GetImageSize(string src)
    {
        Image? image = GetImage(src);
        if (image == null)
        {
            return Size.Empty;
        }

        return new Size(
            Math.Max(1, (int)Math.Round(image.Width * _zoom)),
            Math.Max(1, (int)Math.Round(image.Height * _zoom)));
    }
}
