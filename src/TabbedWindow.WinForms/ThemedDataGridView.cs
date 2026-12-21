using System;
using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>
/// A DataGridView in the colours of <see cref="AppPalette"/>, without row headers. The height of the
/// rows and of the header follows the DPI, except where the application sets one itself.
/// </summary>
public class ThemedDataGridView : DataGridView
{
    private const int DesignRowHeight = 26;
    private const int DesignHeaderHeight = 28;

    private int _rowHeight;
    private int _headerHeight;

    public ThemedDataGridView()
    {
        DoubleBuffered = true;
        BorderStyle = BorderStyle.None;
        RowHeadersVisible = false;
        AllowUserToResizeRows = false;
        EnableHeadersVisualStyles = false;   // Windows would paint the header in its own colours
        CellBorderStyle = DataGridViewCellBorderStyle.Single;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        BackgroundColor = AppPalette.ListBack;
        GridColor = AppPalette.Border;
        SetColors(DefaultCellStyle, AppPalette.ListBack, AppPalette.ListFore, AppPalette.SelectionBack);
        SetColors(ColumnHeadersDefaultCellStyle, AppPalette.HeaderBack, AppPalette.HeaderFore, AppPalette.HeaderBack);

        _rowHeight = RowTemplate.Height;
        _headerHeight = ColumnHeadersHeight;
        ApplyHeights();

        this.UseDarkScrollBars();
        HorizontalScrollBar.UseDarkScrollBars();
        VerticalScrollBar.UseDarkScrollBars();
    }

    private static void SetColors(DataGridViewCellStyle style, Color back, Color fore, Color selectionBack)
    {
        style.BackColor = back;
        style.ForeColor = fore;
        style.SelectionBackColor = selectionBack;
        style.SelectionForeColor = fore;
    }

    /// <summary>Sets the heights for the current DPI, but leaves a height the application chose.</summary>
    private void ApplyHeights()
    {
        var row = LogicalToDeviceUnits(DesignRowHeight);
        if (row != _rowHeight)
        {
            if (RowTemplate.Height == _rowHeight)
                RowTemplate.Height = row;
            for (var index = 0; index < Rows.Count; index++)
            {
                if (Rows.SharedRow(index).Height == _rowHeight)
                    Rows[index].Height = row;
            }
            _rowHeight = row;
        }

        var header = LogicalToDeviceUnits(DesignHeaderHeight);
        if (ColumnHeadersHeight == _headerHeight)
            ColumnHeadersHeight = header;
        _headerHeight = header;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        ApplyHeights();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        ApplyHeights();
    }

    protected override void OnEditingControlShowing(DataGridViewEditingControlShowingEventArgs e)
    {
        // Before the event, so that a handler may still choose other colours.
        e.CellStyle.BackColor = AppPalette.ListBack;
        e.CellStyle.ForeColor = AppPalette.ListFore;
        EditingPanel.BackColor = AppPalette.ListBack;
        if (e.Control is { } control)
        {
            control.BackColor = AppPalette.ListBack;
            control.ForeColor = AppPalette.ListFore;
            control.UseDarkScrollBars();
            if (control is ComboBox comboBox)
                comboBox.FlatStyle = FlatStyle.Flat;
        }
        base.OnEditingControlShowing(e);
    }
}
