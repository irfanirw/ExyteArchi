using Autodesk.Revit.DB;

namespace RevCode.Selection;

/// <summary>Finds the elements related to a selection, for Expand Selection.</summary>
internal static class SelectionExpander
{
    /// <summary>
    /// The elements related to <paramref name="seeds"/> by any of the chosen
    /// options, limited to the active view unless the settings say the whole
    /// model. The seeds themselves are not part of the result.
    /// </summary>
    public static HashSet<ElementId> Expand(Document doc, View view, IList<Element> seeds, ExpandSettings settings,
                                            List<string> notes)
    {
        var options = settings.Options.ToHashSet();
        var found = new HashSet<ElementId>();
        var seedIds = seeds.Select(e => e.Id).ToHashSet();

        FilteredElementCollector Candidates() =>
            (settings.WholeModel ? new FilteredElementCollector(doc) : new FilteredElementCollector(doc, view.Id))
                .WhereElementIsNotElementType();

        // ── Shared properties ───────────────────────────────────────────────
        if (options.Contains(ExpandOption.SameCategory))
        {
            var categories = seeds.Where(e => e.Category is not null).Select(e => e.Category.Id).Distinct().ToList();
            if (categories.Count > 0)
                found.UnionWith(Candidates().WherePasses(new ElementMulticategoryFilter(categories)).ToElementIds());
        }

        if (options.Contains(ExpandOption.SameType))
        {
            var types = seeds.Select(e => e.GetTypeId()).Where(id => id != ElementId.InvalidElementId).ToHashSet();
            if (types.Count > 0)
                found.UnionWith(InSeedCategories(Candidates(), seeds)
                    .Where(e => types.Contains(e.GetTypeId())).Select(e => e.Id));
        }

        if (options.Contains(ExpandOption.SameFamily))
        {
            var families = seeds.Select(e => FamilyKey(doc, e)).Where(k => k is not null).ToHashSet();
            if (families.Count > 0)
                found.UnionWith(InSeedCategories(Candidates(), seeds)
                    .Where(e => FamilyKey(doc, e) is { } key && families.Contains(key)).Select(e => e.Id));
        }

        if (options.Contains(ExpandOption.SameWorkset))
        {
            if (!doc.IsWorkshared)
                notes.Add("Same workset was skipped: the model isn't workshared.");
            else
            {
                var worksets = seeds.Select(e => e.WorksetId).ToHashSet();
                found.UnionWith(Candidates()
                    .Where(e => e.Category is not null && worksets.Contains(e.WorksetId)
                                && e.Category.CategoryType == CategoryType.Model)
                    .Select(e => e.Id));
            }
        }

        // ── Relationships ───────────────────────────────────────────────────
        var related = new HashSet<ElementId>();

        if (options.Contains(ExpandOption.Host))
            foreach (var e in seeds)
            {
                var host = e switch
                {
                    FamilyInstance fi => fi.Host,
                    Opening opening => opening.Host,
                    _ => null,
                };
                if (host is not null) related.Add(host.Id);
            }

        if (options.Contains(ExpandOption.Hosted))
        {
            foreach (var host in seeds.OfType<HostObject>())
            {
                try { related.UnionWith(host.FindInserts(true, true, true, true)); }
                catch { /* Some hosts can't list their inserts. */ }
            }
            // Face-hosted and level-hosted instances aren't inserts; find them by their host.
            foreach (var fi in new FilteredElementCollector(doc).OfClass(typeof(FamilyInstance)).Cast<FamilyInstance>())
                if (fi.Host is { } host && seedIds.Contains(host.Id) && host is not Level)
                    related.Add(fi.Id);
            foreach (var opening in new FilteredElementCollector(doc).OfClass(typeof(Opening)).Cast<Opening>())
                if (opening.Host is { } host && seedIds.Contains(host.Id))
                    related.Add(opening.Id);
        }

        if (options.Contains(ExpandOption.Nested))
            foreach (var fi in seeds.OfType<FamilyInstance>())
                AddSubComponents(doc, fi, related);

        if (options.Contains(ExpandOption.Supercomponent))
            foreach (var fi in seeds.OfType<FamilyInstance>())
                for (var parent = fi.SuperComponent; parent is not null; parent = (parent as FamilyInstance)?.SuperComponent)
                    related.Add(parent.Id);

        if (options.Contains(ExpandOption.Joined))
            foreach (var e in seeds)
            {
                try { related.UnionWith(JoinGeometryUtils.GetJoinedElements(doc, e)); }
                catch { /* Elements without joinable geometry. */ }

                if (e.Location is LocationCurve curve)
                    for (var end = 0; end < 2; end++)
                    {
                        try
                        {
                            foreach (Element joined in curve.get_ElementsAtJoin(end))
                                related.Add(joined.Id);
                        }
                        catch { /* Only walls and some curve elements have end joins. */ }
                    }
            }

        if (options.Contains(ExpandOption.Dependent))
            foreach (var e in seeds)
            {
                try
                {
                    foreach (var id in e.GetDependentElements(null))
                        if (doc.GetElement(id) is { Category: not null } dependent && dependent is not ElementType)
                            related.Add(id);
                }
                catch { /* Some elements can't report dependents. */ }
            }

        if (options.Contains(ExpandOption.Intersects))
        {
            var skipped = 0;
            foreach (var e in seeds)
            {
                if (e.Category is null || e.Category.CategoryType != CategoryType.Model) { skipped++; continue; }
                try
                {
                    found.UnionWith(Candidates()
                        .WherePasses(new ElementIntersectsElementFilter(e))
                        .ToElementIds());
                }
                catch { skipped++; }
            }
            if (skipped > 0)
                notes.Add($"Intersecting: {skipped} selected element(s) without solid geometry were skipped.");
        }

        // Related elements are found model-wide; keep only those in the view when asked.
        if (related.Count > 0)
        {
            if (settings.WholeModel) found.UnionWith(related);
            else
            {
                var inView = new FilteredElementCollector(doc, view.Id)
                    .WherePasses(new ElementIdSetFilter(related)).ToElementIds();
                found.UnionWith(inView);
                var hidden = related.Count - inView.Count;
                if (hidden > 0)
                    notes.Add($"{hidden} related element(s) aren't in the active view and were left out. " +
                              "Choose \"The whole model\" to include them.");
            }
        }

        found.ExceptWith(seedIds);
        found.RemoveWhere(id => doc.GetElement(id) is not { } el || el is ElementType || el.Category is null);
        return found;
    }

    private static IEnumerable<Element> InSeedCategories(FilteredElementCollector collector, IList<Element> seeds)
    {
        var categories = seeds.Where(e => e.Category is not null).Select(e => e.Category.Id).Distinct().ToList();
        return categories.Count == 0
            ? Enumerable.Empty<Element>()
            : collector.WherePasses(new ElementMulticategoryFilter(categories));
    }

    /// <summary>A loadable family's id, or a system family's category and name.</summary>
    private static string? FamilyKey(Document doc, Element e)
    {
        if (doc.GetElement(e.GetTypeId()) is not ElementType type) return null;
        if (type is FamilySymbol symbol) return "F" + symbol.Family.Id.Value;
        return string.IsNullOrEmpty(type.FamilyName)
            ? null
            : $"S{e.Category?.Id.Value}:{type.FamilyName}";
    }

    private static void AddSubComponents(Document doc, FamilyInstance fi, HashSet<ElementId> into)
    {
        foreach (var id in fi.GetSubComponentIds())
            if (into.Add(id) && doc.GetElement(id) is FamilyInstance nested)
                AddSubComponents(doc, nested, into);
    }
}
