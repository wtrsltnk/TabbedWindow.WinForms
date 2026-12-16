using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record MarkdownDocument(IReadOnlyList<MarkdownBlock> Blocks);
