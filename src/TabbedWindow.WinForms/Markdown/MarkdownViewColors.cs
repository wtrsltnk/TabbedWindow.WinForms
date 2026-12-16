using System.Drawing;

namespace TabbedWindow.WinForms;

/// <summary>Colours of a <see cref="MarkdownView"/>; make a variant with a <c>with</c> expression.</summary>
public sealed record MarkdownViewColors
{
    public Color Background { get; init; }

    public Color Text { get; init; }

    public Color MutedText { get; init; }

    public Color Heading { get; init; }

    public Color Link { get; init; }

    public Color CodeText { get; init; }

    public Color CodeBackground { get; init; }

    public Color FrontMatterKey { get; init; }

    public Color FrontMatterValue { get; init; }

    public Color TableBorder { get; init; }

    public Color Rule { get; init; }

    public Color TableHeaderBackground { get; init; }

    public Color SelectionBackground { get; init; }

    public Color SelectionText { get; init; }

    public static MarkdownViewColors Dark { get; } = new()
    {
        Background = Color.FromArgb(29, 33, 36),   // as the selected tab button (AppPalette.ButtonBack)
        Text = Color.FromArgb(234, 234, 234),
        MutedText = Color.FromArgb(154, 154, 154),
        Heading = Color.FromArgb(255, 255, 255),
        Link = Color.FromArgb(76, 194, 255),
        CodeText = Color.FromArgb(222, 222, 222),
        CodeBackground = Color.FromArgb(45, 45, 48),
        FrontMatterKey = Color.FromArgb(86, 156, 214),
        FrontMatterValue = Color.FromArgb(206, 145, 120),
        TableBorder = Color.FromArgb(74, 74, 74),
        Rule = Color.FromArgb(74, 74, 74),
        TableHeaderBackground = Color.FromArgb(54, 54, 54),
        SelectionBackground = Color.FromArgb(38, 79, 120),
        SelectionText = Color.FromArgb(255, 255, 255),
    };

    public static MarkdownViewColors Light { get; } = new()
    {
        Background = Color.FromArgb(255, 255, 255),
        Text = Color.FromArgb(26, 26, 26),
        MutedText = Color.FromArgb(90, 90, 90),
        Heading = Color.FromArgb(0, 0, 0),
        Link = Color.FromArgb(0, 102, 204),
        CodeText = Color.FromArgb(26, 26, 26),
        CodeBackground = Color.FromArgb(243, 243, 243),
        FrontMatterKey = Color.FromArgb(4, 81, 165),
        FrontMatterValue = Color.FromArgb(163, 21, 21),
        TableBorder = Color.FromArgb(208, 208, 208),
        Rule = Color.FromArgb(208, 208, 208),
        TableHeaderBackground = Color.FromArgb(246, 246, 246),
        SelectionBackground = Color.FromArgb(173, 214, 255),
        SelectionText = Color.FromArgb(0, 0, 0),
    };
}
