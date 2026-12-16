using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record TableBlock(
    bool HasHeader,
    IReadOnlyList<TableAlignment> Alignments,
    IReadOnlyList<TableRow> Rows) : MarkdownBlock;
