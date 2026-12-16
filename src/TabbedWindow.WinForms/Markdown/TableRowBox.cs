using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed record TableRowBox(Rectangle Bounds, IReadOnlyList<TableCellBox> Cells);
