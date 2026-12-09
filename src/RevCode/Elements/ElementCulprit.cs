using Autodesk.Revit.DB;
using System.IO;

namespace RevCode.Elements;

/// <summary>Who created, owns and last changed an element, and where it lives.</summary>
internal sealed record CulpritInfo
{
    public required string ElementLabel { get; init; }
    public required long ElementId { get; init; }
    public required string CreatedBy { get; init; }
    public required string CurrentOwner { get; init; }
    public required string LastChangedBy { get; init; }
    public string? Workset { get; init; }
    public bool IsWorkshared { get; init; }

    /// <summary>Linked file name, or null for an element in the host model.</summary>
    public string? LinkedFile { get; init; }

    /// <summary>The link instance's name in the host model, for linked elements.</summary>
    public string? LinkInstance { get; init; }

    /// <summary>The model the element is in (host title or linked file name).</summary>
    public required string ModelName { get; init; }

    public string ToText()
    {
        var lines = new List<string> { ElementLabel };
        if (LinkedFile != null) lines.Add($"Linked file: {LinkedFile}" + (LinkInstance != null ? $" ({LinkInstance})" : string.Empty));
        else lines.Add($"Model: {ModelName}");
        lines.Add($"Created by: {CreatedBy}");
        lines.Add($"Current owner: {CurrentOwner}");
        lines.Add($"Last changed by: {LastChangedBy}");
        lines.Add($"Element ID: {ElementId}");
        if (Workset != null) lines.Add($"Workset: {Workset}");
        return string.Join(Environment.NewLine, lines);
    }
}

internal static class ElementCulprit
{
    private const string NotRecorded = "Not recorded";

    /// <summary>Reads worksharing details for an element in the host or in a linked model.</summary>
    public static CulpritInfo Read(Element element, RevitLinkInstance? link, string currentUser)
    {
        var doc = element.Document;
        string modelName = ModelFileName(doc);

        string createdBy, owner, lastChanged;
        string? workset = null;

        if (!doc.IsWorkshared)
        {
            const string notWorkshared = "Not available: the model isn't workshared";
            createdBy = owner = lastChanged = notWorkshared;
        }
        else
        {
            var info = WorksharingUtils.GetWorksharingTooltipInfo(doc, element.Id);
            createdBy = OrDefault(info.Creator, NotRecorded);
            lastChanged = OrDefault(info.LastChangedBy, NotRecorded);
            owner = OrDefault(info.Owner, "Nobody (not borrowed)");
            if (link == null && !string.IsNullOrEmpty(info.Owner)
                && string.Equals(info.Owner, currentUser, StringComparison.OrdinalIgnoreCase))
                owner += " (you)";

            try
            {
                var ws = doc.GetWorksetTable().GetWorkset(element.WorksetId);
                if (ws != null && !string.IsNullOrEmpty(ws.Name)) workset = ws.Name;
            }
            catch
            {
                // Elements without a workset (rare) just leave it out.
            }
        }

        return new CulpritInfo
        {
            ElementLabel = Describe(element),
            ElementId = element.Id.Value,
            CreatedBy = createdBy,
            CurrentOwner = owner,
            LastChangedBy = lastChanged,
            Workset = workset,
            IsWorkshared = doc.IsWorkshared,
            LinkedFile = link != null ? modelName : null,
            LinkInstance = link?.Name,
            ModelName = modelName,
        };
    }

    /// <summary>"Walls: Basic Wall: Generic - 200mm", or the best name available.</summary>
    public static string Describe(Element element)
    {
        string category = element.Category?.Name ?? element.GetType().Name;
        string name = element switch
        {
            FamilyInstance fi when fi.Symbol != null => $"{fi.Symbol.FamilyName}: {fi.Symbol.Name}",
            _ => element.Name,
        };

        if (string.IsNullOrWhiteSpace(name))
        {
            var typeId = element.GetTypeId();
            name = typeId != ElementId.InvalidElementId ? element.Document.GetElement(typeId)?.Name ?? string.Empty : string.Empty;
        }
        return string.IsNullOrWhiteSpace(name) ? category : $"{category}: {name}";
    }

    private static string ModelFileName(Document doc)
    {
        try
        {
            var path = doc.PathName;
            if (!string.IsNullOrEmpty(path))
            {
                var file = Path.GetFileName(path);
                if (!string.IsNullOrEmpty(file)) return file;
            }
        }
        catch
        {
            // Fall back to the title.
        }
        return doc.Title;
    }

    private static string OrDefault(string? value, string fallback)
        => string.IsNullOrWhiteSpace(value) ? fallback : value;
}
