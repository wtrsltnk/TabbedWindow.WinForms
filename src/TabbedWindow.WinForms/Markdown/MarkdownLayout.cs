using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace TabbedWindow.WinForms;

internal static class MarkdownLayout
{
    public static MarkdownLayoutResult Compute(
        MarkdownDocument document,
        int viewportWidth,
        MarkdownFonts fonts,
        ITextMeasurer measurer,
        MarkdownViewMetrics metrics,
        Func<string, Size>? imageSize)
    {
        var builder = new Builder(viewportWidth, fonts, measurer, metrics, imageSize);
        return builder.Build(document ?? new MarkdownDocument(Array.Empty<MarkdownBlock>()));
    }

    private sealed class Builder
    {
        private const int PlaceholderPadding = 4;

        private readonly int _viewportWidth;
        private readonly MarkdownFonts _fonts;
        private readonly ITextMeasurer _measurer;
        private readonly MarkdownViewMetrics _metrics;
        private readonly Func<string, Size>? _imageSize;

        private readonly StringBuilder _text = new();
        private readonly List<LineBox> _lines = new();
        private readonly List<Rectangle> _codeBlocks = new();
        private readonly List<TableBox> _tables = new();
        private readonly List<Rectangle> _rules = new();
        private readonly List<LayoutRun> _runs = new();
        private readonly Dictionary<(LayoutFontRole Role, MarkdownStyle Style), int> _lineHeights = new();

        private int _y;
        private int _x;
        private int _right;
        private int _indent;
        private int _baseLineHeight;
        private int _lineHeight;
        private int _leading;   // extra height of every line of the block, half above and half below the text
        private int _lineStart;
        private bool _lineHasContent;
        private int _widest;
        private List<LineBox> _target;
        private MarkdownStyle _extraStyle;

        private readonly StringBuilder _runText = new();
        private int _runX;
        private int _runWidth;
        private int _runStart;
        private LayoutFontRole _runRole;
        private MarkdownStyle _runStyle;
        private string? _runLink;

        public Builder(
            int viewportWidth,
            MarkdownFonts fonts,
            ITextMeasurer measurer,
            MarkdownViewMetrics metrics,
            Func<string, Size>? imageSize)
        {
            _viewportWidth = viewportWidth;
            _fonts = fonts ?? throw new ArgumentNullException(nameof(fonts));
            _measurer = measurer ?? throw new ArgumentNullException(nameof(measurer));
            _metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
            _imageSize = imageSize;
            _target = _lines;
        }

        private int Pad => _metrics.ContentPadding;

        public MarkdownLayoutResult Build(MarkdownDocument document)
        {
            _y = Pad;
            _right = _viewportWidth - Pad;
            _target = _lines;
            MarkdownBlock? previous = null;

            foreach (MarkdownBlock block in document.Blocks)
            {
                if (previous != null)
                {
                    _text.Append(Separator(previous, block));
                    _y += Spacing(previous, block);
                }

                EmitBlock(block);
                previous = block;
            }

            int width = _widest > 0 ? _widest + Pad : 0;
            int height =
                _lines.Count > 0 || _codeBlocks.Count > 0 || _tables.Count > 0 || _rules.Count > 0
                    ? _y + Pad
                    : 0;
            return new MarkdownLayoutResult(
                _lines, _codeBlocks, _tables, _rules, _text.ToString(), new Size(width, height));
        }

        private void EmitBlock(MarkdownBlock block)
        {
            switch (block)
            {
                case CodeBlock code:
                    EmitCodeBlock(code);
                    break;

                case FrontMatterBlock front:
                    EmitFrontMatter(front);
                    break;

                case HeadingBlock heading:
                    EmitTextBlock(heading.Inlines, MarkdownFonts.HeadingRole(heading.Level), Pad, Pad);
                    break;

                case ParagraphBlock paragraph:
                    EmitTextBlock(paragraph.Inlines, LayoutFontRole.Body, Pad, Pad);
                    break;

                case ListItemBlock item:
                    EmitListItem(item);
                    break;

                case TableBlock table:
                    EmitTable(table);
                    break;

                case HorizontalRuleBlock:
                    EmitRule();
                    break;
            }
        }

        private void EmitRule()
        {
            int thickness = Math.Max(1, _metrics.RuleThickness);
            int width = Math.Max(1, _viewportWidth - (2 * Pad));

            _text.Append("---");
            _rules.Add(new Rectangle(Pad, _y, width, thickness));
            _y += thickness;
            _widest = Math.Max(_widest, Pad + width);
        }

        private static string Separator(MarkdownBlock previous, MarkdownBlock next)
            => previous is ListItemBlock && next is ListItemBlock ? "\n" : "\n\n";

        private int Spacing(MarkdownBlock previous, MarkdownBlock next)
        {
            if (previous is HorizontalRuleBlock || next is HorizontalRuleBlock)
            {
                return _metrics.RuleSpacing;
            }

            if (previous is HeadingBlock || next is HeadingBlock)
            {
                return _metrics.HeadingSpacing;
            }

            if (previous is ListItemBlock && next is ListItemBlock)
            {
                return _metrics.ListItemSpacing;
            }

            return _metrics.ParagraphSpacing;
        }

        private void EmitTextBlock(
            IReadOnlyList<MarkdownInline> inlines, LayoutFontRole role, int left, int hangingIndent)
        {
            int lineHeight = _measurer.LineHeight(_fonts.Get(role, MarkdownStyle.None));
            BeginBlockLine(left, hangingIndent, lineHeight, role == LayoutFontRole.Body ? LeadingOf(lineHeight) : 0);

            EmitInlines(inlines, role);

            FlushLine();
        }

        private void EmitListItem(ListItemBlock item)
        {
            int left = Pad + (item.Depth * _metrics.ListIndent);
            string marker = item.Ordered ? item.Number + ". " : "\u2022 ";

            Font markerFont = _fonts.Get(LayoutFontRole.ListMarker, MarkdownStyle.None);
            int markerWidth = _measurer.Measure(marker, markerFont).Width;
            int lineHeight = _measurer.LineHeight(_fonts.Get(LayoutFontRole.Body, MarkdownStyle.None));

            // The marker stands right before the text, so the numbers of a list line up at the right.
            // One that is wider than the indent pushes the text further.
            int gap = _metrics.ListIndent / 5;
            int textLeft = left + Math.Max(_metrics.ListIndent, markerWidth + gap);

            BeginBlockLine(textLeft - gap - markerWidth, textLeft, lineHeight, LeadingOf(lineHeight));
            Append(marker, markerWidth, LayoutFontRole.ListMarker, MarkdownStyle.None, null);
            FlushRun();
            _x = textLeft;
            _lineHasContent = false;   // the first word stays next to its marker, however long

            EmitInlines(item.Inlines, LayoutFontRole.Body);

            FlushLine();
        }

        private int LeadingOf(int lineHeight)
            => Math.Max(0, (int)Math.Round(lineHeight * (_metrics.LineSpacing - 1f)));

        private void BeginBlockLine(int left, int hangingIndent, int lineHeight, int leading = 0)
        {
            _leading = leading;
            _indent = hangingIndent;
            _baseLineHeight = lineHeight;
            _x = left;
            _lineHeight = lineHeight;
            _lineStart = _text.Length;
            _lineHasContent = false;
            _runs.Clear();
        }

        private void EmitInlines(IReadOnlyList<MarkdownInline> inlines, LayoutFontRole role)
        {
            for (int i = 0; i < inlines.Count; i++)
            {
                EmitInline(inlines[i], role, AttachedWidth(inlines, i + 1, role));
            }
        }

        /// <summary>
        /// The width of what follows without a space in between, from the inline at <paramref name="next"/> on,
        /// such as the comma after a word in bold: a line cannot break before it.
        /// </summary>
        private int AttachedWidth(IReadOnlyList<MarkdownInline> inlines, int next, LayoutFontRole role)
        {
            int width = 0;
            for (int i = next; i < inlines.Count; i++)
            {
                (string? text, MarkdownStyle style) = inlines[i] switch
                {
                    TextInline plain => (plain.Text, plain.Style),
                    LinkInline link => (link.Text, link.Style),
                    _ => (null, MarkdownStyle.None),
                };

                if (text == null)
                {
                    break;
                }

                int space = text.IndexOf(' ');
                string attached = space < 0 ? text : text.Substring(0, space);
                if (attached.Length > 0)
                {
                    width += _measurer.Measure(attached, _fonts.Get(role, style | _extraStyle)).Width;
                }

                if (space >= 0)
                {
                    break;
                }
            }

            return width;
        }

        private void EmitInline(MarkdownInline inline, LayoutFontRole role, int attachedWidth)
        {
            switch (inline)
            {
                case LineBreakInline:
                    _text.Append('\n');
                    NextLine();
                    break;

                case TextInline text:
                    EmitWords(text.Text, role, text.Style, null, attachedWidth);
                    break;

                case LinkInline link:
                    EmitWords(link.Text, role, link.Style, link.Target ?? string.Empty, attachedWidth);
                    break;

                case ImageInline image:
                    EmitImage(image, role);
                    break;
            }
        }

        private void EmitCodeBlock(CodeBlock block)
        {
            int padding = _metrics.CodeBlockPadding;
            int left = Pad + padding;
            int top = _y;
            int widest = 0;

            Font font = _fonts.Get(LayoutFontRole.Code, MarkdownStyle.Code);
            int lineHeight = _measurer.LineHeight(font);

            _y += padding;
            for (int i = 0; i < block.Lines.Count; i++)
            {
                if (i > 0)
                {
                    _text.Append('\n');
                }

                BeginBlockLine(left, left, lineHeight);
                Append(block.Lines[i], LayoutFontRole.Code, MarkdownStyle.Code, null);
                widest = Math.Max(widest, _x - left);
                FlushLine();
            }

            _y += padding;

            int width = Math.Max(_viewportWidth - (2 * Pad), widest + (2 * padding));
            _codeBlocks.Add(new Rectangle(Pad, top, width, _y - top));
            _widest = Math.Max(_widest, Pad + width);
        }

        private void EmitFrontMatter(FrontMatterBlock block)
        {
            Font font = _fonts.Get(LayoutFontRole.FrontMatterValue, MarkdownStyle.None);
            int lineHeight = _measurer.LineHeight(font);

            for (int i = 0; i < block.Lines.Count; i++)
            {
                if (i > 0)
                {
                    _text.Append('\n');
                }

                FrontMatterLine line = block.Lines[i];
                BeginBlockLine(Pad, Pad, lineHeight);

                if (line.Key.Length > 0)
                {
                    Append(line.Key, LayoutFontRole.FrontMatterKey, MarkdownStyle.None, null);
                }

                if (line.Value.Length > 0)
                {
                    Append(line.Value, LayoutFontRole.FrontMatterValue, MarkdownStyle.None, null);
                }

                FlushLine();
            }
        }

        private void EmitTable(TableBlock table)
        {
            int columns = table.Alignments.Count;
            if (columns == 0 || table.Rows.Count == 0)
            {
                return;
            }

            int border = _metrics.TableBorderThickness;
            int available = Math.Max(1, _viewportWidth - (2 * Pad) - ((columns + 1) * border));
            int[] widths = MarkdownTableWidths.Distribute(
                NaturalWidths(table), MinimumWidths(table), available);

            int left = Pad;
            int top = _y;
            int y = top;
            var rows = new List<TableRowBox>(table.Rows.Count);

            for (int r = 0; r < table.Rows.Count; r++)
            {
                if (r > 0)
                {
                    _text.Append('\n');
                }

                y += border;
                TableRowBox row = EmitRow(table, r, widths, left, y, border);
                rows.Add(row);
                y = row.Bounds.Bottom;
            }

            y += border;

            int width = ((columns + 1) * border) + Total(widths);
            _tables.Add(new TableBox(new Rectangle(left, top, width, y - top), table.HasHeader, rows));
            _y = y;
            _widest = Math.Max(_widest, left + width);
        }

        private TableRowBox EmitRow(
            TableBlock table, int rowIndex, int[] widths, int left, int top, int border)
        {
            TableRow row = table.Rows[rowIndex];
            MarkdownStyle extra = table.HasHeader && rowIndex == 0
                ? MarkdownStyle.Bold
                : MarkdownStyle.None;

            int padding = _metrics.TableCellPadding;
            var cells = new List<TableCellBox>(widths.Length);
            int height = 0;
            int x = left + border;

            for (int c = 0; c < widths.Length; c++)
            {
                if (c > 0)
                {
                    _text.Append('\t');
                }

                var lines = new List<LineBox>();
                int textStart = _text.Length;
                int contentTop = top + padding;

                Region saved = EnterRegion(x + widths[c] - padding, lines, extra);
                _y = contentTop;
                EmitTextBlock(row.Cells[c].Inlines, LayoutFontRole.Body, x + padding, x + padding);
                int contentHeight = _y - contentTop;
                LeaveRegion(saved);

                Align(lines, x + widths[c] - padding, table.Alignments[c]);

                cells.Add(new TableCellBox(
                    new Rectangle(x, top, widths[c], 0), table.Alignments[c], textStart, lines));
                height = Math.Max(height, contentHeight + (2 * padding));
                x += widths[c] + border;
            }

            for (int c = 0; c < cells.Count; c++)
            {
                Rectangle bounds = cells[c].Bounds;
                cells[c] = cells[c] with
                {
                    Bounds = new Rectangle(bounds.X, bounds.Y, bounds.Width, height),
                };
            }

            _y = top + height;
            return new TableRowBox(new Rectangle(left, top, x - left, height), cells);
        }

        private static void Align(List<LineBox> lines, int right, TableAlignment alignment)
        {
            if (alignment == TableAlignment.Left)
            {
                return;
            }

            for (int i = 0; i < lines.Count; i++)
            {
                int slack = right - lines[i].Bounds.Right;
                if (slack <= 0)
                {
                    continue;
                }

                lines[i] = Shift(lines[i], alignment == TableAlignment.Center ? slack / 2 : slack);
            }
        }

        private static LineBox Shift(LineBox line, int dx)
        {
            var runs = new LayoutRun[line.Runs.Count];
            for (int i = 0; i < runs.Length; i++)
            {
                LayoutRun run = line.Runs[i];
                Rectangle bounds = run.Bounds;
                runs[i] = run with
                {
                    Bounds = new Rectangle(bounds.X + dx, bounds.Y, bounds.Width, bounds.Height),
                };
            }

            Rectangle lineBounds = line.Bounds;
            return line with
            {
                Bounds = new Rectangle(
                    lineBounds.X + dx, lineBounds.Y, lineBounds.Width, lineBounds.Height),
                Runs = runs,
            };
        }

        private static int Total(int[] values)
        {
            int total = 0;
            for (int i = 0; i < values.Length; i++)
            {
                total += values[i];
            }

            return total;
        }

        private readonly record struct Region(
            int X,
            int Y,
            int Right,
            int Indent,
            int BaseLineHeight,
            int LineHeight,
            int LineStart,
            bool LineHasContent,
            List<LineBox> Target,
            MarkdownStyle ExtraStyle);

        private Region EnterRegion(int right, List<LineBox> target, MarkdownStyle extraStyle)
        {
            var saved = new Region(
                _x, _y, _right, _indent, _baseLineHeight, _lineHeight, _lineStart, _lineHasContent,
                _target, _extraStyle);

            _right = right;
            _target = target;
            _extraStyle = extraStyle;
            return saved;
        }

        private void LeaveRegion(Region saved)
        {
            _x = saved.X;
            _y = saved.Y;
            _right = saved.Right;
            _indent = saved.Indent;
            _baseLineHeight = saved.BaseLineHeight;
            _lineHeight = saved.LineHeight;
            _lineStart = saved.LineStart;
            _lineHasContent = saved.LineHasContent;
            _target = saved.Target;
            _extraStyle = saved.ExtraStyle;
        }

        private int[] NaturalWidths(TableBlock table)
        {
            int columns = table.Alignments.Count;
            var widths = new int[columns];
            int padding = 2 * _metrics.TableCellPadding;

            for (int r = 0; r < table.Rows.Count; r++)
            {
                MarkdownStyle extra = table.HasHeader && r == 0
                    ? MarkdownStyle.Bold
                    : MarkdownStyle.None;

                for (int c = 0; c < columns; c++)
                {
                    widths[c] = Math.Max(
                        widths[c], MeasureInlines(table.Rows[r].Cells[c].Inlines, extra) + padding);
                }
            }

            return widths;
        }

        private int[] MinimumWidths(TableBlock table)
        {
            int columns = table.Alignments.Count;
            var minimums = new int[columns];
            int padding = 2 * _metrics.TableCellPadding;

            for (int c = 0; c < columns; c++)
            {
                minimums[c] = _metrics.TableMinColumnWidth;
            }

            for (int r = 0; r < table.Rows.Count; r++)
            {
                MarkdownStyle extra = table.HasHeader && r == 0
                    ? MarkdownStyle.Bold
                    : MarkdownStyle.None;

                for (int c = 0; c < columns; c++)
                {
                    minimums[c] = Math.Max(
                        minimums[c],
                        MeasureWidestWord(table.Rows[r].Cells[c].Inlines, extra) + padding);
                }
            }

            return minimums;
        }

        private int MeasureWidestWord(IReadOnlyList<MarkdownInline> inlines, MarkdownStyle extra)
        {
            int widest = 0;
            int word = 0;

            void Measure(string text, MarkdownStyle style)
            {
                if (string.IsNullOrEmpty(text))
                {
                    return;
                }

                Font font = _fonts.Get(LayoutFontRole.Body, style | extra);
                string[] pieces = text.Split(' ');

                for (int i = 0; i < pieces.Length; i++)
                {
                    if (i > 0)
                    {
                        widest = Math.Max(widest, word);
                        word = 0;
                    }

                    if (pieces[i].Length > 0)
                    {
                        word += _measurer.Measure(pieces[i], font).Width;
                    }
                }
            }

            foreach (MarkdownInline inline in inlines)
            {
                switch (inline)
                {
                    case LineBreakInline:
                        widest = Math.Max(widest, word);
                        word = 0;
                        break;

                    case TextInline text:
                        Measure(text.Text, text.Style);
                        break;

                    case LinkInline anchor:
                        Measure(anchor.Text, anchor.Style);
                        break;
                }
            }

            return Math.Max(widest, word);
        }

        // Must segment exactly like the emitter, or a cell laid out at its natural width can still wrap.
        private int MeasureInlines(IReadOnlyList<MarkdownInline> inlines, MarkdownStyle extra)
        {
            int widest = 0;
            int line = 0;
            var segment = new StringBuilder();
            MarkdownStyle style = MarkdownStyle.None;
            string? link = null;

            foreach (MarkdownInline inline in inlines)
            {
                switch (inline)
                {
                    case LineBreakInline:
                        line += FlushSegment(segment, style, extra);
                        widest = Math.Max(widest, line);
                        line = 0;
                        break;

                    case ImageInline image:
                        line += FlushSegment(segment, style, extra);

                        line += ImageBounds(
                            image.Src, image.Alt ?? string.Empty, LayoutFontRole.Body).Width;
                        break;

                    case TextInline text:
                        if (style != text.Style || link != null)
                        {
                            line += FlushSegment(segment, style, extra);
                            style = text.Style;
                            link = null;
                        }

                        segment.Append(text.Text);
                        break;

                    case LinkInline anchor:
                        if (style != anchor.Style
                            || !string.Equals(link, anchor.Target, StringComparison.Ordinal))
                        {
                            line += FlushSegment(segment, style, extra);
                            style = anchor.Style;
                            link = anchor.Target ?? string.Empty;
                        }

                        segment.Append(anchor.Text);
                        break;
                }
            }

            line += FlushSegment(segment, style, extra);
            return Math.Max(widest, line);
        }

        private int FlushSegment(StringBuilder segment, MarkdownStyle style, MarkdownStyle extra)
        {
            if (segment.Length == 0)
            {
                return 0;
            }

            int width = _measurer
                .Measure(segment.ToString(), _fonts.Get(LayoutFontRole.Body, style | extra))
                .Width;

            segment.Clear();
            return width;
        }

        private void EmitImage(ImageInline image, LayoutFontRole role)
        {
            string alt = image.Alt ?? string.Empty;
            Size size = ImageBounds(image.Src, alt, role);

            if (_lineHasContent && _x + size.Width > _right)
            {
                NextLine();
            }

            FlushRun();
            _runs.Add(new LayoutRun(
                alt,
                new Rectangle(_x, _y, size.Width, size.Height),
                MarkdownStyle.None,
                role,
                null,
                image.Src ?? string.Empty,
                _text.Length));

            _text.Append(alt);
            _x += size.Width;
            _lineHeight = Math.Max(_lineHeight, size.Height);
            _lineHasContent = true;
        }

        private Size ImageBounds(string src, string alt, LayoutFontRole role)
        {
            Size natural = _imageSize != null ? _imageSize(src) : Size.Empty;

            if (natural.Width <= 0 || natural.Height <= 0)
            {
                Size text = _measurer.Measure(alt, _fonts.Get(role, MarkdownStyle.None));
                return new Size(
                    text.Width + (2 * PlaceholderPadding),
                    text.Height + (2 * PlaceholderPadding));
            }

            int maxWidth = Math.Max(1, _right - _indent);
            if (natural.Width <= maxWidth)
            {
                return natural;
            }

            int height = Math.Max(1, (int)Math.Round(natural.Height * (maxWidth / (double)natural.Width)));
            return new Size(maxWidth, height);
        }

        // attachedWidth: see AttachedWidth; has to fit on the line with the last word.
        private void EmitWords(string text, LayoutFontRole role, MarkdownStyle style, string? link, int attachedWidth)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            style |= _extraStyle;
            Font font = _fonts.Get(role, style);
            int end = 0;
            foreach (string token in Tokenize(text))
            {
                end += token.Length;
                string word = token.TrimStart(' ');
                int tokenWidth = _measurer.Measure(token, font).Width;

                if (word.Length == 0)
                {
                    // Spaces at the end, before another style: they never make the line wider than it may be.
                    Append(token, Math.Clamp(_right - _x, 0, tokenWidth), role, style, link);
                    continue;
                }

                // The space can also be the last character of the text before this one, in another style.
                bool breakable = word.Length != token.Length || (_text.Length > 0 && _text[_text.Length - 1] == ' ');
                int needed = tokenWidth + (end == text.Length ? attachedWidth : 0);

                if (breakable && _lineHasContent && _x + needed > _right)
                {
                    _text.Append(token, 0, token.Length - word.Length);
                    NextLine();
                    Append(word, role, style, link);
                }
                else
                {
                    Append(token, tokenWidth, role, style, link);
                }
            }
        }

        private static IEnumerable<string> Tokenize(string text)
        {
            int i = 0;
            while (i < text.Length)
            {
                int start = i;
                while (i < text.Length && text[i] == ' ')
                {
                    i++;
                }

                while (i < text.Length && text[i] != ' ')
                {
                    i++;
                }

                yield return text.Substring(start, i - start);
            }
        }

        private void Append(string token, LayoutFontRole role, MarkdownStyle style, string? link)
            => Append(token, _measurer.Measure(token, _fonts.Get(role, style)).Width, role, style, link);

        private void Append(
            string token, int tokenWidth, LayoutFontRole role, MarkdownStyle style, string? link)
        {
            if (_runText.Length > 0
                && (role != _runRole || style != _runStyle || !string.Equals(link, _runLink, StringComparison.Ordinal)))
            {
                FlushRun();
            }

            if (_runText.Length == 0)
            {
                _runX = _x;
                _runWidth = 0;
                _runStart = _text.Length;
                _runRole = role;
                _runStyle = style;
                _runLink = link;
            }

            _runText.Append(token);
            _text.Append(token);

            _runWidth += tokenWidth;
            _x = _runX + _runWidth;
            _lineHeight = Math.Max(_lineHeight, LineHeightOf(role, style));
            _lineHasContent = true;
        }

        private int LineHeightOf(LayoutFontRole role, MarkdownStyle style)
        {
            if (!_lineHeights.TryGetValue((role, style), out int height))
            {
                height = _measurer.LineHeight(_fonts.Get(role, style));
                _lineHeights[(role, style)] = height;
            }

            return height;
        }

        private void FlushRun()
        {
            if (_runText.Length == 0)
            {
                return;
            }

            _runs.Add(new LayoutRun(
                _runText.ToString(),
                new Rectangle(_runX, _y, _runWidth, _lineHeight),
                _runStyle,
                _runRole,
                _runLink,
                null,
                _runStart));

            _runText.Clear();
            _runWidth = 0;
        }

        private void NextLine()
        {
            FlushLine();
            _x = _indent;
            _lineHeight = _baseLineHeight;
            _lineStart = _text.Length;
            _lineHasContent = false;
            _runs.Clear();
        }

        private void FlushLine()
        {
            FlushRun();
            if (_runs.Count == 0 && _text.Length == _lineStart)
            {
                return;
            }

            int right = 0;
            int top = _y + (_leading / 2);
            for (int i = 0; i < _runs.Count; i++)
            {
                LayoutRun run = _runs[i];

                _runs[i] = run with
                {
                    Bounds = new Rectangle(
                        run.Bounds.X, top, run.Bounds.Width, run.ImageSrc == null ? _lineHeight : run.Bounds.Height),
                };

                right = Math.Max(right, _runs[i].Bounds.Right);
            }

            int left = _runs.Count > 0 ? _runs[0].Bounds.X : _indent;
            _target.Add(new LineBox(
                new Rectangle(left, _y, Math.Max(0, right - left), _lineHeight + _leading),
                _runs.ToArray(),
                _lineStart,
                _text.Length - _lineStart));

            _widest = Math.Max(_widest, right);
            _y += _lineHeight + _leading;
        }
    }
}
