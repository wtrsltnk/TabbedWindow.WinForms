using System.Collections.Generic;

namespace TabbedWindow.WinForms;

public static class MarkdownZoom
{
    public const float Default = 1.0f;

    private static readonly ZoomLadder Ladder = new(
    [
        0.5f, 0.67f, 0.8f, 0.9f, 1.0f, 1.1f, 1.25f, 1.5f, 1.75f, 2.0f, 2.5f, 3.0f,
    ],
    Default);

    public static IReadOnlyList<float> Steps => Ladder.Steps;

    public static float Min => Ladder.Min;

    public static float Max => Ladder.Max;

    public static float Clamp(float value) => Ladder.Clamp(value);

    public static float Step(float current, int direction) => Ladder.Step(current, direction);
}
