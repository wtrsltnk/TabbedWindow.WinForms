using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

internal sealed class TextRendererMeasurer : ITextMeasurer
{
    public const TextFormatFlags Flags =
        TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public Size Measure(string text, Font font)
        => string.IsNullOrEmpty(text)
            ? new Size(0, LineHeight(font))
            : TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), Flags);

    public int LineHeight(Font font) => font.Height;
}
