using System;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>A menu to choose the <see cref="AppTheme"/>.</summary>
public static class ThemeMenu
{
    /// <summary>
    /// Creates a menu item with System, Light and Dark below it. After a change it calls
    /// <paramref name="save"/> and tells the user that the application has to be restarted.
    /// </summary>
    /// <param name="current">The theme to check.</param>
    /// <param name="save">Stores the choice, for <see cref="TabbedApplication.Run"/> to use the next time.</param>
    public static ToolStripMenuItem Create(AppTheme current, Action<AppTheme> save)
        => Create(current, save, () => ThemedMessageBox.Show(UiText.RestartForTheme, UiText.Theme, MessageBoxButtons.OK, MessageBoxIcon.Information));

    internal static ToolStripMenuItem Create(AppTheme current, Action<AppTheme> save, Action notify)
    {
        ArgumentNullException.ThrowIfNull(save);

        var menu = new ToolStripMenuItem(UiText.Theme);
        Add(AppTheme.System, UiText.ThemeSystem);
        Add(AppTheme.Light, UiText.ThemeLight);
        Add(AppTheme.Dark, UiText.ThemeDark);
        return menu;

        void Add(AppTheme theme, string text)
        {
            var item = new ToolStripMenuItem(text) { Tag = theme, Checked = theme == current };
            item.Click += (_, _) => Choose(theme);
            menu.DropDownItems.Add(item);
        }

        void Choose(AppTheme theme)
        {
            if (theme == current)
                return;
            save(theme);
            current = theme;
            foreach (ToolStripMenuItem item in menu.DropDownItems)
                item.Checked = Equals(item.Tag, theme);
            notify();
        }
    }
}
