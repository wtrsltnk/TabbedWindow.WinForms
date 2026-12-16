using System;
using System.Collections.Generic;
using System.Drawing;

namespace TabbedWindow.WinForms;

internal static class MarkdownHitTest
{
    public static int IndexAt(
        MarkdownLayoutResult layout, MarkdownFonts fonts, ITextMeasurer measurer, Point point)
    {
        if (layout == null || (layout.Lines.Count == 0 && layout.Tables.Count == 0))
        {
            return 0;
        }

        if (point.Y < ContentTop(layout))
        {
            return 0;
        }

        if (point.Y >= ContentBottom(layout))
        {
            return layout.Text.Length;
        }

        TableBox? table = TableAt(layout, point.Y);
        if (table != null)
        {
            TableCellBox cell = CellAt(RowAt(table, point.Y), point.X);
            return cell.Lines.Count == 0
                ? cell.TextStart
                : IndexIn(cell.Lines, fonts, measurer, point);
        }

        return layout.Lines.Count == 0 ? 0 : IndexIn(layout.Lines, fonts, measurer, point);
    }

    public static LayoutRun? RunAt(MarkdownLayoutResult layout, Point point)
    {
        if (layout == null)
        {
            return null;
        }

        TableBox? table = TableAt(layout, point.Y);
        if (table != null)
        {
            foreach (TableCellBox cell in RowAt(table, point.Y).Cells)
            {
                foreach (LineBox line in cell.Lines)
                {
                    foreach (LayoutRun run in line.Runs)
                    {
                        if (run.Bounds.Contains(point))
                        {
                            return run;
                        }
                    }
                }
            }

            return null;
        }

        foreach (LineBox line in layout.Lines)
        {
            if (point.Y < line.Bounds.Top || point.Y >= line.Bounds.Bottom)
            {
                continue;
            }

            foreach (LayoutRun run in line.Runs)
            {
                if (run.Bounds.Contains(point))
                {
                    return run;
                }
            }

            return null;
        }

        return null;
    }

    private static int IndexIn(
        IReadOnlyList<LineBox> lines, MarkdownFonts fonts, ITextMeasurer measurer, Point point)
    {
        int lineIndex = FindLine(lines, point.Y);
        if (lineIndex < 0)
        {
            return lines[0].TextStart;
        }

        LineBox line = lines[lineIndex];
        if (point.Y >= line.Bounds.Bottom)
        {
            return EndOf(line);
        }

        if (line.Runs.Count == 0 || point.X < line.Bounds.Left)
        {
            return line.TextStart;
        }

        if (point.X >= line.Bounds.Right)
        {
            return EndOf(line);
        }

        foreach (LayoutRun run in line.Runs)
        {
            if (point.X >= run.Bounds.Right)
            {
                continue;
            }

            if (run.ImageSrc != null)
            {
                return point.X < run.Bounds.X + (run.Bounds.Width / 2)
                    ? run.TextStart
                    : run.TextStart + run.Text.Length;
            }

            return run.TextStart + CharIndexAt(run, fonts, measurer, point.X - run.Bounds.X);
        }

        return EndOf(line);
    }

    private static TableBox? TableAt(MarkdownLayoutResult layout, int y)
    {
        foreach (TableBox table in layout.Tables)
        {
            if (y >= table.Bounds.Top && y < table.Bounds.Bottom)
            {
                return table;
            }
        }

        return null;
    }

    private static TableRowBox RowAt(TableBox table, int y)
    {
        for (int r = 0; r < table.Rows.Count; r++)
        {
            if (y < table.Rows[r].Bounds.Bottom)
            {
                return table.Rows[r];
            }
        }

        return table.Rows[table.Rows.Count - 1];
    }

    private static TableCellBox CellAt(TableRowBox row, int x)
    {
        for (int c = 0; c < row.Cells.Count; c++)
        {
            if (x < row.Cells[c].Bounds.Right)
            {
                return row.Cells[c];
            }
        }

        return row.Cells[row.Cells.Count - 1];
    }

    private static int ContentTop(MarkdownLayoutResult layout)
    {
        int top = layout.Lines.Count > 0 ? layout.Lines[0].Bounds.Top : int.MaxValue;

        foreach (TableBox table in layout.Tables)
        {
            top = Math.Min(top, table.Bounds.Top);
        }

        return top;
    }

    private static int ContentBottom(MarkdownLayoutResult layout)
    {
        int bottom = layout.Lines.Count > 0
            ? layout.Lines[layout.Lines.Count - 1].Bounds.Bottom
            : 0;

        foreach (TableBox table in layout.Tables)
        {
            bottom = Math.Max(bottom, table.Bounds.Bottom);
        }

        return bottom;
    }

    private static int FindLine(IReadOnlyList<LineBox> lines, int y)
    {
        if (y < lines[0].Bounds.Top)
        {
            return -1;
        }

        int low = 0;
        int high = lines.Count - 1;
        int best = 0;

        while (low <= high)
        {
            int mid = (low + high) / 2;
            Rectangle bounds = lines[mid].Bounds;

            if (y < bounds.Top)
            {
                high = mid - 1;
            }
            else if (y >= bounds.Bottom)
            {
                best = mid;
                low = mid + 1;
            }
            else
            {
                return mid;
            }
        }

        return best;
    }

    private static int EndOf(LineBox line)
    {
        if (line.Runs.Count == 0)
        {
            return line.TextStart;
        }

        LayoutRun last = line.Runs[line.Runs.Count - 1];
        return last.TextStart + last.Text.Length;
    }

    private static int CharIndexAt(
        LayoutRun run, MarkdownFonts fonts, ITextMeasurer measurer, int dx)
    {
        Font font = fonts.Get(run.Role, run.Style);
        int low = 0;
        int high = run.Text.Length;

        while (low < high)
        {
            int mid = (low + high) / 2;
            int width = measurer.Measure(run.Text.Substring(0, mid + 1), font).Width;
            if (width <= dx)
            {
                low = mid + 1;
            }
            else
            {
                high = mid;
            }
        }

        int before = measurer.Measure(run.Text.Substring(0, low), font).Width;
        if (low < run.Text.Length)
        {
            int after = measurer.Measure(run.Text.Substring(0, low + 1), font).Width;
            if (dx - before >= after - dx)
            {
                return low + 1;
            }
        }

        return low;
    }
}
