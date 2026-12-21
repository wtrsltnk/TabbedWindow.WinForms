using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary><see cref="ThemedListView"/> above, <see cref="ThemedDataGridView"/> below.</summary>
internal sealed class ListsPage : TabPage, IIconTab
{
    private readonly ThemedListView _list = new() { Dock = DockStyle.Fill };

    public ListsPage()
        : base("Lists")
    {
        FillList();

        var search = new FlatTextBox { Width = 220, PlaceholderText = "Highlight…" };
        search.TextChanged += (_, _) => _list.HighlightText = search.Text;

        var badge = new FlatButton { Text = "Show a badge", Size = new Size(120, search.Height), Style = FlatButtonStyle.Toolbar };
        badge.Click += (_, _) =>
        {
            foreach (ListViewItem item in _list.SelectedItems)
                _list.ShowBadge(item, "Copied", TimeSpan.FromSeconds(2));
        };

        var locked = new FlatButton { Text = "Lock", Size = new Size(120, search.Height), Style = FlatButtonStyle.Toolbar };
        locked.Click += (_, _) =>
        {
            _list.Locked = !_list.Locked;
            locked.Text = _list.Locked ? "Unlock" : "Lock";
        };

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = false, Padding = new Padding(4) };
        bar.Controls.AddRange([search, badge, locked]);

        var top = new Panel { Dock = DockStyle.Top, Height = 340 };
        top.Controls.Add(_list);
        top.Controls.Add(bar);

        Controls.Add(CreateGrid());
        Controls.Add(top);
    }

    public string IconGlyph => "\uE8FD";   // bulleted list

    private void FillList()
    {
        _list.Columns.Add("Name", 260);
        _list.Columns.Add("Status", 120);
        _list.Columns.Add("Size", 90, HorizontalAlignment.Right);

        var today = new ListViewGroup("Today") { CollapsedState = ListViewGroupCollapsedState.Expanded };
        var earlier = new ListViewGroup("Earlier") { CollapsedState = ListViewGroupCollapsedState.Expanded };
        _list.Groups.AddRange([today, earlier]);

        for (var number = 1; number <= 12; number++)
        {
            var item = new ListViewItem($"Report {number} – sales & marketing", number <= 4 ? today : earlier) { UseItemStyleForSubItems = false };
            var status = item.SubItems.Add(number % 3 == 0 ? "Done" : "Open");
            if (number % 3 == 0)
            {
                status.BackColor = AppPalette.SuccessBack;   // becomes a pill
                status.ForeColor = AppPalette.SuccessBadgeFore;
            }
            item.SubItems.Add($"{number * 37} kB");
            _list.Items.Add(item);
        }
    }

    private static ThemedDataGridView CreateGrid()
    {
        var grid = new ThemedDataGridView { Dock = DockStyle.Fill };
        grid.Columns.Add("key", "Key");
        grid.Columns.Add("value", "Value");
        grid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "active", HeaderText = "Active" });
        grid.Columns["value"]!.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        for (var number = 1; number <= 30; number++)
            grid.Rows.Add($"key{number}", $"Value {number}", number % 2 == 0);
        return grid;
    }
}
