using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>A dialog of a fixed size with a row of buttons at the bottom right.</summary>
internal abstract class FixedDialog : ThemedDialog
{
    /// <summary>Room around the content, in pixels at 96 dpi.</summary>
    protected const int DesignPadding = 16;

    private const int DesignButtonWidth = 92;
    private const int DesignButtonHeight = 32;
    private const int DesignButtonGap = 8;

    protected FixedDialog(bool hasOwner, string? caption)
    {
        // Laid out for the current DPI; WinForms scales it when it opens on a screen with another.
        AutoScaleDimensions = new SizeF(DeviceDpi, DeviceDpi);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowIcon = false;
        ShowInTaskbar = !hasOwner;
        StartPosition = hasOwner ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
        ThemeChildControls = false;   // these dialogs colour their own
        Text = caption ?? string.Empty;
    }

    protected List<FlatButton> Buttons { get; } = [];

    /// <summary>Adds a button after the others; <see cref="LayoutButtons"/> gives it its place.</summary>
    protected FlatButton AddButton(string text, DialogResult result)
    {
        var button = new FlatButton { Text = text, DialogResult = result };
        Buttons.Add(button);
        Controls.Add(button);
        return button;
    }

    /// <summary>Puts the buttons below the content and gives the window the size that fits both.</summary>
    protected void LayoutButtons(int contentRight, int contentBottom)
    {
        var padding = LogicalToDeviceUnits(DesignPadding);
        var gap = LogicalToDeviceUnits(DesignButtonGap);
        foreach (var button in Buttons)
        {
            var textWidth = TextRenderer.MeasureText(button.Text, button.Font).Width + padding;
            button.Size = new Size(Math.Max(LogicalToDeviceUnits(DesignButtonWidth), textWidth), LogicalToDeviceUnits(DesignButtonHeight));
        }

        var row = Buttons.Sum(button => button.Width) + (Buttons.Count - 1) * gap;
        var width = Math.Max(contentRight, padding + row) + padding;
        var top = contentBottom + padding;
        var left = width - padding - row;
        foreach (var button in Buttons)
        {
            button.Location = new Point(left, top);
            left = button.Right + gap;
        }
        ClientSize = new Size(width, top + LogicalToDeviceUnits(DesignButtonHeight) + padding);
    }
}
