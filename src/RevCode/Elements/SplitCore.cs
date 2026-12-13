using Autodesk.Revit.DB;
using System.IO;
using System.Text.Json;

namespace RevCode.Elements;

/// <summary>How the elements are cut.</summary>
internal enum SplitMethod
{
    /// <summary>At points picked on the elements: each point cuts the element it is on.</summary>
    Points,

    /// <summary>Where chosen levels pass through the elements.</summary>
    Levels,

    /// <summary>Where picked horizontal or sloped reference planes pass through the elements.</summary>
    ReferencePlanes,
}

/// <summary>
/// A kind of element the splitter can cut by height: columns or walls.
/// </summary>
internal interface ISplitKind
{
    /// <summary>Window and dialog title, for example "Columns Splitter".</summary>
    string Title { get; }

    /// <summary>"column" or "wall".</summary>
    string Singular { get; }

    /// <summary>"columns" or "walls".</summary>
    string Plural { get; }

    /// <summary>Settings file name under %APPDATA%\RevCode.</summary>
    string SettingsFile { get; }

    /// <summary>Undo name of the split.</summary>
    string TransactionName { get; }

    /// <summary>True for an element of this kind (whether or not it can be split).</summary>
    bool IsCandidate(Element element);

    /// <summary>Why the element can't be split, or null when it can.</summary>
    string? CannotSplitReason(Element element);

    /// <summary>Base and top elevation (internal Z, feet) from the element's constraints.</summary>
    (double Base, double Top)? GetExtent(Element element);

    /// <summary>The point where a reference plane's height is measured for this element.</summary>
    XYZ PlanePoint(Element element);

    /// <summary>
    /// Splits the element at the planned cuts inside an open transaction and
    /// returns the pieces from bottom to top. Anything the user should know
    /// is added to <paramref name="notes"/>.
    /// </summary>
    IReadOnlyList<ElementId> Split(
        Element element, IReadOnlyList<double> cuts, double upperGap, double lowerGap,
        IReadOnlyList<Level> levels, List<string> notes);
}

/// <summary>Arithmetic shared by the column and wall splitters.</summary>
internal static class SplitMath
{
    /// <summary>Shortest piece allowed, in feet (10 mm).</summary>
    public const double MinimumPieceLength = 10.0 / 304.8;

    /// <summary>Cuts closer than this, in feet, are treated as one (1 mm).</summary>
    private const double SameCutTolerance = 1.0 / 304.8;

    /// <summary>
    /// The cuts that will be made in an element of the given extent: inside it,
    /// sorted, with near-duplicates merged. Null with a reason when there are
    /// none, or the gaps would leave a piece shorter than <see cref="MinimumPieceLength"/>.
    /// </summary>
    public static (List<double>? Cuts, string? Problem) PlanCuts(
        (double Base, double Top) extent, IEnumerable<double> elevations, double upperGap, double lowerGap)
    {
        var cuts = new List<double>();
        foreach (var z in elevations.Where(double.IsFinite).OrderBy(z => z))
        {
            if (z <= extent.Base + SameCutTolerance || z >= extent.Top - SameCutTolerance) continue;
            if (cuts.Count > 0 && z - cuts[^1] < SameCutTolerance) continue;
            cuts.Add(z);
        }
        if (cuts.Count == 0)
            return (null, "none of the cuts pass through it");

        double start = extent.Base;
        for (int i = 0; i <= cuts.Count; i++)
        {
            double end = i < cuts.Count ? cuts[i] - lowerGap : extent.Top;
            if (end - start < MinimumPieceLength)
                return (null, "a piece would be shorter than 10 mm; space the cuts further apart or reduce the gaps");
            if (i < cuts.Count) start = cuts[i] + upperGap;
        }
        return (cuts, null);
    }

    /// <summary>The level nearest to an elevation (internal Z, feet).</summary>
    public static Level NearestLevel(double z, IReadOnlyList<Level> levels)
        => levels.OrderBy(l => Math.Abs(l.ProjectElevation - z)).ThenBy(l => l.ProjectElevation).First();

    /// <summary>Where a non-vertical reference plane crosses the vertical line through a point, or null.</summary>
    public static double? PlaneElevationAt(ReferencePlane plane, XYZ point)
    {
        var p = plane.GetPlane();
        var n = p.Normal;
        if (Math.Abs(n.Z) < 1e-3) return null;  // vertical plane: never crosses a vertical line
        return p.Origin.Z - (n.X * (point.X - p.Origin.X) + n.Y * (point.Y - p.Origin.Y)) / n.Z;
    }

    /// <summary>True for a reference plane that can cut a vertical element.</summary>
    public static bool IsCuttingPlane(Element? element)
        => element is ReferencePlane plane && Math.Abs(plane.GetPlane().Normal.Z) >= 1e-3;

    /// <summary>Elevation (internal Z, feet) of a level parameter plus an offset parameter, or null.</summary>
    public static double? LevelPlusOffset(Element element, BuiltInParameter levelParam, BuiltInParameter offsetParam)
    {
        var level = element.Document.GetElement(
            element.get_Parameter(levelParam)?.AsElementId() ?? ElementId.InvalidElementId) as Level;
        var offset = element.get_Parameter(offsetParam);
        return level is null || offset is null ? null : level.ProjectElevation + offset.AsDouble();
    }

    /// <summary>Hosts one end of an element on the level nearest to <paramref name="z"/>, with the offset to reach it.</summary>
    public static void SetLevelAndOffset(
        Element element, BuiltInParameter levelParam, BuiltInParameter offsetParam, double z,
        IReadOnlyList<Level> levels, string endName)
    {
        var level = NearestLevel(z, levels);
        var levelP = element.get_Parameter(levelParam);
        if (levelP is null || levelP.IsReadOnly)
            throw new InvalidOperationException($"its {endName} constraint can't be changed");
        if (levelP.AsElementId() != level.Id) levelP.Set(level.Id);

        // Read after the level is set: a wall's top offset is read-only until
        // its top is constrained to a level.
        var offsetP = element.get_Parameter(offsetParam);
        if (offsetP is null || offsetP.IsReadOnly)
            throw new InvalidOperationException($"its {endName} offset can't be changed");
        offsetP.Set(z - level.ProjectElevation);
    }
}

/// <summary>
/// Splitter options, remembered per Windows user in %APPDATA%\RevCode, one
/// file per splitter.
/// </summary>
internal sealed class SplitterSettings
{
    public SplitMethod Method { get; set; } = SplitMethod.Levels;

    /// <summary>Gap left above each cut: the upper piece's base moves up by this much, in feet.</summary>
    public double UpperGapFeet { get; set; }

    /// <summary>Gap left below each cut: the lower piece's top moves down by this much, in feet.</summary>
    public double LowerGapFeet { get; set; }

    private static string PathFor(string fileName) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RevCode", fileName);

    public static SplitterSettings Load(string fileName)
    {
        try
        {
            var path = PathFor(fileName);
            if (File.Exists(path))
            {
                var settings = JsonSerializer.Deserialize<SplitterSettings>(File.ReadAllText(path));
                if (settings is not null && Enum.IsDefined(settings.Method)
                    && settings.UpperGapFeet >= 0 && settings.LowerGapFeet >= 0)
                    return settings;
            }
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new SplitterSettings();
    }

    public void Save(string fileName)
    {
        try
        {
            var path = PathFor(fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Not being able to remember the options shouldn't stop the tool.
        }
    }
}
