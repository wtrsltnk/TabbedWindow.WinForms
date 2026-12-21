using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;

namespace TabbedWindow.WinForms;

/// <summary>
/// Keeps the settings of an application in <c>%APPDATA%\app\settings.json</c>. The settings are read once
/// and then stay in memory; <see cref="Load"/> gives a copy, so a change only counts after <see cref="Save"/>.
/// </summary>
public sealed class JsonSettingsStore<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly Lock _lock = new();
    private string? _json;   // the settings in memory; as text, so that every copy is a deep one

    /// <param name="appName">The name of the folder in <c>%APPDATA%</c>.</param>
    public JsonSettingsStore(string appName)
        : this(new FileInfo(PathOf(appName)))
    {
    }

    /// <summary>Uses another file than the one in <c>%APPDATA%</c>.</summary>
    public JsonSettingsStore(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        FilePath = file.FullName;
    }

    /// <summary>The file with the settings; it exists after the first <see cref="Save"/>.</summary>
    public string FilePath { get; }

    /// <summary>
    /// Why the file could not be read; null when all is well. The store then gives the default settings
    /// and leaves the file alone until the next <see cref="Save"/>. Known after the first <see cref="Load"/>.
    /// </summary>
    public string? ReadError { get; private set; }

    /// <summary>A copy of the settings; the default ones when there is no file yet or it cannot be read.</summary>
    public T Load()
    {
        lock (_lock)
        {
            _json ??= Read();
            return JsonSerializer.Deserialize<T>(_json, Options)!;
        }
    }

    /// <summary>Writes the settings to the file. Throws when that fails; the file then keeps what it had.</summary>
    public void Save(T settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var json = JsonSerializer.Serialize(settings, Options);
        lock (_lock)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            // Not directly in the file: it would be damaged when the application stops halfway.
            var temporary = FilePath + ".tmp";
            File.WriteAllText(temporary, json);
            File.Move(temporary, FilePath, overwrite: true);
            _json = json;
            ReadError = null;
        }
    }

    private string Read()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<T>(File.ReadAllText(FilePath), Options)
                ?? throw new JsonException("The file contains no settings.");
            return JsonSerializer.Serialize(settings, Options);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            // The first start.
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        {
            ReadError = e.Message;
        }
        return JsonSerializer.Serialize(new T(), Options);
    }

    private static string PathOf(string appName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), appName, "settings.json");
    }
}
