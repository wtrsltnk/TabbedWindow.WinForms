using System;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A dialog in the colours of <see cref="AppPalette"/>. It keeps the standard title bar, but in the
/// colour of the main window's instead of the Windows accent colour (Windows 11; older versions keep theirs).
/// </summary>
public class ThemedDialog : Form
{
    public ThemedDialog()
    {
        BackColor = AppPalette.WindowBack;
        ForeColor = AppPalette.WindowFore;
    }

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
}
