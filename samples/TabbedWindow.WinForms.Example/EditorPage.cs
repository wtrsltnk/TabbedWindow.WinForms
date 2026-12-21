using System.Windows.Forms;
using ScintillaNET;

namespace TabbedWindow.WinForms.Example;

/// <summary>A Scintilla editor with <see cref="ScintillaTheme"/> and <see cref="SyntaxPalette"/>.</summary>
internal sealed class EditorPage : TabPage, IIconTab
{
    public EditorPage()
        : base("Editor")
    {
        var editor = new Scintilla { Dock = DockStyle.Fill };
        Controls.Add(editor);

        editor.LexerName = "cpp";
        editor.SetKeywords(0, "class int namespace new private public return static string using var void");
        editor.SetKeywords(1, "Console Greeter");
        ScintillaTheme.Apply(editor);
        SetSyntaxColors(editor);

        editor.Text = """
            using System;

            // Ctrl+Space shows the completion list.
            public class Greeter
            {
                public static void Greet(string name)
                {
                    var count = 3;
                    Console.WriteLine("Hello " + name + count);
                }
            }
            """;
        editor.KeyDown += (_, e) =>
        {
            if (e.KeyData != (Keys.Control | Keys.Space))
                return;
            editor.AutoCShow(0, "Console Count Greeter Greet String");
            e.SuppressKeyPress = true;
        };
    }

    public string IconGlyph => "\uE943";   // code

    private static void SetSyntaxColors(Scintilla editor)
    {
        editor.Styles[Style.Cpp.Word].ForeColor = SyntaxPalette.Keyword;
        editor.Styles[Style.Cpp.Word2].ForeColor = SyntaxPalette.Type;
        editor.Styles[Style.Cpp.Comment].ForeColor = SyntaxPalette.Comment;
        editor.Styles[Style.Cpp.CommentLine].ForeColor = SyntaxPalette.Comment;
        editor.Styles[Style.Cpp.String].ForeColor = SyntaxPalette.String;
        editor.Styles[Style.Cpp.Character].ForeColor = SyntaxPalette.String;
        editor.Styles[Style.Cpp.Number].ForeColor = SyntaxPalette.Number;
        editor.Styles[Style.Cpp.Operator].ForeColor = SyntaxPalette.Operator;
    }
}
