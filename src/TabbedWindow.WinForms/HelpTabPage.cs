using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A tab page with a help text in markdown and a question mark as icon. What a click on a link does
/// is up to the application: see <see cref="MarkdownView.LinkClicked"/> of <see cref="View"/>.
/// </summary>
public class HelpTabPage : TabPage, IIconTab
{
    public HelpTabPage(string markdown, string? title = null)
        : base(title ?? UiText.Help)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        View = new MarkdownView { Dock = DockStyle.Fill, Markdown = markdown };
        Controls.Add(View);
    }

    /// <summary>The view that shows the text.</summary>
    public MarkdownView View { get; }

    public string IconGlyph => "\uE897";

    /// <summary>Reads an embedded resource as text, for the constructor.</summary>
    /// <param name="assembly">The assembly that contains the resource.</param>
    /// <param name="resourceName">The full name, such as <c>MyApp.Help.md</c>.</param>
    public static string LoadMarkdown(Assembly assembly, string resourceName)
    {
        using var stream = EmbeddedResource.Open(assembly, resourceName);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
