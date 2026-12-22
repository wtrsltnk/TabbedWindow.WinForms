using System.Collections.Generic;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>Tabs in the order they were last seen, most recent first; a new tab goes at the end until it is seen.</summary>
public sealed class TabHistory
{
    private readonly List<TabPage> _pages = [];

    public IReadOnlyList<TabPage> Pages => _pages;

    public void Add(TabPage page)
    {
        if (!_pages.Contains(page))
            _pages.Add(page);
    }

    /// <summary>Makes <paramref name="page"/> the most recent.</summary>
    public void Touch(TabPage page)
    {
        _pages.Remove(page);
        _pages.Insert(0, page);
    }

    public void Remove(TabPage page) => _pages.Remove(page);
}
