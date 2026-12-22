using System.Collections.Generic;

namespace TabbedWindow.WinForms;

/// <summary>
/// The zoom steps of an <see cref="ImageView"/>. Wider than <see cref="MarkdownZoom"/>, because an
/// image can be a 16x16 icon as well as a photo of fifty megapixels.
/// </summary>
public static class ImageZoom
{
    public const float Default = 1.0f;

    private static readonly ZoomLadder Ladder = new(
    [
        0.1f, 0.125f, 0.167f, 0.25f, 0.333f, 0.5f, 0.667f,
        1.0f,
        1.5f, 2.0f, 3.0f, 4.0f, 6.0f, 8.0f, 12.0f, 16.0f,
    ],
    Default);

    public static IReadOnlyList<float> Steps => Ladder.Steps;

    public static float Min => Ladder.Min;

    public static float Max => Ladder.Max;

    /// <summary><paramref name="value"/> between <see cref="Min"/> and <see cref="Max"/>; NaN becomes <see cref="Default"/>.</summary>
    public static float Clamp(float value) => Ladder.Clamp(value);

    /// <summary>The next step up (positive <paramref name="direction"/>) or down (negative); 0 only clamps.</summary>
    public static float Step(float current, int direction) => Ladder.Step(current, direction);
}
