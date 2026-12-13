using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevCode.Selection;
using RevCode.UI.Selection;
using RevCode.UI.Sheets;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>Shared plumbing for the Selection Filter commands.</summary>
internal static class SelectionCommandHelper
{
    public static UIDocument? ActiveDocument(ExternalCommandData data, string title)
    {
        var uiDoc = data.Application.ActiveUIDocument;
        if (uiDoc is null) TaskDialog.Show(title, "Open a model first.");
        return uiDoc;
    }

    public static bool? ShowOwned(Window window, UIApplication app)
    {
        if (app.MainWindowHandle != IntPtr.Zero)
            new WindowInteropHelper(window).Owner = app.MainWindowHandle;
        return window.ShowDialog();
    }

    public static bool ShiftHeld => (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

    /// <summary>The selected elements, or null when nothing is selected.</summary>
    public static List<Element>? Selected(UIDocument uiDoc)
    {
        var doc = uiDoc.Document;
        var list = uiDoc.Selection.GetElementIds()
            .Select(doc.GetElement)
            .Where(e => e is not null)
            .ToList();
        return list.Count == 0 ? null : list;
    }

    /// <summary>The elements the active view shows, or null when it can't list them.</summary>
    public static List<Element>? InActiveView(UIDocument uiDoc)
    {
        var doc = uiDoc.Document;
        try
        {
            return new FilteredElementCollector(doc, uiDoc.ActiveView.Id)
                .WhereElementIsNotElementType()
                .Where(e => e.Category is not null && e is not View)
                .ToList();
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            return null;
        }
    }

    /// <summary>The selection, or else the active view's elements; null (after telling the user) when there are none.</summary>
    public static List<Element>? SelectionOrView(UIDocument uiDoc, string title, out bool fromSelection)
    {
        var selected = Selected(uiDoc);
        fromSelection = selected is not null;
        if (selected is not null) return selected;

        var inView = InActiveView(uiDoc);
        if (inView is { Count: > 0 }) return inView;

        TaskDialog.Show(title, "Select some elements first. With nothing selected, the elements in the active " +
                               "view are used, but this view has none that can be listed.");
        return null;
    }

    public static void Select(UIDocument uiDoc, ICollection<ElementId> ids, bool zoom)
    {
        uiDoc.Selection.SetElementIds(ids);
        if (zoom && ids.Count > 0)
        {
            try { uiDoc.ShowElements(ids); }
            catch { /* Elements that can't be shown in any open view. */ }
        }
    }

    public static ICollection<ElementId> ToIds(IEnumerable<long> ids) =>
        ids.Select(id => new ElementId(id)).ToList();

    public static string Source(bool fromSelection, int count) =>
        fromSelection ? $"the {count} selected element(s)" : $"the {count} element(s) in the active view (nothing was selected)";
}

/// <summary>
/// Elements ▸ Selection Filter ▸ Filter Selection: a tree of the selection by
/// category, family, type and element; the ticked elements stay selected.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class FilterSelectionCommand : IExternalCommand
{
    private const string Title = "Filter Selection";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        try
        {
            var source = SelectionCommandHelper.SelectionOrView(uiDoc, Title, out var fromSelection);
            if (source is null) return Result.Cancelled;

            var window = new SelectionTreeWindow(Title, "Filter Selection",
                $"Showing {SelectionCommandHelper.Source(fromSelection, source.Count)} by category, family and type. " +
                "Untick what you don't want, then click Select.",
                SelectionTrees.ByCategory(uiDoc.Document, source));
            if (SelectionCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;

            SelectionCommandHelper.Select(uiDoc, SelectionCommandHelper.ToIds(window.CheckedIds), window.ZoomToResult);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>
/// Elements ▸ Selection Filter ▸ Filter by Parameters: the selection grouped by
/// each instance parameter and its values; the ticked elements are selected.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class FilterByParametersCommand : IExternalCommand
{
    private const string Title = "Filter by Parameters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        try
        {
            var source = SelectionCommandHelper.SelectionOrView(uiDoc, Title, out var fromSelection);
            if (source is null) return Result.Cancelled;

            var tree = SelectionTrees.ByParameter(uiDoc.Document, source);
            if (tree.Count == 0)
            {
                TaskDialog.Show(Title, "The elements have no instance parameters to group by.");
                return Result.Cancelled;
            }

            var window = new SelectionTreeWindow(Title, "Filter by Parameters",
                $"Showing {SelectionCommandHelper.Source(fromSelection, source.Count)} grouped by each instance " +
                "parameter and its values, as in the Properties palette. Tick the values you want, then click Select. " +
                "An element ticked under any value is selected.",
                tree, startUnticked: true);
            if (SelectionCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;

            SelectionCommandHelper.Select(uiDoc, SelectionCommandHelper.ToIds(window.CheckedIds), window.ZoomToResult);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>
/// Elements ▸ Selection Filter ▸ Filter by Warnings: the selected elements that
/// have warnings, grouped by warning (or every warned element in the project
/// when nothing is selected). Elements without warnings are left out.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class FilterByWarningsCommand : IExternalCommand
{
    private const string Title = "Filter by Warnings";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        try
        {
            var doc = uiDoc.Document;
            var selected = SelectionCommandHelper.Selected(uiDoc);
            var scope = selected?.Select(e => e.Id.Value).ToHashSet();

            var tree = SelectionTrees.ByWarning(doc, scope, out var warningCount);
            if (tree.Count == 0)
            {
                TaskDialog.Show(Title, selected is null
                    ? "This model has no warnings that name elements."
                    : $"None of the {selected.Count} selected element(s) has a warning.");
                return Result.Cancelled;
            }

            var warned = tree.SelectMany(n => n.ElementIds).Distinct().Count();
            var hint = selected is null
                ? $"Nothing was selected, so all {warningCount} warning(s) in the model are listed, involving {warned} element(s). "
                : $"{warned} of the {selected.Count} selected element(s) have warnings ({warningCount} in all); the rest are left out. ";
            var window = new SelectionTreeWindow(Title, "Filter by Warnings",
                hint + "Tick the warnings or elements to select, then click Select.",
                tree, startUnticked: selected is null);
            if (SelectionCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;

            SelectionCommandHelper.Select(uiDoc, SelectionCommandHelper.ToIds(window.CheckedIds), window.ZoomToResult);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Runs Expand Selection with the options window, or with the last settings.</summary>
internal static class ExpandRunner
{
    public const string Title = "Expand Selection";

    public static Result Run(ExternalCommandData commandData, bool askForOptions, ref string message)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        try
        {
            var seeds = SelectionCommandHelper.Selected(uiDoc);
            if (seeds is null)
            {
                var picked = uiDoc.Selection.PickObjects(ObjectType.Element,
                    "Expand Selection: select the elements to start from, then click Finish");
                seeds = picked.Select(r => doc.GetElement(r)).Where(e => e is not null).ToList();
                if (seeds.Count == 0) return Result.Cancelled;
                uiDoc.Selection.SetElementIds(seeds.Select(e => e.Id).ToList());
            }

            var settings = ExpandSettings.Load();
            if (askForOptions)
            {
                var window = new ExpandSelectionWindow(settings, doc.IsWorkshared);
                if (SelectionCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;
                settings = window.Result;
                settings.Save();
            }

            var notes = new List<string>();
            HashSet<ElementId> found;
            try
            {
                found = SelectionExpander.Expand(doc, uiDoc.ActiveView, seeds, settings, notes);
            }
            catch (Autodesk.Revit.Exceptions.ArgumentException) when (!settings.WholeModel)
            {
                TaskDialog.Show(Title, "The active view can't list its elements. Open a plan, section, elevation or " +
                                       "3D view, or choose \"The whole model\" in Expand Selection.");
                return Result.Cancelled;
            }

            var result = settings.Replace ? found : found.Concat(seeds.Select(e => e.Id)).ToHashSet();
            if (found.Count == 0)
            {
                var none = new TaskDialog(Title)
                {
                    MainInstruction = "No related elements found",
                    MainContent = $"Nothing {(settings.WholeModel ? "in the model" : "in the active view")} matched: " +
                                  string.Join(", ", settings.Options.Select(OptionText)) + ". The selection is unchanged.",
                };
                if (notes.Count > 0) none.ExpandedContent = string.Join("\n", notes.Select(n => "• " + n));
                none.Show();
                return Result.Cancelled;
            }

            uiDoc.Selection.SetElementIds(result.ToList());

            if (notes.Count > 0)
            {
                new TaskDialog(Title)
                {
                    MainInstruction = $"{found.Count} element(s) {(settings.Replace ? "selected" : "added to the selection")}",
                    MainContent = string.Join("\n", notes.Select(n => "• " + n)),
                }.Show();
            }
            return Result.Succeeded;
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Cancelled;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    public static string OptionText(ExpandOption option) => option switch
    {
        ExpandOption.SameCategory => "same category",
        ExpandOption.SameType => "same type",
        ExpandOption.SameFamily => "same family",
        ExpandOption.SameWorkset => "same workset",
        ExpandOption.Host => "host",
        ExpandOption.Hosted => "hosted elements",
        ExpandOption.Nested => "nested elements",
        ExpandOption.Joined => "joined elements",
        ExpandOption.Supercomponent => "supercomponent",
        ExpandOption.Dependent => "dependent elements",
        ExpandOption.Intersects => "intersecting elements",
        _ => option.ToString(),
    };
}

/// <summary>
/// Elements ▸ Selection Filter ▸ Expand Selection: add elements related to the
/// selection (same category, type, family or workset; host, hosted, nested,
/// joined, supercomponent, dependent or intersecting). Shift+click skips the
/// options and uses the last ones.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class ExpandSelectionCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => ExpandRunner.Run(commandData, !SelectionCommandHelper.ShiftHeld, ref message);
}

/// <summary>Elements ▸ Selection Filter ▸ Expand (Last Settings): Expand Selection without the options window.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class ExpandSelectionLastCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => ExpandRunner.Run(commandData, false, ref message);
}

/// <summary>
/// Elements ▸ Selection Filter ▸ Pre-Filter Select: choose categories first,
/// then pick or window-select; only elements of those categories are taken.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class PreFilterSelectCommand : IExternalCommand
{
    private const string Title = "Pre-Filter Select";

    /// <summary>The categories ticked last time, for this Revit session.</summary>
    private static HashSet<long> _lastCategories = new();

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        try
        {
            var inView = SelectionCommandHelper.InActiveView(uiDoc);
            if (inView is not { Count: > 0 })
            {
                TaskDialog.Show(Title, "The active view has no elements to select. Open a plan, section, elevation or 3D view.");
                return Result.Cancelled;
            }

            var categories = inView
                .Where(e => e.Category is not null)
                .GroupBy(e => e.Category.Id.Value)
                .Select(g => (Id: g.Key, Name: g.First().Category.Name, Count: g.Count(),
                              Model: g.First().Category.CategoryType == CategoryType.Model))
                .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
                .ToList();

            var items = categories.Select(c => new PickItem($"{c.Name}  ({c.Count})", c.Id)
            {
                IsChecked = _lastCategories.Contains(c.Id),
            }).ToList();
            var groups = new List<PickGroup>
            {
                new("All categories", null),
                new("Model categories", categories.Where(c => c.Model).Select(c => (object)c.Id)),
                new("Annotation and other", categories.Where(c => !c.Model).Select(c => (object)c.Id)),
            };

            var picker = new ListPickerWindow(Title, "Pre-Filter Select: which categories?",
                "Tick the categories to select from. Then click or drag a window in the view; only elements of " +
                "these categories are taken. Click Finish on the Options Bar when you're done.",
                items, true, "Select in view", "categories", groups, "Show:");
            if (SelectionCommandHelper.ShowOwned(picker, commandData.Application) != true || picker.CheckedValues.Count == 0)
                return Result.Cancelled;

            _lastCategories = picker.CheckedValues.Cast<long>().ToHashSet();
            var names = categories.Where(c => _lastCategories.Contains(c.Id)).Select(c => c.Name).ToList();
            var prompt = names.Count <= 3
                ? $"Select {string.Join(", ", names)}, then click Finish"
                : $"Select elements of the {names.Count} chosen categories, then click Finish";

            var picked = uiDoc.Selection.PickObjects(ObjectType.Element, new CategoryPickFilter(_lastCategories), prompt);
            uiDoc.Selection.SetElementIds(picked.Select(r => r.ElementId).Distinct().ToList());
            return Result.Succeeded;
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Cancelled;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    private sealed class CategoryPickFilter : ISelectionFilter
    {
        private readonly HashSet<long> _categories;

        public CategoryPickFilter(HashSet<long> categories) => _categories = categories;

        public bool AllowElement(Element elem) => elem.Category is { } c && _categories.Contains(c.Id.Value);

        public bool AllowReference(Reference reference, XYZ position) => false;
    }
}

/// <summary>Save, add to, remove from and restore the project's saved selection.</summary>
internal static class SavedSelectionRunner
{
    public const string Title = "Saved Selection";

    public enum Action { Save, Add, Remove }

    public static Result Change(ExternalCommandData commandData, Action action, ref string message)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        try
        {
            var selected = SelectionCommandHelper.Selected(uiDoc);
            if (selected is null)
            {
                TaskDialog.Show(Title, action switch
                {
                    Action.Save => "Select the elements to save first.",
                    Action.Add => "Select the elements to add to the saved selection first.",
                    _ => "Select the elements to remove from the saved selection first.",
                });
                return Result.Cancelled;
            }

            var saved = SavedSelections.Get(doc);
            var current = selected.Select(e => e.UniqueId).ToList();
            var before = saved.Count;
            var after = action switch
            {
                Action.Save => current.Distinct().ToList(),
                Action.Add => saved.Union(current).ToList(),
                _ => saved.Except(current).ToList(),
            };
            SavedSelections.Set(doc, after);

            var headline = action switch
            {
                Action.Save => $"Saved {after.Count} element(s)",
                Action.Add => $"Added {after.Count - before} element(s)",
                _ => $"Removed {before - after.Count} element(s)",
            };
            new TaskDialog(Title)
            {
                MainInstruction = headline,
                MainContent = $"The saved selection for this model now holds {after.Count} element(s). " +
                              "Use Restore Selection to select them again, even after closing Revit.",
            }.Show();
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    public static Result Restore(ExternalCommandData commandData, ref string message)
    {
        var uiDoc = SelectionCommandHelper.ActiveDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        try
        {
            var saved = SavedSelections.Get(doc);
            if (saved.Count == 0)
            {
                TaskDialog.Show(Title, "There's no saved selection for this model yet. Select elements and use Save Selection.");
                return Result.Cancelled;
            }

            var ids = saved.Select(doc.GetElement).Where(e => e is not null).Select(e => e.Id).ToList();
            var missing = saved.Count - ids.Count;
            uiDoc.Selection.SetElementIds(ids);

            if (missing > 0)
                TaskDialog.Show(Title, ids.Count == 0
                    ? $"None of the {saved.Count} saved element(s) exist any more."
                    : $"Selected {ids.Count} element(s). {missing} saved element(s) no longer exist and were skipped.");
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Elements ▸ Selection Filter ▸ Save Selection: remember the current selection for this model.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class SaveSelectionCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SavedSelectionRunner.Change(commandData, SavedSelectionRunner.Action.Save, ref message);
}

/// <summary>Elements ▸ Selection Filter ▸ Add to Saved Selection. Shift+click removes instead.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class AddToSavedSelectionCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SavedSelectionRunner.Change(commandData,
            SelectionCommandHelper.ShiftHeld ? SavedSelectionRunner.Action.Remove : SavedSelectionRunner.Action.Add,
            ref message);
}

/// <summary>Elements ▸ Selection Filter ▸ Remove from Saved Selection.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class RemoveFromSavedSelectionCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SavedSelectionRunner.Change(commandData, SavedSelectionRunner.Action.Remove, ref message);
}

/// <summary>Elements ▸ Selection Filter ▸ Restore Selection: select this model's saved selection again.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class RestoreSelectionCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SavedSelectionRunner.Restore(commandData, ref message);
}
