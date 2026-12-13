using Autodesk.Revit.DB;
using System.Text;
using System.Text.RegularExpressions;

namespace RevCode.Filters;

/// <summary>
/// Shared helpers for the Filter Manager tools: finding filters and the
/// views that use them, matching elements, and copying filter settings.
/// </summary>
internal static class FilterTools
{
    /// <summary>Characters Revit doesn't allow in filter names.</summary>
    public const string ForbiddenNameCharacters = "\\:{}[]|;<>?`~";

    /// <summary>All view filters in the project (rule-based and selection), by name.</summary>
    public static List<FilterElement> AllFilters(Document doc)
        => new FilteredElementCollector(doc)
            .OfClass(typeof(FilterElement))
            .Cast<FilterElement>()
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

    /// <summary>Views and view templates that can have filters, by name.</summary>
    public static List<View> FilterableViews(Document doc)
    {
        var views = new List<View>();
        foreach (var view in new FilteredElementCollector(doc).OfClass(typeof(View)).Cast<View>())
        {
            try
            {
                if (view.AreGraphicsOverridesAllowed()) views.Add(view);
            }
            catch
            {
                // Some internal views throw here; they can't have filters anyway.
            }
        }
        return views
            .OrderBy(v => v.IsTemplate)
            .ThenBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>For each filter, the views and templates it's applied to.</summary>
    public static Dictionary<ElementId, List<View>> Usage(IEnumerable<View> views)
    {
        var usage = new Dictionary<ElementId, List<View>>();
        foreach (var view in views)
        {
            foreach (var id in SafeFilters(view))
            {
                if (!usage.TryGetValue(id, out var list)) usage[id] = list = new List<View>();
                list.Add(view);
            }
        }
        return usage;
    }

    /// <summary>The view's filters in their applied order, or none if it can't have filters.</summary>
    public static IList<ElementId> SafeFilters(View view)
    {
        try
        {
            return view.GetOrderedFilters();
        }
        catch
        {
            return Array.Empty<ElementId>();
        }
    }

    /// <summary>
    /// Why the view's filters can't be changed, or null when they can: the
    /// view doesn't support filters, or its view template controls them.
    /// </summary>
    public static string? EditBlockReason(View view)
    {
        try
        {
            if (!view.AreGraphicsOverridesAllowed())
                return "this view can't have filters";
        }
        catch
        {
            return "this view can't have filters";
        }

        if (!view.IsTemplate && view.ViewTemplateId != ElementId.InvalidElementId
            && view.Document.GetElement(view.ViewTemplateId) is View template)
        {
            var free = template.GetNonControlledTemplateParameterIds();
            if (!free.Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
                return $"its filters are controlled by view template \"{template.Name}\"";
        }
        return null;
    }

    /// <summary>"Level 1 (Floor Plan)" or "Architectural Plan (view template)".</summary>
    public static string ViewLabel(View view)
        => view.IsTemplate ? $"{view.Name} (view template)" : $"{view.Name} ({ViewTypeLabel(view.ViewType)})";

    public static string ViewTypeLabel(ViewType type) => type switch
    {
        ViewType.FloorPlan => "Floor Plan",
        ViewType.CeilingPlan => "Ceiling Plan",
        ViewType.EngineeringPlan => "Structural Plan",
        ViewType.AreaPlan => "Area Plan",
        ViewType.ThreeD => "3D View",
        ViewType.DraftingView => "Drafting View",
        ViewType.Detail => "Detail View",
        _ => Regex.Replace(type.ToString(), "(?<=[a-z])(?=[A-Z])", " "),
    };

    public static string KindLabel(FilterElement filter)
        => filter is SelectionFilterElement ? "selection filter" : "rule-based filter";

    /// <summary>
    /// Elements that pass the filter: in the view when one is given, otherwise
    /// in the whole project. Element types are not included.
    /// </summary>
    public static ICollection<ElementId> Matching(Document doc, FilterElement filter, View? view)
    {
        switch (filter)
        {
            case SelectionFilterElement selection:
            {
                var ids = selection.GetElementIds();
                if (view is null) return ids.Where(id => doc.GetElement(id) is not null).ToList();
                var set = ids.ToHashSet();
                return new FilteredElementCollector(doc, view.Id).ToElementIds().Where(set.Contains).ToList();
            }

            case ParameterFilterElement rules:
            {
                var categories = rules.GetCategories();
                if (categories.Count == 0) return Array.Empty<ElementId>();
                var collector = (view is null ? new FilteredElementCollector(doc) : new FilteredElementCollector(doc, view.Id))
                    .WhereElementIsNotElementType()
                    .WherePasses(new ElementMulticategoryFilter(categories));
                var elementFilter = rules.GetElementFilter();
                if (elementFilter is not null) collector = collector.WherePasses(elementFilter);
                return collector.ToElementIds();
            }

            default:
                return Array.Empty<ElementId>();
        }
    }

    /// <summary>True when the element passes the filter's categories and rules.</summary>
    public static bool Matches(Element element, FilterElement filter)
    {
        switch (filter)
        {
            case SelectionFilterElement selection:
                return selection.Contains(element.Id);

            case ParameterFilterElement rules:
                if (element.Category is null || !rules.GetCategories().Contains(element.Category.Id))
                    return false;
                var elementFilter = rules.GetElementFilter();
                return elementFilter is null || elementFilter.PassesFilter(element);

            default:
                return false;
        }
    }

    /// <summary>Applies the filter to <paramref name="to"/> with the same overrides, visibility and on/off state as in <paramref name="from"/>.</summary>
    public static void CopySettings(View from, View to, ElementId filterId)
        => Apply(to, filterId, from.GetFilterOverrides(filterId), from.GetFilterVisibility(filterId), IsEnabled(from, filterId));

    /// <summary>Applies the filter to the view (if needed) with the given settings.</summary>
    public static void Apply(View view, ElementId filterId, OverrideGraphicSettings overrides, bool visible, bool enabled)
    {
        if (!view.IsFilterApplied(filterId)) view.AddFilter(filterId);
        view.SetFilterOverrides(filterId, overrides);
        view.SetFilterVisibility(filterId, visible);
        view.SetIsFilterEnabled(filterId, enabled);
    }

    public static bool IsEnabled(View view, ElementId filterId)
    {
        try
        {
            return view.GetIsFilterEnabled(filterId);
        }
        catch
        {
            return true;
        }
    }

    /// <summary>The project's solid fill pattern for drafting, or InvalidElementId.</summary>
    public static ElementId SolidFillId(Document doc)
        => new FilteredElementCollector(doc)
               .OfClass(typeof(FillPatternElement))
               .Cast<FillPatternElement>()
               .FirstOrDefault(p => p.GetFillPattern() is { IsSolidFill: true, Target: FillPatternTarget.Drafting })
               ?.Id
           ?? ElementId.InvalidElementId;

    /// <summary>A short description of the overrides, such as "lines 255-0-0, halftone".</summary>
    public static string Describe(OverrideGraphicSettings o)
    {
        var parts = new List<string>();
        if (o.ProjectionLineColor.IsValid) parts.Add("lines " + ColorText(o.ProjectionLineColor));
        if (o.ProjectionLineWeight != OverrideGraphicSettings.InvalidPenNumber) parts.Add($"line weight {o.ProjectionLineWeight}");
        if (o.SurfaceForegroundPatternColor.IsValid) parts.Add("surface " + ColorText(o.SurfaceForegroundPatternColor));
        else if (o.SurfaceForegroundPatternId != ElementId.InvalidElementId) parts.Add("surface pattern");
        if (!o.IsSurfaceForegroundPatternVisible) parts.Add("surface pattern off");
        if (o.CutLineColor.IsValid) parts.Add("cut lines " + ColorText(o.CutLineColor));
        if (o.CutLineWeight != OverrideGraphicSettings.InvalidPenNumber) parts.Add($"cut weight {o.CutLineWeight}");
        if (o.CutForegroundPatternColor.IsValid) parts.Add("cut fill " + ColorText(o.CutForegroundPatternColor));
        else if (o.CutForegroundPatternId != ElementId.InvalidElementId) parts.Add("cut pattern");
        if (o.Transparency > 0) parts.Add($"transparency {o.Transparency}%");
        if (o.Halftone) parts.Add("halftone");
        if (o.ProjectionLinePatternId != ElementId.InvalidElementId || o.CutLinePatternId != ElementId.InvalidElementId)
            parts.Add("line pattern");
        if (o.SurfaceBackgroundPatternId != ElementId.InvalidElementId || o.SurfaceBackgroundPatternColor.IsValid
            || o.CutBackgroundPatternId != ElementId.InvalidElementId || o.CutBackgroundPatternColor.IsValid)
            parts.Add("background pattern");
        return parts.Count == 0 ? "No overrides" : string.Join(", ", parts);
    }

    public static string ColorText(Color c) => $"{c.Red}-{c.Green}-{c.Blue}";

    /// <summary>Why a filter name can't be used, or null when it can.</summary>
    public static string? NameProblem(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "empty name";
        if (name.IndexOfAny(ForbiddenNameCharacters.ToCharArray()) >= 0)
            return $"names can't contain {ForbiddenNameCharacters}";
        return null;
    }

    /// <summary>Lines for a TaskDialog's expanded area, capped so the dialog stays readable.</summary>
    public static string Bullets(IEnumerable<string> lines, int max = 20)
    {
        var list = lines.ToList();
        var sb = new StringBuilder();
        foreach (var line in list.Take(max)) sb.AppendLine("• " + line);
        if (list.Count > max) sb.AppendLine($"…and {list.Count - max} more.");
        return sb.ToString();
    }
}
