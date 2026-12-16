using System.Drawing;

namespace TabbedWindow.WinForms;

internal enum CaptionButton
{
    None,
    Minimize,
    Maximize,
    Close,
}

/// <summary>
/// Layout of the title bar: icon on the left, menu next to it, an optional strip on the right just
/// left of the three window buttons. Sizes in 96-dpi pixels.
/// </summary>
internal sealed record TitleBarLayout(
    Rectangle Icon,
    Point MenuLocation,
    Point RightStripLocation,
    Rectangle Minimize,
    Rectangle Maximize,
    Rectangle Close)
{
    public const int DesignHeight = 36;

    private const int DesignDpi = 96;
    private const int DesignButtonWidth = 46;
    private const int DesignIconSize = 28;
    private const int DesignIconMargin = 8;
    private const int DesignMenuGap = 6;
    private const int DesignRightStripGap = 8;

    public static int Height(int dpi) => Scale(DesignHeight, dpi);

    public static TitleBarLayout Compute(Size client, int dpi, int menuHeight, Size rightStrip)
    {
        var buttonWidth = Scale(DesignButtonWidth, dpi);
        var iconSize = Scale(DesignIconSize, dpi);
        var iconMargin = Scale(DesignIconMargin, dpi);

        var icon = new Rectangle(iconMargin, (client.Height - iconSize) / 2, iconSize, iconSize);
        var menu = new Point(icon.Right + Scale(DesignMenuGap, dpi), (client.Height - menuHeight) / 2);

        var close = new Rectangle(client.Width - buttonWidth, 0, buttonWidth, client.Height);
        var maximize = close with { X = close.X - buttonWidth };
        var minimize = maximize with { X = maximize.X - buttonWidth };

        var right = new Point(
            minimize.Left - Scale(DesignRightStripGap, dpi) - rightStrip.Width,
            (client.Height - rightStrip.Height) / 2);

        return new TitleBarLayout(icon, menu, right, minimize, maximize, close);
    }

    public CaptionButton ButtonAt(Point point)
    {
        if (Close.Contains(point)) return CaptionButton.Close;
        if (Maximize.Contains(point)) return CaptionButton.Maximize;
        return Minimize.Contains(point) ? CaptionButton.Minimize : CaptionButton.None;
    }

    public Rectangle BoundsOf(CaptionButton button) => button switch
    {
        CaptionButton.Minimize => Minimize,
        CaptionButton.Maximize => Maximize,
        CaptionButton.Close => Close,
        _ => Rectangle.Empty,
    };

    private static int Scale(int value, int dpi) => value * dpi / DesignDpi;
}
