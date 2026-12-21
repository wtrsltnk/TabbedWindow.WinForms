using System;
using System.Drawing;
using System.Windows.Forms;
using ScintillaNET;

namespace TabbedWindow.WinForms;

/// <summary>Gives a Scintilla editor the colours of <see cref="AppPalette"/>.</summary>
public static class ScintillaTheme
{
    private const int LineNumberMargin = 0;
    private const int MinLineNumberDigits = 3;

    private const int SCI_SETELEMENTCOLOUR = 2753;
    private const int SC_ELEMENT_LIST = 0;
    private const int SC_ELEMENT_LIST_BACK = 1;
    private const int SC_ELEMENT_LIST_SELECTED = 2;
    private const int SC_ELEMENT_LIST_SELECTED_BACK = 3;

    /// <summary>
    /// Sets the font (Consolas 10), the colours of the text, caret, selection, margins and completion
    /// list, dark scroll bars, and line numbers in a margin that is as wide as they need. Ctrl with a
    /// letter that has no command no longer types a control character. This resets all styles, so set
    /// those of a lexer afterwards, for example with <see cref="SyntaxPalette"/>.
    /// </summary>
    public static void Apply(Scintilla editor)
    {
        ArgumentNullException.ThrowIfNull(editor);

        editor.StyleResetDefault();
        var style = editor.Styles[Style.Default];
        style.Font = "Consolas";
        style.Size = 10;
        style.BackColor = AppPalette.ListBack;
        style.ForeColor = AppPalette.ListFore;
        editor.StyleClearAll();   // copies the default style to all others

        editor.Styles[Style.LineNumber].BackColor = AppPalette.ListBack;
        editor.Styles[Style.LineNumber].ForeColor = AppPalette.GutterFore;
        editor.SetFoldMarginColor(true, AppPalette.ListBack);
        editor.SetFoldMarginHighlightColor(true, AppPalette.ListBack);

        editor.BorderStyle = ScintillaNET.BorderStyle.None;
        editor.CaretForeColor = AppPalette.ListFore;
        editor.SelectionBackColor = AppPalette.SelectionBack;
        editor.SelectionAdditionalBackColor = AppPalette.SelectionBack;
        editor.SelectionInactiveBackColor = AppPalette.RowSelectedInactive;

        SetElementColor(editor, SC_ELEMENT_LIST, AppPalette.WindowFore);
        SetElementColor(editor, SC_ELEMENT_LIST_BACK, AppPalette.DropDownBack);
        SetElementColor(editor, SC_ELEMENT_LIST_SELECTED, AppPalette.WindowFore);
        SetElementColor(editor, SC_ELEMENT_LIST_SELECTED_BACK, AppPalette.SelectionBack);

        editor.UseDarkScrollBars();

        editor.Margins[LineNumberMargin].Type = MarginType.Number;
        UpdateLineNumberWidth(editor);

        // Removed first, so that calling this again does not add them twice.
        editor.TextChanged -= Editor_TextChanged;
        editor.TextChanged += Editor_TextChanged;
        editor.ZoomChanged -= Editor_ZoomChanged;
        editor.ZoomChanged += Editor_ZoomChanged;
        editor.KeyPress -= Editor_KeyPress;
        editor.KeyPress += Editor_KeyPress;
    }

    private static void SetElementColor(Scintilla editor, int element, Color color)
    {
        // 0xAABBGGRR
        var value = unchecked((int)0xFF000000) | (color.B << 16) | (color.G << 8) | color.R;
        editor.DirectMessage(SCI_SETELEMENTCOLOUR, element, value);
    }

    private static void Editor_TextChanged(object? sender, EventArgs e) => UpdateLineNumberWidth((Scintilla)sender!);

    private static void Editor_ZoomChanged(object? sender, EventArgs e) => UpdateLineNumberWidth((Scintilla)sender!);

    private static void UpdateLineNumberWidth(Scintilla editor)
    {
        // One digit extra as room between the numbers and the text.
        var digits = LineNumberDigits(editor.Lines.Count) + 1;
        var width = editor.TextWidth(Style.LineNumber, new string('9', digits));
        var margin = editor.Margins[LineNumberMargin];
        if (margin.Width != width)
            margin.Width = width;
    }

    /// <summary>At least three, so that the margin does not move at the tenth and hundredth line.</summary>
    internal static int LineNumberDigits(int lineCount) => Math.Max(MinLineNumberDigits, lineCount.ToString().Length);

    /// <summary>Enter, Tab and Backspace are handled as keys, so no control character is meant as text.</summary>
    private static void Editor_KeyPress(object? sender, KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar))
            e.Handled = true;
    }
}
