using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A ListView with columns (<see cref="View.Details"/>) that paints its header, rows and group headers
/// itself, in the colours of <see cref="AppPalette"/>. A subitem with a <c>BackColor</c> of its own is
/// shown as a pill. Rows are 26 pixels high at 96 dpi, unless the application sets a
/// <see cref="ListView.SmallImageList"/>.
/// </summary>
public class ThemedListView : ListView
{
    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const string CheckedGlyph = "\uE73A";
    private const string UncheckedGlyph = "\uE739";
    private const string CollapsedGlyph = "\uE76C";
    private const string ExpandedGlyph = "\uE70D";

    private const int DesignRowHeight = 26;
    private const int CellPadding = 6;
    private const TextFormatFlags CellFlags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
        | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;

    private readonly Dictionary<ListViewItem, Badge> _badges = [];
    private ImageList? _rowHeight;   // without images: an image list is the only way to set the row height
    private Font? _glyphFont;
    private ListViewItem? _hot;
    private bool _locked;
    private string? _highlightText;

    public ThemedListView()
    {
        View = View.Details;
        OwnerDraw = true;
        FullRowSelect = true;
        HideSelection = false;
        BorderStyle = BorderStyle.None;
        BackColor = AppPalette.ListBack;
        ForeColor = AppPalette.ListFore;
        DoubleBuffered = true;
        ApplyRowHeight();
        this.UseDarkScrollBars();
    }

    /// <summary>
    /// Ignores clicks and keys, for example while the list is loading; scrolling still works. A
    /// ListView with <c>Enabled = false</c> turns white in dark mode, this one only dims its text.
    /// </summary>
    [DefaultValue(false)]
    public bool Locked
    {
        get => _locked;
        set
        {
            _locked = value;
            SetHot(null);
            Invalidate();
        }
    }

    /// <summary>Text to mark in every cell, ignoring case; null or empty marks nothing.</summary>
    [DefaultValue(null)]
    public string? HighlightText
    {
        get => _highlightText;
        set
        {
            if (_highlightText == value)
                return;
            _highlightText = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Shows a short message at the right of the first column of a row, for example "Copied"; it
    /// disappears by itself. A new badge replaces the one the row still has. Not for virtual mode.
    /// </summary>
    public void ShowBadge(ListViewItem item, string text, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duration, TimeSpan.Zero);

        HideBadge(item);
        var timer = new Timer { Interval = (int)Math.Clamp(duration.TotalMilliseconds, 1, int.MaxValue) };
        timer.Tick += (_, _) => HideBadge(item);
        _badges[item] = new Badge(text, timer);
        InvalidateItem(item);
        timer.Start();
    }

    private void HideBadge(ListViewItem item)
    {
        if (!_badges.Remove(item, out var badge))
            return;
        badge.Timer.Dispose();
        InvalidateItem(item);
    }

    private void InvalidateItem(ListViewItem? item)
    {
        if (item?.ListView == this && IsHandleCreated)
            Invalidate(new Rectangle(0, item.Bounds.Top, ClientSize.Width, item.Bounds.Height));
    }

    // ---------------------------------------------------------------- size and theme

    private void ApplyRowHeight()
    {
        // The application's own images decide the row height themselves.
        if (SmallImageList != _rowHeight)
            return;

        var height = LogicalToDeviceUnits(DesignRowHeight);
        if (_rowHeight?.ImageSize.Height == height)
            return;

        var old = _rowHeight;
        _rowHeight = new ImageList { ImageSize = new Size(1, height) };
        SmallImageList = _rowHeight;
        old?.Dispose();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyRowHeight();
        if (AppPalette.Dark)
            NativeTheme.UseDarkHeaderTheme(Handle);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        _glyphFont?.Dispose();
        _glyphFont = null;
        ApplyRowHeight();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var badge in _badges.Values)
                badge.Timer.Dispose();
            _badges.Clear();
        }
        base.Dispose(disposing);
        if (disposing)
        {
            _rowHeight?.Dispose();
            _glyphFont?.Dispose();
        }
    }

    // ---------------------------------------------------------------- input

    protected override void WndProc(ref Message m)
    {
        if (_locked && ListViewNative.IsInput(m.Msg))
            return;

        if (m.Msg == ListViewNative.WM_REFLECT_NOTIFY && ListViewNative.IsGroupPaint(m.LParam, out var hdc, out var groupId))
        {
            using var graphics = Graphics.FromHdc(hdc);
            PaintGroupHeader(graphics, groupId);
            m.Result = ListViewNative.CDRF_SKIPDEFAULT;
            return;
        }

        base.WndProc(ref m);
    }

    protected override void OnColumnClick(ColumnClickEventArgs e)
    {
        // The header is a window of its own, so its clicks do not pass WndProc.
        if (!_locked)
            base.OnColumnClick(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHot(GetItemAt(e.X, e.Y));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHot(null);
    }

    private void SetHot(ListViewItem? item)
    {
        if (_hot == item)
            return;
        var old = _hot;
        _hot = item;
        InvalidateItem(old);
        InvalidateItem(item);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();   // the selection has another colour without the focus
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    // ---------------------------------------------------------------- painting

    protected override void OnDrawColumnHeader(DrawListViewColumnHeaderEventArgs e)
    {
        using (var back = new SolidBrush(AppPalette.HeaderBack))
            e.Graphics.FillRectangle(back, e.Bounds);
        using (var line = new Pen(AppPalette.Border))
        {
            e.Graphics.DrawLine(line, e.Bounds.Right - 1, e.Bounds.Top, e.Bounds.Right - 1, e.Bounds.Bottom - 1);
            e.Graphics.DrawLine(line, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right - 1, e.Bounds.Bottom - 1);
        }

        var text = Rectangle.Inflate(e.Bounds, -LogicalToDeviceUnits(CellPadding), 0);
        TextRenderer.DrawText(e.Graphics, e.Header?.Text, Font, text, AppPalette.HeaderFore, CellFlags | AlignmentOf(e.Header));
        base.OnDrawColumnHeader(e);
    }

    protected override void OnDrawItem(DrawListViewItemEventArgs e)
    {
        if (View != View.Details)
        {
            e.DrawDefault = true;
        }
        else
        {
            // Only the part after the last column: Windows sometimes asks for the item without its
            // subitems, and painting the whole row would then erase their text.
            var right = e.Item.Bounds.Left + Columns.Cast<ColumnHeader>().Sum(column => column.Width);
            if (right < ClientSize.Width)
            {
                using var back = new SolidBrush(RowBack(e.Item));
                e.Graphics.FillRectangle(back, right, e.Bounds.Top, ClientSize.Width - right, e.Bounds.Height);
            }
        }
        base.OnDrawItem(e);
    }

    protected override void OnDrawSubItem(DrawListViewSubItemEventArgs e)
    {
        if (e.Item is { } item && e.SubItem is { } subItem)
        {
            var cell = CellBounds(e, item);
            using (var back = new SolidBrush(RowBack(item)))
                e.Graphics.FillRectangle(back, cell);

            var content = Rectangle.Inflate(cell, -LogicalToDeviceUnits(CellPadding), 0);
            if (e.ColumnIndex == 0)
            {
                content = PaintCheckBox(e.Graphics, item, content);
                content = PaintImage(e.Graphics, item, content);
                content = PaintBadge(e.Graphics, item, content);
            }
            if (content.Width > 0)
                PaintText(e.Graphics, item, subItem, e.Header, content);
        }
        base.OnDrawSubItem(e);
    }

    private Color RowBack(ListViewItem item)
        => item.Selected ? (Focused ? AppPalette.RowSelected : AppPalette.RowSelectedInactive)
            : item == _hot ? AppPalette.RowHover
            : AppPalette.ListBack;

    /// <summary>The bounds of a cell; for the first column WinForms passes those of the whole row.</summary>
    private Rectangle CellBounds(DrawListViewSubItemEventArgs e, ListViewItem item)
    {
        if (e.ColumnIndex != 0 || Columns.Count == 0)
            return e.Bounds;

        var first = Columns[0];
        var left = item.Bounds.Left + Columns.Cast<ColumnHeader>()
            .Where(column => column.DisplayIndex < first.DisplayIndex)
            .Sum(column => column.Width);
        return new Rectangle(left, e.Bounds.Top, first.Width, e.Bounds.Height);
    }

    private Rectangle PaintCheckBox(Graphics graphics, ListViewItem item, Rectangle content)
    {
        if (!CheckBoxes)
            return content;

        var size = LogicalToDeviceUnits(16);
        PaintGlyph(graphics, item.Checked ? CheckedGlyph : UncheckedGlyph, new Rectangle(content.Left, content.Top, size, content.Height));
        return CutLeft(content, size + LogicalToDeviceUnits(CellPadding));
    }

    private Rectangle PaintImage(Graphics graphics, ListViewItem item, Rectangle content)
    {
        if (SmallImageList is not { } images || images == _rowHeight)
            return content;

        var index = item.ImageIndex >= 0 ? item.ImageIndex : images.Images.IndexOfKey(item.ImageKey);
        if (index >= 0 && index < images.Images.Count && content.Width >= images.ImageSize.Width)
            images.Draw(graphics, content.Left, content.Top + (content.Height - images.ImageSize.Height) / 2, index);
        return CutLeft(content, images.ImageSize.Width + LogicalToDeviceUnits(CellPadding));
    }

    private Rectangle PaintBadge(Graphics graphics, ListViewItem item, Rectangle content)
    {
        if (!_badges.TryGetValue(item, out var badge))
            return content;

        var width = Math.Min(PillWidth(graphics, badge.Text, Font), content.Width);
        if (width <= 0)
            return content;
        PaintPill(graphics, badge.Text, Font, new Rectangle(content.Right - width, content.Top, width, content.Height),
            AppPalette.SuccessBack, AppPalette.SuccessBadgeFore);
        return content with { Width = Math.Max(0, content.Width - width - LogicalToDeviceUnits(CellPadding)) };
    }

    private void PaintText(Graphics graphics, ListViewItem item, ListViewItem.ListViewSubItem subItem, ColumnHeader? column, Rectangle content)
    {
        var text = subItem.Text;
        if (text.Length == 0)
            return;

        // A subitem without colours of its own returns those of the list.
        if (subItem.BackColor != BackColor)
        {
            var width = Math.Min(PillWidth(graphics, text, subItem.Font), content.Width);
            PaintPill(graphics, text, subItem.Font, AlignIn(content, width, column), subItem.BackColor, subItem.ForeColor);
            return;
        }

        var font = item.UseItemStyleForSubItems ? item.Font : subItem.Font;
        var fore = _locked ? AppPalette.MutedFore : item.UseItemStyleForSubItems ? item.ForeColor : subItem.ForeColor;
        PaintHighlights(graphics, text, font, column, content);
        TextRenderer.DrawText(graphics, text, font, content, fore, CellFlags | AlignmentOf(column));
    }

    private void PaintHighlights(Graphics graphics, string text, Font font, ColumnHeader? column, Rectangle content)
    {
        if (string.IsNullOrEmpty(_highlightText))
            return;

        var line = AlignIn(content, Math.Min(TextWidth(graphics, text, font), content.Width), column);
        var height = Math.Min(font.Height, content.Height);
        using var back = new SolidBrush(AppPalette.HighlightBack);
        foreach (var start in TextMatches.Find(text, _highlightText))
        {
            var left = line.Left + TextWidth(graphics, text[..start], font);
            var right = line.Left + TextWidth(graphics, text[..(start + _highlightText.Length)], font);
            var match = new Rectangle(left, content.Top + (content.Height - height) / 2, right - left, height);
            match.Intersect(content);
            graphics.FillRectangle(back, match);
        }
    }

    private void PaintGroupHeader(Graphics graphics, int groupId)
    {
        var bounds = ListViewNative.GroupHeaderBounds(Handle, groupId);
        var (header, collapsible, collapsed) = ListViewNative.GroupInfo(Handle, groupId);
        using (var back = new SolidBrush(AppPalette.ListBack))
            graphics.FillRectangle(back, bounds);

        var padding = LogicalToDeviceUnits(CellPadding);
        var content = Rectangle.Inflate(bounds, -padding, 0);
        if (collapsible)
        {
            var size = LogicalToDeviceUnits(16);
            PaintGlyph(graphics, collapsed ? CollapsedGlyph : ExpandedGlyph, new Rectangle(content.Right - size, content.Top, size, content.Height));
            content.Width = Math.Max(0, content.Width - size - padding);
        }

        using var bold = new Font(Font, FontStyle.Bold);
        TextRenderer.DrawText(graphics, header, bold, content, AppPalette.HeaderFore, CellFlags);

        var lineLeft = content.Left + TextWidth(graphics, header, bold) + padding;
        if (lineLeft < content.Right)
        {
            using var line = new Pen(AppPalette.Border);
            var middle = content.Top + content.Height / 2;
            graphics.DrawLine(line, lineLeft, middle, content.Right, middle);
        }
    }

    private void PaintGlyph(Graphics graphics, string glyph, Rectangle bounds)
    {
        _glyphFont ??= new Font(GlyphFontFamily, LogicalToDeviceUnits(12), GraphicsUnit.Pixel);
        TextRenderer.DrawText(graphics, glyph, _glyphFont, bounds, _locked ? AppPalette.MutedFore : AppPalette.ListFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private int PillWidth(Graphics graphics, string text, Font font)
        => TextWidth(graphics, text, font) + 2 * LogicalToDeviceUnits(8);

    private void PaintPill(Graphics graphics, string text, Font font, Rectangle bounds, Color back, Color fore)
    {
        var height = Math.Min(font.Height + LogicalToDeviceUnits(4), bounds.Height);
        if (height <= 0 || bounds.Width <= 0)
            return;
        bounds = new Rectangle(bounds.Left, bounds.Top + (bounds.Height - height) / 2, bounds.Width, height);

        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (var brush = new SolidBrush(back))
            graphics.FillRoundedRectangle(brush, bounds, new Size(height, height));
        graphics.SmoothingMode = smoothing;

        TextRenderer.DrawText(graphics, text, font, Rectangle.Inflate(bounds, -LogicalToDeviceUnits(4), 0), fore,
            CellFlags | TextFormatFlags.HorizontalCenter);
    }

    private static int TextWidth(Graphics graphics, string text, Font font)
        => text.Length == 0 ? 0
            : TextRenderer.MeasureText(graphics, text, font, new Size(int.MaxValue, int.MaxValue), CellFlags & ~TextFormatFlags.EndEllipsis).Width;

    private static Rectangle CutLeft(Rectangle content, int width)
        => new(content.Left + width, content.Top, Math.Max(0, content.Width - width), content.Height);

    private static Rectangle AlignIn(Rectangle content, int width, ColumnHeader? column)
    {
        var left = column?.TextAlign switch
        {
            HorizontalAlignment.Right => content.Right - width,
            HorizontalAlignment.Center => content.Left + (content.Width - width) / 2,
            _ => content.Left,
        };
        return new Rectangle(left, content.Top, width, content.Height);
    }

    private static TextFormatFlags AlignmentOf(ColumnHeader? column) => column?.TextAlign switch
    {
        HorizontalAlignment.Right => TextFormatFlags.Right,
        HorizontalAlignment.Center => TextFormatFlags.HorizontalCenter,
        _ => TextFormatFlags.Left,
    };

    private sealed record Badge(string Text, Timer Timer);
}
