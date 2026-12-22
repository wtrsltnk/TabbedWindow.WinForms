using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>Asks for one line of text.</summary>
public static class InputDialog
{
    /// <summary>Shows the dialog and returns the text, or null when the user cancels.</summary>
    /// <param name="owner">The window the dialog belongs to; null for the active one.</param>
    /// <param name="caption">The title of the dialog.</param>
    /// <param name="label">The text above the field.</param>
    /// <param name="initialText">The text to start with; it is selected.</param>
    /// <param name="password">Hides the text, with an eye to show it.</param>
    /// <param name="validate">Returns what is wrong with a text, or null when it is fine. As long as
    /// something is wrong OK shows that below the field and the dialog stays open.</param>
    public static string? Show(
        IWin32Window? owner,
        string caption,
        string label,
        string? initialText = null,
        bool password = false,
        Func<string, string?>? validate = null)
    {
        owner ??= Form.ActiveForm;
        using var dialog = new InputForm(owner != null, caption, label, initialText, password, validate);
        return dialog.ShowDialog(owner) == DialogResult.OK ? dialog.Value : null;
    }
}

/// <summary>The window of <see cref="InputDialog"/>.</summary>
internal sealed class InputForm : FixedDialog
{
    private const int DesignFieldWidth = 360;

    private readonly FlatTextBox _field;
    private readonly Label _error;
    private readonly Func<string, string?>? _validate;

    public InputForm(bool hasOwner, string caption, string label, string? initialText, bool password, Func<string, string?>? validate)
        : base(hasOwner, caption)
    {
        _validate = validate;
        var padding = LogicalToDeviceUnits(DesignPadding);
        var width = LogicalToDeviceUnits(DesignFieldWidth);

        var prompt = new Label
        {
            Text = label,
            UseMnemonic = false,
            AutoSize = true,
            MaximumSize = new Size(width, 0),
            Location = new Point(padding, padding),
        };
        Controls.Add(prompt);

        _field = new FlatTextBox
        {
            Text = initialText ?? string.Empty,
            UseSystemPasswordChar = password,
            ShowPasswordToggle = password,
            Location = new Point(padding, padding + prompt.PreferredHeight + LogicalToDeviceUnits(6)),
            Width = width,
            AccessibleName = label,
        };
        _field.TextBox.AccessibleName = label;
        _field.TextChanged += (_, _) => ShowError(null);
        Controls.Add(_field);

        _error = new Label
        {
            ForeColor = AppPalette.ErrorFore,
            UseMnemonic = false,
            AutoSize = true,
            MaximumSize = new Size(width, 0),
            Visible = false,
        };
        Controls.Add(_error);

        var ok = AddButton(UiText.Ok, DialogResult.None);   // only closes after the check
        ok.Style = FlatButtonStyle.Primary;
        ok.Click += (_, _) => Accept();
        AcceptButton = ok;
        CancelButton = AddButton(UiText.Cancel, DialogResult.Cancel);

        LayoutBelowField();
    }

    public string Value => _field.Text;

    internal string? Error => _error.Text.Length > 0 ? _error.Text : null;

    internal void Accept()
    {
        if (_validate?.Invoke(_field.Text) is { } error)
        {
            ShowError(error);
            _field.Focus();
            _field.SelectAll();
            return;
        }
        DialogResult = DialogResult.OK;
    }

    private void ShowError(string? error)
    {
        if ((error ?? string.Empty) == _error.Text)
            return;
        _error.Text = error ?? string.Empty;
        _error.Visible = error != null;
        LayoutBelowField();
    }

    /// <summary>The window grows with the error, which may take more than one line.</summary>
    private void LayoutBelowField()
    {
        var bottom = _field.Bottom;
        if (Error != null)
        {
            _error.MaximumSize = new Size(_field.Width, 0);
            _error.Location = new Point(_field.Left, _field.Bottom + LogicalToDeviceUnits(6));
            bottom = _error.Top + _error.PreferredHeight;
        }
        LayoutButtons(_field.Right, bottom);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _field.Focus();
        _field.SelectAll();
    }
}
