using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Media;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>The window of <see cref="ThemedMessageBox"/>.</summary>
internal sealed class MessageDialog : FixedDialog
{
    private const int MaxTextWidth = 440;
    private const int IconSize = 32;

    private readonly TextBox _text;
    private readonly DialogResult[] _results;
    private readonly DialogResult _escapeResult;
    private readonly FlatButton _defaultButton;
    private readonly MessageBoxIcon _icon;
    private readonly Font? _iconFont;

    public MessageDialog(
        bool hasOwner,
        string? text,
        string? caption,
        MessageBoxButtons buttons,
        MessageBoxIcon icon = MessageBoxIcon.None,
        MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1,
        MessageBoxOptions options = 0,
        Action<Form>? help = null)
        : base(hasOwner, caption)
    {
        if (options.HasFlag(MessageBoxOptions.RtlReading))
        {
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
        }

        _icon = icon;
        _results = ResultsOf(buttons);
        _escapeResult = EscapeResultOf(buttons);
        ControlBox = _escapeResult != DialogResult.None;   // without an answer for it there is no ✕ either

        var padding = LogicalToDeviceUnits(DesignPadding);
        var left = padding;
        var iconSize = LogicalToDeviceUnits(IconSize);
        if (GlyphOf(icon) is { } glyph)
        {
            _iconFont = new Font("Segoe MDL2 Assets", iconSize * 0.875f, GraphicsUnit.Pixel);
            Controls.Add(new Label
            {
                Text = glyph.Text,
                Font = _iconFont,
                ForeColor = glyph.Color,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds = new Rectangle(left, padding, iconSize + LogicalToDeviceUnits(4), iconSize + LogicalToDeviceUnits(4)),
            });
            left += iconSize + padding;
        }

        // The edit control only breaks lines at \r\n.
        var message = (text ?? string.Empty).ReplaceLineEndings("\r\n");
        var size = TextRenderer.MeasureText(message, Font, new Size(LogicalToDeviceUnits(MaxTextWidth), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
        var maxHeight = Screen.FromPoint(Cursor.Position).WorkingArea.Height * 6 / 10;
        var scrolls = size.Height > maxHeight;
        _text = new TextBox
        {
            Text = message,
            Multiline = true,
            ReadOnly = true,
            TabStop = false,
            BorderStyle = BorderStyle.None,
            BackColor = AppPalette.WindowBack,
            ForeColor = AppPalette.WindowFore,
            ScrollBars = scrolls ? ScrollBars.Vertical : ScrollBars.None,
            TextAlign = options.HasFlag(MessageBoxOptions.RightAlign) ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Size = new Size(
                size.Width + LogicalToDeviceUnits(8) + (scrolls ? SystemInformation.VerticalScrollBarWidth : 0),
                Math.Min(size.Height, maxHeight) + LogicalToDeviceUnits(2)),
        };
        _text.UseDarkScrollBars();
        // A short text sits in the middle next to the icon.
        var textTop = padding + (_iconFont != null ? Math.Max(0, (iconSize - _text.Height) / 2) : 0);
        _text.Location = new Point(left, textTop);
        Controls.Add(_text);

        foreach (var result in _results)
            AddButton(TextOf(result, buttons), result);
        var answers = Buttons.ToArray();
        if (help != null)
            AddButton(UiText.Help, DialogResult.None).Click += (_, _) => help(this);

        var index = (int)defaultButton >> 8;
        _defaultButton = Buttons[index < Buttons.Count ? index : 0];
        _defaultButton.Style = FlatButtonStyle.Primary;
        AcceptButton = _defaultButton;
        CancelButton = answers.FirstOrDefault(button => button.DialogResult == _escapeResult);
        ActiveControl = _defaultButton;

        var contentBottom = Math.Max(_text.Bottom, _iconFont != null ? padding + iconSize : 0);
        LayoutButtons(_text.Right, contentBottom);
    }

    public DialogResult ShowMessage(IWin32Window? owner)
    {
        var result = ShowDialog(owner);
        // The ✕ gives Cancel, also when there is no such button.
        return _results.Contains(result) ? result : _escapeResult;
    }

    internal static DialogResult[] ResultsOf(MessageBoxButtons buttons) => buttons switch
    {
        MessageBoxButtons.OK => [DialogResult.OK],
        MessageBoxButtons.OKCancel => [DialogResult.OK, DialogResult.Cancel],
        MessageBoxButtons.AbortRetryIgnore => [DialogResult.Abort, DialogResult.Retry, DialogResult.Ignore],
        MessageBoxButtons.YesNoCancel => [DialogResult.Yes, DialogResult.No, DialogResult.Cancel],
        MessageBoxButtons.YesNo => [DialogResult.Yes, DialogResult.No],
        MessageBoxButtons.RetryCancel => [DialogResult.Retry, DialogResult.Cancel],
        MessageBoxButtons.CancelTryContinue => [DialogResult.Cancel, DialogResult.TryAgain, DialogResult.Continue],
        _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, null),
    };

    /// <summary>The answer Esc and the ✕ give; None when neither does anything.</summary>
    internal static DialogResult EscapeResultOf(MessageBoxButtons buttons)
    {
        var results = ResultsOf(buttons);
        return results.Contains(DialogResult.Cancel) ? DialogResult.Cancel
            : buttons == MessageBoxButtons.YesNo ? DialogResult.No
            : buttons == MessageBoxButtons.OK ? DialogResult.OK
            : DialogResult.None;
    }

    private static string TextOf(DialogResult result, MessageBoxButtons buttons) => result switch
    {
        DialogResult.OK => UiText.Ok,
        DialogResult.Cancel => UiText.Cancel,
        DialogResult.Abort => UiText.Abort,
        DialogResult.Retry => UiText.Retry,
        DialogResult.Ignore => UiText.Ignore,
        DialogResult.Yes => UiText.Yes,
        DialogResult.No => UiText.No,
        DialogResult.TryAgain => UiText.TryAgain,
        DialogResult.Continue => UiText.Continue,
        _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, null),
    };

    private static (string Text, Color Color)? GlyphOf(MessageBoxIcon icon) => icon switch
    {
        MessageBoxIcon.Error => ("\uEA39", AppPalette.DangerFore),
        MessageBoxIcon.Warning => ("\uE7BA", AppPalette.WarningFore),
        MessageBoxIcon.Information => ("\uE946", AppPalette.LinkFore),
        MessageBoxIcon.Question => ("\uE9CE", AppPalette.LinkFore),
        _ => null,
    };

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _defaultButton.Focus();

        // The sound MessageBox makes.
        var sound = _icon switch
        {
            MessageBoxIcon.Error => SystemSounds.Hand,
            MessageBoxIcon.Warning => SystemSounds.Exclamation,
            MessageBoxIcon.Information => SystemSounds.Asterisk,
            MessageBoxIcon.Question => SystemSounds.Question,
            _ => SystemSounds.Beep,
        };
        sound.Play();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Alt+F4 while the question has no answer that stands for closing.
        if (e.CloseReason == CloseReason.UserClosing && _escapeResult == DialogResult.None && !_results.Contains(DialogResult))
            e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        // A selection is copied by the text box itself.
        if (keyData == (Keys.Control | Keys.C) && _text.SelectionLength == 0 && _text.TextLength > 0)
        {
            try
            {
                Clipboard.SetText(_text.Text);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                // Another program has the clipboard open.
            }
            return true;
        }
        if (keyData == (Keys.Control | Keys.C) && !_text.Focused)
        {
            _text.Copy();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _iconFont?.Dispose();
    }
}
