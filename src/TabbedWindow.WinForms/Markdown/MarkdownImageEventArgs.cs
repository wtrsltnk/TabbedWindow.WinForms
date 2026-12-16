using System;
using System.Drawing;

namespace TabbedWindow.WinForms;

public sealed class MarkdownImageEventArgs : EventArgs
{
    public MarkdownImageEventArgs(string src) => Src = src;

    public string Src { get; }

    public Image? Image { get; set; }
}
