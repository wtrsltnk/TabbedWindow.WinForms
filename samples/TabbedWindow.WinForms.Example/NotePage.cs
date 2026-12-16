using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>A text box in a tab; double-clicking the tab button renames it.</summary>
internal sealed class NotePage : TabPage, IIconTab, IRenamableTab
{
    public NotePage(string title)
        : base(title)
    {
        Controls.Add(new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 10F),
            BackColor = AppPalette.ButtonBack,   // as the selected tab button
            ForeColor = AppPalette.WindowFore,
        });
    }

    public string IconGlyph => "";   // pencil
}
