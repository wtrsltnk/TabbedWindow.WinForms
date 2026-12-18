namespace TabbedWindow.WinForms;

/// <summary>The font of a heading level in a <see cref="MarkdownView"/>; its size is in <see cref="MarkdownViewMetrics.HeadingScales"/>.</summary>
/// <param name="Family">A font family such as "Segoe UI Light"; null, or a family that is not installed, is the font of the text.</param>
/// <param name="Bold">Whether the heading is bold. Turn it off for a family that has a weight of its own.</param>
public sealed record MarkdownHeadingFont(string? Family = null, bool Bold = true);
