using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

public class TabHistoryTests
{
    [Test]
    public void Touch_MovesToFront_NewTabsGoAtTheEnd()
    {
        TabPage a = new("a"), b = new("b"), c = new("c");
        var history = new TabHistory();
        history.Add(a);
        history.Add(b);
        history.Touch(c);
        history.Touch(b);
        history.Add(b);

        Assert.That(history.Pages, Is.EqualTo(new[] { b, c, a }));
    }

    [Test]
    public void Remove_LeavesTheOthersInOrder()
    {
        TabPage a = new("a"), b = new("b"), c = new("c");
        var history = new TabHistory();
        history.Touch(a);
        history.Touch(b);
        history.Touch(c);

        history.Remove(c);

        Assert.That(history.Pages, Is.EqualTo(new[] { b, a }));
    }
}
