using System.IO;
using System.Text.Json;

namespace RevCode.Services;

/// <summary>The scripts found in the gallery folder; Reachable is false when the folder can't be opened.</summary>
internal sealed record GalleryListing(string[] Files, bool Reachable);

/// <summary>
/// Where the Scripts Gallery reads its .cs files from. The choice is remembered
/// per Windows user in Gallery.json; without one, the default folder is used.
/// </summary>
internal sealed class GalleryFolder
{
    private sealed class Settings
    {
        /// <summary>The chosen folder, or null for the default one.</summary>
        public string? Folder { get; set; }
    }

    private readonly string _settingsPath;

    public GalleryFolder(string dataFolder)
    {
        _settingsPath = Path.Combine(dataFolder, "Gallery.json");
        Default = Path.Combine(dataFolder, "Scripts");
        Current = ReadChoice() ?? Default;
    }

    /// <summary>The user's own folder, where the sample scripts are kept.</summary>
    public string Default { get; }

    public string Current { get; private set; }

    public bool IsDefault => SamePath(Current, Default);

    /// <summary>Switches to another folder and remembers it. Throws if the choice can't be saved.</summary>
    public void Change(string folder)
    {
        var chosen = Path.GetFullPath(folder);
        var settings = new Settings { Folder = SamePath(chosen, Default) ? null : chosen };
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        Current = settings.Folder ?? Default;
    }

    /// <summary>
    /// Lists the scripts, newest first. A disconnected network drive can block for
    /// a long time, so the search is given up after a few seconds rather than
    /// holding up Revit.
    /// </summary>
    public GalleryListing List(int timeoutMs = 4000)
    {
        var folder = Current;
        var search = Task.Run(() =>
        {
            try
            {
                if (IsDefault) Directory.CreateDirectory(folder);
                var files = new DirectoryInfo(folder)
                    .GetFiles("*.cs", SearchOption.TopDirectoryOnly)
                    .OrderByDescending(f => f.LastWriteTime)
                    .Select(f => f.FullName)
                    .ToArray();
                return new GalleryListing(files, true);
            }
            catch
            {
                return new GalleryListing(Array.Empty<string>(), false);
            }
        });
        return search.Wait(timeoutMs) ? search.Result : new GalleryListing(Array.Empty<string>(), false);
    }

    /// <summary>True when the file sits directly in the current folder.</summary>
    public bool Contains(string file) => SamePath(Path.GetDirectoryName(file) ?? string.Empty, Current);

    private string? ReadChoice()
    {
        try
        {
            if (!File.Exists(_settingsPath)) return null;
            var folder = JsonSerializer.Deserialize<Settings>(File.ReadAllText(_settingsPath))?.Folder;
            return string.IsNullOrWhiteSpace(folder) ? null : Path.GetFullPath(folder);
        }
        catch
        {
            return null;   // a damaged settings file falls back to the default folder
        }
    }

    private static bool SamePath(string a, string b)
        => string.Equals(Path.TrimEndingDirectorySeparator(a), Path.TrimEndingDirectorySeparator(b),
                         StringComparison.OrdinalIgnoreCase);
}
