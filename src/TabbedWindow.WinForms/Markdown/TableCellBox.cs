using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed record TableCellBox(
    Rectangle Bounds,
    TableAlignment Alignment,
    int TextStart,
    IReadOnlyList<LineBox> Lines);
