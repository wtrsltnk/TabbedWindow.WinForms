using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace TabbedWindow.WinForms;

/// <summary>
/// The files opened last, the most recent first. Store <see cref="Paths"/> when <see cref="Changed"/> is
/// raised and pass them to the constructor the next time.
/// </summary>
public sealed class RecentFiles
{
    /// <summary>The number of files that is kept.</summary>
    public const int MaxCount = 10;

    private readonly List<string> _paths = [];

    public RecentFiles(IEnumerable<string>? paths = null)
    {
        foreach (var path in paths ?? [])
        {
            if (!string.IsNullOrWhiteSpace(path) && _paths.Count < MaxCount && IndexOf(path) < 0)
                _paths.Add(path);
        }
    }

    /// <summary>Raised after a change of the list.</summary>
    public event EventHandler? Changed;

    /// <summary>A copy of the list, the most recent first.</summary>
    public IReadOnlyList<string> Paths => _paths.ToArray();

    /// <summary>Puts a file at the top; when it is in the list already, in whatever case, it moves there.</summary>
    public void Add(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        path = Path.GetFullPath(path);
        if (_paths.FirstOrDefault() == path)
            return;

        var index = IndexOf(path);
        if (index >= 0)
            _paths.RemoveAt(index);
        _paths.Insert(0, path);
        if (_paths.Count > MaxCount)
            _paths.RemoveRange(MaxCount, _paths.Count - MaxCount);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(string path)
    {
        var index = IndexOf(path);
        if (index < 0)
            return;
        _paths.RemoveAt(index);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        if (_paths.Count == 0)
            return;
        _paths.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private int IndexOf(string path) => _paths.FindIndex(other => string.Equals(other, path, StringComparison.OrdinalIgnoreCase));
}
