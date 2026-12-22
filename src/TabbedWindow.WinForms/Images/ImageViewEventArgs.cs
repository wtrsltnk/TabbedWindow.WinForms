using System;

namespace TabbedWindow.WinForms;

/// <summary>How an <see cref="ImageView"/> puts the image on its area.</summary>
public enum ImageFitMode
{
    /// <summary>Fits the image in the area, but never enlarges it beyond 100%.</summary>
    Fit,

    /// <summary>The zoom set with <see cref="ImageView.Zoom"/>.</summary>
    Manual,
}

/// <summary>
/// Asks the application for the previous or next image. The view does not do that itself: it would
/// have to list the folder, and it does no I/O.
/// </summary>
public sealed class ImageStepEventArgs(int direction) : EventArgs
{
    /// <summary>-1 for the previous image, +1 for the next.</summary>
    public int Direction { get; } = direction;
}
