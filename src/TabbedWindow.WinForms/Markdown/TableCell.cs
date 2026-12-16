using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record TableCell(IReadOnlyList<MarkdownInline> Inlines);
