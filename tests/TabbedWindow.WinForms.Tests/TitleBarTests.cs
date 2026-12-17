using System.Drawing;
using System.Runtime.InteropServices;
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

    [Test]
    public void SettingsButton_IsLeftOfMinimize_AndMovesTheRightStrip()
    {
        using var form = new TestForm();
        _ = form.Handle;
        _ = form.Bar.Handle;
        form.Bar.AddRightDropDown("A", items => items.Add("One"));
        var strip = form.Bar.RightStrip!;
        var stripRight = strip.Right;
        var minimize = form.Bar.BoundsOf(CaptionButton.Minimize);
        var clicks = 0;
        form.Bar.SettingsRequested += (_, _) => clicks++;

        form.ClickBar(new Point(minimize.Left - minimize.Width / 2, minimize.Height / 2));
        Assert.That(clicks, Is.Zero);

        form.Bar.ShowSettingsButton = true;
        var settings = form.Bar.BoundsOf(CaptionButton.Settings);
        Assert.That(settings, Is.EqualTo(minimize with { X = minimize.X - minimize.Width }));
        Assert.That(strip.Right, Is.EqualTo(stripRight - settings.Width));

        form.ClickBar(new Point(settings.Left + settings.Width / 2, settings.Height / 2));
        Assert.That(clicks, Is.EqualTo(1));
    }

    [TestCase(true, 3)]    // HTSYSMENU
    [TestCase(false, 2)]   // HTCAPTION: without a system menu the icon drags the window
    public void HitTest_OnTheIcon_IsTheSystemMenu(bool controlBox, int expected)
    {
        using var form = new TestForm { ControlBox = controlBox };
        _ = form.Handle;
        var icon = form.Bar.IconBounds;

        Assert.That(form.HitTest(new Point(icon.Left + icon.Width / 2, icon.Top + icon.Height / 2)), Is.EqualTo(expected));
        Assert.That(form.HitTest(new Point(form.Bar.Width / 2, icon.Top + icon.Height / 2)), Is.EqualTo(2));
    }

    private sealed class TestForm : TitleBarForm
    {
        private const int WM_NCHITTEST = 0x0084;

        public TestForm()
        {
            ClientSize = new Size(900, 300);
            InstallTitleBar(new TitleBarMenuStrip());
        }

        public TitleBar Bar => TitleBar!;

        public int HitTest(Point client)
        {
            var screen = PointToScreen(client);
            return (int)SendMessage(Handle, WM_NCHITTEST, 0, (screen.Y << 16) | (screen.X & 0xFFFF));
        }

        /// <summary>Clicks in the title bar.</summary>
        public void ClickBar(Point point)
        {
            const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;
            SendMessage(Bar.Handle, WM_LBUTTONDOWN, 1, (point.Y << 16) | point.X);
            SendMessage(Bar.Handle, WM_LBUTTONUP, 0, (point.Y << 16) | point.X);
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);
    }
}
