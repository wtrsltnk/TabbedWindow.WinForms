using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Menu strip that sits in the <see cref="TitleBar"/>. Where there is no menu item, it passes the
/// mouse through to the window, so the window can also be dragged and double-clicked next to the
/// menus. The font follows the title bar.
/// </summary>
public sealed class TitleBarMenuStrip : MenuStrip
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [AllowNull]
    public override Font Font
    {
        get => Parent?.Font ?? base.Font;
        set => base.Font = value;
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);

        if (m.Msg == TitleBarNative.WM_NCHITTEST
            && m.Result == TitleBarNative.HTCLIENT
            && GetItemAt(PointToClient(TitleBarNative.ScreenPoint(m.LParam))) == null)
        {
            m.Result = TitleBarNative.HTTRANSPARENT;
        }
    }
}
