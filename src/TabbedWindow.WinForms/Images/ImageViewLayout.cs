using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TabbedWindow.WinForms;

/// <summary>
/// Where an <see cref="ImageView"/> draws its image for a zoom and a pan, without any WinForms state.
/// </summary>
/// <remarks>
/// The pan is an offset in client pixels from the centred position, not an absolute position. Zero
/// always means centred, whatever the zoom, so an image that is zoomed out until it fits ends up in
/// the middle by itself.
/// </remarks>
public static class ImageViewLayout
{
    /// <summary>
    /// The factor at which <paramref name="image"/> just fits in <paramref name="client"/>, never above
    /// 1: a 16x16 icon stretched over the screen is only mush. An empty size gives 1.
    /// </summary>
    public static float FitScale(Size image, Size client)
    {
        if (image.Width <= 0 || image.Height <= 0 || client.Width <= 0 || client.Height <= 0)
        {
            return 1.0f;
        }

        float scale = Math.Min((float)client.Width / image.Width, (float)client.Height / image.Height);
        return Math.Min(scale, 1.0f);
    }

    /// <summary>The size of <paramref name="image"/> at <paramref name="zoom"/>, at least 1x1 so it never disappears.</summary>
    public static Size Scaled(Size image, float zoom)
    {
        if (image.Width <= 0 || image.Height <= 0)
        {
            return Size.Empty;
        }

        return new Size(
            Math.Max(1, (int)Math.Round(image.Width * (double)zoom)),
            Math.Max(1, (int)Math.Round(image.Height * (double)zoom)));
    }

    /// <summary>
    /// Where the image is drawn: centred in a direction in which it is smaller than the area, and
    /// moved by <paramref name="pan"/> otherwise.
    /// </summary>
    public static Rectangle Destination(Size image, Size client, float zoom, Point pan)
    {
        Size scaled = Scaled(image, zoom);
        if (scaled.IsEmpty)
        {
            return Rectangle.Empty;
        }

        Point clamped = ClampPan(image, client, zoom, pan);
        return new Rectangle(
            ((client.Width - scaled.Width) / 2) + clamped.X,
            ((client.Height - scaled.Height) / 2) + clamped.Y,
            scaled.Width,
            scaled.Height);
    }

    /// <summary>
    /// <paramref name="pan"/> limited so that no background shows along an edge the image is large
    /// enough to fill. In a direction in which the image fits, the pan becomes 0 (centred).
    /// </summary>
    public static Point ClampPan(Size image, Size client, float zoom, Point pan)
    {
        Size scaled = Scaled(image, zoom);
        return new Point(
            ClampAxis(pan.X, scaled.Width, client.Width),
            ClampAxis(pan.Y, scaled.Height, client.Height));
    }

    /// <summary>
    /// The pan that keeps the image pixel under <paramref name="anchor"/> in its place while the zoom
    /// goes from <paramref name="oldZoom"/> to <paramref name="newZoom"/>, so the image does not jump
    /// away at every step of the mouse wheel.
    /// </summary>
    public static Point PanForZoomAt(Size image, Size client, float oldZoom, float newZoom, Point pan, Point anchor)
    {
        Rectangle before = Destination(image, client, oldZoom, pan);
        if (before.IsEmpty || oldZoom <= 0f)
        {
            return Point.Empty;
        }

        // The point in the image itself, in unscaled pixels, that is under the anchor now.
        double imageX = (anchor.X - before.X) / (double)oldZoom;
        double imageY = (anchor.Y - before.Y) / (double)oldZoom;

        Size scaled = Scaled(image, newZoom);
        int centredX = (client.Width - scaled.Width) / 2;
        int centredY = (client.Height - scaled.Height) / 2;

        var wanted = new Point(
            (int)Math.Round(anchor.X - (imageX * newZoom) - centredX),
            (int)Math.Round(anchor.Y - (imageY * newZoom) - centredY));

        return ClampPan(image, client, newZoom, wanted);
    }

    /// <summary>
    /// Bicubic below 100% so photos stay smooth, nearest neighbour from 200% so pixels stay sharp, and
    /// bilinear in between.
    /// </summary>
    public static InterpolationMode InterpolationFor(float zoom)
    {
        if (float.IsNaN(zoom) || zoom < 1.0f)
        {
            return InterpolationMode.HighQualityBicubic;
        }

        return zoom >= 2.0f ? InterpolationMode.NearestNeighbor : InterpolationMode.Bilinear;
    }

    /// <summary>The pan on one axis: 0 while the image fits, otherwise between aligned left and aligned right.</summary>
    /// <remarks>
    /// The limits are computed from the centred position, not from half the overflow, so the last
    /// pixel column can be reached with an odd overflow too.
    /// </remarks>
    private static int ClampAxis(int pan, int scaled, int client)
    {
        if (scaled <= client)
        {
            return 0;
        }

        int centred = (client - scaled) / 2;
        return Math.Clamp(pan, client - scaled - centred, -centred);
    }
}
