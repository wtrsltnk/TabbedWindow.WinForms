using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// Renderer for the menu strip and its drop-downs in the colours of <see cref="AppPalette"/>. Derive
/// from it to change a detail, for example <c>OnRenderItemImage</c> to draw a disabled item's image
/// yourself.
/// </summary>
public class AppMenuRenderer : ToolStripProfessionalRenderer
{
    private const string GlyphFontFamily = "Segoe MDL2 Assets";
    private const string CheckGlyph = "";

    // One font, only recreated when the check height changes (DPI change).
    private Font? _checkFont;
    private int _checkFontHeight;

    public AppMenuRenderer() : base(new AppMenuColors()) => RoundedEdges = false;

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        // Status strip items set their own (status) colour; leave that alone.
        if (e.ToolStrip is not StatusStrip)
            e.TextColor = e.Item.Enabled ? AppPalette.WindowFore : AppPalette.MutedFore;

        base.OnRenderItemText(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = e.Item?.Enabled == false ? AppPalette.MutedFore : AppPalette.WindowFore;
        base.OnRenderArrow(e);
    }

    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
    {
        if (!e.Item.Selected)
        {
            base.OnRenderButtonBackground(e);
            return;
        }

        var rectangle = new Rectangle(0, 0, e.Item.Size.Width - 1, e.Item.Size.Height - 1);
        using var brush = new SolidBrush(AppPalette.Hover);
        e.Graphics.FillRectangle(brush, rectangle);
    }

    /// <summary>
    /// The default check mark is a black bitmap that disappears on a dark background, so it is drawn
    /// as a glyph in the text colour instead.
    /// </summary>
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var bounds = e.ImageRectangle;
        using (var brush = new SolidBrush(e.Item.Selected ? AppPalette.ButtonPressed : AppPalette.Hover))
            e.Graphics.FillRectangle(brush, bounds);

        TextRenderer.DrawText(e.Graphics, CheckGlyph, CheckFont(bounds.Height), bounds, AppPalette.WindowFore,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private Font CheckFont(int height)
    {
        if (_checkFont == null || _checkFontHeight != height)
        {
            _checkFont?.Dispose();
            _checkFont = new Font(GlyphFontFamily, height * 0.6f, GraphicsUnit.Pixel);
            _checkFontHeight = height;
        }
        return _checkFont;
    }

    private sealed class AppMenuColors : ProfessionalColorTable
    {
        public AppMenuColors() => UseSystemColors = false;

        public override Color MenuStripGradientBegin => AppPalette.WindowBack;   // the menu strip sits in the title bar
        public override Color MenuStripGradientEnd => AppPalette.WindowBack;
        public override Color StatusStripGradientBegin => AppPalette.MenuStripBack;
        public override Color StatusStripGradientEnd => AppPalette.MenuStripBack;

        public override Color MenuItemPressedGradientBegin => AppPalette.DropDownBack;
        public override Color MenuItemPressedGradientMiddle => AppPalette.DropDownBack;
        public override Color MenuItemPressedGradientEnd => AppPalette.DropDownBack;
        public override Color MenuItemBorder => AppPalette.Border;
        public override Color MenuItemSelected => AppPalette.Hover;
        public override Color MenuItemSelectedGradientBegin => AppPalette.Hover;
        public override Color MenuItemSelectedGradientEnd => AppPalette.Hover;

        public override Color ButtonSelectedHighlight => AppPalette.Hover;
        public override Color ButtonSelectedGradientBegin => AppPalette.Hover;
        public override Color ButtonSelectedGradientMiddle => AppPalette.Hover;
        public override Color ButtonSelectedGradientEnd => AppPalette.Hover;
        public override Color ButtonPressedGradientBegin => AppPalette.ButtonPressed;
        public override Color ButtonPressedGradientMiddle => AppPalette.ButtonPressed;
        public override Color ButtonPressedGradientEnd => AppPalette.ButtonPressed;
        public override Color ButtonSelectedBorder => AppPalette.Border;

        public override Color CheckBackground => AppPalette.Hover;
        public override Color CheckSelectedBackground => AppPalette.ButtonPressed;
        public override Color CheckPressedBackground => AppPalette.ButtonPressed;

        public override Color ToolStripGradientBegin => AppPalette.WindowBack;
        public override Color ToolStripGradientMiddle => AppPalette.WindowBack;
        public override Color ToolStripGradientEnd => AppPalette.WindowBack;
        public override Color ToolStripBorder => AppPalette.WindowBack;
        public override Color ToolStripDropDownBackground => AppPalette.DropDownBack;

        public override Color ImageMarginGradientBegin => AppPalette.DropDownBack;
        public override Color ImageMarginGradientMiddle => AppPalette.DropDownBack;
        public override Color ImageMarginGradientEnd => AppPalette.DropDownBack;

        public override Color SeparatorDark => AppPalette.Border;
        public override Color SeparatorLight => AppPalette.DropDownBack;
        public override Color MenuBorder => AppPalette.Border;
    }
}
