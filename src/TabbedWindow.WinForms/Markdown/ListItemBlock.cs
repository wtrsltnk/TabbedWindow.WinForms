using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record ListItemBlock(
    bool Ordered,
    int Number,
    int Depth,
    IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;
