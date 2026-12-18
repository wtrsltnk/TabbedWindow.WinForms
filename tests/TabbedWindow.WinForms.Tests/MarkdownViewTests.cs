namespace TabbedWindow.WinForms.Tests;

[Apartment(ApartmentState.STA)]
public class MarkdownViewTests
{
    [Test]
    public void SelectAll_SelectsTheTextWithoutTheMarkup()
    {
        using var view = new MarkdownView { Width = 400, Height = 300, Markdown = "# Title\n\nSome **bold** text" };

        view.SelectAll();

        Assert.That(view.SelectedText, Does.Contain("Title").And.Contain("Some bold text"));
    }

    [Test]
    public void MeasureContent_NarrowerIsHigher()
    {
        using var view = new MarkdownView { Markdown = string.Join(" ", Enumerable.Repeat("word", 200)) };

        Assert.That(view.MeasureContent(200).Height, Is.GreaterThan(view.MeasureContent(800).Height));
    }

    [Test]
    public void NotFluid_LimitsTheTextAndCentresIt()
    {
        using var view = new MarkdownView { Width = 2400, Height = 5000, Markdown = string.Join(" ", Enumerable.Repeat("word", 1000)) };
        var container = view.LogicalToDeviceUnits(800);
        var fluid = view.ContentSize;

        view.Fluid = false;

        Assert.Multiple(() =>
        {
            Assert.That(fluid.Width, Is.GreaterThan(container));
            Assert.That(view.ContentSize.Width, Is.LessThanOrEqualTo(container));
            Assert.That(view.ContentSize.Height, Is.GreaterThan(fluid.Height));
            Assert.That(view.ContentLeft, Is.EqualTo((2400 - container) / 2));
        });

        view.Fluid = true;
        Assert.That((view.ContentSize, view.ContentLeft), Is.EqualTo((fluid, 0)));
    }

    [Test]
    public void NotFluid_InANarrowView_UsesItsWidth()
    {
        using var view = new MarkdownView { Width = 300, Height = 5000, Markdown = string.Join(" ", Enumerable.Repeat("word", 100)) };
        var fluid = view.ContentSize;

        view.Fluid = false;

        Assert.That((view.ContentSize, view.ContentLeft), Is.EqualTo((fluid, 0)));
    }
}
