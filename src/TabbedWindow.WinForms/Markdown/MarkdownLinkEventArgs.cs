using System;

namespace TabbedWindow.WinForms;

public sealed class MarkdownLinkEventArgs : EventArgs
{
    public MarkdownLinkEventArgs(string target) => Target = target;

    public string Target { get; }
}
