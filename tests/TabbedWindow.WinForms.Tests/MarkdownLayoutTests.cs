using System.Drawing;

namespace TabbedWindow.WinForms.Tests;

public class MarkdownLayoutTests
{
    private static readonly Font TextFont = new("Segoe UI", 11F);

    private static MarkdownLayoutResult Layout(string markdown, MarkdownViewMetrics metrics, int width = 600)
    {
        using var fonts = new MarkdownFonts(TextFont, metrics, "Consolas");
        return MarkdownLayout.Compute(new MarkdownParser().Parse(markdown), width, fonts, new TextRendererMeasurer(), metrics, null);
    }

    [Test]
    public void List_HasBulletsInTheIndent()
    {
        var metrics = new MarkdownViewMetrics { ListIndent = 40 };

        var lines = Layout("- one\n  - two", metrics).Lines;

        Assert.Multiple(() =>
        {
            Assert.That(lines[0].Runs[0].Text, Is.EqualTo("\u2022 "));
            Assert.That(lines[0].Runs[0].Bounds.X, Is.GreaterThan(metrics.ContentPadding));
            Assert.That(lines[0].Runs[1].Bounds.X, Is.EqualTo(metrics.ContentPadding + 40));
            Assert.That(lines[1].Runs[1].Bounds.X, Is.EqualTo(metrics.ContentPadding + 80));
        });
    }

    [Test]
    public void List_WrappedLinesStartBelowTheText()
    {
        var lines = Layout("- " + string.Join(" ", Enumerable.Repeat("word", 100)), new MarkdownViewMetrics()).Lines;

        Assert.That(lines, Has.Count.GreaterThan(1));
        Assert.That(lines[1].Runs[0].Bounds.X, Is.EqualTo(lines[0].Runs[1].Bounds.X));
    }

    [Test]
    public void List_WideNumberDoesNotOverlapTheText()
    {
        var line = Layout("1234567. text", new MarkdownViewMetrics { ListIndent = 10 }).Lines[0];

        Assert.That(line.Runs[1].Bounds.X, Is.GreaterThanOrEqualTo(line.Runs[0].Bounds.Right));
        Assert.That(line.Runs[0].Bounds.X, Is.GreaterThanOrEqualTo(12));
    }

    [Test]
    public void ListItemSpacing_SeparatesTheItems()
    {
        var lines = Layout("- one\n- two", new MarkdownViewMetrics { ListItemSpacing = 7 }).Lines;

        Assert.That(lines[1].Bounds.Top - lines[0].Bounds.Bottom, Is.EqualTo(7));
    }

    [Test]
    public void LineSpacing_MakesTextLinesHigher_NotHeadingsAndCode()
    {
        const string markdown = "# Title\n\ntext\n\n```\ncode\n```";
        var normal = Layout(markdown, new MarkdownViewMetrics()).Lines;
        var wide = Layout(markdown, new MarkdownViewMetrics { LineSpacing = 1.5f }).Lines;

        Assert.Multiple(() =>
        {
            Assert.That(wide[0].Bounds.Height, Is.EqualTo(normal[0].Bounds.Height));
            Assert.That(wide[1].Bounds.Height, Is.EqualTo(normal[1].Bounds.Height * 1.5).Within(1));
            Assert.That(wide[2].Bounds.Height, Is.EqualTo(normal[2].Bounds.Height));
            // The text itself keeps its height, in the middle of the line.
            Assert.That(wide[1].Runs[0].Bounds.Height, Is.EqualTo(normal[1].Bounds.Height));
            Assert.That(wide[1].Runs[0].Bounds.Top, Is.GreaterThan(wide[1].Bounds.Top));
        });
    }

    [Test]
    public void HeadingFonts_PerLevel_TheLastForDeeperLevels()
    {
        var metrics = new MarkdownViewMetrics { HeadingFonts = [new("Segoe UI Light", Bold: false), new("No such font")] };
        using var fonts = new MarkdownFonts(TextFont, metrics, "Consolas");

        var first = fonts.Get(LayoutFontRole.Heading1, MarkdownStyle.None);
        var third = fonts.Get(LayoutFontRole.Heading3, MarkdownStyle.None);

        Assert.Multiple(() =>
        {
            Assert.That(first.FontFamily.Name, Is.EqualTo("Segoe UI Light"));
            Assert.That(first.Bold, Is.False);
            Assert.That(third.FontFamily.Name, Is.EqualTo("Segoe UI"));
            Assert.That(third.Bold, Is.True);
        });
    }

    [Test]
    public void HeadingFonts_ByDefaultBoldInTheFontOfTheText()
    {
        using var fonts = new MarkdownFonts(TextFont, MarkdownViewMetrics.Default, "Consolas");

        var font = fonts.Get(LayoutFontRole.Heading1, MarkdownStyle.None);

        Assert.That((font.FontFamily.Name, font.Bold), Is.EqualTo(("Segoe UI", true)));
    }

    [TestCase("Some plain words that wrap over several lines, with a comma here and there, and then a few words more to fill them.")]
    [TestCase("Some **bold**, in *italic* or in `inline code`, and a [link with words](x). Then **more bold**; `code`, `code`. And *so* on (**really**).")]
    [TestCase("- An item with **bold**, *italic* and `code`, long enough to wrap on a narrow view.\n  - Deeper `code`, **bold**.")]
    [TestCase("| Part | Where |\n|---|---|\n| `ChatInputControl` | the **Chat** tab, with `code`, and more words |\n| `A`, `B`, `C` | another *cell*, that wraps |")]
    [TestCase("```\ncode\n```\n\n---")]
    public void Text_StaysWithinTheWidth(string markdown)
    {
        var tooWide = Enumerable.Range(300, 1100)
            .Select(width => (Width: width, Content: Layout(markdown, MarkdownViewMetrics.Default, width).ContentSize.Width))
            .Where(result => result.Content > result.Width)
            .ToList();

        Assert.That(tooWide, Is.Empty);
    }
}
