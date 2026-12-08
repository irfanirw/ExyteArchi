using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevCode.ViewTools;

/// <summary>
/// One picked thing: an element in the host model, or an element inside a
/// linked model together with the link's transform into host coordinates.
/// </summary>
internal sealed record PickedItem(Element Element, Document Document, Transform ToHost, bool IsLinked)
{
    public string Describe()
    {
        string name = Element is View v ? $"view '{v.Name}'"
            : $"{Element.Category?.Name ?? Element.GetType().Name} {Element.Id.Value}";
        return IsLinked ? $"{name} in link '{Document.Title}'" : name;
    }
}

/// <summary>The computed section box plus what was used and what was skipped.</summary>
internal sealed class SectionBoxResult
{
    public BoundingBoxXYZ? Box { get; init; }
    public string Basis { get; init; } = string.Empty;
    public List<string> Ignored { get; } = new();
}

/// <summary>
/// Turns picked items into a section box, following COINS Auto Section Box:
/// a box around the selection plus a buffer; one linear element, grid, scope
/// box or view on its own gives a box aligned with it; levels set the height;
/// one section, elevation, callout or plan view gives a box from its extents.
/// </summary>
internal static class SectionBoxBuilder
{
    private const double MinimumSize = 0.5;          // ft, so a flat item still gives a usable box
    private const double DefaultStoreyHeight = 10.0; // ft, above the top level when there's nothing higher
    private const double UnclippedViewDepth = 30.0;  // ft, for views without a far clip
    private const double HugeExtent = 1000.0;        // ft, extents beyond this are treated as unbounded

    // ── Reading the selection ────────────────────────────────────────────────

    /// <summary>The current selection, including elements Tab-selected inside linked models.</summary>
    public static List<PickedItem> FromSelection(UIDocument uiDoc)
    {
        var items = new List<PickedItem>();
        var seen = new HashSet<string>();

        IList<Reference> references;
        try { references = uiDoc.Selection.GetReferences(); }
        catch { references = new List<Reference>(); }

        foreach (var reference in references)
            AddReference(uiDoc.Document, reference, items, seen);

        // Views picked in the Project Browser may only show up as element ids.
        foreach (var id in uiDoc.Selection.GetElementIds())
        {
            var element = uiDoc.Document.GetElement(id);
            if (element != null && seen.Add("host:" + id.Value))
                items.Add(new PickedItem(element, uiDoc.Document, Transform.Identity, false));
        }
        return items;
    }

    public static void AddReference(Document doc, Reference reference, List<PickedItem> items, HashSet<string> seen)
    {
        if (reference.LinkedElementId != ElementId.InvalidElementId)
        {
            if (doc.GetElement(reference.ElementId) is not RevitLinkInstance link) return;
            var linkDoc = link.GetLinkDocument();
            var element = linkDoc?.GetElement(reference.LinkedElementId);
            if (element != null && seen.Add($"link:{link.Id.Value}:{element.Id.Value}"))
                items.Add(new PickedItem(element, linkDoc!, link.GetTotalTransform(), true));
        }
        else
        {
            var element = doc.GetElement(reference.ElementId);
            if (element != null && seen.Add("host:" + element.Id.Value))
                items.Add(new PickedItem(element, doc, Transform.Identity, false));
        }
    }

    // ── Building the box ─────────────────────────────────────────────────────

    public static SectionBoxResult Build(Document hostDoc, IReadOnlyList<PickedItem> items, double buffer, bool align)
    {
        var points = new List<XYZ>();
        var levelHeights = new List<(double Z, PickedItem Item)>();
        var views = new List<PickedItem>();
        var ignored = new List<string>();
        XYZ? singleDirection = null;
        PickedItem? singleItem = null;
        int geometryItems = 0;

        foreach (var item in items)
        {
            switch (item.Element)
            {
                case View view:
                    if (IsBoxableView(view)) views.Add(item);
                    else ignored.Add($"{item.Describe()}: only plan, section, elevation and detail views can give a section box");
                    continue;

                case ElevationMarker marker:
                    var markerViews = MarkerViews(marker);
                    if (markerViews.Count == 1) views.Add(item with { Element = markerViews[0] });
                    else ignored.Add($"{item.Describe()}: the elevation marker has {markerViews.Count} views; pick one with a single view");
                    continue;

                case Level level:
                    levelHeights.Add((item.ToHost.OfPoint(new XYZ(0, 0, level.ProjectElevation)).Z, item));
                    continue;
            }

            if (item.Element.Category?.BuiltInCategory == BuiltInCategory.OST_Viewers)
            {
                var view = FindViewForViewer(item.Document, item.Element);
                if (view != null && IsBoxableView(view)) views.Add(item with { Element = view });
                else ignored.Add($"{item.Describe()}: couldn't find the view for this view marker");
                continue;
            }

            var added = ItemPoints(item, out var direction);
            if (added.Count == 0)
            {
                ignored.Add($"{item.Describe()}: has no 3D extents");
                continue;
            }
            points.AddRange(added);
            geometryItems++;
            singleDirection = direction;
            singleItem = item;
        }

        // A view gives the box only when it is the one thing picked.
        if (views.Count == 1 && geometryItems == 0 && levelHeights.Count == 0)
        {
            var viewItem = views[0];
            var viewPoints = ViewPoints((View)viewItem.Element, viewItem.ToHost, out var viewDirection);
            if (viewPoints.Count > 0)
            {
                return WithIgnored(new SectionBoxResult
                {
                    Box = MakeBox(viewPoints, align ? viewDirection : null, 0, null, null),
                    Basis = $"the extents of {viewItem.Describe()}",
                }, ignored);
            }
            ignored.Add($"{viewItem.Describe()}: the view has no crop extents");
        }
        else
        {
            foreach (var view in views)
                ignored.Add($"{view.Describe()}: a view only gives a section box when it is picked on its own");
        }

        if (geometryItems == 0 && levelHeights.Count > 0)
            return WithIgnored(LevelsOnly(hostDoc, levelHeights, buffer), ignored);

        if (geometryItems == 0)
            return WithIgnored(new SectionBoxResult(), ignored);

        double? zMin = null, zMax = null;
        if (levelHeights.Count > 0)
        {
            zMin = levelHeights.Min(l => l.Z);
            zMax = levelHeights.Max(l => l.Z);
        }

        var useDirection = align && geometryItems == 1 ? singleDirection : null;
        if (useDirection != null && singleItem != null && singleItem.Element is not Grid
            && singleItem.Element.Category?.BuiltInCategory != BuiltInCategory.OST_VolumeOfInterest)
        {
            // Bounding boxes are axis-aligned; a turned box needs the real shape to fit tightly.
            var shape = GeometryPoints(singleItem.Element, singleItem.ToHost);
            if (shape.Count > 0) points = shape;
        }
        string basis = geometryItems == 1 ? "1 element" : $"{geometryItems} elements";
        if (useDirection != null) basis += ", aligned with it";
        if (levelHeights.Count > 0) basis += $", reaching the {levelHeights.Count} picked level(s)";

        return WithIgnored(new SectionBoxResult
        {
            Box = MakeBox(points, useDirection, buffer, zMin, zMax),
            Basis = basis,
        }, ignored);
    }

    private static SectionBoxResult WithIgnored(SectionBoxResult result, List<string> ignored)
    {
        result.Ignored.AddRange(ignored);
        return result;
    }

    /// <summary>Points describing the item in host coordinates, and its direction if it is linear.</summary>
    private static List<XYZ> ItemPoints(PickedItem item, out XYZ? direction)
    {
        direction = null;
        var element = item.Element;
        var toHost = item.ToHost;
        var points = new List<XYZ>();

        if (element is Grid grid)
        {
            var curve = grid.Curve;
            var (bottom, top) = GridHeights(grid, item.Document);
            foreach (var p in curve.Tessellate())
            {
                points.Add(toHost.OfPoint(new XYZ(p.X, p.Y, bottom)));
                points.Add(toHost.OfPoint(new XYZ(p.X, p.Y, top)));
            }
            if (curve is Line line)
                direction = Horizontal(toHost.OfVector(line.Direction));
            return points;
        }

        if (element.Category?.BuiltInCategory == BuiltInCategory.OST_VolumeOfInterest)
        {
            // Scope box: use its edges, so a rotated scope box gives a rotated section box.
            var geometry = element.get_Geometry(new Options());
            if (geometry != null)
            {
                foreach (var obj in geometry)
                {
                    if (obj is not Line edge) continue;
                    points.Add(toHost.OfPoint(edge.GetEndPoint(0)));
                    points.Add(toHost.OfPoint(edge.GetEndPoint(1)));
                    direction ??= Horizontal(toHost.OfVector(edge.Direction));
                }
            }
            if (points.Count > 0) return points;
        }

        var box = element.get_BoundingBox(null);
        if (box == null || !box.Enabled) return points;

        foreach (var corner in Corners(box.Min, box.Max))
        {
            var p = toHost.OfPoint(box.Transform.OfPoint(corner));
            if (IsFinite(p)) points.Add(p);
        }

        if (element.Location is LocationCurve { Curve: Line locationLine })
            direction = Horizontal(toHost.OfVector(locationLine.Direction));
        else if (element is FamilyInstance instance && instance.Location is LocationPoint)
            direction = Horizontal(toHost.OfVector(instance.HandOrientation));

        return points;
    }

    /// <summary>Vertices of an element's model geometry, in host coordinates.</summary>
    private static List<XYZ> GeometryPoints(Element element, Transform toHost)
    {
        var points = new List<XYZ>();
        GeometryElement? geometry;
        try { geometry = element.get_Geometry(new Options { DetailLevel = ViewDetailLevel.Fine }); }
        catch { return points; }
        if (geometry != null) Collect(geometry, toHost, points);
        return points;

        static void Collect(GeometryElement geometry, Transform transform, List<XYZ> points)
        {
            foreach (var obj in geometry)
            {
                switch (obj)
                {
                    case Solid solid when solid.Volume > 0 || solid.Faces.Size > 0:
                        foreach (Edge edge in solid.Edges)
                            foreach (var p in edge.Tessellate())
                                points.Add(transform.OfPoint(p));
                        break;
                    case Mesh mesh:
                        foreach (var p in mesh.Vertices) points.Add(transform.OfPoint(p));
                        break;
                    case Curve curve:
                        foreach (var p in curve.Tessellate()) points.Add(transform.OfPoint(p));
                        break;
                    case Point point:
                        points.Add(transform.OfPoint(point.Coord));
                        break;
                    case GeometryInstance instance:
                        Collect(instance.GetSymbolGeometry(), transform.Multiply(instance.Transform), points);
                        break;
                }
            }
        }
    }

    /// <summary>Bottom and top of a grid: its 3D extents, or the model's levels when they look unbounded.</summary>
    private static (double Bottom, double Top) GridHeights(Grid grid, Document doc)
    {
        try
        {
            var extents = grid.GetExtents();
            double bottom = extents.MinimumPoint.Z, top = extents.MaximumPoint.Z;
            if (top - bottom > MinimumSize && top - bottom < HugeExtent && double.IsFinite(bottom) && double.IsFinite(top))
                return (bottom, top);
        }
        catch
        {
            // Fall back to the levels below.
        }

        var heights = LevelHeights(doc);
        return heights.Count > 0
            ? (heights.Min(), heights.Max() + DefaultStoreyHeight)
            : (0, DefaultStoreyHeight);
    }

    /// <summary>Only levels picked: a storey slice across the whole model.</summary>
    private static SectionBoxResult LevelsOnly(Document hostDoc, List<(double Z, PickedItem Item)> levels, double buffer)
    {
        double bottom = levels.Min(l => l.Z);
        double top = levels.Max(l => l.Z);
        string basis;

        if (levels.Count == 1)
        {
            // One level: from it up to the next level in the same model.
            var item = levels[0].Item;
            var above = LevelHeights(item.Document)
                .Select(z => item.ToHost.OfPoint(new XYZ(0, 0, z)).Z)
                .Where(z => z > bottom + 0.01)
                .DefaultIfEmpty(bottom + DefaultStoreyHeight)
                .Min();
            top = above;
            basis = $"the storey from {item.Describe()} to the level above";
        }
        else
        {
            basis = $"the {levels.Count} picked levels";
        }

        var extents = ModelExtents(hostDoc);
        if (extents.Count == 0)
            return new SectionBoxResult();

        var box = MakeBox(extents, null, buffer, null, null);
        box.Min = new XYZ(box.Min.X, box.Min.Y, bottom);
        box.Max = new XYZ(box.Max.X, box.Max.Y, Math.Max(top, bottom + MinimumSize));
        return new SectionBoxResult { Box = box, Basis = basis + ", across the whole model" };
    }

    private static List<double> LevelHeights(Document doc)
        => new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>()
            .Select(l => l.ProjectElevation).ToList();

    /// <summary>Corner points of the host model's elements and linked models.</summary>
    private static List<XYZ> ModelExtents(Document doc)
    {
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        bool any = false;

        var elements = new FilteredElementCollector(doc).WhereElementIsNotElementType().WhereElementIsViewIndependent();
        foreach (var element in elements)
        {
            if (element.Category is not { CategoryType: CategoryType.Model } category) continue;
            if (category.BuiltInCategory is BuiltInCategory.OST_Cameras or BuiltInCategory.OST_VolumeOfInterest) continue;

            var box = element.get_BoundingBox(null);
            if (box == null) continue;
            foreach (var corner in Corners(box.Min, box.Max))
            {
                var p = box.Transform.OfPoint(corner);
                if (!IsFinite(p) || Math.Abs(p.X) > 1e6 || Math.Abs(p.Y) > 1e6) continue;
                minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); minZ = Math.Min(minZ, p.Z);
                maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); maxZ = Math.Max(maxZ, p.Z);
                any = true;
            }
        }
        return any ? new List<XYZ> { new(minX, minY, minZ), new(maxX, maxY, maxZ) } : new List<XYZ>();
    }

    // ── Views ────────────────────────────────────────────────────────────────

    private static bool IsBoxableView(View view)
        => !view.IsTemplate && view is ViewSection or ViewPlan;

    private static List<View> MarkerViews(ElevationMarker marker)
    {
        var views = new List<View>();
        for (int i = 0; i < marker.MaximumViewCount; i++)
        {
            if (!marker.IsAvailableIndex(i))
            {
                var id = marker.GetViewId(i);
                if (id != ElementId.InvalidElementId && marker.Document.GetElement(id) is View view)
                    views.Add(view);
            }
        }
        return views;
    }

    /// <summary>The section, elevation or callout view a view marker on a plan stands for.</summary>
    private static View? FindViewForViewer(Document doc, Element viewer)
    {
        var name = viewer.Name;
        return new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>()
            .Where(v => !v.IsTemplate && v is ViewSection or ViewPlan && v.Name == name)
            .OrderBy(v => v is ViewSection ? 0 : 1)
            .FirstOrDefault();
    }

    /// <summary>Corners of a view's extents in host coordinates, and the view's horizontal direction.</summary>
    private static List<XYZ> ViewPoints(View view, Transform toHost, out XYZ? direction)
    {
        direction = null;
        var points = new List<XYZ>();
        var crop = view.CropBox;
        if (crop == null) return points;

        var min = crop.Min;
        var max = crop.Max;

        if (view is ViewPlan plan)
        {
            var (bottom, top) = PlanHeights(plan);
            foreach (var corner in Corners(new XYZ(min.X, min.Y, 0), new XYZ(max.X, max.Y, 0)))
            {
                var p = crop.Transform.OfPoint(corner);
                points.Add(toHost.OfPoint(new XYZ(p.X, p.Y, bottom)));
                points.Add(toHost.OfPoint(new XYZ(p.X, p.Y, top)));
            }
            direction = Horizontal(toHost.OfVector(crop.Transform.BasisX));
            return points;
        }

        // Section, elevation, detail: the crop box's Z is the view depth.
        if (max.Z - min.Z > HugeExtent || !double.IsFinite(min.Z))
            min = new XYZ(min.X, min.Y, max.Z - UnclippedViewDepth);

        foreach (var corner in Corners(min, max))
            points.Add(toHost.OfPoint(crop.Transform.OfPoint(corner)));
        direction = Horizontal(toHost.OfVector(view.RightDirection));
        return points;
    }

    /// <summary>Bottom and top of a plan's view range, in its model's coordinates.</summary>
    private static (double Bottom, double Top) PlanHeights(ViewPlan plan)
    {
        var doc = plan.Document;
        double baseZ = plan.GenLevel?.ProjectElevation ?? 0;
        double bottom = baseZ, top = baseZ + DefaultStoreyHeight;

        try
        {
            var range = plan.GetViewRange();
            if (doc.GetElement(range.GetLevelId(PlanViewPlane.BottomClipPlane)) is Level bottomLevel)
                bottom = bottomLevel.ProjectElevation + range.GetOffset(PlanViewPlane.BottomClipPlane);
            if (doc.GetElement(range.GetLevelId(PlanViewPlane.TopClipPlane)) is Level topLevel)
                top = topLevel.ProjectElevation + range.GetOffset(PlanViewPlane.TopClipPlane);
        }
        catch
        {
            // Keep the storey-height default.
        }

        return top - bottom > MinimumSize ? (bottom, top) : (baseZ, baseZ + DefaultStoreyHeight);
    }

    // ── Geometry helpers ─────────────────────────────────────────────────────

    /// <summary>
    /// Box around the points in a frame turned about the vertical axis to follow
    /// <paramref name="direction"/> (or the project's X axis), grown by the buffer.
    /// </summary>
    private static BoundingBoxXYZ MakeBox(IReadOnlyList<XYZ> points, XYZ? direction, double buffer, double? zMin, double? zMax)
    {
        var x = direction ?? XYZ.BasisX;
        var frame = Transform.Identity;
        frame.BasisX = x;
        frame.BasisY = XYZ.BasisZ.CrossProduct(x).Normalize();
        frame.BasisZ = XYZ.BasisZ;

        var inverse = frame.Inverse;
        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        foreach (var point in points)
        {
            var p = inverse.OfPoint(point);
            minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); minZ = Math.Min(minZ, p.Z);
            maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); maxZ = Math.Max(maxZ, p.Z);
        }
        if (zMin.HasValue) minZ = Math.Min(minZ, zMin.Value);
        if (zMax.HasValue) maxZ = Math.Max(maxZ, zMax.Value);

        minX -= buffer; minY -= buffer; minZ -= buffer;
        maxX += buffer; maxY += buffer; maxZ += buffer;
        Widen(ref minX, ref maxX);
        Widen(ref minY, ref maxY);
        Widen(ref minZ, ref maxZ);

        // Put the frame's origin at the box centre so the numbers stay small.
        var centre = new XYZ((minX + maxX) / 2, (minY + maxY) / 2, (minZ + maxZ) / 2);
        frame.Origin = frame.OfPoint(centre);
        var half = new XYZ((maxX - minX) / 2, (maxY - minY) / 2, (maxZ - minZ) / 2);

        return new BoundingBoxXYZ { Transform = frame, Min = half.Negate(), Max = half };
    }

    private static void Widen(ref double min, ref double max)
    {
        if (max - min >= MinimumSize) return;
        double centre = (min + max) / 2;
        min = centre - MinimumSize / 2;
        max = centre + MinimumSize / 2;
    }

    /// <summary>The horizontal part of a direction, or null if it points (nearly) straight up or down.</summary>
    private static XYZ? Horizontal(XYZ vector)
    {
        var flat = new XYZ(vector.X, vector.Y, 0);
        return flat.GetLength() < 1e-6 ? null : flat.Normalize();
    }

    private static IEnumerable<XYZ> Corners(XYZ min, XYZ max)
    {
        foreach (var x in new[] { min.X, max.X })
        foreach (var y in new[] { min.Y, max.Y })
        foreach (var z in new[] { min.Z, max.Z })
            yield return new XYZ(x, y, z);
    }

    private static bool IsFinite(XYZ p) => double.IsFinite(p.X) && double.IsFinite(p.Y) && double.IsFinite(p.Z);

    /// <summary>The section box's eight corners in model coordinates.</summary>
    public static IEnumerable<XYZ> WorldCorners(BoundingBoxXYZ box)
        => Corners(box.Min, box.Max).Select(box.Transform.OfPoint);
}
