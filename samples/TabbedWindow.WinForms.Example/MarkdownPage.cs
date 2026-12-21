using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>Markdown source above its <see cref="MarkdownView"/>, with a <see cref="BoxSplitter"/> in between.</summary>
internal sealed class MarkdownPage : TabPage, IIconTab, IPinnedTab
{
    private const string Sample = """
        ---
        name: example
        shows: MarkdownView
        ---

        # MarkdownView

        Edit the text above and this view follows. Drag the bar in between to resize it.

        ## Text

        Some **bold**, *italic* and `inline code`, and a [link](https://github.com/wtrsltnk/TabbedWindow.WinForms).

        A long paragraph shows how the text reads when it wraps over several lines. The view breaks the lines at the width of the window, so they change when you resize it, and again when you zoom in or out. The space between the lines comes from the font and from `LineSpacing`: a little extra helps the eye to find the start of the next line, but with too much the paragraph falls apart into loose lines. The length of a line matters as well. Around seventy to ninety characters reads comfortably; on a wide screen it is better to limit the width of the view than to let the text run from one edge to the other. Words in **bold**, in *italic* or in `code` keep the same line height, so the paragraph stays even from the first line to the last.

        - Select text with the mouse and copy it with Ctrl+C
        - Zoom with Ctrl+mouse wheel, or with the drop-down in the title bar
        - Right-click for the menu
          - This item is one level deeper

        ### Steps

        1. The first step
        2. The second step

        ## Table

        | Part | Where to see it |
        |------|-----------------|
        | `ChatInputControl` | the Chat tab |
        | `ChoiceBox`, `FlatTextBox`, `FlatButton`, dialogs | the Controls tab |
        | `ThemedListView`, `ThemedDataGridView` | the Lists tab |
        | `ScintillaTheme`, `SyntaxPalette` | the Editor tab |
        | `IBusyTab`, `ICancellableTab` | the Busy tab |
        | `IRenamableTab` | a new tab: double-click its title |
        | `IPinnedTab` | this tab: it has no ✕ |
        | `ICloseableTab` | a new tab with text in it: close it |
        | the settings of the tabs | the Tabs menu |

        ## Code

        ```csharp
        var view = new MarkdownView { Dock = DockStyle.Fill };
        view.Markdown = "# Hello";
        ```

        ---

        An image, supplied by the app: ![information](app:information)
        """;

    private readonly Bitmap _information = SystemIcons.Information.ToBitmap();

    public MarkdownPage()
        : base("Markdown")
    {
        var source = new TextBox
        {
            Dock = DockStyle.Top,
            Height = 180,
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 10F),
            BackColor = View.Colors.Background,   // one surface with the view below it
            ForeColor = View.Colors.Text,
            Text = Sample.ReplaceLineEndings(),
        };
        source.TextChanged += (_, _) => View.Markdown = source.Text;

        View.ImageRequested += (_, e) =>
        {
            if (e.Src == "app:information")
                e.Image = _information;
        };
        View.LinkClicked += (_, e) => OpenLink(e.Target);
        View.Markdown = source.Text;

        // Docked from the last one added to the first: source, bar, view.
        Controls.Add(View);
        Controls.Add(new BoxSplitter(source, LogicalToDeviceUnits(60), LogicalToDeviceUnits(450)) { Height = 8 });
        Controls.Add(source);
    }

    public MarkdownView View { get; } = new()
    {
        Dock = DockStyle.Fill,
        Fluid = false,   // the Markdown menu switches it
        Font = new Font("Segoe UI", 11F),
        Metrics = new MarkdownViewMetrics
        {
            ContentPadding = 24,
            ParagraphSpacing = 14,
            HeadingSpacing = 20,
            ListIndent = 28,
            ListItemSpacing = 4,
            LineSpacing = 1.1f,
            TableCellPadding = 8,
            CodeBlockPadding = 12,
            HeadingScales = [2.5f, 1.8f, 1.2f],
            HeadingFonts = [new("Segoe UI Light", Bold: false), new("Segoe UI Light", Bold: false), new("Segoe UI Semibold", Bold: false)],
        },
    };

    public string IconGlyph => "";   // document

    /// <summary>Opens web links only: the text can hold anything, also the path of a program.</summary>
    private static void OpenLink(string target)
    {
        if (Uri.TryCreate(target, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp))
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true })?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _information.Dispose();
    }
}
