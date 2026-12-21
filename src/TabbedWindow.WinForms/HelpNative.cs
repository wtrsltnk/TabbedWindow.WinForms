using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

internal static class HelpNative
{
    private const int WM_HELP = 0x0053;
    private const int HELPINFO_WINDOW = 1;

    /// <summary>Makes a WinForms window raise its HelpRequested event, as F1 does.</summary>
    public static void RequestHelp(IntPtr window)
    {
        var info = new HELPINFO
        {
            cbSize = Marshal.SizeOf<HELPINFO>(),
            iContextType = HELPINFO_WINDOW,
            hItemHandle = window,
            x = Cursor.Position.X,
            y = Cursor.Position.Y,
        };
        _ = SendMessage(window, WM_HELP, IntPtr.Zero, ref info);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HELPINFO
    {
        public int cbSize;
        public int iContextType;
        public int iCtrlId;
        public IntPtr hItemHandle;
        public IntPtr dwContextId;
        public int x;
        public int y;
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, ref HELPINFO lParam);
}
