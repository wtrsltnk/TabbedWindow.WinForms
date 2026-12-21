using System;
using System.Collections.Generic;

namespace TabbedWindow.WinForms;

internal static class TextMatches
{
    /// <summary>The start of every occurrence of <paramref name="term"/>, ignoring case, without overlaps.</summary>
    public static IEnumerable<int> Find(string text, string? term)
    {
        if (string.IsNullOrEmpty(term))
            yield break;
        for (var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
             index >= 0;
             index = text.IndexOf(term, index + term.Length, StringComparison.OrdinalIgnoreCase))
        {
            yield return index;
        }
    }
}
