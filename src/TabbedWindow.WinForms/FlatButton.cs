using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A button that paints only its background and text, never a border: WinForms' own painting draws
/// one in dark mode, around the focused button and around the form's default (Accept) button, even
/// with a border size of 0. Colours: <see cref="Control.BackColor"/>, and
/// <see cref="FlatButtonAppearance.MouseOverBackColor"/> and <see cref="FlatButtonAppearance.MouseDownBackColor"/>
/// while the mouse is over it or presses it. Enter still clicks the Accept button.
/// </summary>
public class FlatButton : Button
{
    private bool _hover;
    private bool _pressed;

    public FlatButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    /// <summary>The font the text is painted in; override it for example for a font with symbols.</summary>
    protected virtual Font TextFont => Font;

    protected override bool ShowFocusCues => false;

    public override void NotifyDefault(bool value) => base.NotifyDefault(false);

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var back = _pressed && !FlatAppearance.MouseDownBackColor.IsEmpty ? FlatAppearance.MouseDownBackColor
            : _hover && !FlatAppearance.MouseOverBackColor.IsEmpty ? FlatAppearance.MouseOverBackColor
            : BackColor;

        using (var brush = new SolidBrush(back))
            pevent.Graphics.FillRectangle(brush, ClientRectangle);

        TextRenderer.DrawText(pevent.Graphics, Text, TextFont, ClientRectangle, Enabled ? ForeColor : AppPalette.MutedFore, back,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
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

    protected override void OnMouseDown(MouseEventArgs mevent)
    {
        if (mevent.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(mevent);
    }

    protected override void OnMouseUp(MouseEventArgs mevent)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(mevent);
    }
}
