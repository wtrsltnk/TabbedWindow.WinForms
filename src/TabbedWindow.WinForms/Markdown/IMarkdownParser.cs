namespace TabbedWindow.WinForms;

internal interface IMarkdownParser
{
    MarkdownDocument Parse(string? markdown);
}
