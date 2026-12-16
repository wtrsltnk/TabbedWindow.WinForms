using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record ParagraphBlock(IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;
