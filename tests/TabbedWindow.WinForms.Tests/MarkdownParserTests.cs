namespace TabbedWindow.WinForms.Tests;

public class MarkdownParserTests
{
    private static IReadOnlyList<MarkdownBlock> Parse(string markdown) => new MarkdownParser().Parse(markdown).Blocks;

    [Test]
    public void Parse_Null_HasNoBlocks()
        => Assert.That(new MarkdownParser().Parse(null).Blocks, Is.Empty);

    [Test]
    public void Parse_HeadingAndParagraph()
    {
        var blocks = Parse("## Title\n\nSome text");

        Assert.That(blocks, Has.Count.EqualTo(2));
        Assert.That(blocks[0], Is.InstanceOf<HeadingBlock>());
        Assert.That(((HeadingBlock)blocks[0]).Level, Is.EqualTo(2));
        Assert.That(blocks[1], Is.InstanceOf<ParagraphBlock>());
    }

    [Test]
    public void Parse_FrontMatter_IsItsOwnBlock()
    {
        var blocks = Parse("---\nname: writer\n---\n\nText");

        Assert.That(blocks[0], Is.InstanceOf<FrontMatterBlock>());
        Assert.That(((FrontMatterBlock)blocks[0]).Lines, Has.Count.EqualTo(1));
        Assert.That(blocks[1], Is.InstanceOf<ParagraphBlock>());
    }

    [Test]
    public void Parse_Table_HasHeaderAndRows()
    {
        var blocks = Parse("| a | b |\n|---|---|\n| 1 | 2 |");

        Assert.That(blocks, Has.Count.EqualTo(1));
        Assert.That(((TableBlock)blocks[0]).HasHeader, Is.True);
    }
}
