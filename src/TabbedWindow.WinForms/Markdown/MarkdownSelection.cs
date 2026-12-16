using System;

namespace TabbedWindow.WinForms;

internal readonly record struct MarkdownSelection(int Anchor, int Caret)
{
    public int Start => Math.Min(Anchor, Caret);

    public int End => Math.Max(Anchor, Caret);

    public bool IsEmpty => Anchor == Caret;

    public string TextOf(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        int start = Math.Clamp(Start, 0, text.Length);
        int end = Math.Clamp(End, 0, text.Length);
        return text.Substring(start, end - start);
    }

    public MarkdownSelection ExtendToWords(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return this;
        }

        MarkdownSelection first = WordAt(text, Start);

        MarkdownSelection last = WordAt(text, End > Start ? End - 1 : End);

        int low = Math.Min(first.Start, last.Start);
        int high = Math.Max(first.End, last.End);
        return Anchor <= Caret ? new MarkdownSelection(low, high) : new MarkdownSelection(high, low);
    }

    public static MarkdownSelection WordAt(string? text, int index)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new MarkdownSelection(0, 0);
        }

        int at = Math.Clamp(index, 0, text.Length);
        if (at == text.Length)
        {
            at--;
        }

        CharClass kind = ClassOf(text[at]);
        if (kind == CharClass.Punctuation)
        {
            return new MarkdownSelection(at, at + 1);
        }

        int start = at;
        while (start > 0 && ClassOf(text[start - 1]) == kind)
        {
            start--;
        }

        int end = at + 1;
        while (end < text.Length && ClassOf(text[end]) == kind)
        {
            end++;
        }

        return new MarkdownSelection(start, end);
    }

    private static CharClass ClassOf(char c)
    {
        if (char.IsWhiteSpace(c))
        {
            return CharClass.Whitespace;
        }

        return char.IsLetterOrDigit(c) || c == '_' ? CharClass.Word : CharClass.Punctuation;
    }

    private enum CharClass
    {
        Whitespace,
        Word,
        Punctuation,
    }
}
