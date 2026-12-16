using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace TabbedWindow.WinForms;

internal sealed class MarkdownParser : IMarkdownParser
{
    private const int SpacesPerLevel = 2;
    private const int CodeIndent = 4;

    public MarkdownDocument Parse(string? markdown)
    {
        var blocks = new List<MarkdownBlock>();
        string[] lines = Normalize(markdown);

        int i = ReadFrontMatter(lines, blocks);
        while (i < lines.Length)
        {
            string line = lines[i];
            if (line.Trim().Length == 0)
            {
                i++;
                continue;
            }

            if (TryReadFence(line, out var language))
            {
                i = ReadFencedCode(lines, i + 1, language, blocks);
            }
            else if (TryReadHeading(line, out int level, out var headingText))
            {
                blocks.Add(new HeadingBlock(level, ParseInlines(headingText)));
                i++;
            }
            else if (IsHorizontalRule(line))
            {
                blocks.Add(new HorizontalRuleBlock());
                i++;
            }
            else if (TryReadListItem(line, out bool ordered, out int number, out int depth, out var itemText))
            {
                i = ReadListItem(lines, i + 1, ordered, number, depth, itemText, blocks);
            }
            else if (IsIndentedCode(line, blocks))
            {
                i = ReadIndentedCode(lines, i, blocks);
            }
            else if (TryReadTable(lines, i, out var table, out int afterTable))
            {
                blocks.Add(table);
                i = afterTable;
            }
            else
            {
                i = ReadParagraph(lines, i, blocks);
            }
        }

        return new MarkdownDocument(blocks);
    }

    private static string[] Normalize(string? markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return Array.Empty<string>();
        }

        return markdown
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Replace("\t", new string(' ', CodeIndent))
            .Split('\n');
    }

    private static int ReadFrontMatter(string[] lines, List<MarkdownBlock> blocks)
    {
        if (lines.Length == 0 || !IsFrontMatterMarker(lines[0]))
        {
            return 0;
        }

        int end = 1;
        while (end < lines.Length && !IsFrontMatterMarker(lines[end]))
        {
            end++;
        }

        if (end == lines.Length)
        {
            return 0;
        }

        var entries = new List<FrontMatterLine>(end - 1);
        for (int i = 1; i < end; i++)
        {
            entries.Add(SplitFrontMatterLine(lines[i]));
        }

        blocks.Add(new FrontMatterBlock(entries));
        return end + 1;
    }

    private static bool IsFrontMatterMarker(string line) =>
        string.Equals(line.Trim(), "---", StringComparison.Ordinal);

    private static FrontMatterLine SplitFrontMatterLine(string line)
    {
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == ':' && (i + 1 == line.Length || line[i + 1] == ' '))
            {
                return new FrontMatterLine(line.Substring(0, i + 1), line.Substring(i + 1));
            }
        }

        return new FrontMatterLine(string.Empty, line);
    }

    private static bool TryReadFence(string line, [NotNullWhen(true)] out string? language)
    {
        string trimmed = line.TrimStart(' ');
        if (trimmed.StartsWith("```", StringComparison.Ordinal))
        {
            language = trimmed.Substring(3).Trim();
            return true;
        }

        language = null;
        return false;
    }

    private static int ReadFencedCode(string[] lines, int i, string language, List<MarkdownBlock> blocks)
    {
        var code = new List<string>();
        while (i < lines.Length && !lines[i].TrimStart(' ').StartsWith("```", StringComparison.Ordinal))
        {
            code.Add(lines[i]);
            i++;
        }

        blocks.Add(new CodeBlock(language, code));
        return i < lines.Length ? i + 1 : i;
    }

    private static bool TryReadHeading(string line, out int level, [NotNullWhen(true)] out string? text)
    {
        int hashes = 0;
        while (hashes < line.Length && line[hashes] == '#')
        {
            hashes++;
        }

        if (hashes == 0 || hashes >= line.Length || line[hashes] != ' ')
        {
            level = 0;
            text = null;
            return false;
        }

        level = Math.Min(hashes, 5);
        text = line.Substring(hashes + 1).Trim();
        return true;
    }

    private static bool IsHorizontalRule(string line)
    {
        int indent = 0;
        while (indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        if (indent >= CodeIndent || indent == line.Length)
        {
            return false;
        }

        char marker = line[indent];
        if (marker != '-' && marker != '*' && marker != '_')
        {
            return false;
        }

        int count = 0;
        for (int i = indent; i < line.Length; i++)
        {
            char c = line[i];
            if (c == marker)
            {
                count++;
            }
            else if (c != ' ')
            {
                return false;
            }
        }

        return count >= 3;
    }

    private static bool TryReadListItem(
        string line, out bool ordered, out int number, out int depth, [NotNullWhen(true)] out string? text)
    {
        int indent = 0;
        while (indent < line.Length && line[indent] == ' ')
        {
            indent++;
        }

        depth = indent / SpacesPerLevel;
        string rest = line.Substring(indent);

        if (rest.Length >= 2 && (rest[0] == '-' || rest[0] == '*' || rest[0] == '+') && rest[1] == ' ')
        {
            ordered = false;
            number = 0;
            text = rest.Substring(2).Trim();
            return true;
        }

        int digits = 0;
        while (digits < rest.Length && char.IsDigit(rest[digits]))
        {
            digits++;
        }

        if (digits > 0 && digits + 1 < rest.Length
            && (rest[digits] == '.' || rest[digits] == ')') && rest[digits + 1] == ' ')
        {
            ordered = true;
            number = int.Parse(rest.Substring(0, digits));
            text = rest.Substring(digits + 2).Trim();
            return true;
        }

        ordered = false;
        number = 0;
        text = null;
        return false;
    }

    private int ReadListItem(
        string[] lines, int i, bool ordered, int number, int depth, string text, List<MarkdownBlock> blocks)
    {
        var content = new StringBuilder(text);

        while (i < lines.Length)
        {
            string line = lines[i];
            if (line.Trim().Length == 0
                || TryReadFence(line, out _)
                || TryReadHeading(line, out _, out _)
                || TryReadListItem(line, out _, out _, out _, out _)
                || IsHorizontalRule(line)
                || TryReadTable(lines, i, out _, out _))
            {
                break;
            }

            AppendLine(content, line.Trim());
            i++;
        }

        blocks.Add(new ListItemBlock(ordered, number, depth, ParseInlines(content.ToString())));
        return i;
    }

    private static bool IsIndentedCode(string line, List<MarkdownBlock> blocks)
    {
        if (!line.StartsWith(new string(' ', CodeIndent), StringComparison.Ordinal))
        {
            return false;
        }

        return blocks.Count == 0 || blocks[blocks.Count - 1] is not ListItemBlock;
    }

    private static int ReadIndentedCode(string[] lines, int i, List<MarkdownBlock> blocks)
    {
        var code = new List<string>();
        while (i < lines.Length
               && lines[i].StartsWith(new string(' ', CodeIndent), StringComparison.Ordinal))
        {
            code.Add(lines[i].Substring(CodeIndent));
            i++;
        }

        blocks.Add(new CodeBlock(string.Empty, code));
        return i;
    }

    private static bool TryReadTable(string[] lines, int start, [NotNullWhen(true)] out TableBlock? table, out int next)
    {
        table = null;
        next = start;

        return TryReadHeaderTable(lines, start, out table, out next)
               || TryReadBorderedTable(lines, start, out table, out next);
    }

    private static bool TryReadBorderedTable(
        string[] lines, int start, [NotNullWhen(true)] out TableBlock? table, out int next)
    {
        table = null;
        next = start;

        if (!IsBorderedRow(lines, start) || !IsBorderedRow(lines, start + 1))
        {
            return false;
        }

        var rows = new List<List<string>>();
        int i = start;
        while (IsBorderedRow(lines, i))
        {
            rows.Add(SplitCells(lines[i]));
            i++;
        }

        table = BuildTable(false, new List<TableAlignment>(), rows);
        next = i;
        return true;
    }

    private static bool IsBorderedRow(string[] lines, int i)
    {
        if (i < 0 || i >= lines.Length)
        {
            return false;
        }

        string trimmed = lines[i].Trim();
        return trimmed.Length >= 2 && trimmed[0] == '|' && trimmed[trimmed.Length - 1] == '|';
    }

    private static bool TryReadHeaderTable(
        string[] lines, int start, [NotNullWhen(true)] out TableBlock? table, out int next)
    {
        table = null;
        next = start;

        if (start + 1 >= lines.Length || lines[start].IndexOf('|') < 0)
        {
            return false;
        }

        List<string> header = SplitCells(lines[start]);
        if (!TryReadAlignments(lines[start + 1], header.Count, out var alignments))
        {
            return false;
        }

        var rows = new List<List<string>> { header };
        int i = start + 2;

        while (i < lines.Length && ContinuesTable(lines[i]) && lines[i].IndexOf('|') >= 0)
        {
            rows.Add(SplitCells(lines[i]));
            i++;
        }

        table = BuildTable(true, alignments, rows);
        next = i;
        return true;
    }

    private static bool ContinuesTable(string line)
        => line.Trim().Length > 0
           && !TryReadFence(line, out _)
           && !TryReadHeading(line, out _, out _)
           && !TryReadListItem(line, out _, out _, out _, out _);

    private static bool TryReadAlignments(
        string line, int columns, [NotNullWhen(true)] out List<TableAlignment>? alignments)
    {
        alignments = null;
        if (line.IndexOf('-') < 0)
        {
            return false;
        }

        List<string> cells = SplitCells(line);
        if (cells.Count != columns)
        {
            return false;
        }

        var result = new List<TableAlignment>(cells.Count);
        foreach (string cell in cells)
        {
            bool leading = cell.StartsWith(":", StringComparison.Ordinal);
            bool trailing = cell.EndsWith(":", StringComparison.Ordinal);

            string dashes = cell.Trim(':');
            if (dashes.Length == 0 || dashes.Trim('-').Length != 0)
            {
                return false;
            }

            result.Add((leading, trailing) switch
            {
                (true, true) => TableAlignment.Center,
                (false, true) => TableAlignment.Right,
                _ => TableAlignment.Left,
            });
        }

        alignments = result;
        return true;
    }

    private static List<string> SplitCells(string line)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        string trimmed = line.Trim();

        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];

            if (c == '\\' && i + 1 < trimmed.Length && trimmed[i + 1] == '|')
            {
                cell.Append(c).Append(trimmed[i + 1]);
                i++;
                continue;
            }

            if (c == '|')
            {
                cells.Add(cell.ToString().Trim());
                cell.Clear();
                continue;
            }

            cell.Append(c);
        }

        cells.Add(cell.ToString().Trim());

        if (cells.Count > 1 && cells[0].Length == 0)
        {
            cells.RemoveAt(0);
        }

        if (cells.Count > 1 && cells[cells.Count - 1].Length == 0)
        {
            cells.RemoveAt(cells.Count - 1);
        }

        return cells;
    }

    private static TableBlock BuildTable(
        bool hasHeader, List<TableAlignment> alignments, List<List<string>> rows)
    {
        int columns = alignments.Count;
        foreach (List<string> row in rows)
        {
            columns = Math.Max(columns, row.Count);
        }

        while (alignments.Count < columns)
        {
            alignments.Add(TableAlignment.Left);
        }

        var result = new List<TableRow>(rows.Count);
        foreach (List<string> row in rows)
        {
            var cells = new List<TableCell>(columns);
            for (int c = 0; c < columns; c++)
            {
                cells.Add(new TableCell(ParseInlines(c < row.Count ? row[c] : string.Empty)));
            }

            result.Add(new TableRow(cells));
        }

        return new TableBlock(hasHeader, alignments, result);
    }

    private int ReadParagraph(string[] lines, int i, List<MarkdownBlock> blocks)
    {
        var content = new StringBuilder();
        while (i < lines.Length)
        {
            string line = lines[i];
            if (line.Trim().Length == 0
                || TryReadFence(line, out _)
                || TryReadHeading(line, out _, out _)
                || TryReadListItem(line, out _, out _, out _, out _)
                || IsHorizontalRule(line)
                || TryReadTable(lines, i, out _, out _))
            {
                break;
            }

            bool hardBreak = line.EndsWith("  ", StringComparison.Ordinal);
            AppendLine(content, line.Trim(), hardBreak);
            i++;
        }

        blocks.Add(new ParagraphBlock(ParseInlines(content.ToString())));
        return i;
    }

    private static void AppendLine(StringBuilder content, string line, bool hardBreak = false)
    {
        if (content.Length > 0 && content[content.Length - 1] != '\n')
        {
            content.Append(' ');
        }

        content.Append(line);
        if (hardBreak)
        {
            content.Append('\n');
        }
    }

    private const string Escapable = @"\`*_[]()#!-+.<>|";

    private static IReadOnlyList<MarkdownInline> ParseInlines(string text)
    {
        var result = new List<MarkdownInline>();
        var buffer = new StringBuilder();
        MarkdownStyle style = MarkdownStyle.None;
        int i = 0;

        void Flush()
        {
            if (buffer.Length > 0)
            {
                result.Add(new TextInline(buffer.ToString(), style));
                buffer.Clear();
            }
        }

        while (i < text.Length)
        {
            char c = text[i];

            if (c == '\\' && i + 1 < text.Length && Escapable.IndexOf(text[i + 1]) >= 0)
            {
                buffer.Append(text[i + 1]);
                i += 2;
                continue;
            }

            if (c == '\n')
            {
                Flush();
                result.Add(new LineBreakInline());
                i++;
                continue;
            }

            if (c == '`')
            {
                int end = text.IndexOf('`', i + 1);
                if (end > i)
                {
                    Flush();
                    result.Add(new TextInline(
                        text.Substring(i + 1, end - i - 1), style | MarkdownStyle.Code));
                    i = end + 1;
                    continue;
                }
            }

            if (c == '!' && i + 1 < text.Length && text[i + 1] == '['
                && TryReadLink(text, i + 1, out var alt, out var src, out int afterImage))
            {
                Flush();
                result.Add(new ImageInline(src, alt));
                i = afterImage;
                continue;
            }

            if (c == '['
                && TryReadLink(text, i, out var label, out var target, out int afterLink))
            {
                Flush();
                result.Add(new LinkInline(label, target, style));
                i = afterLink;
                continue;
            }

            if (TryReadDelimiter(text, i, out MarkdownStyle toggled, out int width))
            {
                Flush();
                style ^= toggled;
                i += width;
                continue;
            }

            buffer.Append(c);
            i++;
        }

        Flush();
        return result;
    }

    private static bool TryReadLink(string text, int start, [NotNullWhen(true)] out string? label, [NotNullWhen(true)] out string? target, out int after)
    {
        label = null;
        target = null;
        after = start;

        int close = text.IndexOf(']', start + 1);
        if (close < 0 || close + 1 >= text.Length || text[close + 1] != '(')
        {
            return false;
        }

        int end = text.IndexOf(')', close + 2);
        if (end < 0)
        {
            return false;
        }

        label = text.Substring(start + 1, close - start - 1);
        target = text.Substring(close + 2, end - close - 2).Trim();
        after = end + 1;
        return true;
    }

    private static bool TryReadDelimiter(string text, int i, out MarkdownStyle style, out int width)
    {
        char c = text[i];
        style = MarkdownStyle.None;
        width = 0;

        if (c != '*' && c != '_')
        {
            return false;
        }

        bool doubled = i + 1 < text.Length && text[i + 1] == c;
        width = doubled ? 2 : 1;
        style = doubled ? MarkdownStyle.Bold : MarkdownStyle.Italic;

        char before = i > 0 ? text[i - 1] : ' ';
        char after = i + width < text.Length ? text[i + width] : ' ';

        bool opens = !char.IsWhiteSpace(after) && !(c == '_' && char.IsLetterOrDigit(before));
        bool closes = !char.IsWhiteSpace(before) && !(c == '_' && char.IsLetterOrDigit(after));
        return opens || closes;
    }
}
