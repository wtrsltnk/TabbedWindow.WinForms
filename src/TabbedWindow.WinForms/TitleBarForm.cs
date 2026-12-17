using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A main window without the standard caption: <see cref="WinForms.TitleBar"/> takes over that role,
/// with the menu in it. The top edge stays resizable, and dragging or double-clicking the title bar
/// behaves as on a normal caption,
/// as does clicking (system menu) or double-clicking (close) the window icon. Derive the main form from this class and call
/// <see cref="InstallTitleBar"/> after <c>InitializeComponent</c>.
/// </summary>
public class TitleBarForm : Form
{
    /// <summary>The custom title bar; null until <see cref="InstallTitleBar"/> is called.</summary>
    protected TitleBar? TitleBar { get; private set; }

    /// <summary>
    /// Moves the menu strip into a custom title bar and themes it and the window. Call once, after
    /// <c>InitializeComponent</c> and after adding other controls docked at the top.
    /// </summary>
    protected void InstallTitleBar(TitleBarMenuStrip menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        if (TitleBar != null)
            throw new InvalidOperationException("The title bar is already installed.");

        SuspendLayout();

        BackColor = AppPalette.WindowBack;

        Controls.Remove(menu);
        menu.Dock = DockStyle.None;
        menu.AutoSize = true;
        menu.GripStyle = ToolStripGripStyle.Hidden;
        menu.Renderer = new AppMenuRenderer();
        menu.BackColor = AppPalette.WindowBack;
        menu.ForeColor = AppPalette.WindowFore;

        TitleBar = new TitleBar { Name = "titleBar" };
        TitleBar.Controls.Add(menu);
        Controls.Add(TitleBar);   // added last, so docked first at the top

        ResumeLayout(true);
    }

    /// <summary>
    /// Brings the window back when it is minimized, as it was before: normal or maximized. Setting
    /// <see cref="Form.WindowState"/> to <see cref="FormWindowState.Normal"/> loses the latter.
    /// </summary>
    public void RestoreFromMinimized()
    {
        if (WindowState == FormWindowState.Minimized)
            TitleBarNative.Restore(Handle);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // The designer runs the code of a base form; there the window keeps its standard caption.
        if (DesignMode)
            return;

        TitleBarNative.RecalculateFrame(Handle);
        if (AppPalette.Dark)
            NativeTheme.UseDarkTitleBar(Handle);
    }

    protected override void WndProc(ref Message m)
    {
        if (DesignMode)
        {
            base.WndProc(ref m);
            return;
        }

        switch (m.Msg)
        {
            case TitleBarNative.WM_NCCALCSIZE when m.WParam != IntPtr.Zero:
                RemoveCaptionFromFrame(ref m);
                return;

            case TitleBarNative.WM_NCHITTEST:
                base.WndProc(ref m);
                if (m.Result == TitleBarNative.HTCLIENT)
                    m.Result = HitTestTitleBar(PointToClient(TitleBarNative.ScreenPoint(m.LParam)));
                return;

            default:
                base.WndProc(ref m);
                return;
        }
    }

    /// <summary>Lets Windows compute the borders, but restores the top so no caption remains.</summary>
    private void RemoveCaptionFromFrame(ref Message m)
    {
        var top = TitleBarNative.ReadProposedTop(m.LParam);

        base.WndProc(ref m);

        // A maximized window hangs its border outside the screen; without this margin the title bar
        // would be cut off at the top.
        var overhang = TitleBarNative.IsMaximized(Handle) ? TitleBarNative.MaximizedOverhang(DeviceDpi) : 0;

        TitleBarNative.WriteProposedTop(m.LParam, top + overhang);
    }

    private IntPtr HitTestTitleBar(Point point)
    {
        if (!TitleBarNative.IsMaximized(Handle) && point.Y < TitleBarNative.ResizeBorder(DeviceDpi))
            return TitleBarNative.HTTOP;

        if (TitleBar == null || !TitleBar.Bounds.Contains(point))
            return TitleBarNative.HTCLIENT;

        // Windows opens the system menu on a click there, and closes the window on a double-click.
        return ControlBox && TitleBar.IconBounds.Contains(point.X - TitleBar.Left, point.Y - TitleBar.Top)
            ? TitleBarNative.HTSYSMENU
            : TitleBarNative.HTCAPTION;
    }
}
