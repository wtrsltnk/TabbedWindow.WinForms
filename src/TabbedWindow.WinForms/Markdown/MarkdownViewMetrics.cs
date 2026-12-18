using System;
using System.Collections.Generic;

namespace TabbedWindow.WinForms;

public sealed record MarkdownViewMetrics
{
    public int ContentPadding { get; init; } = 12;

    /// <summary>The width of the text, its padding included, when <see cref="MarkdownView.Fluid"/> is off.</summary>
    public int ContainerWidth { get; init; } = 800;

    public int ParagraphSpacing { get; init; } = 8;

    public int HeadingSpacing { get; init; } = 12;

    /// <summary>How far the text of each list level starts to the right of the level above it; the marker stands in that space.</summary>
    public int ListIndent { get; init; } = 20;

    /// <summary>Extra space between two items of a list.</summary>
    public int ListItemSpacing { get; init; }

    /// <summary>
    /// The height of a line of text, as a factor of the line height of the font: 1 is the font's own.
    /// For paragraphs, lists and tables; not for headings and code blocks.
    /// </summary>
    public float LineSpacing { get; init; } = 1.0f;

    public int CodeBlockPadding { get; init; } = 8;

    public int CodeBlockCornerRadius { get; init; } = 4;

    public int TableCellPadding { get; init; } = 4;

    public int TableMinColumnWidth { get; init; } = 40;

    public int TableBorderThickness { get; init; } = 1;

    public int RuleThickness { get; init; } = 1;

    public int RuleSpacing { get; init; } = 16;

    public IReadOnlyList<float> HeadingScales { get; init; } = new[] { 2.0f, 1.6f, 1.35f, 1.15f, 1.0f };

    /// <summary>The fonts of the headings, from level 1 on; deeper levels use the last one.</summary>
    public IReadOnlyList<MarkdownHeadingFont> HeadingFonts { get; init; } = new[] { new MarkdownHeadingFont() };

    public static MarkdownViewMetrics Default { get; } = new();

    public float HeadingScale(int level)
    {
        int index = Math.Clamp(level, 1, HeadingScales.Count) - 1;
        return HeadingScales[index];
    }

    internal MarkdownHeadingFont HeadingFont(int level)
        => HeadingFonts.Count == 0 ? new MarkdownHeadingFont() : HeadingFonts[Math.Clamp(level, 1, HeadingFonts.Count) - 1];

    public MarkdownViewMetrics Scale(float factor) => this with
    {
        ContentPadding = Round(ContentPadding, factor),
        ContainerWidth = Round(ContainerWidth, factor),
        ParagraphSpacing = Round(ParagraphSpacing, factor),
        HeadingSpacing = Round(HeadingSpacing, factor),
        ListIndent = Round(ListIndent, factor),
        ListItemSpacing = Round(ListItemSpacing, factor),
        CodeBlockPadding = Round(CodeBlockPadding, factor),
        CodeBlockCornerRadius = Round(CodeBlockCornerRadius, factor),
        TableCellPadding = Round(TableCellPadding, factor),
        TableMinColumnWidth = Round(TableMinColumnWidth, factor),
        TableBorderThickness = Round(TableBorderThickness, factor),
        RuleThickness = Round(RuleThickness, factor),
        RuleSpacing = Round(RuleSpacing, factor),
    };

    private static int Round(int value, float factor) => (int)Math.Round(value * factor);
}
