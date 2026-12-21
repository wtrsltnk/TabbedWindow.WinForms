using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.Json.Serialization;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Where a window was, in screen pixels; see <see cref="TitleBarForm.CaptureWindowPlacement"/>. Can be
/// stored as JSON as it is.
/// </summary>
/// <param name="X">The left of the window when neither maximized nor minimized.</param>
/// <param name="Y">The top.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="State">The state of the window.</param>
/// <param name="MaximizedBeforeMinimize">Whether a minimized window was maximized before that.</param>
public sealed record WindowPlacement(int X, int Y, int Width, int Height, FormWindowState State, bool MaximizedBeforeMinimize)
{
    [JsonIgnore]
    internal Rectangle Bounds => new(X, Y, Width, Height);

    /// <summary>A minimized window comes back as it was before.</summary>
    [JsonIgnore]
    internal bool OpensMaximized
        => State == FormWindowState.Maximized || (State == FormWindowState.Minimized && MaximizedBeforeMinimize);

    /// <summary>Whether enough of a title bar is on one of the screens to drag the window with.</summary>
    internal static bool IsReachable(Rectangle titleBar, Size minimum, IEnumerable<Rectangle> workingAreas)
        => workingAreas.Any(area =>
        {
            var visible = Rectangle.Intersect(titleBar, area);
            return visible.Width >= minimum.Width && visible.Height >= minimum.Height;
        });
}
