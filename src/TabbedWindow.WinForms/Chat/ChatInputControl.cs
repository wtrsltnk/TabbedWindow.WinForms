using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// The input of a chat: a rounded card with a text box that grows with its text, and a send button
/// that becomes a stop button while an answer is being generated. Enter sends, Shift+Enter starts a
/// new line. With <see cref="AllowImages"/> images can be attached, also by pasting them.
/// Docked at the top or bottom it sets its own height; otherwise see <see cref="PreferredHeight"/>.
/// </summary>
public sealed class ChatInputControl : UserControl
{
    /// <summary>With more lines the text scrolls.</summary>
    private const int MaxLines = 8;

    private const string AddGlyph = "";
    private const string SendGlyph = "";   // arrow up
    private const string StopGlyph = "";

    private static readonly string[] ImageExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".webp"];
    private static readonly Color CardBack = AppPalette.Dark ? AppPalette.WindowBack : AppPalette.ListBack;

    private readonly TextBox _input;
    private readonly RoundIconButton _addButton;
    private readonly RoundIconButton _sendButton;
    private readonly FlatButton _imagesButton;
    private readonly ContextMenuStrip _imagesMenu = new() { Renderer = new AppMenuRenderer() };

    private readonly List<string> _images = [];
    private readonly HashSet<string> _pastedImages = [];   // files of our own, until they are sent
    private Rectangle _card;
    private bool _allowImages;
    private bool _generating;
    private bool _inLayout;

    public ChatInputControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

        _input = new TextBox
        {
            Multiline = true,
            AcceptsReturn = true,
            BorderStyle = BorderStyle.None,
            BackColor = CardBack,
            ForeColor = AppPalette.WindowFore,
            PlaceholderText = "Send a message…",
        };
        _addButton = new RoundIconButton { Glyph = AddGlyph, BackColor = CardBack, AccessibleName = "Add images", Visible = false };
        _sendButton = new RoundIconButton { Glyph = SendGlyph, BackColor = CardBack, AccessibleName = "Send", Enabled = false };
        _imagesButton = new FlatButton { BackColor = AppPalette.Hover, ForeColor = AppPalette.WindowFore, TabStop = false, Visible = false };
        _imagesButton.FlatAppearance.MouseOverBackColor = AppPalette.ButtonPressed;

        _input.TextChanged += (_, _) =>
        {
            OnTextChanged(EventArgs.Empty);
            UpdateLayout();
        };
        _input.KeyDown += Input_KeyDown;
        _addButton.Click += (_, _) => ChooseImages();
        _sendButton.Click += (_, _) =>
        {
            if (_generating)
                StopRequested?.Invoke(this, EventArgs.Empty);
            else
                Submit();
        };
        _imagesButton.Click += (_, _) => ShowImagesMenu();

        Controls.AddRange([_input, _addButton, _sendButton, _imagesButton]);
        Cursor = Cursors.IBeam;   // the whole card reads as one text box
        Font = new Font("Segoe UI", 11F);
        Padding = new Padding(8);
        Size = new Size(600, 100);
    }

    /// <summary>The user sent a message; the input is already empty again.</summary>
    public event EventHandler<ChatInputEventArgs>? MessageSubmitted;

    /// <summary>The stop button was clicked while <see cref="Generating"/>.</summary>
    public event EventHandler? StopRequested;

    public event EventHandler? PreferredHeightChanged;

    /// <summary>The height that fits the text, for when something else decides the height of this control.</summary>
    [Browsable(false)]
    public int PreferredHeight { get; private set; }

    /// <summary>The text that has not been sent yet.</summary>
    [AllowNull]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public override string Text
    {
        get => _input.Text;
        set => _input.Text = value;
    }

    /// <summary>Shown while the input is empty.</summary>
    [DefaultValue("Send a message…")]
    public string PlaceholderText
    {
        get => _input.PlaceholderText;
        set => _input.PlaceholderText = value;
    }

    /// <summary>Whether images can be attached. Turning it off removes those not sent yet.</summary>
    [DefaultValue(false)]
    public bool AllowImages
    {
        get => _allowImages;
        set
        {
            _allowImages = value;
            _addButton.Visible = value;
            if (!value)
                RemoveImages([.. _images]);
            UpdateLayout();
        }
    }

    /// <summary>
    /// Set this while an answer is being generated: the send button becomes a stop button. The next
    /// message can be typed meanwhile, but not sent.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Generating
    {
        get => _generating;
        set
        {
            _generating = value;
            _sendButton.Glyph = value ? StopGlyph : SendGlyph;
            _sendButton.AccessibleName = value ? "Stop" : "Send";
            UpdateSendButton();
        }
    }

    /// <summary>Puts the caret in the text.</summary>
    public void FocusInput() => _input.Focus();

    /// <summary>Sends the message, as Enter does; nothing happens without one or while <see cref="Generating"/>.</summary>
    public void Submit()
    {
        var text = _input.Text.Trim();
        if (_generating || (text.Length == 0 && _images.Count == 0))
            return;

        var message = new ChatInputEventArgs(text, [.. _images]);
        _images.Clear();
        _pastedImages.Clear();   // the app's now
        _input.Clear();
        UpdateLayout();
        MessageSubmitted?.Invoke(this, message);
    }

    private void Input_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter || e.Shift)
            return;

        e.SuppressKeyPress = true;
        Submit();
    }

    private void UpdateSendButton()
        => _sendButton.Enabled = _generating || _images.Count > 0 || !string.IsNullOrWhiteSpace(_input.Text);

    // ---------------------------------------------------------------- layout

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        UpdateLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateLayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateLayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateLayout();
    }

    private void UpdateLayout()
    {
        if (_inLayout || !IsHandleCreated)
            return;

        _inLayout = true;
        try
        {
            LayoutCard();
        }
        finally
        {
            _inLayout = false;
        }

        UpdateSendButton();
    }

    /// <summary>From top to bottom: the attached images, the text, and the row with the buttons.</summary>
    private void LayoutCard()
    {
        var sidePadding = LogicalToDeviceUnits(16);
        var topPadding = LogicalToDeviceUnits(12);
        var gap = LogicalToDeviceUnits(8);
        var buttonInset = LogicalToDeviceUnits(4);   // the icon, not its circle, lines up with the text

        var cardWidth = ClientSize.Width - Padding.Horizontal;
        var left = Padding.Left + sidePadding;
        var width = cardWidth - 2 * sidePadding;
        if (width <= 0)
            return;

        var lineHeight = _input.Font.Height;
        var buttonSize = Math.Max(LogicalToDeviceUnits(30), lineHeight + LogicalToDeviceUnits(10));
        var y = Padding.Top + topPadding;

        _imagesButton.Visible = _images.Count > 0;
        if (_images.Count > 0)
        {
            _imagesButton.Text = _images.Count == 1 ? Path.GetFileName(_images[0]) : $"{_images.Count} images";
            var textWidth = TextRenderer.MeasureText(_imagesButton.Text, _imagesButton.Font).Width;
            _imagesButton.SetBounds(left, y, Math.Min(width, textWidth + 2 * gap), lineHeight + gap);
            y += _imagesButton.Height + gap;
        }

        // The text box itself knows best how its text wraps, but only at its final width.
        _input.SetBounds(left, y, width, 0, BoundsSpecified.Location | BoundsSpecified.Width);
        var lines = _input.IsHandleCreated ? _input.GetLineFromCharIndex(_input.TextLength) + 1 : 1;
        var scrollBars = lines > MaxLines ? ScrollBars.Vertical : ScrollBars.None;
        _input.Height = Math.Min(lines, MaxLines) * lineHeight + LogicalToDeviceUnits(4);
        if (_input.ScrollBars != scrollBars)
        {
            _input.ScrollBars = scrollBars;   // makes a new window, which shows the top
            _input.ScrollToCaret();
        }
        y += _input.Height + gap;

        _addButton.SetBounds(left - buttonInset, y, buttonSize, buttonSize);
        _sendButton.SetBounds(left + width + buttonInset - buttonSize, y, buttonSize, buttonSize);
        y += buttonSize + topPadding;

        _card = new Rectangle(Padding.Left, Padding.Top, cardWidth, y - Padding.Top);
        Invalidate();

        var height = y + Padding.Bottom;
        if (Dock is DockStyle.Top or DockStyle.Bottom)
            Height = height;
        if (height != PreferredHeight)
        {
            PreferredHeight = height;
            PreferredHeightChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_card.Width <= 1 || _card.Height <= 1)
            return;

        var diameter = LogicalToDeviceUnits(20);
        var card = new Rectangle(_card.X, _card.Y, _card.Width - 1, _card.Height - 1);
        using var path = new GraphicsPath();
        path.AddArc(card.X, card.Y, diameter, diameter, 180, 90);
        path.AddArc(card.Right - diameter, card.Y, diameter, diameter, 270, 90);
        path.AddArc(card.Right - diameter, card.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(card.X, card.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(CardBack);
        using var border = new Pen(AppPalette.Border);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(border, path);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        FocusInput();
    }

    // ---------------------------------------------------------------- images

    private void ChooseImages()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Add images",
            Filter = $"Images|{string.Join(';', ImageExtensions.Select(extension => "*" + extension))}",
            Multiselect = true,
        };
        if (dialog.ShowDialog(FindForm()) == DialogResult.OK)
            AddImages(dialog.FileNames);
        FocusInput();
    }

    private void AddImages(IEnumerable<string> paths)
    {
        _images.AddRange(paths.Except(_images, StringComparer.OrdinalIgnoreCase).ToList());
        UpdateLayout();
    }

    private void RemoveImages(IReadOnlyList<string> paths)
    {
        foreach (var path in paths)
        {
            _images.Remove(path);
            if (_pastedImages.Remove(path))
                DeletePastedImage(path);
        }
        UpdateLayout();
    }

    /// <summary>The attached images, each to be removed with a click.</summary>
    private void ShowImagesMenu()
    {
        _imagesMenu.Items.Clear();
        foreach (var path in _images)
            _imagesMenu.Items.Add($"Remove {Path.GetFileName(path)}", null, (_, _) => RemoveImages([path]));
        if (_images.Count > 1)
        {
            _imagesMenu.Items.Add(new ToolStripSeparator());
            _imagesMenu.Items.Add("Remove all", null, (_, _) => RemoveImages([.. _images]));
        }
        _imagesMenu.Show(_imagesButton, new Point(0, _imagesButton.Height));
    }

    /// <summary>Ctrl+V with images on the clipboard attaches them; text is pasted as always.</summary>
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => (_allowImages && keyData == (Keys.Control | Keys.V) && TryPasteImages()) || base.ProcessCmdKey(ref msg, keyData);

    private bool TryPasteImages()
    {
        try
        {
            // Text from e.g. Word or Excel comes with a picture of it.
            if (Clipboard.ContainsText())
                return false;

            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList().Cast<string>()
                    .Where(path => ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
                    .ToList();
                AddImages(files);
                return files.Count > 0;
            }

            if (Clipboard.GetImage() is not { } image)
                return false;

            using (image)
            {
                var folder = Path.Combine(Path.GetTempPath(), "TabbedWindow.WinForms");
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, $"pasted-{Guid.NewGuid():N}.png");
                image.Save(path, ImageFormat.Png);
                _pastedImages.Add(path);
                AddImages([path]);
            }
            return true;
        }
        catch (Exception ex) when (ex is ExternalException or IOException or UnauthorizedAccessException)
        {
            return false;   // the clipboard is in use by another app, or the image cannot be saved
        }
    }

    private static void DeletePastedImage(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // It stays in the temp folder.
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var path in _pastedImages)
                DeletePastedImage(path);
            _pastedImages.Clear();
            _imagesMenu.Dispose();
        }
        base.Dispose(disposing);
    }
}
