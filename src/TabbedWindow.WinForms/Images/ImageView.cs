using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Shows one image: fitted or zoomed, panned by dragging, and animated GIFs play. The mouse wheel and
/// Ctrl+plus/minus zoom, Ctrl+0 fits, Ctrl+1 and a double-click show 100%. The view does no I/O: the
/// application sets <see cref="Image"/>, which stays its own, and the arrow keys only raise
/// <see cref="StepRequested"/>.
/// </summary>
public sealed class ImageView : Control
{
    private Image? _image;
    private ImageViewColors _colors = AppPalette.Dark ? ImageViewColors.Dark : ImageViewColors.Light;
    private ImageFitMode _fitMode = ImageFitMode.Fit;
    private float _zoom = ImageZoom.Default;
    private string? _message;
    private Point _pan;
    private bool _animating;

    private bool _panning;
    private Point _panDownAt;
    private Point _panDownOffset;

    public ImageView()
    {
        SetStyle(
            ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw
            | ControlStyles.Selectable,
            true);

        TabStop = true;
        BackColor = _colors.Background;
    }

    /// <summary>Raised when <see cref="Zoom"/> or <see cref="FitMode"/> changes, also when a fitted image gets another size.</summary>
    public event EventHandler? ZoomChanged;

    /// <summary>Asks for the previous or next image, after the left or right arrow key.</summary>
    public event EventHandler<ImageStepEventArgs>? StepRequested;

    /// <summary>
    /// The image, or null for none. Setting it centres the image and fits it again. The view does not
    /// take it over: the application disposes it, after it has set another one or null here.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Image
    {
        get => _image;
        set
        {
            if (ReferenceEquals(_image, value))
            {
                return;
            }

            StopAnimation();
            _image = value;
            _pan = Point.Empty;
            _fitMode = ImageFitMode.Fit;
            _zoom = ImageZoom.Default;
            StartAnimationIfNeeded();
            UpdateCursor();
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The size of <see cref="Image"/> in pixels, or <see cref="Size.Empty"/>.</summary>
    [Browsable(false)]
    public Size ImageSize => _image?.Size ?? Size.Empty;

    /// <summary>How the image is put on the area; fitted by default.</summary>
    [DefaultValue(ImageFitMode.Fit)]
    public ImageFitMode FitMode
    {
        get => _fitMode;
        set
        {
            if (_fitMode == value)
            {
                return;
            }

            _fitMode = value;
            _pan = Point.Empty;
            UpdateCursor();
            Invalidate();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// The zoom, limited by <see cref="ImageZoom.Clamp"/>. Setting it switches to
    /// <see cref="ImageFitMode.Manual"/>. While fitted it returns the factor of the fit, so a status
    /// bar can show the same value in both modes.
    /// </summary>
    [DefaultValue(ImageZoom.Default)]
    public float Zoom
    {
        get => _fitMode == ImageFitMode.Fit ? ImageViewLayout.FitScale(ImageSize, ClientSize) : _zoom;
        set => SetZoom(value, new Point(ClientSize.Width / 2, ClientSize.Height / 2));
    }

    /// <summary>
    /// A line in the middle of the area, such as "Loading…", or why a file cannot be shown. Null or
    /// empty shows nothing.
    /// </summary>
    [DefaultValue(null)]
    public string? Message
    {
        get => _message;
        set
        {
            if (_message == value)
            {
                return;
            }

            _message = value;
            Invalidate();
        }
    }

    /// <summary>The colours; <see cref="ImageViewColors.Dark"/> or <see cref="ImageViewColors.Light"/> after the colour mode of the application.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ImageViewColors Colors
    {
        get => _colors;
        set
        {
            _colors = value ?? throw new ArgumentNullException(nameof(value));
            BackColor = _colors.Background;
            Invalidate();
        }
    }

    /// <summary>Fits the image in the area again.</summary>
    public void FitToWindow() => FitMode = ImageFitMode.Fit;

    /// <summary>Shows the image at 100%, centred.</summary>
    public void ZoomToActualSize()
    {
        _fitMode = ImageFitMode.Manual;
        _zoom = ImageZoom.Default;
        _pan = Point.Empty;
        UpdateCursor();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Where the image is drawn now; empty without an image.</summary>
    public Rectangle GetImageBounds() => ImageViewLayout.Destination(ImageSize, ClientSize, Zoom, _pan);

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(_colors.Background);

        Rectangle destination = GetImageBounds();
        if (_image is null || destination.IsEmpty)
        {
            PaintMessage(e.Graphics);
            return;
        }

        if (_animating)
        {
            // Moves the image to the frame of this moment; without it a GIF stays on its first frame.
            ImageAnimator.UpdateFrames(_image);
        }

        e.Graphics.InterpolationMode = ImageViewLayout.InterpolationFor(Zoom);
        e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;

        // With the default wrap mode GDI+ interpolates with pixels from outside the image, and a
        // zoomed image gets a half transparent edge.
        using var attributes = new ImageAttributes();
        attributes.SetWrapMode(WrapMode.TileFlipXY);
        e.Graphics.DrawImage(_image, destination, 0, 0, _image.Width, _image.Height, GraphicsUnit.Pixel, attributes);

        e.Graphics.PixelOffsetMode = PixelOffsetMode.Default;
        using var pen = new Pen(_colors.Border);
        e.Graphics.DrawRectangle(pen, destination.X, destination.Y, destination.Width - 1, destination.Height - 1);

        PaintMessage(e.Graphics);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);

        // The pan of the old size could show background at the new one.
        _pan = ImageViewLayout.ClampPan(ImageSize, ClientSize, Zoom, _pan);
        UpdateCursor();

        if (_fitMode == ImageFitMode.Fit)
        {
            ZoomChanged?.Invoke(this, EventArgs.Empty);   // the fit has moved with the size
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();

        if (e.Button != MouseButtons.Left || !CanPan())
        {
            return;
        }

        _panning = true;
        _panDownAt = e.Location;
        _panDownOffset = _pan;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (!_panning)
        {
            return;
        }

        var wanted = new Point(_panDownOffset.X + (e.X - _panDownAt.X), _panDownOffset.Y + (e.Y - _panDownAt.Y));
        Point clamped = ImageViewLayout.ClampPan(ImageSize, ClientSize, Zoom, wanted);
        if (clamped != _pan)
        {
            _pan = clamped;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_panning)
        {
            _panning = false;
            Capture = false;
        }
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        _panning = false;   // for example after Alt+Tab while dragging
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);

        if (e.Button != MouseButtons.Left || _image is null)
        {
            return;
        }

        if (_fitMode == ImageFitMode.Fit)
        {
            ZoomToActualSize();
        }
        else
        {
            FitToWindow();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);

        if (_image is null || e.Delta == 0)
        {
            return;
        }

        SetZoom(ImageZoom.Step(Zoom, Math.Sign(e.Delta)), e.Location);
    }

    /// <summary>The left and right arrow keys step through the images; without this the container takes them to move the focus.</summary>
    protected override bool IsInputKey(Keys keyData)
        => (keyData & Keys.Modifiers) == Keys.None && (keyData & Keys.KeyCode) is Keys.Left or Keys.Right
           || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Control)
        {
            OnControlKeyDown(e);
            return;
        }

        int direction = e.KeyCode switch
        {
            Keys.Left => -1,
            Keys.Right => 1,
            _ => 0,
        };

        if (direction != 0 && !e.Alt && !e.Shift)
        {
            StepRequested?.Invoke(this, new ImageStepEventArgs(direction));
            e.Handled = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Otherwise the animator holds on to the image and keeps running after the tab has closed.
            StopAnimation();
        }

        base.Dispose(disposing);
    }

    private void OnControlKeyDown(KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.D0:
            case Keys.NumPad0:
                FitToWindow();
                e.Handled = true;
                break;
            case Keys.D1:
            case Keys.NumPad1:
                ZoomToActualSize();
                e.Handled = true;
                break;
            case Keys.Add:
            case Keys.Oemplus:
                Zoom = ImageZoom.Step(Zoom, 1);
                e.Handled = true;
                break;
            case Keys.Subtract:
            case Keys.OemMinus:
                Zoom = ImageZoom.Step(Zoom, -1);
                e.Handled = true;
                break;
        }
    }

    /// <summary>Sets the zoom and keeps the image pixel under <paramref name="anchor"/> in its place.</summary>
    private void SetZoom(float value, Point anchor)
    {
        float wanted = ImageZoom.Clamp(value);
        float current = Zoom;

        if (_fitMode == ImageFitMode.Manual && Math.Abs(current - wanted) < 0.0001f)
        {
            return;
        }

        _pan = ImageViewLayout.PanForZoomAt(ImageSize, ClientSize, current, wanted, _pan, anchor);
        _fitMode = ImageFitMode.Manual;
        _zoom = wanted;

        UpdateCursor();
        Invalidate();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool CanPan()
    {
        if (_image is null)
        {
            return false;
        }

        Size scaled = ImageViewLayout.Scaled(ImageSize, Zoom);
        return scaled.Width > ClientSize.Width || scaled.Height > ClientSize.Height;
    }

    private void UpdateCursor() => Cursor = CanPan() ? Cursors.SizeAll : Cursors.Default;

    private void PaintMessage(Graphics graphics)
    {
        if (string.IsNullOrEmpty(_message))
        {
            return;
        }

        TextRenderer.DrawText(graphics, _message, Font, ClientRectangle, _colors.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
    }

    private void StartAnimationIfNeeded()
    {
        if (_image is not null && ImageAnimator.CanAnimate(_image))
        {
            ImageAnimator.Animate(_image, OnFrameChanged);
            _animating = true;
        }
    }

    private void StopAnimation()
    {
        if (!_animating)
        {
            return;
        }

        _animating = false;
        if (_image is not null)
        {
            ImageAnimator.StopAnimate(_image, OnFrameChanged);
        }
    }

    /// <summary>The animator reports a new frame on its own thread; the painting has to happen on the UI thread.</summary>
    private void OnFrameChanged(object? sender, EventArgs e)
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        try
        {
            BeginInvoke(Invalidate);
        }
        catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
        {
            // The view closed between the check and the call; the frame is worth nothing now.
        }
    }
}
