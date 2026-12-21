using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Custom title bar for the main window: window icon, the menu strip (as a child) and the minimize,
/// maximize and close buttons, with an optional settings button before them. The window removes the standard caption (see <see cref="TitleBarForm"/>);
/// dragging and double-clicking work because this control returns <c>HTTRANSPARENT</c> outside the
/// buttons.
/// </summary>
public sealed class TitleBar : Control
{
    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const float DesignGlyphSize = 10f;
    private const float DesignSettingsGlyphSize = 14f;   // a gear needs more pixels than the lines of the others

    private const char SettingsGlyph = (char)0xE713;
    private const char MinimizeGlyph = (char)0xE921;
    private const char MaximizeGlyph = (char)0xE922;
    private const char RestoreGlyph = (char)0xE923;
    private const char CloseGlyph = (char)0xE8BB;

    private Form? _window;   // owned by the window, not by us
    private Font? _glyphFont;
    private Font? _settingsGlyphFont;
    private bool _showSettingsButton;
    private Bitmap? _icon;
    private ToolStrip? _rightStrip;
    private CaptionButton _hot;
    private CaptionButton _pressed;

    public TitleBar()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.UserPaint
            | ControlStyles.ResizeRedraw,
            true);

        BackColor = AppPalette.WindowBack;   // same as the strip behind the tab buttons
        ForeColor = AppPalette.WindowFore;
        Dock = DockStyle.Top;
        Height = TitleBarLayout.Height(DeviceDpi);
    }

    /// <summary>Raised when the user clicks the settings button; see <see cref="ShowSettingsButton"/>.</summary>
    public event EventHandler? SettingsRequested;

    /// <summary>
    /// Whether there is a settings button (a gear) just left of the minimize button, which looks the same
    /// in every application. A click raises <see cref="SettingsRequested"/>.
    /// </summary>
    [System.ComponentModel.DefaultValue(false)]
    public bool ShowSettingsButton
    {
        get => _showSettingsButton;
        set
        {
            if (_showSettingsButton == value)
                return;

            _showSettingsButton = value;
            PerformLayout();   // the right strip makes way
            Invalidate();
        }
    }

    /// <summary>
    /// Tool strip shown on the right, just left of the window buttons (for example a selector).
    /// Setting it adds it to the title bar; a previous strip is removed, not disposed.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ToolStrip? RightStrip
    {
        get => _rightStrip;
        set
        {
            if (_rightStrip == value)
                return;

            if (_rightStrip is { } previous)
            {
                previous.SizeChanged -= RightStrip_SizeChanged;
                Controls.Remove(previous);
            }

            _rightStrip = value;   // before adding it: the layout takes any other strip for the menu

            if (value != null)
            {
                value.SizeChanged += RightStrip_SizeChanged;
                Controls.Add(value);
            }

            PerformLayout();
        }
    }

    /// <summary>
    /// Adds a drop-down button on the right, just left of the window buttons, for example to select
    /// something for the whole window. It goes in <see cref="RightStrip"/>, after what is already there.
    /// </summary>
    /// <param name="text">Text on the button; change it later through the returned button.</param>
    /// <param name="fill">
    /// Adds the menu items to the (empty) collection. Called now, as the button only shows its arrow
    /// when it has items, and again every time the menu opens.
    /// </param>
    public ToolStripDropDownButton AddRightDropDown(string text, Action<ToolStripItemCollection> fill)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fill);

        var button = new ToolStripDropDownButton(text);
        button.DropDownOpening += (_, _) => Refill();
        Refill();

        RightStrip ??= new TitleBarMenuStrip
        {
            Dock = DockStyle.None,
            AutoSize = true,
            GripStyle = ToolStripGripStyle.Hidden,
            Renderer = new AppMenuRenderer(),
            BackColor = AppPalette.WindowBack,
            ForeColor = AppPalette.WindowFore,
        };
        RightStrip.Items.Add(button);
        return button;

        void Refill()
        {
            button.DropDownItems.Clear();
            fill(button.DropDownItems);
        }
    }

    /// <summary>Where the window icon is.</summary>
    internal Rectangle IconBounds => CurrentLayout.Icon;

    internal Rectangle BoundsOf(CaptionButton button) => CurrentLayout.BoundsOf(button);

    private void RightStrip_SizeChanged(object? sender, EventArgs e) => PerformLayout();

    private ToolStrip? Menu => Controls.OfType<ToolStrip>().FirstOrDefault(strip => strip != RightStrip);

    private TitleBarLayout CurrentLayout
        => TitleBarLayout.Compute(ClientSize, DeviceDpi, Menu?.Height ?? 0, RightStrip?.Size ?? Size.Empty, ShowSettingsButton);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DetachWindow();
            _glyphFont?.Dispose();
            _settingsGlyphFont?.Dispose();
            _icon?.Dispose();
        }

        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AttachWindow();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        DetachWindow();
        base.OnHandleDestroyed(e);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ResetScaledResources();
        Height = TitleBarLayout.Height(DeviceDpi);
    }

    protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
    {
        base.ScaleControl(factor, specified);
        Height = TitleBarLayout.Height(DeviceDpi);
    }

    protected override void OnLayout(LayoutEventArgs levent)
    {
        base.OnLayout(levent);

        if (Menu is { } menu)
            menu.Location = CurrentLayout.MenuLocation;

        if (RightStrip is { } right)
            right.Location = CurrentLayout.RightStripLocation;
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg != TitleBarNative.WM_NCHITTEST || m.Result != TitleBarNative.HTCLIENT)
            return;

        var point = PointToClient(TitleBarNative.ScreenPoint(m.LParam));

        // Outside the buttons the window decides: drag (HTCAPTION) or resize the top edge (HTTOP).
        if (IsResizeEdge(point) || CurrentLayout.ButtonAt(point) == CaptionButton.None)
            m.Result = TitleBarNative.HTTRANSPARENT;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        SetHot(CurrentLayout.ButtonAt(e.Location));
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHot(CaptionButton.None);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (e.Button == MouseButtons.Left)
        {
            _pressed = CurrentLayout.ButtonAt(e.Location);
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (e.Button != MouseButtons.Left)
            return;

        var pressed = _pressed;
        _pressed = CaptionButton.None;
        Invalidate();

        if (pressed != CaptionButton.None && pressed == CurrentLayout.ButtonAt(e.Location))
            Execute(pressed);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var layout = CurrentLayout;

        if (GetIcon() is { } icon)
            e.Graphics.DrawImage(icon, layout.Icon);

        var maximizeGlyph = _window?.WindowState == FormWindowState.Maximized ? RestoreGlyph : MaximizeGlyph;

        if (ShowSettingsButton)
            PaintButton(e.Graphics, layout, CaptionButton.Settings, SettingsGlyph);
        PaintButton(e.Graphics, layout, CaptionButton.Minimize, MinimizeGlyph);
        PaintButton(e.Graphics, layout, CaptionButton.Maximize, maximizeGlyph);
        PaintButton(e.Graphics, layout, CaptionButton.Close, CloseGlyph);
    }

    private void PaintButton(Graphics graphics, TitleBarLayout layout, CaptionButton button, char glyph)
    {
        var bounds = layout.BoundsOf(button);
        var isClose = button == CaptionButton.Close;
        var isPressed = _pressed == button && _hot == button;
        var isHot = _hot == button && (_pressed == CaptionButton.None || isPressed);

        Color? background = (isClose, isPressed, isHot) switch
        {
            (true, true, _) => AppPalette.ClosePressed,
            (true, _, true) => AppPalette.CloseHover,
            (false, true, _) => AppPalette.ButtonPressed,
            (false, _, true) => AppPalette.Hover,
            _ => null,
        };

        if (background is { } color)
        {
            using var brush = new SolidBrush(color);
            graphics.FillRectangle(brush, bounds);
        }

        var isActive = _window == null || Form.ActiveForm == _window;
        var glyphColor = isClose && background != null
            ? Color.White   // white on red, also in light mode
            : isActive || background != null ? ForeColor : AppPalette.MutedFore;

        TextRenderer.DrawText(
            graphics,
            glyph.ToString(),
            button == CaptionButton.Settings ? GetSettingsGlyphFont() : GetGlyphFont(),
            bounds,
            glyphColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private bool IsResizeEdge(Point point)
        => _window?.WindowState != FormWindowState.Maximized && point.Y < TitleBarNative.ResizeBorder(DeviceDpi);

    private void SetHot(CaptionButton button)
    {
        if (_hot == button)
            return;

        _hot = button;
        Invalidate();
    }

    private void Execute(CaptionButton button)
    {
        if (button == CaptionButton.Settings)
        {
            SettingsRequested?.Invoke(this, EventArgs.Empty);
            return;
        }

        if (_window == null)
            return;

        switch (button)
        {
            case CaptionButton.Minimize:
                _window.WindowState = FormWindowState.Minimized;
                break;
            case CaptionButton.Maximize:
                _window.WindowState = _window.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
                break;
            case CaptionButton.Close:
                _window.Close();
                break;
        }
    }

    private Font GetGlyphFont()
        => _glyphFont ??= new Font(GlyphFontFamily, DesignGlyphSize * DeviceDpi / 96f, GraphicsUnit.Pixel);

    private Font GetSettingsGlyphFont()
        => _settingsGlyphFont ??= new Font(GlyphFontFamily, DesignSettingsGlyphSize * DeviceDpi / 96f, GraphicsUnit.Pixel);

    private Bitmap? GetIcon()
    {
        if (_icon == null && _window?.Icon is { } windowIcon)
        {
            using var sized = new Icon(windowIcon, CurrentLayout.Icon.Size);
            _icon = sized.ToBitmap();
        }

        return _icon;
    }

    /// <summary>Shows the icon of the window again, after it has changed.</summary>
    internal void ResetIcon()
    {
        _icon?.Dispose();
        _icon = null;
        Invalidate();
    }

    private void ResetScaledResources()
    {
        _glyphFont?.Dispose();
        _glyphFont = null;

        _settingsGlyphFont?.Dispose();
        _settingsGlyphFont = null;

        _icon?.Dispose();
        _icon = null;
    }

    private void AttachWindow()
    {
        DetachWindow();

        _window = FindForm();
        if (_window == null)
            return;

        _window.Activated += Window_Changed;
        _window.Deactivate += Window_Changed;
        _window.Resize += Window_Changed;
    }

    private void DetachWindow()
    {
        if (_window == null)
            return;

        _window.Activated -= Window_Changed;
        _window.Deactivate -= Window_Changed;
        _window.Resize -= Window_Changed;
        _window = null;
    }

    private void Window_Changed(object? sender, EventArgs e) => Invalidate();
}
