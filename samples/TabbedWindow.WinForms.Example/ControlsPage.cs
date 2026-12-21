using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>The input fields, the styles of <see cref="FlatButton"/> and the dialogs.</summary>
internal sealed class ControlsPage : TabPage, IIconTab
{
    public ControlsPage()
        : base("Controls")
    {
        var chosen = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 24) };

        var choice = new ChoiceBox
        {
            Width = 260,
        };
        choice.Height = choice.PreferredSize.Height;   // as high as the text fields
        choice.Items.AddRange(["Apple", "Banana", "Salt & pepper"]);
        choice.SelectedIndexChanged += (_, _) => chosen.Text = $"Chosen: {choice.SelectedItem}";
        choice.SelectedItem = "Apple";

        var name = new FlatTextBox { Width = 260, PlaceholderText = "FlatTextBox" };
        var password = new FlatTextBox { Width = 260, Text = "secret", UseSystemPasswordChar = true, ShowPasswordToggle = true };
        var disabled = new FlatTextBox { Width = 260, Text = "Disabled", Enabled = false, Margin = new Padding(3, 3, 3, 24) };

        var field = CreateButton("Field");
        var toolbar = CreateButton("Toolbar");
        toolbar.Style = FlatButtonStyle.Toolbar;
        var primary = CreateButton("Primary");
        primary.Style = FlatButtonStyle.Primary;
        primary.Margin = new Padding(3, 3, 3, 24);

        var question = CreateButton("ThemedMessageBox…");
        question.Click += (_, _) =>
        {
            var answer = ThemedMessageBox.Show(FindForm(), "Is this text selectable?\n\nEsc answers No, Ctrl+C copies the text.",
                "ThemedMessageBox", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            question.Text = $"Answer: {answer}";
        };

        var input = CreateButton("InputDialog…");
        input.Click += (_, _) =>
        {
            var text = InputDialog.Show(FindForm(), "InputDialog", "A name of at least three characters:", input.Text,
                validate: value => value.Trim().Length < 3 ? "This name is too short." : null);
            if (text != null)
                input.Text = text;
        };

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
            new Label { Text = "FlatTextBox", AutoSize = true },
            name,
            password,
            disabled,
            new Label { Text = "FlatButton: the three styles", AutoSize = true },
            field,
            toolbar,
            primary,
            new Label { Text = "Dialogs", AutoSize = true },
            question,
            input,
            openDialog,
        ]);
        Controls.Add(layout);
    }

    public string IconGlyph => "";   // settings

    public static FlatButton CreateButton(string text) => new() { Text = text, Size = new Size(200, 32) };

    private void ShowDialog()
    {
        using var dialog = new ThemedDialog
        {
            AutoScaleDimensions = new SizeF(7F, 15F),
            AutoScaleMode = AutoScaleMode.Font,
            ClientSize = new Size(360, 230),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            StartPosition = FormStartPosition.CenterParent,
            Text = "ThemedDialog",
        };

        var ok = CreateButton("OK");
        ok.SetBounds(244, 182, 100, 32);
        ok.Style = FlatButtonStyle.Primary;
        ok.DialogResult = DialogResult.OK;
        dialog.Controls.Add(new Label { Text = "A dialog in the colours of the main window.", AutoSize = true, Location = new Point(16, 20) });
        // A plain TextBox and ListBox: the dialog gives them its colours.
        dialog.Controls.Add(new TextBox { Text = "TextBox", Bounds = new Rectangle(16, 50, 328, 23) });
        var list = new ListBox { Bounds = new Rectangle(16, 84, 328, 84) };
        for (var number = 1; number <= 20; number++)
            list.Items.Add($"Item {number}");
        dialog.Controls.Add(list);
        dialog.Controls.Add(ok);
        dialog.AcceptButton = ok;
        dialog.CancelButton = ok;
        dialog.ShowDialog(FindForm());
    }
}
