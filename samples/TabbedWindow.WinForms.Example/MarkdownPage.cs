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

        - Select text with the mouse and copy it with Ctrl+C
        - Zoom with Ctrl+mouse wheel, or with the drop-down in the title bar
        - Right-click for the menu

        ## Table

        | Part | Where to see it |
        |------|-----------------|
        | `ChatInputControl` | the Chat tab |
        | `ChoiceBox`, `FlatButton`, `ThemedDialog` | the Controls tab |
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

    public MarkdownView View { get; } = new() { Dock = DockStyle.Fill };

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
