using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record FrontMatterBlock(IReadOnlyList<FrontMatterLine> Lines) : MarkdownBlock;
