using System;
using System.Collections.Generic;

namespace TabbedWindow.WinForms;

/// <summary>Data for <see cref="ChatInputControl.MessageSubmitted"/>.</summary>
public sealed class ChatInputEventArgs(string text, IReadOnlyList<string> images) : EventArgs
{
    /// <summary>The message, without white space around it; empty when only images were sent.</summary>
    public string Text { get; } = text;

    /// <summary>Paths of the attached image files. Pasted images are files in the temp folder, from now on the app's to delete.</summary>
    public IReadOnlyList<string> Images { get; } = images;
}
