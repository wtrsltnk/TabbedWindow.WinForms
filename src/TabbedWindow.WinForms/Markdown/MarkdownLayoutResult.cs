using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed record MarkdownLayoutResult(
    IReadOnlyList<LineBox> Lines,
    IReadOnlyList<Rectangle> CodeBlockBounds,
    IReadOnlyList<TableBox> Tables,
    IReadOnlyList<Rectangle> RuleBounds,
    string Text,
    Size ContentSize);
