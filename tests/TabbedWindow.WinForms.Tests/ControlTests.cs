using System.Drawing;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Tests;

/// <summary>The controls and dialogs, on windows that are never shown.</summary>
[Apartment(ApartmentState.STA)]
public class ControlTests
{
    [Test]
    public void FlatButton_HasTheColoursOfItsStyle()
    {
        using var parent = new Panel { BackColor = Color.Navy };
        using var button = new FlatButton();
        parent.Controls.Add(button);

        Assert.That(button.BackColor, Is.EqualTo(AppPalette.Hover));
        button.Style = FlatButtonStyle.Toolbar;
        Assert.That(button.BackColor, Is.EqualTo(Color.Navy));
        button.Style = FlatButtonStyle.Primary;
        Assert.That(button.BackColor, Is.EqualTo(AppPalette.InputFocusBorder));
        Assert.That(button.ForeColor, Is.EqualTo(Color.White));
    }

    [Test]
    public void FlatButton_OwnColoursGoBeforeTheStyle()
    {
        using var button = new FlatButton { BackColor = Color.Red, ForeColor = Color.Yellow, Style = FlatButtonStyle.Primary };

        Assert.That(button.BackColor, Is.EqualTo(Color.Red));
        Assert.That(button.ForeColor, Is.EqualTo(Color.Yellow));

        button.BackColor = Color.Empty;
        Assert.That(button.BackColor, Is.EqualTo(AppPalette.InputFocusBorder));
    }

    [Test]
    public void FlatTextBox_IsAsHighAsAChoiceBox_AndFollowsTheFont()
    {
        using var field = new FlatTextBox();
        using var choice = new ChoiceBox();
        Assert.That(field.Height, Is.EqualTo(choice.PreferredSize.Height));

        using var font = new Font("Segoe UI", 16F);
        field.Font = font;
        choice.Font = font;
        Assert.That(field.Height, Is.EqualTo(choice.PreferredSize.Height));
    }

    [Test]
    public void FlatTextBox_KeepsAHeightThatWasSet()
    {
        using var field = new FlatTextBox { Height = 50 };
        using var font = new Font("Segoe UI", 16F);

        field.Font = font;

        Assert.That(field.Height, Is.EqualTo(50));
    }

    [Test]
    public void FlatTextBox_PassesItsTextOn()
    {
        using var field = new FlatTextBox();
        var changes = 0;
        field.TextChanged += (_, _) => changes++;

        field.Text = "one";
        field.TextBox.Text = "two";

        Assert.That(field.Text, Is.EqualTo("two"));
        Assert.That(changes, Is.EqualTo(2));
    }

    [Test]
    public void ThemedListView_CreatesItsHandleWithBadgesAndGroups()
    {
        using var form = new Form();
        using var list = new ThemedListView { Locked = true, HighlightText = "a" };
        list.Columns.Add("Name");
        var group = new ListViewGroup("Group");
        list.Groups.Add(group);
        var item = list.Items.Add(new ListViewItem("a", group));
        form.Controls.Add(list);
        _ = form.Handle;
        _ = list.Handle;

        list.ShowBadge(item, "Copied", TimeSpan.FromMinutes(1));
        list.ShowBadge(item, "Again", TimeSpan.FromMinutes(1));
        list.Items.Remove(item);

        Assert.That(list.SmallImageList!.ImageSize.Height, Is.EqualTo(list.LogicalToDeviceUnits(26)));
    }

    [TestCase("banana", "an", new[] { 1, 3 })]
    [TestCase("Banana", "BA", new[] { 0 })]
    [TestCase("aaa", "aa", new[] { 0 })]
    [TestCase("abc", "", new int[0])]
    [TestCase("abc", null, new int[0])]
    public void TextMatches_FindsEveryOccurrence(string text, string? term, int[] expected)
        => Assert.That(TextMatches.Find(text, term), Is.EqualTo(expected));

    [Test]
    public void ThemedDataGridView_KeepsARowHeightThatWasSet()
    {
        using var form = new Form();
        using var grid = new ThemedDataGridView { AllowUserToAddRows = false };
        grid.Columns.Add("a", "A");
        grid.Rows.Add("one");
        grid.Rows.Add("two");
        grid.Rows[1].Height = 60;
        form.Controls.Add(grid);
        _ = form.Handle;
        _ = grid.Handle;

        Assert.That(grid.Rows[0].Height, Is.EqualTo(grid.LogicalToDeviceUnits(26)));
        Assert.That(grid.Rows[1].Height, Is.EqualTo(60));
    }

    [TestCase(MessageBoxButtons.OK, DialogResult.OK)]
    [TestCase(MessageBoxButtons.OKCancel, DialogResult.Cancel)]
    [TestCase(MessageBoxButtons.YesNo, DialogResult.No)]
    [TestCase(MessageBoxButtons.YesNoCancel, DialogResult.Cancel)]
    [TestCase(MessageBoxButtons.AbortRetryIgnore, DialogResult.None)]
    [TestCase(MessageBoxButtons.CancelTryContinue, DialogResult.Cancel)]
    public void MessageDialog_HasAnAnswerForEsc(MessageBoxButtons buttons, DialogResult expected)
    {
        using var dialog = new MessageDialog(false, "Text", "Caption", buttons, MessageBoxIcon.Warning);

        Assert.That(MessageDialog.EscapeResultOf(buttons), Is.EqualTo(expected));
        Assert.That(dialog.CancelButton?.DialogResult ?? DialogResult.None, Is.EqualTo(expected));
    }

    [TestCase(MessageBoxDefaultButton.Button1, DialogResult.Yes)]
    [TestCase(MessageBoxDefaultButton.Button2, DialogResult.No)]
    [TestCase(MessageBoxDefaultButton.Button4, DialogResult.Yes)]   // there is no fourth
    public void MessageDialog_DefaultButtonIsPrimary(MessageBoxDefaultButton defaultButton, DialogResult expected)
    {
        using var dialog = new MessageDialog(false, "Text", "Caption", MessageBoxButtons.YesNo, defaultButton: defaultButton);

        var button = (FlatButton)dialog.AcceptButton!;
        Assert.That(button.DialogResult, Is.EqualTo(expected));
        Assert.That(button.Style, Is.EqualTo(FlatButtonStyle.Primary));
    }

    [Test]
    public void InputForm_StaysOpenWhileTheTextIsWrong()
    {
        using var form = new InputForm(false, "Caption", "Label", "ab", false, text => text.Length < 3 ? "Too short" : null);
        var height = form.ClientSize.Height;

        form.Accept();
        Assert.That(form.DialogResult, Is.EqualTo(DialogResult.None));
        Assert.That(form.Error, Is.EqualTo("Too short"));
        Assert.That(form.ClientSize.Height, Is.GreaterThan(height));

        form.Controls.OfType<FlatTextBox>().Single().Text = "abc";
        Assert.That(form.Error, Is.Null);
        Assert.That(form.ClientSize.Height, Is.EqualTo(height));

        form.Accept();
        Assert.That(form.DialogResult, Is.EqualTo(DialogResult.OK));
    }

    [Test]
    public void ThemedDialog_ColoursItsChildren_ButKeepsChosenColours()
    {
        using var dialog = new LoadableDialog();
        var panel = new Panel();
        var nested = new TextBox();
        var chosen = new TextBox { BackColor = Color.Maroon };
        panel.Controls.AddRange([nested, chosen]);
        dialog.Controls.Add(panel);

        dialog.Load();
        var later = new ListBox();
        panel.Controls.Add(later);

        Assert.That(nested.BackColor, Is.EqualTo(AppPalette.ListBack));
        Assert.That(chosen.BackColor, Is.EqualTo(Color.Maroon));
        Assert.That(later.BackColor, Is.EqualTo(AppPalette.ListBack));
    }

    [Test]
    public void ThemedDialog_WithoutThemeChildControls_LeavesThem()
    {
        using var dialog = new LoadableDialog { ThemeChildControls = false };
        var box = new TextBox();
        dialog.Controls.Add(box);
        var before = box.BackColor;

        dialog.Load();

        Assert.That(box.BackColor, Is.EqualTo(before));
    }

    private sealed class LoadableDialog : ThemedDialog
    {
        public new void Load() => OnLoad(EventArgs.Empty);
    }
}
