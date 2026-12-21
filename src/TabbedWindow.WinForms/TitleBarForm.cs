using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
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
    private WindowPlacement? _pendingPlacement;
    private TabTitleFollower? _titleFollower;
    private bool _loaded;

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

    /// <summary>
    /// The position, size and state of the window, to store and pass to <see cref="RestoreWindowPlacement"/>
    /// the next time. Call it for example in <c>OnFormClosing</c>.
    /// </summary>
    public WindowPlacement CaptureWindowPlacement()
    {
        var bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        var restoresToMaximized = WindowState == FormWindowState.Minimized && IsHandleCreated
            && TitleBarNative.RestoresToMaximized(Handle);
        return new WindowPlacement(bounds.X, bounds.Y, bounds.Width, bounds.Height, WindowState, restoresToMaximized);
    }

    /// <summary>
    /// Puts the window back where it was. Before the window is shown, for example in the constructor,
    /// this waits until it has loaded and is scaled to the DPI. When the title bar would be out of reach,
    /// for example because a screen is gone, the window keeps its default position and size. A window
    /// that was minimized comes back as it was before that. Null does nothing.
    /// </summary>
    public void RestoreWindowPlacement(WindowPlacement? placement)
    {
        if (_loaded)
            ApplyPlacement(placement);
        else
            _pendingPlacement = placement;
    }

    private void ApplyPlacement(WindowPlacement? placement)
    {
        if (placement == null)
            return;

        var titleBar = placement.Bounds with { Height = TitleBar?.Height ?? LogicalToDeviceUnits(32) };
        var minimum = new Size(LogicalToDeviceUnits(100), LogicalToDeviceUnits(15));
        if (WindowPlacement.IsReachable(titleBar, minimum, Screen.AllScreens.Select(screen => screen.WorkingArea)))
        {
            WindowState = FormWindowState.Normal;
            Bounds = placement.Bounds;
            // On a screen with another DPI Windows scaled the window while it moved there.
            if (Bounds != placement.Bounds)
                Bounds = placement.Bounds;
        }

        if (placement.OpensMaximized)
            WindowState = FormWindowState.Maximized;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _loaded = true;
        var placement = _pendingPlacement;
        _pendingPlacement = null;
        if (!DesignMode)
            ApplyPlacement(placement);
    }

    /// <summary>
    /// Uses an embedded .ico file as the icon of the window; WinForms does not use the
    /// <c>ApplicationIcon</c> of the project for that.
    /// </summary>
    /// <param name="assembly">The assembly that contains the resource.</param>
    /// <param name="resourceName">The full name, such as <c>MyApp.App.ico</c>.</param>
    public void LoadIconFromResource(Assembly assembly, string resourceName)
    {
        using var stream = EmbeddedResource.Open(assembly, resourceName);
        Icon = new Icon(stream);
        TitleBar?.ResetIcon();
    }

    /// <summary>
    /// Keeps the title of the window at "tab - app", also when another tab is selected or the tab is
    /// renamed; without tabs it is just the name of the app.
    /// </summary>
    public void FollowSelectedTab(DarkModeTabControl tabs, string appName)
    {
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentNullException.ThrowIfNull(appName);
        _titleFollower?.Dispose();
        _titleFollower = new TabTitleFollower(this, tabs, appName);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _titleFollower?.Dispose();
        base.Dispose(disposing);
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
