using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal sealed record LineBox(
    Rectangle Bounds,
    IReadOnlyList<LayoutRun> Runs,
    int TextStart,
    int TextLength);
