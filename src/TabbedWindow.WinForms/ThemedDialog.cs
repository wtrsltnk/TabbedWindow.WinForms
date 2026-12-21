using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A dialog in the colours of <see cref="AppPalette"/>. It keeps the standard title bar, but in the
/// colour of the main window's instead of the Windows accent colour (Windows 11; older versions keep theirs).
/// </summary>
public class ThemedDialog : Form
{
    private bool _themed;

    public ThemedDialog()
    {
        BackColor = AppPalette.WindowBack;
        ForeColor = AppPalette.WindowFore;
    }

    /// <summary>
    /// Whether text boxes, lists and trees get the colours of the application and dark scroll bars when
    /// the dialog loads, also the ones added later. A colour the dialog sets itself is kept. Set it
    /// before the dialog is shown.
    /// </summary>
    [DefaultValue(true)]
    public bool ThemeChildControls { get; set; } = true;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // The designer runs the code of a base form; there the window keeps its own title bar.
        if (DesignMode)
            return;

        if (AppPalette.Dark)
            NativeTheme.UseDarkTitleBar(Handle);
        NativeTheme.SetTitleBarColors(Handle, AppPalette.WindowBack, AppPalette.WindowFore, AppPalette.Border);
    }

    protected override void OnLoad(EventArgs e)
    {
        if (ThemeChildControls && !DesignMode && !_themed)
        {
            _themed = true;
            ThemeChildren(this);
        }
        base.OnLoad(e);
    }

    private void ThemeChildren(Control parent)
    {
        parent.ControlAdded += (_, e) =>
        {
            if (e.Control is { } added)
                ThemeControl(added);
        };
        foreach (Control child in parent.Controls)
            ThemeControl(child);
    }

    private void ThemeControl(Control control)
    {
        // The controls of this library colour themselves, and so do the parts of an UpDown or a grid.
        var fromLibrary = control.GetType().Assembly == typeof(ThemedDialog).Assembly && control is not DarkModeTabControl;
        if (fromLibrary || control is UpDownBase or DataGridView)
            return;

        if (control is TextBoxBase or ListControl or ListView or TreeView)
        {
            // The defaults are system colours; anything else was chosen for this dialog.
            if (control.BackColor.IsSystemColor)
                control.BackColor = AppPalette.ListBack;
            if (control.ForeColor.IsSystemColor || control.ForeColor == ForeColor)
                control.ForeColor = AppPalette.ListFore;
            control.UseDarkScrollBars();
            if (control is ListView)
                UseDarkHeader(control);
            return;
        }

        ThemeChildren(control);
    }

    private static void UseDarkHeader(Control listView)
    {
        if (!AppPalette.Dark)
            return;
        listView.HandleCreated += (_, _) => NativeTheme.UseDarkHeaderTheme(listView.Handle);
        if (listView.IsHandleCreated)
            NativeTheme.UseDarkHeaderTheme(listView.Handle);
    }
}
