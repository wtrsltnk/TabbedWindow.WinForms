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
}
