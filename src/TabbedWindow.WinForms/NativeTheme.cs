using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>Win32 calls for the dark theme of native controls and window title bars.</summary>
public static class NativeTheme
{
    private const string DarkExplorerTheme = "DarkMode_Explorer";
    private const string DarkItemsViewTheme = "DarkMode_ItemsView";
    private const int LVM_GETHEADER = 0x101F;

    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;

    /// <summary>Makes Windows paint the scroll bars of a native control dark.</summary>
    public static void UseDarkExplorerTheme(IntPtr handle) => _ = SetWindowTheme(handle, DarkExplorerTheme, null);

    /// <summary>
    /// Makes the scroll bars of a control dark: at once when it already has a handle, and again for every
    /// handle it gets later. Does nothing in light mode. Calling it more than once does no harm.
    /// </summary>
    public static void UseDarkScrollBars(this Control control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!AppPalette.Dark)
            return;

        control.HandleCreated -= Control_HandleCreated;
        control.HandleCreated += Control_HandleCreated;
        if (control.IsHandleCreated)
            UseDarkExplorerTheme(control.Handle);

        // A DataGridView has its scroll bars as separate controls.
        foreach (Control child in control.Controls)
        {
            if (child is ScrollBar)
                child.UseDarkScrollBars();
        }
    }

    private static void Control_HandleCreated(object? sender, EventArgs e) => UseDarkExplorerTheme(((Control)sender!).Handle);

    /// <summary>
    /// Dark theme for the column header of a ListView, including the empty part right of the last
    /// column, which <see cref="UseDarkExplorerTheme"/> leaves light. Pass the handle of the ListView.
    /// </summary>
    public static void UseDarkHeaderTheme(IntPtr listViewHandle)
    {
        var header = SendMessage(listViewHandle, LVM_GETHEADER, IntPtr.Zero, IntPtr.Zero);
        if (header != IntPtr.Zero)
            _ = SetWindowTheme(header, DarkItemsViewTheme, null);
    }

    /// <summary>Makes the DWM-drawn title bar and border of a window dark.</summary>
    public static void UseDarkTitleBar(IntPtr handle)
    {
        if (!IsWindows10Build(17763))
            return;

        var attribute = IsWindows10Build(18985)
            ? DWMWA_USE_IMMERSIVE_DARK_MODE
            : DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1;

        var enabled = 1;
        _ = DwmSetWindowAttribute(handle, attribute, ref enabled, sizeof(int));
    }

    /// <summary>
    /// Paints the DWM-drawn title bar and border of a window in the given colours, instead of the
    /// accent colour Windows may use for active windows. Windows 11 only; older versions keep theirs.
    /// </summary>
    public static void SetTitleBarColors(IntPtr handle, Color caption, Color text, Color border)
    {
        if (!IsWindows10Build(22000))
            return;

        var value = ToColorRef(caption);
        _ = DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref value, sizeof(int));
        value = ToColorRef(text);
        _ = DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref value, sizeof(int));
        value = ToColorRef(border);
        _ = DwmSetWindowAttribute(handle, DWMWA_BORDER_COLOR, ref value, sizeof(int));
    }

    /// <summary>A COLORREF: 0x00BBGGRR.</summary>
    private static int ToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);

    private static bool IsWindows10Build(int build)
        => Environment.OSVersion.Version.Major >= 10 && Environment.OSVersion.Version.Build >= build;

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hWnd, string? subAppName, string? subIdList);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
