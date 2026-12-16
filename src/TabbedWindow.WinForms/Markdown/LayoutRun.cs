using System.Drawing;

namespace TabbedWindow.WinForms;

internal readonly record struct LayoutRun(
    string Text,
    Rectangle Bounds,
    MarkdownStyle Style,
    LayoutFontRole Role,
    string? LinkTarget,
    string? ImageSrc,
    int TextStart);
