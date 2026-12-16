using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

[Apartment(ApartmentState.STA)]
public class TitleBarTests
{
    [Test]
    public void AddRightDropDown_FillsTheMenuAtOnce()
    {
        using var titleBar = new TitleBar();

        var button = titleBar.AddRightDropDown("Choose", items => items.Add("One"));

        Assert.That(button.Text, Is.EqualTo("Choose"));
        Assert.That(button.DropDownItems, Has.Count.EqualTo(1));
        Assert.That(titleBar.RightStrip!.Items.Contains(button), Is.True);
    }

    [Test]
    public void AddRightDropDown_Twice_SharesTheStrip()
    {
        using var titleBar = new TitleBar();

        titleBar.AddRightDropDown("A", items => items.Add("One"));
        var strip = titleBar.RightStrip;
        titleBar.AddRightDropDown("B", items => items.Add("Two"));

        Assert.That(titleBar.RightStrip, Is.SameAs(strip));
        Assert.That(strip!.Items, Has.Count.EqualTo(2));
    }
}
