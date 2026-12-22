using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevCode.Filters;
using RevCode.UI.Filters;
using RevCode.UI.Sheets;
using System.Windows;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>Shared plumbing for the Filter Manager commands.</summary>
internal static class FilterCommandHelper
{
    /// <summary>The active project document, or null with a message for the user.</summary>
    public static UIDocument? ProjectDocument(ExternalCommandData data, string title)
    {
        var uiDoc = data.Application.ActiveUIDocument;
        if (uiDoc is null || uiDoc.Document.IsFamilyDocument)
        {
            TaskDialog.Show(title, "Open a project first. Filter Manager works in projects, not in the Family Editor.");
            return null;
        }
        return uiDoc;
    }

    public static bool? ShowOwned(Window window, UIApplication app)
    {
        if (app.MainWindowHandle != IntPtr.Zero)
            new WindowInteropHelper(window).Owner = app.MainWindowHandle;
        return window.ShowDialog();
    }

    /// <summary>A TaskDialog with a headline, optional text and an expandable list.</summary>
    public static void Report(string title, string headline, string? content = null, IEnumerable<string>? details = null)
    {
        var dialog = new TaskDialog(title) { MainInstruction = headline };
        if (!string.IsNullOrEmpty(content)) dialog.MainContent = content;
        var list = details?.ToList();
        if (list is { Count: > 0 }) dialog.ExpandedContent = FilterTools.Bullets(list);
        dialog.Show();
    }

    /// <summary>Asks a question with two command links; returns 1, 2, or 0 when cancelled.</summary>
    public static int Choose(string title, string question, string first, string firstNote, string second, string secondNote,
                             string? verification, out bool verified)
    {
        var dialog = new TaskDialog(title)
        {
            MainInstruction = question,
            CommonButtons = TaskDialogCommonButtons.Cancel,
        };
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, first, firstNote);
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, second, secondNote);
        // Revit checks the default button against the buttons already added,
        // so it can only be set once the command links exist.
        dialog.DefaultButton = TaskDialogResult.CommandLink1;
        if (verification is not null) dialog.VerificationText = verification;
        var result = dialog.Show();
        verified = verification is not null && dialog.WasVerificationChecked();
        return result switch
        {
            TaskDialogResult.CommandLink1 => 1,
            TaskDialogResult.CommandLink2 => 2,
            _ => 0,
        };
    }

    /// <summary>Picks filters from a searchable list.</summary>
    public static List<FilterElement>? PickFilters(
        UIApplication app, string title, string heading, string hint, IEnumerable<FilterElement> filters,
        bool multiSelect, string acceptText, Func<FilterElement, string>? label = null,
        IList<PickGroup>? groups = null, Func<FilterElement, bool>? preChecked = null)
    {
        var items = filters.Select(f => new PickItem(label?.Invoke(f) ?? $"{f.Name}  ·  {FilterTools.KindLabel(f)}", f.Id.Value)
        {
            IsChecked = preChecked?.Invoke(f) ?? false,
        }).ToList();
        var byId = filters.ToDictionary(f => f.Id.Value);

        var window = new ListPickerWindow(title, heading, hint, items, multiSelect, acceptText, "filters", groups);
        if (ShowOwned(window, app) != true) return null;

        return multiSelect
            ? window.CheckedValues.Select(v => byId[(long)v]).ToList()
            : window.SelectedValue is long id ? [byId[id]] : null;
    }

    /// <summary>Opens the overrides editor over <paramref name="owner"/>.</summary>
    public static Func<Window, OverrideGraphicSettings, string, OverrideGraphicSettings?> OverridesEditor(Document doc)
    {
        var solid = FilterTools.SolidFillId(doc);
        return (owner, current, target) =>
        {
            var editor = new OverridesEditorWindow(current, solid, target) { Owner = owner };
            return editor.ShowDialog() == true ? editor.Result : null;
        };
    }

    /// <summary>Applies the changed rows from a FilterRowsWindow in one transaction.</summary>
    public static void ApplyRows(Document doc, IReadOnlyList<FilterRow> rows, string title, string transactionName)
    {
        if (rows.Count == 0) return;
        var failed = new List<string>();
        int done = 0;
        using (var t = new Transaction(doc, transactionName))
        {
            t.Start();
            foreach (var row in rows)
            {
                try
                {
                    if (doc.GetElement(row.ViewId) is not View view) continue;
                    if (row.Remove)
                    {
                        view.RemoveFilter(row.FilterId);
                    }
                    else
                    {
                        if (row.OverridesChanged) view.SetFilterOverrides(row.FilterId, row.Overrides);
                        if (row.IsVisible != row.OriginalVisible) view.SetFilterVisibility(row.FilterId, row.IsVisible);
                        if (row.IsOn != row.OriginalOn) view.SetIsFilterEnabled(row.FilterId, row.IsOn);
                    }
                    done++;
                }
                catch (Exception ex)
                {
                    failed.Add($"{row.FilterName} in {row.ViewName}: {ex.Message}");
                }
            }
            t.Commit();
        }

        Report(title, done == 1 ? "Applied 1 change." : $"Applied {done} changes.",
               failed.Count > 0 ? $"{failed.Count} couldn't be applied. Expand for details." : null, failed);
    }

    /// <summary>Groups for a view picker: all, views, templates, then each view type present.</summary>
    public static List<PickGroup> ViewGroups(IReadOnlyList<View> views)
    {
        var groups = new List<PickGroup>
        {
            new("All views and view templates", null),
            new("Views", views.Where(v => !v.IsTemplate).Select(v => (object)v.Id.Value)),
            new("View templates", views.Where(v => v.IsTemplate).Select(v => (object)v.Id.Value)),
        };
        foreach (var type in views.Where(v => !v.IsTemplate).GroupBy(v => v.ViewType).OrderBy(g => FilterTools.ViewTypeLabel(g.Key)))
            groups.Add(new PickGroup(FilterTools.ViewTypeLabel(type.Key) + "s", type.Select(v => (object)v.Id.Value)));
        return groups;
    }

    /// <summary>The view whose filters the active view shows: its template when the template controls filters.</summary>
    public static View FilterSourceOf(View view)
    {
        if (!view.IsTemplate && view.ViewTemplateId != ElementId.InvalidElementId
            && view.Document.GetElement(view.ViewTemplateId) is View template
            && !template.GetNonControlledTemplateParameterIds().Contains(new ElementId(BuiltInParameter.VIS_GRAPHICS_FILTERS)))
            return template;
        return view;
    }
}

/// <summary>Filter Manager ▸ Select By Filters: selects the elements that pass chosen filters.</summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class SelectByFiltersCommand : IExternalCommand
{
    private const string Title = "Select By Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        try
        {
            var filters = FilterTools.AllFilters(doc);
            if (filters.Count == 0)
            {
                TaskDialog.Show(Title, "The project has no view filters.");
                return Result.Cancelled;
            }

            var inView = FilterTools.SafeFilters(FilterCommandHelper.FilterSourceOf(view)).Select(id => id.Value).ToHashSet();
            var groups = new List<PickGroup>
            {
                new("All filters", null),
                new("Filters in the active view", inView.Cast<object>()),
            };

            var chosen = FilterCommandHelper.PickFilters(commandData.Application, Title, "Select By Filters",
                "Tick the filters. Elements that pass any of them are selected.", filters, true, "Next", groups: groups);
            if (chosen is null || chosen.Count == 0) return Result.Cancelled;

            int scope = FilterCommandHelper.Choose(Title, "Where should elements be selected?",
                "In the active view", $"Only elements visible in {view.Name}.",
                "In the whole project", "Every element in the model that passes the filters.", null, out _);
            if (scope == 0) return Result.Cancelled;

            var ids = new HashSet<ElementId>();
            foreach (var filter in chosen)
                ids.UnionWith(FilterTools.Matching(doc, filter, scope == 1 ? view : null));

            uiDoc.Selection.SetElementIds(ids.ToList());
            FilterCommandHelper.Report(Title,
                ids.Count == 0 ? "No elements pass the chosen filters." : ids.Count == 1 ? "Selected 1 element." : $"Selected {ids.Count} elements.",
                scope == 2 && ids.Count > 0 ? "Elements outside the active view are selected too; the Properties palette and Modify tools work on all of them." : null);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Filter Manager ▸ Copy Filters: copies filters and their settings from the active view to other views and templates.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class CopyFiltersCommand : IExternalCommand
{
    private const string Title = "Copy Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        var app = commandData.Application;

        try
        {
            var source = FilterCommandHelper.FilterSourceOf(uiDoc.ActiveView);
            var sourceIds = FilterTools.SafeFilters(source);
            if (sourceIds.Count == 0)
            {
                TaskDialog.Show(Title, $"{FilterTools.ViewLabel(source)} has no filters to copy. Open a view with filters first.");
                return Result.Cancelled;
            }
            var sourceFilters = sourceIds.Select(doc.GetElement).OfType<FilterElement>().ToList();

            var chosen = FilterCommandHelper.PickFilters(app, Title, "Copy Filters: which filters?",
                $"From {FilterTools.ViewLabel(source)}. Their overrides, visibility and on/off state are copied too.",
                sourceFilters, true, "Next", preChecked: _ => true);
            if (chosen is null || chosen.Count == 0) return Result.Cancelled;

            var targets = FilterTools.FilterableViews(doc).Where(v => v.Id != source.Id).ToList();
            var locked = targets.Where(v => FilterTools.EditBlockReason(v) is not null).ToList();
            var open = targets.Except(locked).ToList();
            if (open.Count == 0)
            {
                TaskDialog.Show(Title, "No other views or view templates can take filters.");
                return Result.Cancelled;
            }

            var items = open.Select(v => new PickItem(FilterTools.ViewLabel(v), v.Id.Value)).ToList();
            var viewPicker = new ListPickerWindow(Title, "Copy Filters: to which views?",
                locked.Count > 0
                    ? $"Views whose filters are controlled by a view template aren't listed ({locked.Count}); copy to the template instead."
                    : "Tick the views and view templates to copy the filters to.",
                items, true, "Next", "views", FilterCommandHelper.ViewGroups(open), "Show:");
            if (FilterCommandHelper.ShowOwned(viewPicker, app) != true || viewPicker.CheckedValues.Count == 0)
                return Result.Cancelled;
            var chosenViews = viewPicker.CheckedValues.Select(v => doc.GetElement(new ElementId((long)v))).OfType<View>().ToList();

            int mode = FilterCommandHelper.Choose(Title, $"Copy {chosen.Count} filter(s) to {chosenViews.Count} view(s)?",
                "Append", "Add the filters, keeping the views' other filters. A filter already there takes the copied settings.",
                "Replace", "Remove the views' current filters first, so they end up with exactly these filters.", null, out _);
            if (mode == 0) return Result.Cancelled;

            var failed = new List<string>();
            int updated = 0;
            using (var t = new Transaction(doc, "Copy Filters"))
            {
                t.Start();
                foreach (var view in chosenViews)
                {
                    try
                    {
                        if (mode == 2)
                        {
                            foreach (var id in FilterTools.SafeFilters(view).ToList())
                                view.RemoveFilter(id);
                        }
                        foreach (var filter in chosen)
                            FilterTools.CopySettings(source, view, filter.Id);
                        updated++;
                    }
                    catch (Exception ex)
                    {
                        failed.Add($"{FilterTools.ViewLabel(view)}: {ex.Message}");
                    }
                }
                t.Commit();
            }

            FilterCommandHelper.Report(Title,
                updated == 1 ? "Copied the filters to 1 view." : $"Copied the filters to {updated} views.",
                failed.Count > 0 ? $"{failed.Count} view(s) couldn't be updated. Expand for details." : null, failed);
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
}

/// <summary>Filter Manager ▸ Find Filters: shows which of the active view's filters affect a clicked element.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class FindFiltersCommand : IExternalCommand
{
    private const string Title = "Find Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        try
        {
            var source = FilterCommandHelper.FilterSourceOf(view);
            var applied = FilterTools.SafeFilters(source).Select(doc.GetElement).OfType<FilterElement>().ToList();
            if (applied.Count == 0)
            {
                TaskDialog.Show(Title, $"{FilterTools.ViewLabel(view)} has no filters.");
                return Result.Cancelled;
            }

            Element? element = uiDoc.Selection.GetElementIds().Count == 1
                ? doc.GetElement(uiDoc.Selection.GetElementIds().First())
                : null;
            element ??= doc.GetElement(uiDoc.Selection.PickObject(ObjectType.Element, "Find Filters: click an element (Esc to cancel)"));
            if (element is null) return Result.Cancelled;

            var matching = applied.Where(f => FilterTools.Matches(element, f)).ToList();
            var elementLabel = $"{element.Category?.Name ?? "Element"}: {element.Name} (ID {element.Id.Value})";
            if (matching.Count == 0)
            {
                FilterCommandHelper.Report(Title, "None of this view's filters affect the element.", elementLabel,
                    applied.Select(f => $"{f.Name} ({FilterTools.KindLabel(f)})"));
                return Result.Succeeded;
            }

            var locked = FilterTools.EditBlockReason(view);
            var rows = matching.Select(f => new FilterRow(source, f, source.Id == view.Id ? locked : null)).ToList();
            var hint = source.Id == view.Id
                ? $"{elementLabel} in {FilterTools.ViewLabel(view)}. Where filters overlap, their order in Visibility/Graphics decides which wins."
                : $"{elementLabel}. This view's filters come from its template, {source.Name}; changes here change the template.";
            var window = new FilterRowsWindow(Title, $"{matching.Count} filter(s) affect this element", hint,
                rows, showViewColumn: false, showFilterColumn: true, FilterCommandHelper.OverridesEditor(doc));
            if (FilterCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;

            FilterCommandHelper.ApplyRows(doc, window.ChangedRows, Title, "Find Filters: Edit");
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
}

/// <summary>Filter Manager ▸ Purge Filters: deletes unused, disabled and zero-target filters.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class PurgeFiltersCommand : IExternalCommand
{
    private const string Title = "Purge Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;

        try
        {
            var filters = FilterTools.AllFilters(doc);
            var usage = FilterTools.Usage(FilterTools.FilterableViews(doc));

            var unused = new HashSet<long>();
            var disabled = new HashSet<long>();
            var empty = new HashSet<long>();
            var reasons = new Dictionary<long, List<string>>();

            foreach (var filter in filters)
            {
                var why = new List<string>();
                if (!usage.TryGetValue(filter.Id, out var views))
                {
                    unused.Add(filter.Id.Value);
                    why.Add("not used in any view");
                }
                else if (views.All(v => !FilterTools.IsEnabled(v, filter.Id)))
                {
                    disabled.Add(filter.Id.Value);
                    why.Add($"turned off in all {views.Count} view(s) that use it");
                }

                if (FilterTools.Matching(doc, filter, null).Count == 0)
                {
                    empty.Add(filter.Id.Value);
                    why.Add("no elements match it");
                }
                if (why.Count > 0) reasons[filter.Id.Value] = why;
            }

            var candidates = filters.Where(f => reasons.ContainsKey(f.Id.Value)).ToList();
            if (candidates.Count == 0)
            {
                FilterCommandHelper.Report(Title, "Nothing to purge.",
                    "Every filter is used, turned on somewhere and matches at least one element.");
                return Result.Succeeded;
            }

            var groups = new List<PickGroup>
            {
                new("All candidates", null),
                new("Not used in any view", unused.Cast<object>()),
                new("Turned off everywhere", disabled.Cast<object>()),
                new("No matching elements", empty.Cast<object>()),
            };
            var chosen = FilterCommandHelper.PickFilters(commandData.Application, Title, "Purge Filters",
                "Tick the filters to delete. Unused filters are ticked for you. A deleted filter is removed from every view and template.",
                candidates, true, "Delete",
                f => $"{f.Name}  ·  {string.Join("; ", reasons[f.Id.Value])}",
                groups, f => unused.Contains(f.Id.Value));
            if (chosen is null || chosen.Count == 0) return Result.Cancelled;

            var confirm = new TaskDialog(Title)
            {
                MainInstruction = chosen.Count == 1 ? "Delete 1 filter?" : $"Delete {chosen.Count} filters?",
                MainContent = "They're removed from every view and view template that uses them. Undo (Ctrl+Z) brings them back.",
                CommonButtons = TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No,
                DefaultButton = TaskDialogResult.No,
            };
            if (confirm.Show() != TaskDialogResult.Yes) return Result.Cancelled;

            using (var t = new Transaction(doc, "Purge Filters"))
            {
                t.Start();
                doc.Delete(chosen.Select(f => f.Id).ToList());
                t.Commit();
            }

            FilterCommandHelper.Report(Title, chosen.Count == 1 ? "Deleted 1 filter." : $"Deleted {chosen.Count} filters.");
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Filter Manager ▸ Replace Filters: swaps one filter for another across views and templates.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class ReplaceFiltersCommand : IExternalCommand
{
    private const string Title = "Replace Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        var app = commandData.Application;

        try
        {
            var filters = FilterTools.AllFilters(doc);
            var usage = FilterTools.Usage(FilterTools.FilterableViews(doc));
            var used = filters.Where(f => usage.ContainsKey(f.Id)).ToList();
            if (used.Count == 0 || filters.Count < 2)
            {
                TaskDialog.Show(Title, "There's nothing to replace: the project needs a filter that's used in a view, and another filter to put in its place.");
                return Result.Cancelled;
            }

            var oldPick = FilterCommandHelper.PickFilters(app, Title, "Replace Filters: which filter goes?",
                "Pick the filter to replace.", used, false, "Next",
                f => $"{f.Name}  ·  used in {usage[f.Id].Count} view(s)");
            if (oldPick is not { Count: 1 }) return Result.Cancelled;
            var oldFilter = oldPick[0];

            var newPick = FilterCommandHelper.PickFilters(app, Title, "Replace Filters: replace it with?",
                $"Pick the filter that takes the place of {oldFilter.Name}.",
                filters.Where(f => f.Id != oldFilter.Id), false, "Next");
            if (newPick is not { Count: 1 }) return Result.Cancelled;
            var newFilter = newPick[0];

            var views = usage[oldFilter.Id];
            var locked = views.Where(v => FilterTools.EditBlockReason(v) is not null).ToList();
            var open = views.Except(locked).ToList();
            if (open.Count == 0)
            {
                FilterCommandHelper.Report(Title, "None of the views using this filter can be changed.",
                    "Their filters are controlled by view templates. Replace the filter in the templates instead.",
                    locked.Select(v => $"{FilterTools.ViewLabel(v)}: {FilterTools.EditBlockReason(v)}"));
                return Result.Cancelled;
            }

            var items = open.Select(v => new PickItem(FilterTools.ViewLabel(v), v.Id.Value) { IsChecked = true }).ToList();
            var viewPicker = new ListPickerWindow(Title, "Replace Filters: in which views?",
                locked.Count > 0
                    ? $"{locked.Count} view(s) whose filters come from a view template aren't listed; their templates are, if they use the filter."
                    : "Untick any views and templates to leave unchanged.",
                items, true, "Next", "views", FilterCommandHelper.ViewGroups(open), "Show:");
            if (FilterCommandHelper.ShowOwned(viewPicker, app) != true || viewPicker.CheckedValues.Count == 0)
                return Result.Cancelled;
            var chosenViews = viewPicker.CheckedValues.Select(v => doc.GetElement(new ElementId((long)v))).OfType<View>().ToList();

            int mode = FilterCommandHelper.Choose(Title, $"Replace {oldFilter.Name} with {newFilter.Name} in {chosenViews.Count} view(s)?",
                "Keep the settings", "The new filter takes the old one's overrides, visibility and on/off state.",
                "Use default settings", "The new filter is added on, visible, with no overrides.",
                "Delete the old filter if no view uses it any more", out bool deleteOld);
            if (mode == 0) return Result.Cancelled;

            var failed = new List<string>();
            int replaced = 0;
            bool deleted = false;
            using (var t = new Transaction(doc, "Replace Filters"))
            {
                t.Start();
                foreach (var view in chosenViews)
                {
                    try
                    {
                        if (mode == 1)
                            FilterTools.Apply(view, newFilter.Id, view.GetFilterOverrides(oldFilter.Id),
                                view.GetFilterVisibility(oldFilter.Id), FilterTools.IsEnabled(view, oldFilter.Id));
                        else
                            FilterTools.Apply(view, newFilter.Id, new OverrideGraphicSettings(), true, true);
                        view.RemoveFilter(oldFilter.Id);
                        replaced++;
                    }
                    catch (Exception ex)
                    {
                        failed.Add($"{FilterTools.ViewLabel(view)}: {ex.Message}");
                    }
                }

                if (deleteOld && !FilterTools.Usage(FilterTools.FilterableViews(doc)).ContainsKey(oldFilter.Id))
                {
                    doc.Delete(oldFilter.Id);
                    deleted = true;
                }
                t.Commit();
            }

            var notes = new List<string> { "The new filter is added at the bottom of each view's filter list." };
            if (deleteOld) notes.Add(deleted ? "The old filter was deleted." : "The old filter is still used elsewhere, so it was kept.");
            FilterCommandHelper.Report(Title,
                replaced == 1 ? "Replaced the filter in 1 view." : $"Replaced the filter in {replaced} views.",
                string.Join(" ", notes) + (failed.Count > 0 ? $" {failed.Count} view(s) couldn't be changed; expand for details." : string.Empty),
                failed);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Filter Manager ▸ Filter Targets: shows every view and template that uses a filter, to review or change it there.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class FilterTargetsCommand : IExternalCommand
{
    private const string Title = "Filter Targets";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;

        try
        {
            var filters = FilterTools.AllFilters(doc);
            if (filters.Count == 0)
            {
                TaskDialog.Show(Title, "The project has no view filters.");
                return Result.Cancelled;
            }
            var usage = FilterTools.Usage(FilterTools.FilterableViews(doc));

            var pick = FilterCommandHelper.PickFilters(commandData.Application, Title, "Filter Targets",
                "Pick a filter to see every view and view template that uses it.", filters, false, "Show",
                f => $"{f.Name}  ·  {(usage.TryGetValue(f.Id, out var v) ? $"used in {v.Count} view(s)" : "not used")}");
            if (pick is not { Count: 1 }) return Result.Cancelled;
            var filter = pick[0];

            if (!usage.TryGetValue(filter.Id, out var views))
            {
                FilterCommandHelper.Report(Title, $"{filter.Name} isn't used in any view or view template.",
                    "Purge Filters can delete it, or Copy Filters can add it to views.");
                return Result.Succeeded;
            }

            var rows = views.Select(v => new FilterRow(v, filter, FilterTools.EditBlockReason(v))).ToList();
            var window = new FilterRowsWindow(Title, filter.Name,
                $"{FilterTools.KindLabel(filter)} used in {views.Count} view(s) and template(s). Select rows to edit overrides or remove the filter from them.",
                rows, showViewColumn: true, showFilterColumn: false, FilterCommandHelper.OverridesEditor(doc));
            if (FilterCommandHelper.ShowOwned(window, commandData.Application) != true) return Result.Cancelled;

            FilterCommandHelper.ApplyRows(doc, window.ChangedRows, Title, "Filter Targets: Edit");
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

/// <summary>Filter Manager ▸ Bulk Rename: renames many filters with find and replace, prefix and suffix.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class BulkRenameFiltersCommand : IExternalCommand
{
    private const string Title = "Bulk Rename Filters";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;

        try
        {
            var filters = FilterTools.AllFilters(doc);
            if (filters.Count == 0)
            {
                TaskDialog.Show(Title, "The project has no view filters.");
                return Result.Cancelled;
            }

            var window = new RenameFiltersWindow(filters.Select(f => new RenameRow(f.Id.Value, f.Name)).ToList());
            if (FilterCommandHelper.ShowOwned(window, commandData.Application) != true || window.Renames.Count == 0)
                return Result.Cancelled;

            var failed = new List<string>();
            using (var t = new Transaction(doc, "Bulk Rename Filters"))
            {
                t.Start();

                // Two passes, so names can be swapped between filters.
                var targets = window.Renames
                    .Select(r => (Filter: doc.GetElement(new ElementId(r.Id)) as FilterElement, r.NewName))
                    .Where(r => r.Filter is not null)
                    .ToList();
                foreach (var (filter, _) in targets)
                    filter!.Name = $"~rename {Guid.NewGuid():N}";
                foreach (var (filter, newName) in targets)
                {
                    try
                    {
                        filter!.Name = newName;
                    }
                    catch (Exception ex)
                    {
                        failed.Add($"{newName}: {ex.Message}");
                    }
                }

                if (failed.Count > 0)
                {
                    t.RollBack();
                    FilterCommandHelper.Report(Title, "Nothing was renamed.",
                        "Revit refused some of the names. Expand for details.", failed);
                    return Result.Failed;
                }
                t.Commit();
            }

            FilterCommandHelper.Report(Title, window.Renames.Count == 1 ? "Renamed 1 filter." : $"Renamed {window.Renames.Count} filters.");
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
/// Filter Manager ▸ Quick Filters: a one-rule filter built on the fly to
/// select, isolate or colour elements in the active view, or saved as a
/// real filter.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class QuickFiltersCommand : IExternalCommand
{
    private const string Title = "Quick Filters";

    /// <summary>Name of the filter Colour in View creates and reuses.</summary>
    public const string TemporaryName = "Quick Filter (temporary)";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = FilterCommandHelper.ProjectDocument(commandData, Title);
        if (uiDoc is null) return Result.Cancelled;
        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        try
        {
            var source = new QuickFilterSource(doc, view);
            if (source.Categories.Count == 0)
            {
                TaskDialog.Show(Title, "The active view shows no elements in categories that filters can use.");
                return Result.Cancelled;
            }

            var selectedCats = uiDoc.Selection.GetElementIds()
                .Select(doc.GetElement)
                .Where(e => e?.Category is not null)
                .Select(e => e!.Category.Id.Value)
                .ToHashSet();
            var categories = source.Categories
                .Select(c => new QuickCategory(c.Id.Value, c.Name, c.Count, selectedCats.Contains(c.Id.Value)))
                .ToList();

            var window = new QuickFilterWindow(categories, source, NextFilterName(doc));
            if (FilterCommandHelper.ShowOwned(window, commandData.Application) != true || window.Request is not { } request)
                return Result.Cancelled;

            return Run(uiDoc, source, request);
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    private static Result Run(UIDocument uiDoc, QuickFilterSource source, QuickRequest request)
    {
        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        if (request.Action == QuickAction.RemoveTemporary)
        {
            var temp = FindByName(doc, TemporaryName);
            if (temp is null)
            {
                FilterCommandHelper.Report(Title, "There's no temporary quick filter to remove.");
                return Result.Succeeded;
            }
            using var t = new Transaction(doc, "Remove Quick Filter");
            t.Start();
            doc.Delete(temp.Id);
            t.Commit();
            FilterCommandHelper.Report(Title, "Removed the temporary quick filter from the project.");
            return Result.Succeeded;
        }

        var categories = request.CategoryIds.Select(id => new ElementId(id)).ToList();
        var (filter, _) = source.BuildFilter(request);

        switch (request.Action)
        {
            case QuickAction.Select:
            {
                var ids = source.Matching(categories, filter);
                uiDoc.Selection.SetElementIds(ids);
                FilterCommandHelper.Report(Title, ids.Count == 0 ? "No elements in the view match." : ids.Count == 1 ? "Selected 1 element." : $"Selected {ids.Count} elements.");
                return Result.Succeeded;
            }

            case QuickAction.Isolate:
            {
                var ids = source.Matching(categories, filter);
                if (ids.Count == 0)
                {
                    FilterCommandHelper.Report(Title, "No elements in the view match, so nothing was isolated.");
                    return Result.Succeeded;
                }
                using var t = new Transaction(doc, "Quick Filter Isolate");
                t.Start();
                view.IsolateElementsTemporary(ids);
                t.Commit();
                FilterCommandHelper.Report(Title, $"Isolated {ids.Count} element(s).",
                    "This is a temporary isolate: use Reset Temporary Hide/Isolate on the view control bar to show everything again.");
                return Result.Succeeded;
            }

            case QuickAction.Colour:
            {
                using var t = new Transaction(doc, "Quick Filter Colour");
                t.Start();
                var temp = FindByName(doc, TemporaryName) as ParameterFilterElement;
                if (temp is null)
                {
                    temp = filter is null
                        ? ParameterFilterElement.Create(doc, TemporaryName, categories)
                        : ParameterFilterElement.Create(doc, TemporaryName, categories, filter);
                }
                else
                {
                    temp.SetCategories(categories);
                    if (filter is null) temp.ClearRules();
                    else temp.SetElementFilter(filter);
                }

                var solid = FilterTools.SolidFillId(doc);
                var overrides = new OverrideGraphicSettings()
                    .SetProjectionLineColor(request.Color)
                    .SetCutLineColor(request.Color);
                if (solid != ElementId.InvalidElementId)
                {
                    overrides.SetSurfaceForegroundPatternId(solid).SetSurfaceForegroundPatternColor(request.Color);
                    overrides.SetCutForegroundPatternId(solid).SetCutForegroundPatternColor(request.Color);
                }
                FilterTools.Apply(view, temp.Id, overrides, true, true);
                t.Commit();
                FilterCommandHelper.Report(Title, "Coloured the matching elements in the active view.",
                    $"This uses a filter named \"{TemporaryName}\", reused the next time you colour. Use Save as Filter to keep the rule, " +
                    "or Remove Temporary Filter to delete it.");
                return Result.Succeeded;
            }

            case QuickAction.Save:
            {
                using var t = new Transaction(doc, "Save Quick Filter");
                t.Start();
                var saved = filter is null
                    ? ParameterFilterElement.Create(doc, request.SaveName, categories)
                    : ParameterFilterElement.Create(doc, request.SaveName, categories, filter);
                bool applied = false;
                if (request.ApplyToView && FilterTools.EditBlockReason(view) is null)
                {
                    view.AddFilter(saved.Id);
                    applied = true;
                }
                t.Commit();
                FilterCommandHelper.Report(Title, $"Saved the filter \"{request.SaveName}\".",
                    applied ? "It was added to the active view with no overrides; set them in Visibility/Graphics or with Filter Targets."
                    : request.ApplyToView ? $"It wasn't added to the active view: {FilterTools.EditBlockReason(view)}." : null);
                return Result.Succeeded;
            }
        }
        return Result.Cancelled;
    }

    private static FilterElement? FindByName(Document doc, string name)
        => FilterTools.AllFilters(doc).FirstOrDefault(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));

    private static string NextFilterName(Document doc)
    {
        for (int i = 1; ; i++)
        {
            var name = $"Quick Filter {i}";
            if (FilterElement.IsNameUnique(doc, name)) return name;
        }
    }
}

/// <summary>The model side of Quick Filters: categories, parameters, values and the rule.</summary>
internal sealed class QuickFilterSource : IQuickFilterSource
{
    private const int SampleSize = 60;
    private const int ValueScanLimit = 3000;

    private readonly Document _doc;
    private readonly View _view;
    private readonly Dictionary<long, ForgeTypeId?> _specs = new();
    private readonly Dictionary<long, Dictionary<string, ElementId>> _refs = new();

    public QuickFilterSource(Document doc, View view)
    {
        _doc = doc;
        _view = view;

        var filterable = ParameterFilterUtilities.GetAllFilterableCategories().ToHashSet();
        Categories = new FilteredElementCollector(doc, view.Id)
            .WhereElementIsNotElementType()
            .Where(e => e.Category is not null && filterable.Contains(e.Category.Id))
            .GroupBy(e => e.Category.Id)
            .Select(g => (Id: g.Key, Name: g.First().Category.Name, Count: g.Count()))
            .OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public List<(ElementId Id, string Name, int Count)> Categories { get; }

    public IReadOnlyList<QuickParam> Parameters(IReadOnlyList<long> categoryIds)
    {
        var cats = categoryIds.Select(id => new ElementId(id)).ToList();
        var samples = Elements(cats).Take(SampleSize).ToList();
        var typeSamples = samples.Select(e => _doc.GetElement(e.GetTypeId())).Where(t => t is not null).Distinct().ToList();

        var result = new List<QuickParam>();
        foreach (var id in ParameterFilterUtilities.GetFilterableParametersInCommon(_doc, cats))
        {
            var parameter = samples.Concat(typeSamples).Select(e => Find(e!, id)).FirstOrDefault(p => p is not null);
            if (parameter is null) continue;  // no element in the view has it

            var spec = SafeSpec(parameter);
            _specs[id.Value] = spec;
            var kind = parameter.StorageType switch
            {
                StorageType.String => QuickParamKind.Text,
                StorageType.Double => QuickParamKind.Number,
                StorageType.Integer => spec == SpecTypeId.Boolean.YesNo ? QuickParamKind.YesNo : QuickParamKind.Integer,
                StorageType.ElementId => QuickParamKind.ElementRef,
                _ => QuickParamKind.None,
            };
            if (kind == QuickParamKind.None) continue;
            result.Add(new QuickParam(id.Value, Name(id), kind));
        }
        return result.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public IReadOnlyList<string> Values(IReadOnlyList<long> categoryIds, QuickParam parameter)
    {
        var id = new ElementId(parameter.Id);
        var cats = categoryIds.Select(c => new ElementId(c)).ToList();
        var values = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        var refs = new Dictionary<string, ElementId>(StringComparer.CurrentCultureIgnoreCase);
        var seenTypes = new HashSet<ElementId>();

        foreach (var element in Elements(cats).Take(ValueScanLimit))
        {
            Add(Find(element, id));
            var typeId = element.GetTypeId();
            if (typeId != ElementId.InvalidElementId && seenTypes.Add(typeId) && _doc.GetElement(typeId) is { } type)
                Add(Find(type, id));
            if (values.Count >= 300) break;
        }

        if (parameter.Kind == QuickParamKind.ElementRef) _refs[parameter.Id] = refs;
        return values.OrderBy(v => v, StringComparer.CurrentCultureIgnoreCase).ToList();

        void Add(Parameter? p)
        {
            if (p is null || !p.HasValue) return;
            string? text = p.StorageType switch
            {
                StorageType.String => p.AsString(),
                StorageType.Integer when parameter.Kind == QuickParamKind.YesNo => p.AsInteger() == 1 ? "Yes" : "No",
                StorageType.Integer => p.AsInteger().ToString(),
                _ => p.AsValueString(),
            };
            if (string.IsNullOrEmpty(text)) return;
            values.Add(text);
            if (p.StorageType == StorageType.ElementId) refs.TryAdd(text, p.AsElementId());
        }
    }

    public string? Validate(QuickRequest request)
    {
        if (request.CategoryIds.Count == 0) return "Tick at least one category.";

        var (filter, problem) = BuildFilter(request);
        if (problem is not null) return problem;

        if (request.Action is QuickAction.Save or QuickAction.Colour && filter is not null)
        {
            var cats = request.CategoryIds.Select(id => new ElementId(id)).ToHashSet();
            if (!ParameterFilterElement.ElementFilterIsAcceptableForParameterFilterElement(_doc, cats, filter))
                return "Revit can't save this rule as a filter for these categories.";
        }

        if (request.Action == QuickAction.Save)
        {
            if (FilterTools.NameProblem(request.SaveName) is { } nameProblem) return "Filter name: " + nameProblem + ".";
            if (!FilterElement.IsNameUnique(_doc, request.SaveName)) return "A filter with that name already exists.";
        }

        if (request.Action == QuickAction.Colour && FilterTools.EditBlockReason(_view) is { } blocked)
            return $"Can't colour in this view: {blocked}.";
        if (request.Action == QuickAction.Isolate && _view.IsTemplate)
            return "Open a view to isolate elements in.";
        return null;
    }

    /// <summary>The element filter for the request's rule (null for no rule), or a reason it can't be built.</summary>
    public (ElementFilter? Filter, string? Problem) BuildFilter(QuickRequest request)
    {
        var parameter = request.Parameter;
        if (parameter.Kind == QuickParamKind.None) return (null, null);

        var id = new ElementId(parameter.Id);
        var text = request.Value;

        FilterRule? rule;
        string? problem = null;
        switch (request.Op)
        {
            case QuickOp.HasValue:
                rule = ParameterFilterRuleFactory.CreateHasValueParameterRule(id);
                break;
            case QuickOp.HasNoValue:
                rule = ParameterFilterRuleFactory.CreateHasNoValueParameterRule(id);
                break;
            default:
                (rule, problem) = parameter.Kind switch
                {
                    QuickParamKind.Text => TextRule(id, request.Op, text),
                    QuickParamKind.Number => NumberRule(id, request.Op, text),
                    QuickParamKind.Integer => IntegerRule(id, request.Op, text),
                    QuickParamKind.YesNo => YesNoRule(id, request.Op, text),
                    _ => RefRule(id, parameter.Id, request.Op, text),
                };
                break;
        }

        return rule is null ? (null, problem ?? "Enter a value.") : (new ElementParameterFilter(rule), null);
    }

    public List<ElementId> Matching(IList<ElementId> categories, ElementFilter? filter)
    {
        var collector = new FilteredElementCollector(_doc, _view.Id)
            .WhereElementIsNotElementType()
            .WherePasses(new ElementMulticategoryFilter(categories));
        if (filter is not null) collector = collector.WherePasses(filter);
        return collector.ToElementIds().ToList();
    }

    private static (FilterRule?, string?) TextRule(ElementId id, QuickOp op, string text)
    {
        if (text.Length == 0 && op is not (QuickOp.Equals or QuickOp.NotEquals)) return (null, "Enter some text.");
        FilterRule? rule = op switch
        {
            QuickOp.Equals => ParameterFilterRuleFactory.CreateEqualsRule(id, text),
            QuickOp.NotEquals => ParameterFilterRuleFactory.CreateNotEqualsRule(id, text),
            QuickOp.Contains => ParameterFilterRuleFactory.CreateContainsRule(id, text),
            QuickOp.NotContains => ParameterFilterRuleFactory.CreateNotContainsRule(id, text),
            QuickOp.BeginsWith => ParameterFilterRuleFactory.CreateBeginsWithRule(id, text),
            QuickOp.NotBeginsWith => ParameterFilterRuleFactory.CreateNotBeginsWithRule(id, text),
            QuickOp.EndsWith => ParameterFilterRuleFactory.CreateEndsWithRule(id, text),
            QuickOp.NotEndsWith => ParameterFilterRuleFactory.CreateNotEndsWithRule(id, text),
            _ => null,
        };
        return (rule, rule is null ? "That condition doesn't apply to text." : null);
    }

    private (FilterRule?, string?) NumberRule(ElementId id, QuickOp op, string text)
    {
        _specs.TryGetValue(id.Value, out var spec);
        double value;
        bool measurable = spec is not null && UnitUtils.IsMeasurableSpec(spec);
        if (measurable)
        {
            if (!UnitFormatUtils.TryParse(_doc.GetUnits(), spec, text, out value))
                return (null, "Enter a number in project units, for example 3000 or 3000 mm.");
        }
        else if (!double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.CurrentCulture, out value))
        {
            return (null, "Enter a number.");
        }

        double epsilon = measurable ? 1e-4 : 1e-6;
        FilterRule? rule = op switch
        {
            QuickOp.Equals => ParameterFilterRuleFactory.CreateEqualsRule(id, value, epsilon),
            QuickOp.NotEquals => ParameterFilterRuleFactory.CreateNotEqualsRule(id, value, epsilon),
            QuickOp.Greater => ParameterFilterRuleFactory.CreateGreaterRule(id, value, epsilon),
            QuickOp.GreaterOrEqual => ParameterFilterRuleFactory.CreateGreaterOrEqualRule(id, value, epsilon),
            QuickOp.Less => ParameterFilterRuleFactory.CreateLessRule(id, value, epsilon),
            QuickOp.LessOrEqual => ParameterFilterRuleFactory.CreateLessOrEqualRule(id, value, epsilon),
            _ => null,
        };
        return (rule, rule is null ? "That condition doesn't apply to numbers." : null);
    }

    private static (FilterRule?, string?) IntegerRule(ElementId id, QuickOp op, string text)
    {
        if (!int.TryParse(text, out int value)) return (null, "Enter a whole number.");
        FilterRule? rule = op switch
        {
            QuickOp.Equals => ParameterFilterRuleFactory.CreateEqualsRule(id, value),
            QuickOp.NotEquals => ParameterFilterRuleFactory.CreateNotEqualsRule(id, value),
            QuickOp.Greater => ParameterFilterRuleFactory.CreateGreaterRule(id, value),
            QuickOp.GreaterOrEqual => ParameterFilterRuleFactory.CreateGreaterOrEqualRule(id, value),
            QuickOp.Less => ParameterFilterRuleFactory.CreateLessRule(id, value),
            QuickOp.LessOrEqual => ParameterFilterRuleFactory.CreateLessOrEqualRule(id, value),
            _ => null,
        };
        return (rule, rule is null ? "That condition doesn't apply to whole numbers." : null);
    }

    private static (FilterRule?, string?) YesNoRule(ElementId id, QuickOp op, string text)
    {
        int? value = text.Trim().ToLowerInvariant() switch
        {
            "yes" or "1" or "true" => 1,
            "no" or "0" or "false" => 0,
            _ => null,
        };
        if (value is null) return (null, "Enter Yes or No.");
        return op == QuickOp.NotEquals
            ? (ParameterFilterRuleFactory.CreateNotEqualsRule(id, value.Value), null)
            : (ParameterFilterRuleFactory.CreateEqualsRule(id, value.Value), null);
    }

    private (FilterRule?, string?) RefRule(ElementId id, long paramId, QuickOp op, string text)
    {
        if (!_refs.TryGetValue(paramId, out var map) || !map.TryGetValue(text, out var target))
            return (null, "Pick a value from the list.");
        return op == QuickOp.NotEquals
            ? (ParameterFilterRuleFactory.CreateNotEqualsRule(id, target), null)
            : (ParameterFilterRuleFactory.CreateEqualsRule(id, target), null);
    }

    private IEnumerable<Element> Elements(IList<ElementId> categories)
        => categories.Count == 0
            ? []
            : new FilteredElementCollector(_doc, _view.Id)
                .WhereElementIsNotElementType()
                .WherePasses(new ElementMulticategoryFilter(categories));

    private string Name(ElementId id)
    {
        if (id.Value < 0)
        {
            try
            {
                return LabelUtils.GetLabelFor((BuiltInParameter)id.Value);
            }
            catch
            {
                return ((BuiltInParameter)id.Value).ToString();
            }
        }
        return _doc.GetElement(id)?.Name ?? $"Parameter {id.Value}";
    }

    private static Parameter? Find(Element element, ElementId id)
    {
        if (id.Value < 0) return element.get_Parameter((BuiltInParameter)id.Value);
        foreach (Parameter p in element.Parameters)
        {
            if (p.Id == id) return p;
        }
        return null;
    }

    private static ForgeTypeId? SafeSpec(Parameter parameter)
    {
        try
        {
            return parameter.Definition.GetDataType();
        }
        catch
        {
            return null;
        }
    }
}
