using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed record CodeBlock(string Language, IReadOnlyList<string> Lines) : MarkdownBlock;
