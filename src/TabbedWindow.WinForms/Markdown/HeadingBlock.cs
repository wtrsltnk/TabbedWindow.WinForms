using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record HeadingBlock(int Level, IReadOnlyList<MarkdownInline> Inlines) : MarkdownBlock;
