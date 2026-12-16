using System;
using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal sealed class ZoomLadder(
    float[] steps,
    float defaultZoom)
{
    // Must stay well below the smallest step, or float noise makes adjacent steps compare wrongly.
    private const float Epsilon = 0.001f;

    public IReadOnlyList<float> Steps => steps;

    public float Min => steps[0];

    public float Max => steps[^1];

    public float Clamp(float value)
    {
        if (float.IsNaN(value))
        {
            return defaultZoom;
        }

        return Math.Clamp(value, Min, Max);
    }

    public float Step(float current, int direction)
    {
        float zoom = Clamp(current);

        if (direction > 0)
        {
            foreach (float step in steps)
            {
                if (step > zoom + Epsilon)
                {
                    return step;
                }
            }

            return Max;
        }

        if (direction < 0)
        {
            for (int i = steps.Length - 1; i >= 0; i--)
            {
                if (steps[i] < zoom - Epsilon)
                {
                    return steps[i];
                }
            }

            return Min;
        }

        return zoom;
    }
}
