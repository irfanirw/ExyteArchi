using System.IO;
using System.Text.Json;

namespace RevCode.ViewTools;

/// <summary>
/// Section Box options, remembered per Windows user in
/// %APPDATA%\RevCode\SectionBox.json so Quick Section Box can reuse them.
/// </summary>
internal sealed class SectionBoxSettings
{
    /// <summary>300 mm, in Revit's internal unit (feet).</summary>
    public const double DefaultBufferFeet = 300.0 / 304.8;

    /// <summary>Apply the box to the active 3D view instead of the named view, when the active view is 3D.</summary>
    public bool UseActiveView { get; set; }

    /// <summary>Name of the 3D view to use; created if the project doesn't have it. Empty means the default name.</summary>
    public string ViewName { get; set; } = string.Empty;

    /// <summary>Space added around the selection on every side, in feet.</summary>
    public double BufferFeet { get; set; } = DefaultBufferFeet;

    /// <summary>Rotate the box to follow a single linear element, grid, scope box or view.</summary>
    public bool AlignToSingleItem { get; set; } = true;

    /// <summary>Tile the open windows after switching to the 3D view.</summary>
    public bool TileWindows { get; set; }

    private static string FilePath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                     "RevCode", "SectionBox.json");

    /// <summary>True once the options dialog has been confirmed at least once.</summary>
    public static bool Exists => File.Exists(FilePath);

    public static string DefaultViewName(string revitUserName)
    {
        var user = string.IsNullOrWhiteSpace(revitUserName) ? Environment.UserName : revitUserName;
        return SanitizeViewName($"Section Box - {user}");
    }

    public string ResolvedViewName(string revitUserName)
        => string.IsNullOrWhiteSpace(ViewName) ? DefaultViewName(revitUserName) : ViewName.Trim();

    public static SectionBoxSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<SectionBoxSettings>(File.ReadAllText(FilePath)) ?? new SectionBoxSettings();
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new SectionBoxSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Not being able to remember the options shouldn't stop the tool.
        }
    }

    /// <summary>Characters Revit doesn't allow in view names.</summary>
    public const string ForbiddenNameCharacters = "\\:{}[]|;<>?`~";

    public static string SanitizeViewName(string name)
        => new string(name.Where(c => ForbiddenNameCharacters.IndexOf(c) < 0).ToArray()).Trim();
}
