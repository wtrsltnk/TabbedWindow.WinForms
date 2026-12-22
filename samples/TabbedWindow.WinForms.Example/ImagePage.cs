using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TabbedWindow.WinForms.Example;

/// <summary>An image file in an <see cref="ImageView"/>; the arrow keys go to the other images in its folder.</summary>
internal sealed class ImagePage : TabPage, IIconTab
{
    public static readonly string[] Extensions = [".png", ".jpg", ".jpeg", ".gif", ".bmp", ".tif", ".tiff", ".ico"];

    private readonly ImageView _view = new() { Dock = DockStyle.Fill };
    private Image? _image;
    private Stream? _stream;   // GDI+ reads from it as long as the image lives, for the frames of a GIF
    private string _path;

    public ImagePage(string path)
    {
        _path = path;
        _view.StepRequested += (_, e) => Step(e.Direction);
        Controls.Add(_view);
        Load(path);
    }

    public string IconGlyph => "\uEB9F";   // photo

    public static bool IsImage(string path) => Extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    private void Step(int direction)
    {
        var folder = Path.GetDirectoryName(_path);
        if (folder is null || !Directory.Exists(folder))
            return;

        var files = Directory.EnumerateFiles(folder).Where(IsImage).Order(StringComparer.OrdinalIgnoreCase).ToList();
        if (files.Count == 0)
            return;
        var index = files.FindIndex(file => string.Equals(file, _path, StringComparison.OrdinalIgnoreCase));
        Load(files[((index < 0 ? 0 : index + direction) % files.Count + files.Count) % files.Count]);
    }

    private void Load(string path)
    {
        _path = path;
        Text = Path.GetFileName(path);
        ToolTipText = path;

        Image? image = null;
        Stream? stream = null;
        try
        {
            stream = new MemoryStream(File.ReadAllBytes(path));   // does not keep the file locked
            image = Image.FromStream(stream);
            _view.Message = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException)
        {
            stream?.Dispose();
            stream = null;
            _view.Message = $"{Path.GetFileName(path)} cannot be shown: {e.Message}";
        }

        var oldImage = _image;
        var oldStream = _stream;
        _image = image;
        _stream = stream;
        _view.Image = image;   // first, so the view lets go of the old one
        oldImage?.Dispose();
        oldStream?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _view.Image = null;
            _image?.Dispose();
            _stream?.Dispose();
        }
        base.Dispose(disposing);
    }
}
