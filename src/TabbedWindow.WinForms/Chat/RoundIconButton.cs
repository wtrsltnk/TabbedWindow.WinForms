using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>An icon on the background colour, in a lighter circle under the mouse.</summary>
internal sealed class RoundIconButton : Control
{
    private const string GlyphFontFamily = "Segoe MDL2 Assets";

    private string _glyph = string.Empty;
    private bool _hover;
    private bool _pressed;

    public RoundIconButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable | ControlStyles.StandardDoubleClick, false);   // keeps the focus in the text; every click counts
        Cursor = Cursors.Hand;
        TabStop = false;
    }

    /// <summary>A character of the font Segoe MDL2 Assets.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value;
            Invalidate();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var diameter = Math.Min(Width, Height) - 2;
        if (diameter <= 0)
            return;

        if (Enabled && _hover)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var circle = new SolidBrush(_pressed ? AppPalette.ButtonPressed : AppPalette.Hover);
            e.Graphics.FillEllipse(circle, (Width - diameter) / 2, (Height - diameter) / 2, diameter, diameter);
        }

        using var font = new Font(GlyphFontFamily, Math.Max(6f, diameter * 0.45f), GraphicsUnit.Pixel);
        TextRenderer.DrawText(e.Graphics, Glyph, font, ClientRectangle, Enabled ? AppPalette.WindowFore : AppPalette.ButtonPressed,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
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
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _pressed = e.Button == MouseButtons.Left;
        Invalidate();
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }
}
