using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A drop-down list that looks like the padded, borderless text fields: the selected item on the
/// field colour with a ▾ at the right; a click (or Space, Enter, F4, Alt+Down) opens the items in a
/// dark menu below it, Up and Down pick the previous or next item directly. Unlike a ComboBox its
/// height is free, so it can match the text fields.
/// </summary>
public sealed class ChoiceBox : Control
{
    private const string Arrow = "▾";

    private string? _selectedItem;
    private bool _hover;

    public ChoiceBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.Selectable | ControlStyles.ResizeRedraw, true);
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    /// <summary>The items, as shown.</summary>
    public List<string> Items { get; } = [];

    /// <summary>The selected item, or null; setting one that is not in <see cref="Items"/> selects nothing.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? SelectedItem
    {
        get => _selectedItem;
        set
        {
            var item = value is not null && Items.Contains(value) ? value : null;
            if (item == _selectedItem)
                return;
            _selectedItem = item;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? SelectedIndexChanged;

    /// <summary>Room between the edge and the text, as in the text fields, in pixels at 96 dpi.</summary>
    internal const int TextIndent = 10;

    /// <summary>Room above and below the text at the preferred height, in pixels at 96 dpi.</summary>
    internal const int TextVerticalPadding = 5;

    /// <summary>The height that fits the font, the same as that of a <see cref="FlatTextBox"/>.</summary>
    public override Size GetPreferredSize(Size proposedSize) => new(Width, FieldHeight(this));

    /// <summary>The height of a field with the font of <paramref name="control"/>.</summary>
    internal static int FieldHeight(Control control)
        => control.Font.Height + 2 * control.LogicalToDeviceUnits(TextVerticalPadding);

    protected override void OnPaint(PaintEventArgs e)
    {
        var back = !Enabled ? AppPalette.ButtonBack : _hover || Focused ? AppPalette.ButtonPressed : AppPalette.Hover;
        var fore = Enabled ? AppPalette.WindowFore : AppPalette.MutedFore;
        using (var brush = new SolidBrush(back))
            e.Graphics.FillRectangle(brush, ClientRectangle);

        var indent = LogicalToDeviceUnits(TextIndent);
        var arrowWidth = LogicalToDeviceUnits(28);
        var text = new Rectangle(indent, 0, Math.Max(0, Width - indent - arrowWidth), Height);
        TextRenderer.DrawText(e.Graphics, _selectedItem ?? string.Empty, Font, text, fore, back,
            TextFormatFlags.NoPrefix | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, Arrow, Font, new Rectangle(Width - arrowWidth, 0, arrowWidth, Height), fore, back,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hover = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hover = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        Invalidate();
        base.OnGotFocus(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        Invalidate();
        base.OnLostFocus(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        Focus();
        OpenList();
    }

    protected override bool IsInputKey(Keys keyData)
        => keyData is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyData)
        {
            case Keys.Space or Keys.F4 or (Keys.Alt | Keys.Down):
                OpenList();
                e.Handled = true;
                break;
            case Keys.Down:
                Step(1);
                e.Handled = true;
                break;
            case Keys.Up:
                Step(-1);
                e.Handled = true;
                break;
        }
    }

    private void Step(int step)
    {
        if (Items.Count == 0)
            return;
        var index = _selectedItem is null ? -1 : Items.IndexOf(_selectedItem);
        SelectedItem = Items[Math.Clamp(index + step, 0, Items.Count - 1)];
    }

    /// <summary>The items in a dark menu right below the field, as wide as the field, the selected one checked.</summary>
    private void OpenList()
    {
        if (Items.Count == 0)
            return;

        var menu = new ContextMenuStrip
        {
            Renderer = new AppMenuRenderer(),
            ShowImageMargin = false,
            ShowCheckMargin = true,
        };
        foreach (var item in Items)
        {
            // A menu item reads a single & as the start of a shortcut key.
            var menuItem = new ToolStripMenuItem(item.Replace("&", "&&")) { Checked = item == _selectedItem };
            menuItem.Click += (_, _) => SelectedItem = item;
            menu.Items.Add(menuItem);
        }

        menu.MinimumSize = new Size(Width, 0);
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, new Point(0, Height));
    }
}
