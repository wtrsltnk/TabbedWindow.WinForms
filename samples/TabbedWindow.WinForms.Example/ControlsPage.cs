using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary><see cref="ChoiceBox"/>, <see cref="FlatButton"/> and <see cref="ThemedDialog"/>.</summary>
internal sealed class ControlsPage : TabPage, IIconTab
{
    public ControlsPage()
        : base("Controls")
    {
        var chosen = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 24) };

        var choice = new ChoiceBox
        {
            Size = new Size(260, 32),
            BackColor = AppPalette.WindowBack,
            ForeColor = AppPalette.WindowFore,
        };
        choice.Items.AddRange(["Apple", "Banana", "Cherry"]);
        choice.SelectedIndexChanged += (_, _) => chosen.Text = $"Chosen: {choice.SelectedItem}";
        choice.SelectedItem = "Apple";

        var openDialog = CreateButton("Open a ThemedDialog…");
        openDialog.Click += (_, _) => ShowDialog();

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(24),
        };
        layout.Controls.AddRange(
        [
            new Label { Text = "ChoiceBox", AutoSize = true },
            choice,
            chosen,
            new Label { Text = "FlatButton and ThemedDialog", AutoSize = true },
            openDialog,
        ]);
        Controls.Add(layout);
    }

    public string IconGlyph => "";   // settings

    public static FlatButton CreateButton(string text)
    {
        var button = new FlatButton
        {
            Text = text,
            Size = new Size(200, 32),
            BackColor = AppPalette.Hover,
            ForeColor = AppPalette.WindowFore,
        };
        button.FlatAppearance.MouseOverBackColor = AppPalette.ButtonPressed;
        button.FlatAppearance.MouseDownBackColor = AppPalette.SelectionBack;
        return button;
    }

    private void ShowDialog()
    {
        using var dialog = new ThemedDialog
        {
            AutoScaleDimensions = new SizeF(7F, 15F),
            AutoScaleMode = AutoScaleMode.Font,
            ClientSize = new Size(360, 130),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            Text = "ThemedDialog",
        };

        var ok = CreateButton("OK");
        ok.SetBounds(244, 82, 100, 32);
        ok.DialogResult = DialogResult.OK;
        dialog.Controls.Add(new Label { Text = "A dialog in the colours of the main window.", AutoSize = true, Location = new Point(16, 20) });
        dialog.Controls.Add(ok);
        dialog.AcceptButton = ok;
        dialog.CancelButton = ok;
        dialog.ShowDialog(FindForm());
    }
}
