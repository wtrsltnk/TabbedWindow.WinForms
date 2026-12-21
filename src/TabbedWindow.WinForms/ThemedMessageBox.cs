using System;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// <see cref="MessageBox"/> in the colours of the application: the same overloads and results. Esc
/// answers Cancel or No, the text can be selected and Ctrl+C copies it.
/// </summary>
public static class ThemedMessageBox
{
    public static DialogResult Show(string? text)
        => ShowCore(null, text);

    public static DialogResult Show(string? text, string? caption)
        => ShowCore(null, text, caption);

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons)
        => ShowCore(null, text, caption, buttons);

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        => ShowCore(null, text, caption, buttons, icon);

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
        => ShowCore(null, text, caption, buttons, icon, defaultButton);

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options)
        => ShowCore(null, text, caption, buttons, icon, defaultButton, options);

    /// <summary>With a Help button that raises <see cref="Control.HelpRequested"/> on the active form.</summary>
    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, bool displayHelpButton)
    {
        var form = Form.ActiveForm;
        Action<Form>? help = !displayHelpButton ? null : _ =>
        {
            if (form is { IsHandleCreated: true })
                HelpNative.RequestHelp(form.Handle);
        };
        return ShowCore(form, text, caption, buttons, icon, defaultButton, options, help);
    }

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath)
        => ShowCore(null, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath));

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, string keyword)
        => ShowCore(null, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, keyword));

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, HelpNavigator navigator)
        => ShowCore(null, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, navigator));

    public static DialogResult Show(string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, HelpNavigator navigator, object? param)
        => ShowCore(null, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, navigator, param));

    public static DialogResult Show(IWin32Window? owner, string? text)
        => ShowCore(owner, text);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption)
        => ShowCore(owner, text, caption);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons)
        => ShowCore(owner, text, caption, buttons);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        => ShowCore(owner, text, caption, buttons, icon);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton, options);

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath));

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, string keyword)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, keyword));

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, HelpNavigator navigator)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, navigator));

    public static DialogResult Show(IWin32Window? owner, string? text, string? caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton, MessageBoxOptions options, string helpFilePath, HelpNavigator navigator, object? param)
        => ShowCore(owner, text, caption, buttons, icon, defaultButton, options, dialog => Help.ShowHelp(dialog, helpFilePath, navigator, param));

    private static DialogResult ShowCore(
        IWin32Window? owner,
        string? text,
        string? caption = null,
        MessageBoxButtons buttons = MessageBoxButtons.OK,
        MessageBoxIcon icon = MessageBoxIcon.None,
        MessageBoxDefaultButton defaultButton = MessageBoxDefaultButton.Button1,
        MessageBoxOptions options = 0,
        Action<Form>? help = null)
    {
        owner ??= Form.ActiveForm;
        using var dialog = new MessageDialog(owner != null, text, caption, buttons, icon, defaultButton, options, help);
        return dialog.ShowMessage(owner);
    }

    /// <summary>An error without an owner, for a thread other than that of the windows.</summary>
    internal static void ShowErrorWithoutOwner(string text, string caption)
    {
        using var dialog = new MessageDialog(false, text, caption, MessageBoxButtons.OK, MessageBoxIcon.Error);
        dialog.ShowMessage(null);
    }
}
