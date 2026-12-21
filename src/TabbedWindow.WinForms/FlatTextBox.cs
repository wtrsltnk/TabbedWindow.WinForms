using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A padded text field without a border, in the style of <see cref="ChoiceBox"/> and, with the same
/// font, as high. The height follows the font until it is set to something else. Everything not
/// passed on here is on <see cref="TextBox"/>.
/// </summary>
[DefaultProperty(nameof(Text))]
[DefaultEvent(nameof(TextChanged))]
public class FlatTextBox : Control
{
    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const string ShowGlyph = "\uE7B3";
    private const string HideGlyph = "\uED1A";

    private readonly TextBox _box = new() { BorderStyle = BorderStyle.None };
    private bool _password;
    private bool _showToggle;
    private bool _revealed;
    private int _automaticHeight;

    public FlatTextBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);   // the text box takes the focus, not this control

        _box.BackColor = AppPalette.Hover;
        _box.ForeColor = AppPalette.WindowFore;
        _box.TextChanged += (_, e) => OnTextChanged(e);
        _box.KeyDown += (_, e) => OnKeyDown(e);
        _box.KeyPress += (_, e) => OnKeyPress(e);
        _box.KeyUp += (_, e) => OnKeyUp(e);
        _box.MultilineChanged += (_, _) => PerformLayout();
        Controls.Add(_box);

        Cursor = Cursors.IBeam;
        _automaticHeight = ChoiceBox.FieldHeight(this);
        Size = new Size(200, _automaticHeight);
    }

    /// <summary>The text box inside, for everything that is not on this control.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public TextBox TextBox => _box;

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text
    {
        get => _box.Text;
        set => _box.Text = value;
    }

    /// <summary>The hint shown while there is no text.</summary>
    [DefaultValue("")]
    [Localizable(true)]
    public string PlaceholderText
    {
        get => _box.PlaceholderText;
        set
        {
            _box.PlaceholderText = value;
            Invalidate();
        }
    }

    [DefaultValue(false)]
    public bool ReadOnly
    {
        get => _box.ReadOnly;
        set => _box.ReadOnly = value;
    }

    /// <summary>Shows bullets instead of the text; the text itself stays in <see cref="Text"/>.</summary>
    [DefaultValue(false)]
    public bool UseSystemPasswordChar
    {
        get => _password;
        set
        {
            _password = value;
            Reveal(false);
        }
    }

    /// <summary>Whether a password field has an eye at the right that shows and hides the password.</summary>
    [DefaultValue(false)]
    public bool ShowPasswordToggle
    {
        get => _showToggle;
        set
        {
            _showToggle = value;
            Reveal(false);
        }
    }

    public void SelectAll() => _box.SelectAll();

    public override Size GetPreferredSize(Size proposedSize) => new(Width, ChoiceBox.FieldHeight(this));

    private bool HasToggle => _showToggle && _password;

    private Rectangle ToggleBounds
    {
        get
        {
            var width = LogicalToDeviceUnits(28);
            return new Rectangle(Width - width, 0, width, Height);
        }
    }

    /// <summary>The room for the text: inside the padding, and left of the eye.</summary>
    private Rectangle TextArea
    {
        get
        {
            var indent = LogicalToDeviceUnits(ChoiceBox.TextIndent);
            var vertical = LogicalToDeviceUnits(ChoiceBox.TextVerticalPadding);
            var right = HasToggle ? ToggleBounds.Left : Width - indent;
            return new Rectangle(indent, vertical, Math.Max(0, right - indent), Math.Max(0, Height - 2 * vertical));
        }
    }

    private void Reveal(bool reveal)
    {
        _revealed = reveal;
        var hide = _password && !reveal;
        if (_box.UseSystemPasswordChar != hide)
        {
            // This may create a new handle, which loses the selection.
            var (start, length) = (_box.SelectionStart, _box.SelectionLength);
            _box.UseSystemPasswordChar = hide;
            _box.Select(start, length);
        }
        PerformLayout();
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);

        var area = TextArea;
        if (!_box.Multiline)
            area = new Rectangle(area.Left, (Height - _box.PreferredHeight) / 2, area.Width, _box.PreferredHeight);
        _box.Bounds = area;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var back = Enabled ? AppPalette.Hover : AppPalette.ButtonBack;
        using (var brush = new SolidBrush(back))
            e.Graphics.FillRectangle(brush, ClientRectangle);

        if (!Enabled)
            PaintDisabledText(e.Graphics, back);

        if (HasToggle)
        {
            using var font = new Font(GlyphFontFamily, LogicalToDeviceUnits(14), GraphicsUnit.Pixel);
            TextRenderer.DrawText(e.Graphics, _revealed ? HideGlyph : ShowGlyph, font, ToggleBounds,
                Enabled ? AppPalette.WindowFore : AppPalette.MutedFore, back,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>Windows gives a disabled text box colours of its own, so it is hidden and its text painted here.</summary>
    private void PaintDisabledText(Graphics graphics, Color back)
    {
        var text = _box.TextLength == 0 ? PlaceholderText
            : _box.UseSystemPasswordChar ? new string('●', _box.TextLength)
            : _box.Text;
        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        flags |= _box.Multiline
            ? TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl
            : TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(graphics, text, Font, TextArea, AppPalette.MutedFore, back, flags);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        _box.Visible = Enabled;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        if (!Enabled)
            Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        FollowFont();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        FollowFont();
    }

    /// <summary>Keeps the height that fits the font, unless the application chose another.</summary>
    private void FollowFont()
    {
        var height = ChoiceBox.FieldHeight(this);
        if (Height == _automaticHeight)
            Height = height;
        _automaticHeight = height;
        PerformLayout();
    }

    protected override void OnTabStopChanged(EventArgs e)
    {
        _box.TabStop = TabStop;
        base.OnTabStopChanged(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        _box.Focus();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Cursor = HasToggle && ToggleBounds.Contains(e.Location) ? Cursors.Hand : Cursors.IBeam;
        base.OnMouseMove(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        if (HasToggle && ToggleBounds.Contains(e.Location))
            Reveal(!_revealed);
        _box.Focus();
    }
}
