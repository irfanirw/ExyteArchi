using Autodesk.Revit.DB;
using RevCode.UI.Selection;
using System.IO;
using System.Text.Json;

namespace RevCode.Selection;

/// <summary>The ways Expand Selection can grow the selection.</summary>
public enum ExpandOption
{
    SameCategory,
    SameType,
    SameFamily,
    SameWorkset,
    Host,
    Hosted,
    Nested,
    Joined,
    Supercomponent,
    Dependent,
    Intersects,
}

/// <summary>Expand Selection's choices, remembered between sessions.</summary>
public sealed class ExpandSettings
{
    private const string FileName = "ExpandSelection.json";

    public List<ExpandOption> Options { get; set; } = [ExpandOption.SameType];

    /// <summary>Look in the whole model rather than the active view.</summary>
    public bool WholeModel { get; set; }

    /// <summary>Select only the new elements rather than adding them.</summary>
    public bool Replace { get; set; }

    public static ExpandSettings Load()
    {
        try
        {
            var path = SettingsFiles.PathFor(FileName);
            if (File.Exists(path)
                && JsonSerializer.Deserialize<ExpandSettings>(File.ReadAllText(path)) is { } settings
                && settings.Options is { Count: > 0 }
                && settings.Options.All(o => Enum.IsDefined(o)))
                return settings;
        }
        catch
        {
            // A damaged settings file falls back to the defaults.
        }
        return new ExpandSettings();
    }

    public void Save() => SettingsFiles.Write(FileName, this);
}

internal static class SettingsFiles
{
    public static string PathFor(string fileName) =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RevCode", fileName);

    public static void Write<T>(string fileName, T value)
    {
        try
        {
            var path = PathFor(fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // Not being able to remember settings must not stop the command.
        }
    }
}

/// <summary>
/// Saved selections, one per project, kept as unique IDs in
/// %APPDATA%\RevCode\SavedSelections.json so they survive closing Revit.
/// </summary>
internal static class SavedSelections
{
    private const string FileName = "SavedSelections.json";

    /// <summary>The key a project's selection is stored under: its path, or its title if it was never saved.</summary>
    public static string KeyFor(Document doc)
    {
        if (doc.IsWorkshared)
        {
            try
            {
                var central = doc.GetWorksharingCentralModelPath();
                if (central is not null)
                    return ModelPathUtils.ConvertModelPathToUserVisiblePath(central);
            }
            catch
            {
                // Fall back to the local path.
            }
        }
        return string.IsNullOrEmpty(doc.PathName) ? doc.Title : doc.PathName;
    }

    private static Dictionary<string, List<string>> ReadAll()
    {
        try
        {
            var path = SettingsFiles.PathFor(FileName);
            if (File.Exists(path)
                && JsonSerializer.Deserialize<Dictionary<string, List<string>>>(File.ReadAllText(path)) is { } all)
                return new Dictionary<string, List<string>>(all, StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            // A damaged file is treated as empty.
        }
        return new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
    }

    public static List<string> Get(Document doc) =>
        ReadAll().TryGetValue(KeyFor(doc), out var ids) ? ids : new List<string>();

    public static void Set(Document doc, IEnumerable<string> uniqueIds)
    {
        var all = ReadAll();
        var list = uniqueIds.Distinct().ToList();
        if (list.Count == 0) all.Remove(KeyFor(doc));
        else all[KeyFor(doc)] = list;
        SettingsFiles.Write(FileName, all);
    }
}

/// <summary>Labels and groupings shared by the selection tools.</summary>
internal static class SelectionText
{
    public static string CategoryName(Element e) => e.Category?.Name ?? "(no category)";

    public static string FamilyName(Document doc, Element e)
    {
        if (doc.GetElement(e.GetTypeId()) is ElementType type)
        {
            if (type is FamilySymbol symbol) return symbol.FamilyName;
            if (!string.IsNullOrEmpty(type.FamilyName)) return type.FamilyName;
        }
        return "(no family)";
    }

    public static string TypeName(Document doc, Element e) =>
        doc.GetElement(e.GetTypeId()) is ElementType type ? type.Name : "(no type)";

    /// <summary>"Name [id]", or "Category [id]" for an element without a name.</summary>
    public static string ElementLabel(Element e)
    {
        var name = string.IsNullOrWhiteSpace(e.Name) ? CategoryName(e) : e.Name;
        return $"{name}  [{e.Id.Value}]";
    }

    public static string Describe(Document doc, Element e) =>
        $"{CategoryName(e)}: {FamilyName(doc, e)}: {TypeName(doc, e)}  [{e.Id.Value}]";

    /// <summary>The value as the Properties palette shows it.</summary>
    public static string ValueText(Parameter p)
    {
        if (!p.HasValue) return "(empty)";
        string? text;
        try
        {
            text = p.StorageType switch
            {
                StorageType.String => p.AsString(),
                StorageType.ElementId => p.AsValueString() ?? ElementIdText(p),
                _ => p.AsValueString(),
            };
        }
        catch
        {
            text = null;
        }
        if (text is null && p.StorageType == StorageType.Integer) text = p.AsInteger().ToString();
        if (text is null && p.StorageType == StorageType.Double) text = p.AsDouble().ToString("0.###");
        return string.IsNullOrEmpty(text) ? "(empty)" : text;
    }

    private static string? ElementIdText(Parameter p)
    {
        var id = p.AsElementId();
        if (id == ElementId.InvalidElementId) return "(none)";
        return p.Element?.Document.GetElement(id)?.Name ?? id.Value.ToString();
    }
}

/// <summary>Builds the trees shown by the filter commands.</summary>
internal static class SelectionTrees
{
    private static readonly StringComparer Order = StringComparer.CurrentCultureIgnoreCase;

    /// <summary>Category ▸ family ▸ type ▸ element.</summary>
    public static List<SelectionNode> ByCategory(Document doc, IEnumerable<Element> elements) =>
        elements
            .GroupBy(SelectionText.CategoryName)
            .OrderBy(g => g.Key, Order)
            .Select(category => new SelectionNode(category.Key,
                category.GroupBy(e => SelectionText.FamilyName(doc, e))
                    .OrderBy(g => g.Key, Order)
                    .Select(family => new SelectionNode(family.Key,
                        family.GroupBy(e => SelectionText.TypeName(doc, e))
                            .OrderBy(g => g.Key, Order)
                            .Select(type => new SelectionNode(type.Key,
                                type.OrderBy(e => e.Id.Value)
                                    .Select(e => new SelectionNode(SelectionText.ElementLabel(e), e.Id.Value))))))))
            .ToList();

    /// <summary>
    /// Parameter ▸ value ▸ element, using each element's instance parameters
    /// as the Properties palette lists them.
    /// </summary>
    public static List<SelectionNode> ByParameter(Document doc, IList<Element> elements)
    {
        // name → value → elements
        var table = new Dictionary<string, Dictionary<string, List<Element>>>(Order);
        foreach (var element in elements)
        {
            var seen = new HashSet<string>(Order);
            foreach (Parameter p in element.Parameters)
            {
                var name = p.Definition?.Name;
                if (string.IsNullOrWhiteSpace(name) || !seen.Add(name)) continue;
                if (!table.TryGetValue(name, out var values))
                    table[name] = values = new Dictionary<string, List<Element>>(StringComparer.CurrentCulture);
                var value = SelectionText.ValueText(p);
                if (!values.TryGetValue(value, out var list)) values[value] = list = new List<Element>();
                list.Add(element);
            }
        }

        return table
            .OrderBy(kv => kv.Key, Order)
            .Select(parameter => new SelectionNode(parameter.Key,
                parameter.Value
                    .OrderBy(kv => kv.Key, Order)
                    .Select(value => new SelectionNode(value.Key,
                        value.Value.Select(e => new SelectionNode(SelectionText.ElementLabel(e), e.Id.Value,
                            SelectionText.CategoryName(e))))),
                parameter.Value.Count == 1 ? "· same value" : $"· {parameter.Value.Count} values"))
            .ToList();
    }

    /// <summary>
    /// Warning ▸ element. Each warning in the project that involves one of
    /// <paramref name="scope"/> (or any element, when scope is null) is listed
    /// once per description, with the elements it names.
    /// </summary>
    public static List<SelectionNode> ByWarning(Document doc, ISet<long>? scope, out int warningCount)
    {
        var groups = new Dictionary<string, (int Count, HashSet<long> Ids)>(StringComparer.CurrentCulture);
        warningCount = 0;
        foreach (var warning in doc.GetWarnings())
        {
            var ids = warning.GetFailingElements().Concat(warning.GetAdditionalElements())
                .Select(id => id.Value)
                .Where(id => scope is null || scope.Contains(id))
                .ToList();
            if (ids.Count == 0) continue;
            warningCount++;

            var text = warning.GetDescriptionText();
            if (!groups.TryGetValue(text, out var group)) group = (0, new HashSet<long>());
            group.Ids.UnionWith(ids);
            groups[text] = (group.Count + 1, group.Ids);
        }

        return groups
            .OrderByDescending(kv => kv.Value.Count)
            .ThenBy(kv => kv.Key, Order)
            .Select(kv => new SelectionNode(kv.Key,
                kv.Value.Ids
                    .Select(id => doc.GetElement(new ElementId(id)))
                    .Where(e => e is not null)
                    .OrderBy(e => SelectionText.CategoryName(e), Order).ThenBy(e => e.Id.Value)
                    .Select(e => new SelectionNode(SelectionText.Describe(doc, e), e.Id.Value)),
                kv.Value.Count == 1 ? "· 1 warning" : $"· {kv.Value.Count} warnings"))
            .Where(n => n.Children.Count > 0)
            .ToList();
    }
}
