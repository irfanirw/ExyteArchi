using System.IO;
using System.Text.Json;

namespace RevCode.Elements;

/// <summary>How the columns are cut.</summary>
internal enum SplitMethod
{
    /// <summary>At points picked on the columns: each point cuts the column it is on.</summary>
    Points,

    /// <summary>Where chosen levels pass through the columns.</summary>
    Levels,

    /// <summary>Where picked horizontal or sloped reference planes pass through the columns.</summary>
    ReferencePlanes,
}

/// <summary>
/// Columns Splitter options, remembered per Windows user in
/// %APPDATA%\RevCode\ColumnsSplitter.json.
/// </summary>
internal sealed class ColumnsSplitterSettings
{
    public SplitMethod Method { get; set; } = SplitMethod.Levels;

    /// <summary>Gap left above each cut: the upper column's base moves up by this much, in feet.</summary>
    public double UpperGapFeet { get; set; }

    /// <summary>Gap left below each cut: the lower column's top moves down by this much, in feet.</summary>
    public double LowerGapFeet { get; set; }

    private static string FilePath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                     "RevCode", "ColumnsSplitter.json");

    public static ColumnsSplitterSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var settings = JsonSerializer.Deserialize<ColumnsSplitterSettings>(File.ReadAllText(FilePath));
                if (settings is not null && Enum.IsDefined(settings.Method)
                    && settings.UpperGapFeet >= 0 && settings.LowerGapFeet >= 0)
                    return settings;
            }
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new ColumnsSplitterSettings();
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
}
