namespace TabbedWindow.WinForms;

internal sealed record LinkInline(string Text, string Target, MarkdownStyle Style) : MarkdownInline;
