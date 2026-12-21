using System;
using System.IO;
using System.Windows.Forms;

namespace TabbedWindow.WinForms;

/// <summary>A menu with the files of a <see cref="RecentFiles"/>.</summary>
public static class RecentFilesMenu
{
    /// <summary>
    /// Creates a menu item with the files below it, which follows the list, and an item that clears it.
    /// The first nine have their number as shortcut key. For a file that no longer exists the menu asks
    /// whether to remove it from the list, instead of opening it.
    /// </summary>
    /// <param name="files">The list.</param>
    /// <param name="open">Opens a file. Call <see cref="RecentFiles.Add"/> there, as for every opened file.</param>
    public static ToolStripMenuItem Create(RecentFiles files, Action<string> open)
        => Create(files, open, path => ThemedMessageBox.Show(
            UiText.RemoveMissing(path), UiText.RecentFiles, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes);

    internal static ToolStripMenuItem Create(RecentFiles files, Action<string> open, Func<string, bool> confirmRemove)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(open);

        var menu = new ToolStripMenuItem(UiText.RecentFiles);
        files.Changed += (_, _) => Fill();
        Fill();
        return menu;

        void Fill()
        {
            // Not disposed: this may run in the click of one of them.
            menu.DropDownItems.Clear();
            var paths = files.Paths;
            for (var index = 0; index < paths.Count; index++)
            {
                var path = paths[index];
                menu.DropDownItems.Add(new ToolStripMenuItem(ItemText(index, path), null, (_, _) => Open(path)) { ToolTipText = path });
            }
            menu.Enabled = paths.Count > 0;
            if (paths.Count == 0)
                return;
            menu.DropDownItems.Add(new ToolStripSeparator());
            menu.DropDownItems.Add(new ToolStripMenuItem(UiText.ClearList, null, (_, _) => files.Clear()));
        }

        void Open(string path)
        {
            if (File.Exists(path) || Directory.Exists(path))
                open(path);
            else if (confirmRemove(path))
                files.Remove(path);
        }
    }

    /// <summary>The number, with a shortcut key up to 9, and the name of the file.</summary>
    internal static string ItemText(int index, string path)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
        if (name.Length == 0)
            name = path;   // the root of a drive
        return $"{(index < 9 ? "&" : "")}{index + 1} {name.Replace("&", "&&")}";
    }
}
