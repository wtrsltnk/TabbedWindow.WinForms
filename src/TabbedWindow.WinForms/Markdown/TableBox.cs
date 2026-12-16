using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed record TableBox(
    Rectangle Bounds,
    bool HasHeader,
    IReadOnlyList<TableRowBox> Rows);
