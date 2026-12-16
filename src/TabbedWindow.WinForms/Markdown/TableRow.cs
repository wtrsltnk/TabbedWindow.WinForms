using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record TableRow(IReadOnlyList<TableCell> Cells);
