using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

public class ImageViewLayoutTests
{
    [Test]
    public void FitScale_ShrinksALargeImageButNeverEnlargesASmallOne()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ImageViewLayout.FitScale(new Size(2000, 1000), new Size(1000, 1000)), Is.EqualTo(0.5f));
            Assert.That(ImageViewLayout.FitScale(new Size(16, 16), new Size(1000, 1000)), Is.EqualTo(1f));
            Assert.That(ImageViewLayout.FitScale(Size.Empty, new Size(1000, 1000)), Is.EqualTo(1f));
        });
    }

    [Test]
    public void Destination_CentresAnImageThatFits()
    {
        var bounds = ImageViewLayout.Destination(new Size(100, 50), new Size(300, 200), 1f, new Point(40, 40));

        Assert.That(bounds, Is.EqualTo(new Rectangle(100, 75, 100, 50)));
    }

    [Test]
    public void ClampPan_ShowsNoBackgroundAlongAnEdge()
    {
        var image = new Size(1001, 100);
        var client = new Size(200, 200);

        var right = ImageViewLayout.Destination(image, client, 1f, new Point(-5000, 0));
        var left = ImageViewLayout.Destination(image, client, 1f, new Point(5000, 0));

        Assert.Multiple(() =>
        {
            Assert.That(right.Right, Is.EqualTo(client.Width));
            Assert.That(left.Left, Is.EqualTo(0));
            Assert.That(right.Top, Is.EqualTo(50));   // fits vertically, so centred
        });
    }

    [Test]
    public void PanForZoomAt_KeepsThePixelUnderTheAnchor()
    {
        var image = new Size(1000, 1000);
        var client = new Size(400, 400);
        var anchor = new Point(100, 300);
        var before = ImageViewLayout.Destination(image, client, 1f, Point.Empty);

        var pan = ImageViewLayout.PanForZoomAt(image, client, 1f, 2f, Point.Empty, anchor);
        var after = ImageViewLayout.Destination(image, client, 2f, pan);

        Assert.Multiple(() =>
        {
            Assert.That((anchor.X - after.X) / 2.0, Is.EqualTo(anchor.X - before.X).Within(1));
            Assert.That((anchor.Y - after.Y) / 2.0, Is.EqualTo(anchor.Y - before.Y).Within(1));
        });
    }

    [Test]
    public void InterpolationFor_KeepsPixelsSharpWhenEnlarged()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ImageViewLayout.InterpolationFor(0.5f), Is.EqualTo(InterpolationMode.HighQualityBicubic));
            Assert.That(ImageViewLayout.InterpolationFor(1.5f), Is.EqualTo(InterpolationMode.Bilinear));
            Assert.That(ImageViewLayout.InterpolationFor(4f), Is.EqualTo(InterpolationMode.NearestNeighbor));
        });
    }

    [Test]
    public void ImageZoom_StepsThroughOneHundredPercent()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ImageZoom.Step(0.8f, 1), Is.EqualTo(1f));
            Assert.That(ImageZoom.Step(ImageZoom.Max, 1), Is.EqualTo(ImageZoom.Max));
            Assert.That(ImageZoom.Clamp(float.NaN), Is.EqualTo(ImageZoom.Default));
        });
    }
}

[Apartment(ApartmentState.STA)]
public class ImageViewTests
{
    [Test]
    public void Zoom_WhileFitted_IsTheFactorOfTheFit()
    {
        using var bitmap = new Bitmap(800, 400);
        using var view = new ImageView { Width = 400, Height = 400, Image = bitmap };

        Assert.Multiple(() =>
        {
            Assert.That(view.FitMode, Is.EqualTo(ImageFitMode.Fit));
            Assert.That(view.Zoom, Is.EqualTo(0.5f));
        });
    }

    [Test]
    public void SettingZoom_SwitchesToManual_AndANewImageFitsAgain()
    {
        using var first = new Bitmap(800, 400);
        using var second = new Bitmap(100, 100);
        using var view = new ImageView { Width = 400, Height = 400, Image = first };
        var changes = 0;
        view.ZoomChanged += (_, _) => changes++;

        view.Zoom = 2f;
        var manual = view.FitMode;
        view.Image = second;

        Assert.Multiple(() =>
        {
            Assert.That(manual, Is.EqualTo(ImageFitMode.Manual));
            Assert.That(view.FitMode, Is.EqualTo(ImageFitMode.Fit));
            Assert.That(view.Zoom, Is.EqualTo(1f));
            Assert.That(changes, Is.EqualTo(2));
        });
    }

    [Test]
    public void Zoom_IsClamped()
    {
        using var bitmap = new Bitmap(10, 10);
        using var view = new ImageView { Width = 100, Height = 100, Image = bitmap };

        view.Zoom = 1000f;

        Assert.That(view.Zoom, Is.EqualTo(ImageZoom.Max));
    }

    [Test]
    public void ZoomToActualSize_ShowsTheImageCentredAt100Percent()
    {
        using var bitmap = new Bitmap(1000, 600);
        using var view = new ImageView { Width = 400, Height = 300, Image = bitmap };

        view.ZoomToActualSize();

        Assert.That(view.GetImageBounds(), Is.EqualTo(new Rectangle(-300, -150, 1000, 600)));
    }

    [Test]
    public void GetImageBounds_IsEmptyWithoutAnImage()
    {
        using var view = new ImageView { Width = 100, Height = 100 };

        Assert.That(view.GetImageBounds(), Is.EqualTo(Rectangle.Empty));
    }
}
