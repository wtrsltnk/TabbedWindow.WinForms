using System.Drawing;

namespace TabbedWindow.WinForms;

internal interface ITextMeasurer
{
    Size Measure(string text, Font font);

    int LineHeight(Font font);
}
