using Autodesk.Revit.DB;

namespace RevCode.Elements;

/// <summary>
/// Splits vertical architectural and structural columns at given elevations,
/// optionally leaving a gap above and below each cut.
/// </summary>
/// <remarks>
/// Each cut uses Revit's own column split (<see cref="FamilyInstance.Split"/>),
/// so every piece keeps the column's type and instance parameters. The
/// column's original base and top are not changed. The new ends at each cut
/// are then set explicitly: hosted on the nearest level, with an offset that
/// includes the gap.
/// </remarks>
internal static class ColumnSplitter
{
    /// <summary>Shortest piece allowed, in feet (10 mm).</summary>
    public const double MinimumPieceLength = 10.0 / 304.8;

    /// <summary>Cuts closer than this, in feet, are treated as one (1 mm).</summary>
    private const double SameCutTolerance = 1.0 / 304.8;

    /// <summary>True for an architectural or structural column instance.</summary>
    public static bool IsColumn(Element? element)
        => element is FamilyInstance { Category: not null } instance
           && instance.Category.BuiltInCategory is BuiltInCategory.OST_Columns or BuiltInCategory.OST_StructuralColumns;

    /// <summary>
    /// Why the column can't be split, or null when it can.
    /// </summary>
    public static string? CannotSplitReason(FamilyInstance column)
    {
        if (column.Location is not LocationPoint)
            return "it's slanted; only vertical columns can be split";
        if (column.GroupId != ElementId.InvalidElementId)
            return "it's in a group";
        if (!column.CanSplit)
            return "Revit doesn't allow this column to be split";
        if (GetExtent(column) is null)
            return "its base or top level couldn't be read";
        return null;
    }

    /// <summary>
    /// The column's base and top elevations (internal Z, feet) from its base
    /// and top level and offsets. An end attached to a floor or roof is still
    /// read from its level and offset.
    /// </summary>
    public static (double Base, double Top)? GetExtent(FamilyInstance column)
    {
        var doc = column.Document;
        var baseLevel = doc.GetElement(column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_PARAM)?.AsElementId() ?? ElementId.InvalidElementId) as Level;
        var topLevel = doc.GetElement(column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM)?.AsElementId() ?? ElementId.InvalidElementId) as Level;
        var baseOffset = column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
        var topOffset = column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM);
        if (baseLevel is null || topLevel is null || baseOffset is null || topOffset is null)
            return null;

        double bottom = baseLevel.ProjectElevation + baseOffset.AsDouble();
        double top = topLevel.ProjectElevation + topOffset.AsDouble();
        return top > bottom ? (bottom, top) : null;
    }

    /// <summary>
    /// The cuts that will be made in a column of the given extent: inside it,
    /// sorted, with near-duplicates merged. Null with a reason when the gaps
    /// would leave a piece shorter than <see cref="MinimumPieceLength"/>.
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

    /// <summary>
    /// Splits the column at the planned cuts. Must run inside an open
    /// transaction. Returns the pieces from bottom to top.
    /// </summary>
    public static List<FamilyInstance> Split(
        FamilyInstance column, IReadOnlyList<double> cuts, double upperGap, double lowerGap, IReadOnlyList<Level> levels)
    {
        var doc = column.Document;
        var pieces = new List<FamilyInstance> { column };

        foreach (var z in cuts)
        {
            // The piece this cut falls in.
            FamilyInstance? current = null;
            (double Base, double Top) extent = default;
            foreach (var p in pieces)
            {
                if (GetExtent(p) is { } e && z > e.Base && z < e.Top)
                {
                    current = p;
                    extent = e;
                    break;
                }
            }
            if (current is null)
                throw new InvalidOperationException("A cut fell outside the column after an earlier cut.");

            double parameter = (z - extent.Base) / (extent.Top - extent.Base);
            var newId = current.Split(parameter);
            if (doc.GetElement(newId) is not FamilyInstance piece)
                throw new InvalidOperationException("Revit didn't return the new column piece.");
            pieces.Add(piece);
            doc.Regenerate();
        }

        // Bottom to top. Set the ends at each cut exactly (whichever way Revit
        // measured the split), hosted on the nearest level and including the gaps.
        // The column's own base and top are left as they were.
        pieces = pieces.OrderBy(p => GetExtent(p)?.Base ?? double.MaxValue).ToList();
        for (int i = 0; i < pieces.Count; i++)
        {
            if (i > 0) SetEnd(pieces[i], top: false, cuts[i - 1] + upperGap, levels);
            if (i < cuts.Count) SetEnd(pieces[i], top: true, cuts[i] - lowerGap, levels);
        }
        doc.Regenerate();
        return pieces;
    }

    /// <summary>The level nearest to an elevation (internal Z, feet).</summary>
    public static Level NearestLevel(double z, IReadOnlyList<Level> levels)
        => levels.OrderBy(l => Math.Abs(l.ProjectElevation - z)).ThenBy(l => l.ProjectElevation).First();

    /// <summary>Where a non-vertical reference plane crosses the vertical line through a column, or null.</summary>
    public static double? PlaneElevationAt(ReferencePlane plane, XYZ point)
    {
        var p = plane.GetPlane();
        var n = p.Normal;
        if (Math.Abs(n.Z) < 1e-3) return null;  // vertical plane: never crosses a vertical column
        return p.Origin.Z - (n.X * (point.X - p.Origin.X) + n.Y * (point.Y - p.Origin.Y)) / n.Z;
    }

    /// <summary>True for a reference plane that can cut a vertical column.</summary>
    public static bool IsCuttingPlane(Element? element)
        => element is ReferencePlane plane && Math.Abs(plane.GetPlane().Normal.Z) >= 1e-3;

    private static void SetEnd(FamilyInstance column, bool top, double z, IReadOnlyList<Level> levels)
    {
        var level = NearestLevel(z, levels);
        var levelParam = column.get_Parameter(top ? BuiltInParameter.FAMILY_TOP_LEVEL_PARAM : BuiltInParameter.FAMILY_BASE_LEVEL_PARAM);
        var offsetParam = column.get_Parameter(top ? BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM : BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
        if (levelParam is null || offsetParam is null || levelParam.IsReadOnly || offsetParam.IsReadOnly)
            throw new InvalidOperationException($"The column's {(top ? "top" : "base")} level can't be changed.");

        if (levelParam.AsElementId() != level.Id) levelParam.Set(level.Id);
        offsetParam.Set(z - level.ProjectElevation);
    }
}
