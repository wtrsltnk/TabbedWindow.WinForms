using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

[Apartment(ApartmentState.STA)]
public class ChatInputControlTests
{
    private ChatInputControl _input = null!;
    private List<ChatInputEventArgs> _sent = null!;

    [SetUp]
    public void SetUp()
    {
        _input = new ChatInputControl { Width = 500 };
        _input.CreateControl();
        _sent = [];
        _input.MessageSubmitted += (_, e) => _sent.Add(e);
    }

    [TearDown]
    public void TearDown() => _input.Dispose();

    [Test]
    public void Submit_SendsTheTrimmedText_AndEmptiesTheInput()
    {
        _input.Text = "  Hello \r\n";

        _input.Submit();

        Assert.That(_sent, Has.Count.EqualTo(1));
        Assert.That(_sent[0].Text, Is.EqualTo("Hello"));
        Assert.That(_sent[0].Images, Is.Empty);
        Assert.That(_input.Text, Is.Empty);
    }

    [Test]
    public void Submit_WithoutText_SendsNothing()
    {
        _input.Text = " \r\n ";

        _input.Submit();

        Assert.That(_sent, Is.Empty);
    }

    [Test]
    public void Submit_WhileGenerating_KeepsTheText()
    {
        _input.Text = "Next";
        _input.Generating = true;

        _input.Submit();

        Assert.That(_sent, Is.Empty);
        Assert.That(_input.Text, Is.EqualTo("Next"));
    }

    [Test]
    public void PreferredHeight_GrowsWithTheText_UpToAMaximum()
    {
        int HeightOf(string text)
        {
            _input.Text = text;
            return _input.PreferredHeight;
        }

        var one = HeightOf("a");
        var three = HeightOf("a\r\nb\r\nc");
        var wrapped = HeightOf(string.Concat(Enumerable.Repeat("word ", 60)));
        var eight = HeightOf(string.Join("\r\n", Enumerable.Repeat("a", 8)));
        var fifty = HeightOf(string.Join("\r\n", Enumerable.Repeat("a", 50)));

        Assert.That(one, Is.GreaterThan(0));
        Assert.That(three, Is.GreaterThan(one));
        Assert.That(wrapped, Is.GreaterThan(one));
        Assert.That(eight, Is.GreaterThan(three));
        Assert.That(fifty, Is.EqualTo(eight));
        Assert.That(HeightOf(""), Is.EqualTo(one));
    }

    [Test]
    public void DockedAtTheBottom_SetsItsOwnHeight()
    {
        using var form = new Form();
        _input.Dock = DockStyle.Bottom;
        form.Controls.Add(_input);

        _input.Text = "a\r\nb\r\nc\r\nd";

        Assert.That(_input.Height, Is.EqualTo(_input.PreferredHeight));
    }
}
