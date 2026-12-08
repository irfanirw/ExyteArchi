using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevCode.Sheets;
using RevCode.UI.Sheets;
using System.Windows;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>
/// Sheets ▸ Assign Titleblock for Sheet Set: pick sheets (optionally by sheet set
/// or sheet collection), pick a title block type, optionally fill in instance
/// parameter values per sheet, then apply and report what changed.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class AssignTitleblockCommand : IExternalCommand
{
    private const string ToolTitle = "Assign Titleblock for Sheet Set";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiApp = commandData.Application;
        var uiDoc = uiApp.ActiveUIDocument;
        if (uiDoc is null)
        {
            TaskDialog.Show(ToolTitle, "Open a project first.");
            return Result.Cancelled;
        }

        var doc = uiDoc.Document;
        if (doc.IsFamilyDocument)
        {
            TaskDialog.Show(ToolTitle, "This tool works in a project, not in the Family Editor.");
            return Result.Cancelled;
        }

        try
        {
            return Run(uiApp, uiDoc, doc);
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    private static Result Run(UIApplication uiApp, UIDocument uiDoc, Document doc)
    {
        var owner = uiApp.MainWindowHandle;

        // ── 1. Sheets ────────────────────────────────────────────────────────
        var sheets = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewSheet))
            .Cast<ViewSheet>()
            .Where(s => !s.IsPlaceholder && !s.IsTemplate)
            .OrderBy(s => s.SheetNumber, NaturalComparer.Instance)
            .ToList();
        if (sheets.Count == 0)
        {
            TaskDialog.Show(ToolTitle, "There are no sheets in this project.");
            return Result.Cancelled;
        }

        var preselected = new HashSet<ElementId>(uiDoc.Selection.GetElementIds());
        var sheetItems = sheets
            .Select(s => new PickItem(TitleblockAssigner.SheetLabel(s), s.Id) { IsChecked = preselected.Contains(s.Id) })
            .ToList();

        var sheetPicker = new ListPickerWindow(
            ToolTitle,
            "Select Sheets",
            "Choose a sheet set or sheet collection to list only its sheets, then check the sheets to update.",
            sheetItems, multiSelect: true, acceptText: "Next", noun: "sheets",
            groups: SheetGroups(doc));
        if (!ShowDialog(sheetPicker, owner))
            return Result.Cancelled;

        var chosenIds = new HashSet<ElementId>(sheetPicker.CheckedValues.Cast<ElementId>());
        var chosenSheets = sheets.Where(s => chosenIds.Contains(s.Id)).ToList();

        // ── 2. Title block type ──────────────────────────────────────────────
        var symbols = new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsElementType()
            .OfType<FamilySymbol>()
            .OrderBy(s => s.FamilyName, NaturalComparer.Instance)
            .ThenBy(s => s.Name, NaturalComparer.Instance)
            .ToList();
        if (symbols.Count == 0)
        {
            TaskDialog.Show(ToolTitle, "There are no title block types in this project.");
            return Result.Cancelled;
        }

        var typePicker = new ListPickerWindow(
            ToolTitle,
            "Select Title Block Type",
            $"This type will be set on the {chosenSheets.Count} selected sheet(s). Sheets without a title block get one placed at the origin.",
            symbols.Select(s => new PickItem(TitleblockAssigner.SymbolLabel(s), s.Id)),
            multiSelect: false, acceptText: "Next");
        if (!ShowDialog(typePicker, owner) || typePicker.SelectedValue is not ElementId symbolId)
            return Result.Cancelled;
        var symbol = (FamilySymbol)doc.GetElement(symbolId);

        // ── 3. Optional instance parameter values ────────────────────────────
        var parameters = new List<TitleblockParameter>();
        IReadOnlyList<string[]> values = chosenSheets.Select(_ => Array.Empty<string>()).ToList();

        var ask = new TaskDialog(ToolTitle)
        {
            MainInstruction = "Set instance parameters for individual sheets?",
            MainContent = "Choose Yes to enter title block parameter values per sheet (you can paste them from Excel). " +
                          "Choose No to only change the title block type.",
            CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No | TaskDialogCommonButtons.Cancel,
            DefaultButton = TaskDialogResult.No,
        };
        var answer = ask.Show();
        if (answer == TaskDialogResult.Cancel || answer == TaskDialogResult.Close)
            return Result.Cancelled;

        if (answer == TaskDialogResult.Yes)
        {
            List<TitleblockParameter> available;
            try
            {
                available = TitleblockAssigner.GetInstanceParameters(doc, symbol);
            }
            catch (Exception ex)
            {
                TaskDialog.Show(ToolTitle, "Could not inspect title block parameters:\n" + ex.Message);
                return Result.Cancelled;
            }

            if (available.Count == 0)
            {
                TaskDialog.Show(ToolTitle,
                    "The selected title block has no writable instance parameters. Only the type will be changed.");
            }
            else
            {
                var paramPicker = new ListPickerWindow(
                    ToolTitle,
                    "Select Instance Parameters",
                    "Check the parameters to fill in. Each one becomes a column in the next window.",
                    available.OrderBy(p => p.ChoiceLabel, NaturalComparer.Instance)
                             .Select(p => new PickItem(p.ChoiceLabel, p)),
                    multiSelect: true, acceptText: "Next", noun: "parameters");
                if (!ShowDialog(paramPicker, owner))
                    return Result.Cancelled;
                parameters = paramPicker.CheckedValues.Cast<TitleblockParameter>().ToList();

                var grid = new ParameterGridWindow(
                    chosenSheets.Select(TitleblockAssigner.SheetLabel).ToList(), parameters);
                if (!ShowDialog(grid, owner))
                    return Result.Cancelled;
                values = grid.Values;
            }
        }

        // ── 4. Apply, one transaction per sheet, one undo step overall ───────
        var updated = new List<string>();
        var failed = new List<string>();

        using (var group = new TransactionGroup(doc, ToolTitle))
        {
            group.Start();
            for (int i = 0; i < chosenSheets.Count; i++)
            {
                var sheet = chosenSheets[i];
                string label = TitleblockAssigner.SheetLabel(sheet);
                try
                {
                    TitleblockAssigner.UpdateSheet(doc, sheet, symbol, parameters, values[i]);
                    updated.Add(label);
                }
                catch (Exception ex)
                {
                    failed.Add($"{label}: {ex.Message}");
                }
            }

            if (updated.Count > 0)
                group.Assimilate();
            else
                group.RollBack();
        }

        ShowDialog(new ReportWindow(TitleblockAssigner.SymbolLabel(symbol), updated, failed), owner);
        return Result.Succeeded;
    }

    /// <summary>"All Sheets", then each print sheet set, then each sheet collection.</summary>
    private static List<PickGroup> SheetGroups(Document doc)
    {
        var groups = new List<PickGroup> { new("All Sheets", null) };

        var sheetSets = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewSheetSet))
            .Cast<ViewSheetSet>()
            .OrderBy(s => s.Name, NaturalComparer.Instance);
        foreach (var set in sheetSets)
        {
            var ids = new List<object>();
            foreach (View view in set.Views)
                if (view is ViewSheet)
                    ids.Add(view.Id);
            groups.Add(new PickGroup($"Sheet Set: {set.Name} ({ids.Count})", ids));
        }

        var bySheetCollection = new FilteredElementCollector(doc)
            .OfClass(typeof(ViewSheet))
            .Cast<ViewSheet>()
            .Where(s => s.SheetCollectionId != ElementId.InvalidElementId)
            .GroupBy(s => s.SheetCollectionId)
            .ToDictionary(g => g.Key, g => g.Select(s => (object)s.Id).ToList());
        var collections = new FilteredElementCollector(doc)
            .OfClass(typeof(SheetCollection))
            .Cast<SheetCollection>()
            .OrderBy(c => c.Name, NaturalComparer.Instance);
        foreach (var collection in collections)
        {
            var ids = bySheetCollection.TryGetValue(collection.Id, out var list) ? list : new List<object>();
            groups.Add(new PickGroup($"Sheet Collection: {collection.Name} ({ids.Count})", ids));
        }

        return groups;
    }

    private static bool ShowDialog(Window window, IntPtr owner)
    {
        if (owner != IntPtr.Zero)
            new WindowInteropHelper(window).Owner = owner;
        return window.ShowDialog() == true;
    }
}

/// <summary>Sorts "A2" before "A10", ignoring case.</summary>
internal sealed class NaturalComparer : IComparer<string>
{
    public static readonly NaturalComparer Instance = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;

        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            if (char.IsDigit(x[i]) && char.IsDigit(y[j]))
            {
                int si = i, sj = j;
                while (i < x.Length && char.IsDigit(x[i])) i++;
                while (j < y.Length && char.IsDigit(y[j])) j++;
                var a = x[si..i].TrimStart('0');
                var b = y[sj..j].TrimStart('0');
                int cmp = a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.CompareOrdinal(a, b);
                if (cmp != 0) return cmp;
            }
            else
            {
                int cmp = char.ToUpperInvariant(x[i]).CompareTo(char.ToUpperInvariant(y[j]));
                if (cmp != 0) return cmp;
                i++; j++;
            }
        }
        return (x.Length - i).CompareTo(y.Length - j);
    }
}
