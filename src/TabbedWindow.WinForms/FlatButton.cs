using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>The colours a <see cref="FlatButton"/> has where the application sets none itself.</summary>
public enum FlatButtonStyle
{
    /// <summary>As the input fields, such as <see cref="ChoiceBox"/>.</summary>
    Field,

    /// <summary>The colour of the parent until the mouse is over it.</summary>
    Toolbar,

    /// <summary>The main button of a dialog: white on the accent colour.</summary>
    Primary,
}

/// <summary>
/// A button that paints only its background and text, never a border: WinForms' own painting draws
/// one in dark mode, around the focused button and around the form's default (Accept) button, even
/// with a border size of 0. The colours come from <see cref="Style"/>; the ones the application sets go first:
/// <see cref="Control.BackColor"/>, <see cref="Control.ForeColor"/>, and
/// <see cref="FlatButtonAppearance.MouseOverBackColor"/> and <see cref="FlatButtonAppearance.MouseDownBackColor"/>
/// while the mouse is over it or presses it. Enter still clicks the Accept button.
/// </summary>
public class FlatButton : Button
{
    private static readonly Color PrimaryHover = Color.FromArgb(26, 134, 219);
    private static readonly Color PrimaryPressed = Color.FromArgb(0, 99, 177);

    private FlatButtonStyle _style;
    private bool _ownBackColor;
    private bool _ownForeColor;
    private bool _hover;
    private bool _pressed;

    public FlatButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    /// <summary>The colours for everything the application does not set itself.</summary>
    [DefaultValue(FlatButtonStyle.Field)]
    public FlatButtonStyle Style
    {
        get => _style;
        set
        {
            _style = value;
            Invalidate();
        }
    }

    /// <summary>The background; <see cref="Color.Empty"/> goes back to that of <see cref="Style"/>.</summary>
    public override Color BackColor
    {
        get => _ownBackColor || _style == FlatButtonStyle.Toolbar ? base.BackColor
            : _style == FlatButtonStyle.Primary ? AppPalette.InputFocusBorder
            : AppPalette.Hover;
        set
        {
            _ownBackColor = !value.IsEmpty;
            base.BackColor = value;
            Invalidate();
        }
    }

    /// <summary>The text colour; <see cref="Color.Empty"/> goes back to that of <see cref="Style"/>.</summary>
    public override Color ForeColor
    {
        get => _ownForeColor ? base.ForeColor
            : _style == FlatButtonStyle.Primary ? Color.White
            : AppPalette.WindowFore;
        set
        {
            _ownForeColor = !value.IsEmpty;
            base.ForeColor = value;
            Invalidate();
        }
    }

    /// <summary>The font the text is painted in; override it for example for a font with symbols.</summary>
    protected virtual Font TextFont => Font;

    protected override bool ShowFocusCues => false;

    public override void NotifyDefault(bool value) => base.NotifyDefault(false);

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var back = CurrentBackColor();

        using (var brush = new SolidBrush(back))
            pevent.Graphics.FillRectangle(brush, ClientRectangle);

        TextRenderer.DrawText(pevent.Graphics, Text, TextFont, ClientRectangle, Enabled ? ForeColor : AppPalette.MutedFore, back,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private Color CurrentBackColor()
    {
        if (_pressed && !FlatAppearance.MouseDownBackColor.IsEmpty)
            return FlatAppearance.MouseDownBackColor;
        if (_hover && !FlatAppearance.MouseOverBackColor.IsEmpty)
            return FlatAppearance.MouseOverBackColor;
        if (_ownBackColor)
            return BackColor;

        if (!Enabled)
            return _style == FlatButtonStyle.Toolbar ? BackColor : AppPalette.ButtonBack;

        // The keyboard focus shows as the mouse does; base.ShowFocusCues is only true once the keyboard is used.
        var highlighted = _hover || (Focused && base.ShowFocusCues);
        return _style switch
        {
            FlatButtonStyle.Toolbar => _pressed ? AppPalette.ButtonPressed : highlighted ? AppPalette.Hover : BackColor,
            FlatButtonStyle.Primary => _pressed ? PrimaryPressed : highlighted ? PrimaryHover : BackColor,
            _ => _pressed ? AppPalette.ButtonBack : highlighted ? AppPalette.ButtonPressed : BackColor,
        };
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
