using Autodesk.Revit.DB;
using System.Runtime.CompilerServices;

namespace RevCode.Elements;

/// <summary>
/// Splits straight-sided (vertical) basic walls by height at given
/// elevations, optionally leaving a gap above and below each cut.
/// </summary>
/// <remarks>
/// Revit has no API to split a wall horizontally, so each upper piece is a
/// copy of the wall made in place; every piece then gets its own base and top
/// constraints. Copies keep the wall's type and instance parameters. Doors,
/// windows and openings stay only in the piece that holds their middle.
/// </remarks>
internal sealed class WallSplitter : ISplitKind
{
    public static WallSplitter Instance { get; } = new();

    public string Title => "Walls Splitter";
    public string Singular => "wall";
    public string Plural => "walls";
    public string SettingsFile => "WallsSplitter.json";
    public string TransactionName => "Split Walls";

    /// <summary>
    /// The wall attachment API (Wall.GetAttachmentIds and friends) arrived in
    /// Revit 2025.2. Earlier 2025 builds can still split walls that aren't
    /// attached to a roof, floor or ceiling.
    /// </summary>
    private static readonly bool AttachmentApiAvailable =
        typeof(Wall).GetMethod("GetAttachmentIds") is not null;

    public bool IsCandidate(Element element) => element is Wall;

    public string? CannotSplitReason(Element element)
    {
        if (element is not Wall wall)
            return "it isn't a wall";
        if (wall.WallType.Kind == WallKind.Curtain)
            return "curtain walls aren't supported";
        if (wall.IsStackedWall || wall.WallType.Kind == WallKind.Stacked)
            return "stacked walls aren't supported";
        if (wall.IsStackedWallMember)
            return "it's part of a stacked wall";
        if (wall.CrossSection != WallCrossSection.Vertical)
            return "it's slanted or tapered; only vertical walls can be split";
        if (wall.SketchId != ElementId.InvalidElementId)
            return "its profile has been edited";
        if (wall.GroupId != ElementId.InvalidElementId)
            return "it's in a group";
        if (wall.Location is not LocationCurve)
            return "it has no location line";
        if (GetExtent(wall) is null)
            return "its base or top constraint couldn't be read";
        if (IsAttached(wall) && !AttachmentApiAvailable)
            return "it's attached at its top or base; splitting attached walls needs Revit 2025.2 or later";
        return null;
    }

    /// <summary>
    /// The wall's base and top elevations from its constraints: base level
    /// plus offset, and top level plus offset or, for an unconnected top,
    /// base plus unconnected height. An attached end is still read from its
    /// constraint.
    /// </summary>
    public (double Base, double Top)? GetExtent(Element element)
    {
        var bottom = SplitMath.LevelPlusOffset(element, BuiltInParameter.WALL_BASE_CONSTRAINT, BuiltInParameter.WALL_BASE_OFFSET);
        if (bottom is not { } b) return null;

        double? top = IsTopUnconnected(element)
            ? b + (element.get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM)?.AsDouble() ?? 0)
            : SplitMath.LevelPlusOffset(element, BuiltInParameter.WALL_HEIGHT_TYPE, BuiltInParameter.WALL_TOP_OFFSET);
        return top is { } t && t > b ? (b, t) : null;
    }

    /// <summary>Reference planes are measured at the middle of the wall's location line.</summary>
    public XYZ PlanePoint(Element element) => ((LocationCurve)element.Location).Curve.Evaluate(0.5, true);

    public IReadOnlyList<ElementId> Split(
        Element element, IReadOnlyList<double> cuts, double upperGap, double lowerGap,
        IReadOnlyList<Level> levels, List<string> notes)
    {
        var wall = (Wall)element;
        var doc = wall.Document;
        var extent = GetExtent(wall) ?? throw new InvalidOperationException("its base or top constraint couldn't be read");
        bool topUnconnected = IsTopUnconnected(wall);
        var attachments = IsAttached(wall) ? Attachments.Read(wall) : null;
        var start = ((LocationCurve)wall.Location).Curve;

        // ── Copies in place, one per cut: the original stays as the bottom piece.
        var pieces = new List<Wall> { wall };
        for (int i = 0; i < cuts.Count; i++)
        {
            var copied = ElementTransformUtils.CopyElement(doc, wall.Id, XYZ.Zero);
            var copy = copied.Select(doc.GetElement).OfType<Wall>().FirstOrDefault(w => SameLine(w, start))
                ?? throw new InvalidOperationException("Revit didn't return the copied wall");
            pieces.Add(copy);
        }
        doc.Regenerate();

        // ── Inserts: keep each door, window or opening only in the piece that holds its middle.
        int replaced = 0, crossing = 0;
        for (int i = 0; i < pieces.Count; i++)
        {
            foreach (var id in pieces[i].FindInserts(true, false, true, false))
            {
                var insert = doc.GetElement(id);
                if (insert is null) continue;
                var span = VerticalSpan(insert);
                int owner = span is { } s ? cuts.Count(c => c <= (s.Min + s.Max) / 2) : 0;
                if (owner != i)
                {
                    doc.Delete(id);
                    if (i == 0) replaced++;
                }
                else if (span is { } sp && cuts.Any(c => c > sp.Min + 1e-6 && c < sp.Max - 1e-6))
                {
                    crossing++;
                }
            }
        }

        // ── Attachments: only the bottom piece keeps the base's, only the top piece the top's.
        if (attachments is not null)
            Attachments.RemoveInner(pieces, attachments);

        // ── New ends at each cut, on the nearest level and including the gaps.
        for (int i = 0; i < pieces.Count; i++)
        {
            if (i > 0)
                SplitMath.SetLevelAndOffset(pieces[i], BuiltInParameter.WALL_BASE_CONSTRAINT,
                    BuiltInParameter.WALL_BASE_OFFSET, cuts[i - 1] + upperGap, levels, "base");

            if (i < cuts.Count)
            {
                SplitMath.SetLevelAndOffset(pieces[i], BuiltInParameter.WALL_HEIGHT_TYPE,
                    BuiltInParameter.WALL_TOP_OFFSET, cuts[i] - lowerGap, levels, "top");
            }
            else if (topUnconnected && i > 0)
            {
                // An unconnected top moves with the base, so keep it where it was.
                var height = pieces[i].get_Parameter(BuiltInParameter.WALL_USER_HEIGHT_PARAM);
                if (height is null || height.IsReadOnly)
                    throw new InvalidOperationException("its unconnected height can't be changed");
                height.Set(extent.Top - (cuts[i - 1] + upperGap));
            }
        }

        if (attachments is not null)
            Attachments.RestoreTop(pieces[^1], attachments);
        doc.Regenerate();

        var label = $"{wall.Name} (ID {wall.Id.Value})";
        if (replaced > 0)
            notes.Add($"{label}: {Count(replaced, "door, window or opening", "doors, windows or openings")} above the first cut now belong to the upper pieces as copies. Their tags, and any links to them in schedules, need re-adding.");
        if (crossing > 0)
            notes.Add($"{label}: {Count(crossing, "door, window or opening crosses", "doors, windows or openings cross")} a cut; check {(crossing == 1 ? "it" : "them")}.");

        return pieces.Select(p => p.Id).ToList();
    }

    private static string Count(int n, string one, string many) => n == 1 ? $"1 {one}" : $"{n} {many}";

    private static bool IsTopUnconnected(Element wall)
        => wall.get_Parameter(BuiltInParameter.WALL_HEIGHT_TYPE)?.AsElementId() is not { } id
           || id == ElementId.InvalidElementId;

    private static bool IsAttached(Element wall)
        => wall.get_Parameter(BuiltInParameter.WALL_TOP_IS_ATTACHED)?.AsInteger() == 1
           || wall.get_Parameter(BuiltInParameter.WALL_BOTTOM_IS_ATTACHED)?.AsInteger() == 1;

    private static bool SameLine(Wall candidate, Curve original)
    {
        if (candidate.Location is not LocationCurve { Curve: { } curve }) return false;
        return curve.GetEndPoint(0).IsAlmostEqualTo(original.GetEndPoint(0))
               && curve.GetEndPoint(1).IsAlmostEqualTo(original.GetEndPoint(1));
    }

    /// <summary>Bottom and top of an insert (internal Z, feet), or null when it can't be measured.</summary>
    private static (double Min, double Max)? VerticalSpan(Element insert)
    {
        if (insert.get_BoundingBox(null) is { } box)
            return (box.Min.Z, box.Max.Z);
        if (insert is Opening { IsRectBoundary: true } opening && opening.BoundaryRect is { Count: > 0 } rect)
            return (rect.Min(p => p.Z), rect.Max(p => p.Z));
        return null;
    }

    /// <summary>
    /// Uses the wall attachment API added in Revit 2025.2. Kept in its own
    /// class and only reached when that API exists, so earlier 2025 builds
    /// never load these calls.
    /// </summary>
    private static class Attachments
    {
        public sealed record Targets(List<ElementId> Top, List<ElementId> Base);

        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Targets Read(Wall wall)
            => new(wall.GetAttachmentIds(AttachmentLocation.Top).ToList(),
                   wall.GetAttachmentIds(AttachmentLocation.Base).ToList());

        /// <summary>Detaches the tops of all but the top piece, and the bases of all but the bottom piece.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void RemoveInner(IReadOnlyList<Wall> pieces, Targets targets)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                if (i < pieces.Count - 1)
                    foreach (var id in targets.Top) pieces[i].RemoveAttachment(id, AttachmentLocation.Top);
                if (i > 0)
                    foreach (var id in targets.Base) pieces[i].RemoveAttachment(id, AttachmentLocation.Base);
            }
        }

        /// <summary>Makes sure the top piece is attached where the wall's top was.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void RestoreTop(Wall top, Targets targets)
        {
            var existing = top.GetAttachmentIds(AttachmentLocation.Top).ToHashSet();
            foreach (var id in targets.Top)
            {
                if (!existing.Contains(id) && Wall.IsValidTargetAttachment(top.Document, id))
                    top.AddAttachment(id, AttachmentLocation.Top);
            }
        }
    }
}
