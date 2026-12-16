using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

internal static class MarkdownPainter
{
    private const int PlaceholderPadding = 4;
    private const int LinkUnderlineOffset = 2;

    public static void Paint(
        Graphics g,
        MarkdownLayoutResult layout,
        MarkdownFonts fonts,
        ITextMeasurer measurer,
        MarkdownViewColors colors,
        MarkdownViewMetrics metrics,
        MarkdownSelection selection,
        Point scroll,
        Rectangle clientArea,
        Func<string, Image?>? images)
    {
        if (g == null || layout == null || fonts == null || measurer == null || colors == null)
        {
            return;
        }

        using (var background = new SolidBrush(colors.Background))
        {
            g.FillRectangle(background, clientArea);
        }

        g.SmoothingMode = SmoothingMode.AntiAlias;
        PaintCodeBackgrounds(g, layout, colors, metrics, scroll, clientArea);
        PaintTables(g, layout, fonts, measurer, colors, metrics, selection, scroll, clientArea, images);
        PaintRules(g, layout, colors, scroll, clientArea);

        foreach (LineBox line in VisibleLines(layout, scroll, clientArea))
        {
            PaintLine(g, line, fonts, measurer, colors, selection, scroll, images);
        }
    }

    private static void PaintLine(
        Graphics g,
        LineBox line,
        MarkdownFonts fonts,
        ITextMeasurer measurer,
        MarkdownViewColors colors,
        MarkdownSelection selection,
        Point scroll,
        Func<string, Image?>? images)
    {
        foreach (LayoutRun run in line.Runs)
        {
            Rectangle bounds = Offset(run.Bounds, scroll);
            if (run.ImageSrc != null)
            {
                PaintImage(g, run, bounds, fonts, colors, selection, images);
            }
            else
            {
                PaintTextRun(g, run, bounds, fonts, measurer, colors, selection);
            }
        }
    }

    private static void PaintCodeBackgrounds(
        Graphics g,
        MarkdownLayoutResult layout,
        MarkdownViewColors colors,
        MarkdownViewMetrics metrics,
        Point scroll,
        Rectangle clientArea)
    {
        if (layout.CodeBlockBounds.Count == 0)
        {
            return;
        }

        int radius = metrics != null ? metrics.CodeBlockCornerRadius : 0;
        using var brush = new SolidBrush(colors.CodeBackground);

        foreach (Rectangle rect in layout.CodeBlockBounds)
        {
            Rectangle onScreen = Offset(rect, scroll);
            if (!onScreen.IntersectsWith(clientArea))
            {
                continue;
            }

            if (radius <= 0)
            {
                g.FillRectangle(brush, onScreen);
                continue;
            }

            using GraphicsPath path = RoundedRectangle(onScreen, radius);
            g.FillPath(brush, path);
        }
    }

    private static void PaintRules(
        Graphics g,
        MarkdownLayoutResult layout,
        MarkdownViewColors colors,
        Point scroll,
        Rectangle clientArea)
    {
        if (layout.RuleBounds.Count == 0)
        {
            return;
        }

        SmoothingMode smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;

        using (var brush = new SolidBrush(colors.Rule))
        {
            foreach (Rectangle rule in layout.RuleBounds)
            {
                Rectangle onScreen = Offset(rule, scroll);
                if (onScreen.IntersectsWith(clientArea))
                {
                    g.FillRectangle(brush, onScreen);
                }
            }
        }

        g.SmoothingMode = smoothing;
    }

    private static void PaintTables(
        Graphics g,
        MarkdownLayoutResult layout,
        MarkdownFonts fonts,
        ITextMeasurer measurer,
        MarkdownViewColors colors,
        MarkdownViewMetrics metrics,
        MarkdownSelection selection,
        Point scroll,
        Rectangle clientArea,
        Func<string, Image?>? images)
    {
        foreach (TableBox table in layout.Tables)
        {
            if (!Offset(table.Bounds, scroll).IntersectsWith(clientArea))
            {
                continue;
            }

            SmoothingMode smoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            PaintTableHeader(g, table, colors, scroll);
            PaintTableBorders(g, table, colors, metrics, scroll);
            g.SmoothingMode = smoothing;

            foreach (TableRowBox row in table.Rows)
            {
                if (!Offset(row.Bounds, scroll).IntersectsWith(clientArea))
                {
                    continue;
                }

                foreach (TableCellBox cell in row.Cells)
                {
                    foreach (LineBox line in cell.Lines)
                    {
                        PaintLine(g, line, fonts, measurer, colors, selection, scroll, images);
                    }
                }
            }
        }
    }

    private static void PaintTableHeader(
        Graphics g, TableBox table, MarkdownViewColors colors, Point scroll)
    {
        if (!table.HasHeader || table.Rows.Count == 0)
        {
            return;
        }

        using var brush = new SolidBrush(colors.TableHeaderBackground);
        g.FillRectangle(brush, Offset(table.Rows[0].Bounds, scroll));
    }

    private static void PaintTableBorders(
        Graphics g,
        TableBox table,
        MarkdownViewColors colors,
        MarkdownViewMetrics metrics,
        Point scroll)
    {
        int thickness = Math.Max(1, metrics != null ? metrics.TableBorderThickness : 1);
        Rectangle bounds = Offset(table.Bounds, scroll);
        using var brush = new SolidBrush(colors.TableBorder);

        g.FillRectangle(brush, bounds.X, bounds.Y, bounds.Width, thickness);
        g.FillRectangle(brush, bounds.X, bounds.Bottom - thickness, bounds.Width, thickness);
        g.FillRectangle(brush, bounds.X, bounds.Y, thickness, bounds.Height);
        g.FillRectangle(brush, bounds.Right - thickness, bounds.Y, thickness, bounds.Height);

        for (int r = 0; r < table.Rows.Count; r++)
        {
            TableRowBox row = table.Rows[r];
            Rectangle onScreen = Offset(row.Bounds, scroll);

            if (r > 0)
            {
                g.FillRectangle(brush, bounds.X, onScreen.Y - thickness, bounds.Width, thickness);
            }

            for (int c = 1; c < row.Cells.Count; c++)
            {
                Rectangle cell = Offset(row.Cells[c].Bounds, scroll);
                g.FillRectangle(brush, cell.X - thickness, onScreen.Y, thickness, onScreen.Height);
            }
        }
    }

    private static void PaintTextRun(
        Graphics g,
        LayoutRun run,
        Rectangle bounds,
        MarkdownFonts fonts,
        ITextMeasurer measurer,
        MarkdownViewColors colors,
        MarkdownSelection selection)
    {
        Font font = fonts.Get(run.Role, run.Style);

        if ((run.Style & MarkdownStyle.Code) != 0 && run.Role != LayoutFontRole.Code)
        {
            using var chip = new SolidBrush(colors.CodeBackground);
            g.FillRectangle(chip, bounds);
        }

        int selectionStart = Math.Max(selection.Start - run.TextStart, 0);
        int selectionEnd = Math.Min(selection.End - run.TextStart, run.Text.Length);
        bool hasSelection = selectionEnd > selectionStart;

        if (hasSelection)
        {
            int left = measurer.Measure(run.Text.Substring(0, selectionStart), font).Width;
            int right = measurer.Measure(run.Text.Substring(0, selectionEnd), font).Width;

            using var brush = new SolidBrush(colors.SelectionBackground);
            g.FillRectangle(brush, new Rectangle(bounds.X + left, bounds.Y, right - left, bounds.Height));
        }

        Color normal = ColorOf(run, colors);
        if (hasSelection)
        {
            DrawSegment(g, run, bounds, font, measurer, 0, selectionStart, normal);
            DrawSegment(g, run, bounds, font, measurer, selectionStart, selectionEnd, colors.SelectionText);
            DrawSegment(g, run, bounds, font, measurer, selectionEnd, run.Text.Length, normal);
        }
        else
        {
            DrawSegment(g, run, bounds, font, measurer, 0, run.Text.Length, normal);
        }

        if (run.LinkTarget != null)
        {
            using var pen = new Pen(colors.Link);
            int y = bounds.Bottom - LinkUnderlineOffset;
            g.DrawLine(pen, bounds.Left, y, bounds.Right, y);
        }
    }

    private static void DrawSegment(
        Graphics g,
        LayoutRun run,
        Rectangle bounds,
        Font font,
        ITextMeasurer measurer,
        int from,
        int to,
        Color color)
    {
        if (to <= from)
        {
            return;
        }

        int offset = from == 0 ? 0 : measurer.Measure(run.Text.Substring(0, from), font).Width;
        TextRenderer.DrawText(
            g,
            run.Text.Substring(from, to - from),
            font,
            new Point(bounds.X + offset, bounds.Y),
            color,
            TextRendererMeasurer.Flags);
    }

    private static void PaintImage(
        Graphics g,
        LayoutRun run,
        Rectangle bounds,
        MarkdownFonts fonts,
        MarkdownViewColors colors,
        MarkdownSelection selection,
        Func<string, Image?>? images)
    {
        bool selected = selection.Start <= run.TextStart
            && selection.End >= run.TextStart + Math.Max(run.Text.Length, 1);

        if (selected)
        {
            using var brush = new SolidBrush(colors.SelectionBackground);
            g.FillRectangle(brush, bounds);
        }

        Image? image = images != null && run.ImageSrc != null ? images(run.ImageSrc) : null;
        if (image != null)
        {
            g.DrawImage(image, bounds);
            return;
        }

        using (var pen = new Pen(colors.MutedText))
        {
            g.DrawRectangle(pen, bounds.X, bounds.Y, Math.Max(0, bounds.Width - 1), Math.Max(0, bounds.Height - 1));
        }

        TextRenderer.DrawText(
            g,
            run.Text,
            fonts.Get(LayoutFontRole.Body, MarkdownStyle.None),
            new Point(bounds.X + PlaceholderPadding, bounds.Y + PlaceholderPadding),
            selected ? colors.SelectionText : colors.MutedText,
            TextRendererMeasurer.Flags);
    }

    private static Color ColorOf(LayoutRun run, MarkdownViewColors colors)
    {
        if (run.LinkTarget != null)
        {
            return colors.Link;
        }

        if (run.Role == LayoutFontRole.FrontMatterKey)
        {
            return colors.FrontMatterKey;
        }

        if (run.Role == LayoutFontRole.FrontMatterValue)
        {
            return colors.FrontMatterValue;
        }

        if ((run.Style & MarkdownStyle.Code) != 0 || run.Role == LayoutFontRole.Code)
        {
            return colors.CodeText;
        }

        if (run.Role == LayoutFontRole.ListMarker)
        {
            return colors.MutedText;
        }

        if (run.Role >= LayoutFontRole.Heading1 && run.Role <= LayoutFontRole.Heading5)
        {
            return colors.Heading;
        }

        return colors.Text;
    }

    private static IEnumerable<LineBox> VisibleLines(
        MarkdownLayoutResult layout, Point scroll, Rectangle clientArea)
    {
        int top = clientArea.Top + scroll.Y;
        int bottom = clientArea.Bottom + scroll.Y;

        for (int i = FirstLineBelow(layout, top); i < layout.Lines.Count; i++)
        {
            LineBox line = layout.Lines[i];
            if (line.Bounds.Top >= bottom)
            {
                break;
            }

            yield return line;
        }
    }

    private static int FirstLineBelow(MarkdownLayoutResult layout, int top)
    {
        int low = 0;
        int high = layout.Lines.Count;

        while (low < high)
        {
            int mid = (low + high) / 2;
            if (layout.Lines[mid].Bounds.Bottom <= top)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private static Rectangle Offset(Rectangle rect, Point scroll)
        => new Rectangle(rect.X - scroll.X, rect.Y - scroll.Y, rect.Width, rect.Height);

    private static GraphicsPath RoundedRectangle(Rectangle rect, int radius)
    {
        int diameter = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
        var path = new GraphicsPath();

        if (diameter <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }

        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
