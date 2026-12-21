using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace TabbedWindow.WinForms;

/// <summary>Win32 messages for the group headers and the input of <see cref="ThemedListView"/>.</summary>
internal static class ListViewNative
{
    private const int WM_CONTEXTMENU = 0x007B;
    private const int WM_KEYFIRST = 0x0100;
    private const int WM_KEYLAST = 0x0109;
    private const int WM_MOUSEFIRST = 0x0200;
    private const int WM_MOUSEWHEEL = 0x020A;
    private const int WM_MOUSEHWHEEL = 0x020E;

    /// <summary>WM_NOTIFY as WinForms sends it back to the control it is about.</summary>
    public const int WM_REFLECT_NOTIFY = 0x2000 + 0x004E;

    public const int CDRF_SKIPDEFAULT = 4;

    private const int NM_CUSTOMDRAW = -12;
    private const int CDDS_PREPAINT = 1;
    private const int LVCDI_GROUP = 1;

    private const int LVM_GETGROUPRECT = 0x1000 + 98;
    private const int LVM_GETGROUPINFO = 0x1000 + 149;
    private const int LVGGR_HEADER = 1;
    private const uint LVGF_HEADER = 1;
    private const uint LVGF_STATE = 4;
    private const uint LVGS_COLLAPSED = 1;
    private const uint LVGS_COLLAPSIBLE = 8;
    private const int MaxHeader = 512;

    /// <summary>Whether a message is a key, a click or a mouse move; the mouse wheel is not included.</summary>
    public static bool IsInput(int message)
        => message is WM_CONTEXTMENU
            or (>= WM_KEYFIRST and <= WM_KEYLAST)
            or (>= WM_MOUSEFIRST and < WM_MOUSEHWHEEL and not WM_MOUSEWHEEL);

    /// <summary>Whether a reflected notification asks to paint a group header, and if so of which group.</summary>
    public static bool IsGroupPaint(IntPtr lParam, out IntPtr hdc, out int groupId)
    {
        hdc = IntPtr.Zero;
        groupId = 0;
        if (Marshal.PtrToStructure<NMHDR>(lParam).code != NM_CUSTOMDRAW)
            return false;

        var draw = Marshal.PtrToStructure<NMLVCUSTOMDRAW>(lParam);
        if (draw.dwDrawStage != CDDS_PREPAINT || draw.dwItemType != LVCDI_GROUP)
            return false;

        hdc = draw.hdc;
        groupId = (int)draw.dwItemSpec;
        return true;
    }

    public static Rectangle GroupHeaderBounds(IntPtr listView, int groupId)
    {
        var rect = new RECT { top = LVGGR_HEADER };   // which part to return
        _ = SendMessage(listView, LVM_GETGROUPRECT, groupId, ref rect);
        return Rectangle.FromLTRB(rect.left, rect.top, rect.right, rect.bottom);
    }

    public static (string Header, bool Collapsible, bool Collapsed) GroupInfo(IntPtr listView, int groupId)
    {
        var buffer = Marshal.AllocHGlobal(MaxHeader * sizeof(char));
        try
        {
            Marshal.WriteInt16(buffer, 0);
            var group = new LVGROUP
            {
                cbSize = Marshal.SizeOf<LVGROUP>(),
                mask = LVGF_HEADER | LVGF_STATE,
                pszHeader = buffer,
                cchHeader = MaxHeader,
                stateMask = LVGS_COLLAPSED | LVGS_COLLAPSIBLE,
            };
            _ = SendMessage(listView, LVM_GETGROUPINFO, groupId, ref group);
            var header = group.pszHeader == IntPtr.Zero ? null : Marshal.PtrToStringUni(group.pszHeader);
            return (header ?? string.Empty, (group.state & LVGS_COLLAPSIBLE) != 0, (group.state & LVGS_COLLAPSED) != 0);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left, top, right, bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NMHDR
    {
        public IntPtr hwndFrom;
        public IntPtr idFrom;
        public int code;
    }

    /// <summary>NMLVCUSTOMDRAW up to the item type; the rest is not needed.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NMLVCUSTOMDRAW
    {
        public NMHDR hdr;
        public int dwDrawStage;
        public IntPtr hdc;
        public RECT rc;
        public IntPtr dwItemSpec;
        public uint uItemState;
        public IntPtr lItemlParam;
        public int clrText;
        public int clrTextBk;
        public int iSubItem;
        public int dwItemType;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LVGROUP
    {
        public int cbSize;
        public uint mask;
        public IntPtr pszHeader;
        public int cchHeader;
        public IntPtr pszFooter;
        public int cchFooter;
        public int iGroupId;
        public uint stateMask;
        public uint state;
        public uint uAlign;
        public IntPtr pszSubtitle;
        public int cchSubtitle;
        public IntPtr pszTask;
        public int cchTask;
        public IntPtr pszDescriptionTop;
        public int cchDescriptionTop;
        public IntPtr pszDescriptionBottom;
        public int cchDescriptionBottom;
        public int iTitleImage;
        public int iExtendedImage;
        public int iFirstItem;
        public int cItems;
        public IntPtr pszSubsetTitle;
        public int cchSubsetTitle;
    }

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, ref RECT lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, ref LVGROUP lParam);
}
