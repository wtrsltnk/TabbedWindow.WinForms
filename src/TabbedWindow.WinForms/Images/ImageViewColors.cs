using System.Drawing;

namespace TabbedWindow.WinForms;

/// <summary>
/// Colours of an <see cref="ImageView"/>; make a variant with a <c>with</c> expression:
/// <c>ImageViewColors.Dark with { Background = Color.Black }</c>.
/// </summary>
/// <remarks>
/// There is no checkerboard behind transparent parts on purpose: on a dark background transparent
/// simply is dark, and that reads fine.
/// </remarks>
public sealed record ImageViewColors
{
    /// <summary>Around the image.</summary>
    public Color Background { get; init; }

    /// <summary>The text of <see cref="ImageView.Message"/>.</summary>
    public Color Text { get; init; }

    /// <summary>A thin line around the image, so a light photo does not run into the background.</summary>
    public Color Border { get; init; }

    public static ImageViewColors Dark { get; } = new()
    {
        Background = Color.FromArgb(29, 33, 36),   // as the selected tab button (AppPalette.ButtonBack)
        Text = Color.FromArgb(154, 154, 154),
        Border = Color.FromArgb(74, 74, 74),
    };

    public static ImageViewColors Light { get; } = new()
    {
        Background = Color.FromArgb(250, 250, 250),
        Text = Color.FromArgb(90, 90, 90),
        Border = Color.FromArgb(208, 208, 208),
    };
}
