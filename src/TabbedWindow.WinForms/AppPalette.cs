using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Colours of the window chrome (title bar, menus, tabs), derived from the active WinForms colour
/// mode.
/// </summary>
public static class AppPalette
{
    // Read once: the application must call Application.SetColorMode before it creates its first window.
#pragma warning disable SYSLIB5002 // IsDarkModeEnabled is marked experimental
    public static readonly bool Dark = Application.IsDarkModeEnabled;
#pragma warning restore SYSLIB5002

    public static readonly Color WindowBack = Dark ? Color.FromArgb(45, 45, 48) : Color.FromArgb(240, 240, 240);
    public static readonly Color WindowFore = Dark ? Color.White : Color.Black;
    public static readonly Color MutedFore = Color.FromArgb(150, 150, 150);
    public static readonly Color MenuStripBack = Dark ? Color.FromArgb(29, 33, 36) : Color.FromArgb(243, 243, 243);
    public static readonly Color Border = Dark ? Color.FromArgb(61, 61, 61) : Color.FromArgb(204, 204, 204);
    public static readonly Color Hover = Dark ? Color.FromArgb(66, 66, 66) : Color.FromArgb(229, 229, 229);
    public static readonly Color ButtonBack = Dark ? Color.FromArgb(29, 33, 36) : Color.FromArgb(225, 225, 225);
    public static readonly Color ButtonPressed = Dark ? Color.FromArgb(84, 84, 84) : Color.FromArgb(204, 204, 204);
    public static readonly Color DropDownBack = Dark ? Color.FromArgb(46, 46, 46) : Color.FromArgb(249, 249, 249);
    public static readonly Color ListBack = Dark ? Color.FromArgb(32, 32, 32) : SystemColors.Window;
    public static readonly Color ListFore = Dark ? Color.FromArgb(240, 240, 240) : SystemColors.WindowText;
    public static readonly Color SelectionBack = Dark ? Color.FromArgb(38, 79, 120) : Color.FromArgb(204, 232, 255);

    // Lists and input fields drawn by the application itself.
    public static readonly Color HeaderBack = Dark ? Color.FromArgb(29, 33, 36) : Color.FromArgb(243, 243, 243);
    public static readonly Color HeaderFore = Dark ? Color.FromArgb(200, 200, 200) : Color.FromArgb(70, 70, 70);
    public static readonly Color RowHover = Dark ? Color.FromArgb(44, 44, 48) : Color.FromArgb(229, 243, 255);
    /// <summary>The same as <see cref="SelectionBack"/>.</summary>
    public static readonly Color RowSelected = SelectionBack;
    /// <summary>A selected row while the list does not have the focus.</summary>
    public static readonly Color RowSelectedInactive = Dark ? Color.FromArgb(58, 58, 62) : Color.FromArgb(225, 225, 225);
    public static readonly Color InputBorder = Dark ? Color.FromArgb(80, 80, 80) : Color.FromArgb(180, 180, 180);
    public static readonly Color InputFocusBorder = Color.FromArgb(0, 120, 212);

    // Text with a meaning.
    public static readonly Color ErrorFore = Dark ? Color.FromArgb(244, 108, 108) : Color.FromArgb(205, 49, 49);
    public static readonly Color LinkFore = Dark ? Color.FromArgb(86, 156, 214) : Color.FromArgb(0, 102, 204);
    /// <summary>Line numbers.</summary>
    public static readonly Color GutterFore = Dark ? Color.FromArgb(133, 133, 133) : Color.FromArgb(110, 110, 110);
    /// <summary>Behind the matches of a search.</summary>
    public static readonly Color HighlightBack = Dark ? Color.FromArgb(120, 98, 20) : Color.FromArgb(255, 226, 120);

    // Status colours, the same in both themes.
    public static readonly Color SuccessFore = Color.FromArgb(46, 160, 67);
    public static readonly Color WarningFore = Color.FromArgb(210, 153, 34);
    public static readonly Color DangerFore = Color.FromArgb(211, 58, 47);

    /// <summary>The background of a badge that reports success; its text is in <see cref="SuccessBadgeFore"/>.</summary>
    public static readonly Color SuccessBack = Dark ? Color.FromArgb(30, 110, 60) : Color.FromArgb(220, 244, 226);
    /// <summary>The text on <see cref="SuccessBack"/>.</summary>
    public static readonly Color SuccessBadgeFore = Dark ? Color.FromArgb(230, 255, 236) : Color.FromArgb(16, 110, 48);

    // Windows convention for the close button in the title bar, the same in both themes.
    public static readonly Color CloseHover = Color.FromArgb(232, 17, 35);
    public static readonly Color ClosePressed = Color.FromArgb(241, 112, 122);
}
