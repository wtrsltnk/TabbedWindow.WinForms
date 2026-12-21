using System.Drawing;

namespace TabbedWindow.WinForms;

/// <summary>The syntax colours of VS Code (Dark+ and Light+), for the styles of a lexer.</summary>
public static class SyntaxPalette
{
    public static readonly Color Keyword = AppPalette.Dark ? Color.FromArgb(86, 156, 214) : Color.FromArgb(0, 0, 255);
    public static readonly Color Type = AppPalette.Dark ? Color.FromArgb(78, 201, 176) : Color.FromArgb(38, 127, 153);
    public static readonly Color Function = AppPalette.Dark ? Color.FromArgb(220, 220, 170) : Color.FromArgb(121, 94, 38);
    public static readonly Color Comment = AppPalette.Dark ? Color.FromArgb(106, 153, 85) : Color.FromArgb(0, 128, 0);
    public static readonly Color String = AppPalette.Dark ? Color.FromArgb(206, 145, 120) : Color.FromArgb(163, 21, 21);
    public static readonly Color Number = AppPalette.Dark ? Color.FromArgb(181, 206, 168) : Color.FromArgb(9, 134, 88);
    public static readonly Color Operator = AppPalette.Dark ? Color.FromArgb(212, 212, 212) : Color.Black;
}
