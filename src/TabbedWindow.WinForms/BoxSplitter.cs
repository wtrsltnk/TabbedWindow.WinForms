using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A horizontal bar below a box that changes the box's height when dragged, for boxes docked on top
/// of each other in a scrolling panel (where the WinForms Splitter cannot grow its box beyond the
/// visible area). Shows a grip, lighter under the mouse.
/// </summary>
public sealed class BoxSplitter : Control
{
    private readonly Control _box;
    private readonly int _minHeight;
    private readonly int _maxHeight;
    private bool _hover;
    private int? _dragStartY;
    private int _dragStartHeight;

    /// <param name="box">The box right above the bar, whose height it sets.</param>
    /// <param name="minHeight">The box gets no lower than this, in device pixels.</param>
    /// <param name="maxHeight">The box gets no higher than this, in device pixels.</param>
    public BoxSplitter(Control box, int minHeight, int maxHeight)
    {
        _box = box ?? throw new ArgumentNullException(nameof(box));
        _minHeight = minHeight;
        _maxHeight = maxHeight;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        Cursor = Cursors.HSplit;
        BackColor = AppPalette.WindowBack;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_hover || _dragStartY is not null)
        {
            using var hover = new SolidBrush(AppPalette.Hover);
            e.Graphics.FillRectangle(hover, ClientRectangle);
        }

        // A short line in the middle: something to take hold of.
        var gripWidth = LogicalToDeviceUnits(40);
        var gripHeight = Math.Max(1, LogicalToDeviceUnits(2));
        using var grip = new SolidBrush(_hover || _dragStartY is not null ? AppPalette.WindowFore : AppPalette.MutedFore);
        e.Graphics.FillRectangle(grip, (Width - gripWidth) / 2, (Height - gripHeight) / 2, gripWidth, gripHeight);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        _dragStartY = Cursor.Position.Y;   // screen coordinates: the bar itself moves while dragging
        _dragStartHeight = _box.Height;
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragStartY is not { } startY)
            return;

        _box.Height = Math.Clamp(_dragStartHeight + Cursor.Position.Y - startY, _minHeight, _maxHeight);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        EndDrag();
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        EndDrag();
    }

    private void EndDrag()
    {
        if (_dragStartY is null)
            return;
        _dragStartY = null;
        Capture = false;
        Invalidate();
    }
}
