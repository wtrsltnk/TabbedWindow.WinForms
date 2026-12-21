using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace TabbedWindow.WinForms;

/// <summary>Win32 messages and metrics for the custom title bar of the main window.</summary>
internal static class TitleBarNative
{
    public const int WM_NCCALCSIZE = 0x0083;
    public const int WM_NCHITTEST = 0x0084;

    public const int HTTRANSPARENT = -1;
    public const int HTCLIENT = 1;
    public const int HTCAPTION = 2;
    public const int HTSYSMENU = 3;
    public const int HTTOP = 12;

    private const int WPF_RESTORETOMAXIMIZED = 2;

    private const int SW_RESTORE = 9;

    private const int SM_CYFRAME = 33;
    private const int SM_CXPADDEDBORDER = 92;

    // Offset of rgrc[0].top in NCCALCSIZE_PARAMS (RECT: left, top, right, bottom).
    private const int NcCalcSizeTopOffset = 4;

    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_FRAMECHANGED = 0x0020;

    /// <summary>Screen point from the lParam of a mouse or hit-test message (signed, for multiple monitors).</summary>
    public static Point ScreenPoint(IntPtr lParam)
    {
        var value = lParam.ToInt64();
        return new Point((short)(value & 0xFFFF), (short)((value >> 16) & 0xFFFF));
    }

    public static int ResizeBorder(int dpi) => GetSystemMetricsForDpi(SM_CYFRAME, (uint)dpi);

    public static int MaximizedOverhang(int dpi)
        => GetSystemMetricsForDpi(SM_CYFRAME, (uint)dpi) + GetSystemMetricsForDpi(SM_CXPADDEDBORDER, (uint)dpi);

    public static int ReadProposedTop(IntPtr ncCalcSizeParams) => Marshal.ReadInt32(ncCalcSizeParams, NcCalcSizeTopOffset);

    public static void WriteProposedTop(IntPtr ncCalcSizeParams, int top)
        => Marshal.WriteInt32(ncCalcSizeParams, NcCalcSizeTopOffset, top);

    public static bool IsMaximized(IntPtr handle) => IsZoomed(handle);

    /// <summary>Brings a minimized window back as it was, normal or maximized.</summary>
    public static void Restore(IntPtr handle) => _ = ShowWindow(handle, SW_RESTORE);

    /// <summary>Whether a minimized window becomes maximized when it is restored.</summary>
    public static bool RestoresToMaximized(IntPtr handle)
    {
        var placement = new WINDOWPLACEMENT { length = Marshal.SizeOf<WINDOWPLACEMENT>() };
        return GetWindowPlacement(handle, ref placement) && (placement.flags & WPF_RESTORETOMAXIMIZED) != 0;
    }

    /// <summary>Makes Windows recalculate the non-client area, so WM_NCCALCSIZE applies immediately.</summary>
    public static void RecalculateFrame(IntPtr handle) => _ = SetWindowPos(
        handle, IntPtr.Zero, 0, 0, 0, 0,
        SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);

    [StructLayout(LayoutKind.Sequential)]
    private struct WINDOWPLACEMENT
    {
        public int length;
        public int flags;
        public int showCmd;
        public Point minPosition;
        public Point maxPosition;
        public Rectangle normalPosition;   // left, top, right, bottom; not read
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT placement);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetricsForDpi(int index, uint dpi);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsZoomed(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int command);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
}
