using System;
using System.Collections.Generic;

namespace TabbedWindow.WinForms;

public sealed record MarkdownViewMetrics
{
    public int ContentPadding { get; init; } = 12;

    public int ParagraphSpacing { get; init; } = 8;

    public int HeadingSpacing { get; init; } = 12;

    public int ListIndent { get; init; } = 20;

    public int CodeBlockPadding { get; init; } = 8;

    public int CodeBlockCornerRadius { get; init; } = 4;

    public int TableCellPadding { get; init; } = 4;

    public int TableMinColumnWidth { get; init; } = 40;

    public int TableBorderThickness { get; init; } = 1;

    public int RuleThickness { get; init; } = 1;

    public int RuleSpacing { get; init; } = 16;

    public IReadOnlyList<float> HeadingScales { get; init; } = new[] { 2.0f, 1.6f, 1.35f, 1.15f, 1.0f };

    public static MarkdownViewMetrics Default { get; } = new();

    public float HeadingScale(int level)
    {
        int index = Math.Clamp(level, 1, HeadingScales.Count) - 1;
        return HeadingScales[index];
    }

    public MarkdownViewMetrics Scale(float factor) => this with
    {
        ContentPadding = Round(ContentPadding, factor),
        ParagraphSpacing = Round(ParagraphSpacing, factor),
        HeadingSpacing = Round(HeadingSpacing, factor),
        ListIndent = Round(ListIndent, factor),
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
