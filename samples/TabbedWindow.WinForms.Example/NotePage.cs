using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>A text box in a tab; double-clicking the tab button renames it, and closing it asks first when there is text.</summary>
internal sealed class NotePage : TabPage, IIconTab, IRenamableTab, ICloseableTab
{
    private readonly TextBox _text;

    public NotePage(string title, string text = "")
        : base(title)
    {
        ToolTipText = "Double-click to rename, middle-click to close";
        _text = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            MaxLength = 0,   // no limit
            Text = text.ReplaceLineEndings(),
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 10F),
            BackColor = AppPalette.ButtonBack,   // as the selected tab button
            ForeColor = AppPalette.WindowFore,
        };
        _text.UseDarkScrollBars();
        Controls.Add(_text);
    }

    public Task<bool> RequestCloseAsync()
        => Task.FromResult(_text.TextLength == 0
            || ThemedMessageBox.Show(FindForm(), $"Close {Text} and lose its text?", "Close tab", MessageBoxButtons.YesNo) == DialogResult.Yes);

    public string IconGlyph => "";   // pencil
}
