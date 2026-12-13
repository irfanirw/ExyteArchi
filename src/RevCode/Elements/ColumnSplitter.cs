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
internal sealed class ColumnSplitter : ISplitKind
{
    public static ColumnSplitter Instance { get; } = new();

    public string Title => "Columns Splitter";
    public string Singular => "column";
    public string Plural => "columns";
    public string SettingsFile => "ColumnsSplitter.json";
    public string TransactionName => "Split Columns";

    /// <summary>True for an architectural or structural column instance.</summary>
    public bool IsCandidate(Element element)
        => element is FamilyInstance { Category: not null } instance
           && instance.Category.BuiltInCategory is BuiltInCategory.OST_Columns or BuiltInCategory.OST_StructuralColumns;

    public string? CannotSplitReason(Element element)
    {
        if (element is not FamilyInstance column)
            return "it isn't a column";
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
    /// The column's base and top elevations from its base and top level and
    /// offsets. An end attached to a floor or roof is still read from its
    /// level and offset.
    /// </summary>
    public (double Base, double Top)? GetExtent(Element element)
    {
        var bottom = SplitMath.LevelPlusOffset(element, BuiltInParameter.FAMILY_BASE_LEVEL_PARAM, BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM);
        var top = SplitMath.LevelPlusOffset(element, BuiltInParameter.FAMILY_TOP_LEVEL_PARAM, BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM);
        return bottom is { } b && top is { } t && t > b ? (b, t) : null;
    }

    public XYZ PlanePoint(Element element) => ((LocationPoint)element.Location).Point;

    public IReadOnlyList<ElementId> Split(
        Element element, IReadOnlyList<double> cuts, double upperGap, double lowerGap,
        IReadOnlyList<Level> levels, List<string> notes)
    {
        var column = (FamilyInstance)element;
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
                throw new InvalidOperationException("a cut fell outside the column after an earlier cut");

            double parameter = (z - extent.Base) / (extent.Top - extent.Base);
            var newId = current.Split(parameter);
            if (doc.GetElement(newId) is not FamilyInstance piece)
                throw new InvalidOperationException("Revit didn't return the new column piece");
            pieces.Add(piece);
            doc.Regenerate();
        }

        // Bottom to top. Set the ends at each cut exactly (whichever way Revit
        // measured the split), hosted on the nearest level and including the gaps.
        // The column's own base and top are left as they were.
        pieces = pieces.OrderBy(p => GetExtent(p)?.Base ?? double.MaxValue).ToList();
        for (int i = 0; i < pieces.Count; i++)
        {
            if (i > 0)
                SplitMath.SetLevelAndOffset(pieces[i], BuiltInParameter.FAMILY_BASE_LEVEL_PARAM,
                    BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM, cuts[i - 1] + upperGap, levels, "base");
            if (i < cuts.Count)
                SplitMath.SetLevelAndOffset(pieces[i], BuiltInParameter.FAMILY_TOP_LEVEL_PARAM,
                    BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM, cuts[i] - lowerGap, levels, "top");
        }
        doc.Regenerate();
        return pieces.Select(p => p.Id).ToList();
    }
}
