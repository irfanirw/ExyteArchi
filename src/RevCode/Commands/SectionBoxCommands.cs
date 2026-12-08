using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevCode.UI.ViewTools;
using RevCode.ViewTools;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>View ▸ Section Box: options dialog, then a section box around the selection.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class SectionBoxCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SectionBoxRunner.Run(commandData.Application, showOptions: true, ref message);
}

/// <summary>View ▸ Quick Section Box: same as Section Box, skipping the dialog.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class QuickSectionBoxCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SectionBoxRunner.Run(commandData.Application, showOptions: !SectionBoxSettings.Exists, ref message);
}

/// <summary>View ▸ Toggle Section Box: switch the active 3D view's section box off and back on.</summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class ToggleSectionBoxCommand : IExternalCommand
{
    /// <summary>Boxes switched off this session, per document and view.</summary>
    private static readonly Dictionary<(string Document, long View), BoundingBoxXYZ> SavedBoxes = new();

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = commandData.Application.ActiveUIDocument;
        if (uiDoc?.ActiveView is not View3D view || view.IsTemplate)
        {
            TaskDialog.Show(SectionBoxRunner.Title,
                "Open a 3D view first. Toggle Section Box switches the active 3D view between its section box and the full model.");
            return Result.Cancelled;
        }

        try
        {
            var key = (uiDoc.Document.PathName + "|" + uiDoc.Document.Title, view.Id.Value);
            using var transaction = new Transaction(uiDoc.Document, "Toggle Section Box");
            transaction.Start();
            if (view.IsSectionBoxActive)
            {
                // Remember the box so switching it back on restores the same extents.
                SavedBoxes[key] = view.GetSectionBox();
                view.IsSectionBoxActive = false;
            }
            else
            {
                view.IsSectionBoxActive = true;
                if (SavedBoxes.TryGetValue(key, out var saved))
                    view.SetSectionBox(saved);
            }
            transaction.Commit();
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}

internal static class SectionBoxRunner
{
    public const string Title = "Section Box";

    public static Result Run(UIApplication uiApp, bool showOptions, ref string message)
    {
        var uiDoc = uiApp.ActiveUIDocument;
        if (uiDoc is null || uiDoc.Document.IsFamilyDocument)
        {
            TaskDialog.Show(Title, "Open a project first. Section Box works in projects, not in the Family Editor.");
            return Result.Cancelled;
        }

        try
        {
            return RunCore(uiApp, uiDoc, showOptions);
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Cancelled;  // Esc while picking
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    private static Result RunCore(UIApplication uiApp, UIDocument uiDoc, bool showOptions)
    {
        var doc = uiDoc.Document;
        var activeView = uiDoc.ActiveView;

        // ── 1. What to box: the selection, or pick now ───────────────────────
        var items = SectionBoxBuilder.FromSelection(uiDoc);
        if (items.Count == 0)
        {
            items = AskForItems(uiDoc, activeView);
            if (items.Count == 0)
                return Result.Cancelled;
        }

        // ── 2. Options ───────────────────────────────────────────────────────
        var settings = SectionBoxSettings.Load();
        string userName = uiApp.Application.Username;
        var view3Ds = new FilteredElementCollector(doc).OfClass(typeof(View3D)).Cast<View3D>()
            .Where(v => !v.IsTemplate)
            .OrderBy(v => v.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var active3D = activeView is View3D { IsTemplate: false } a ? a : null;

        if (showOptions)
        {
            var units = doc.GetUnits();
            var window = new SectionBoxWindow(
                settings,
                SectionBoxSettings.DefaultViewName(userName),
                view3Ds.Select(v => v.Name).ToList(),
                active3D?.Name,
                Summarize(items),
                feet => UnitFormatUtils.Format(units, SpecTypeId.Length, feet, true),
                text => UnitFormatUtils.TryParse(units, SpecTypeId.Length, text ?? string.Empty, out double value) ? value : null);
            if (uiApp.MainWindowHandle != IntPtr.Zero)
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
            if (window.ShowDialog() != true)
                return Result.Cancelled;
            settings.Save();
        }

        // ── 3. Compute the box ───────────────────────────────────────────────
        var result = SectionBoxBuilder.Build(doc, items, settings.BufferFeet, settings.AlignToSingleItem);
        if (result.Box is null)
        {
            var why = result.Ignored.Count > 0
                ? "Nothing in the selection could be boxed:\n\n" + string.Join("\n", result.Ignored.Select(i => "• " + i))
                : "Nothing in the selection has 3D extents.";
            TaskDialog.Show(Title, why);
            return Result.Cancelled;
        }

        // ── 4. Apply to the 3D view ──────────────────────────────────────────
        View3D target;
        using (var transaction = new Transaction(doc, "Section Box"))
        {
            transaction.Start();
            if (settings.UseActiveView && active3D != null)
            {
                target = active3D;
            }
            else
            {
                string name = settings.ResolvedViewName(userName);
                target = view3Ds.FirstOrDefault(v => v.Name == name) ?? Create3DView(doc, name);
            }

            target.IsSectionBoxActive = true;
            target.SetSectionBox(result.Box);
            transaction.Commit();
        }

        bool switched = activeView.Id != target.Id;
        if (switched)
            uiDoc.ActiveView = target;

        ZoomTo(uiDoc, target, result.Box);

        if (switched && settings.TileWindows)
            uiApp.PostCommand(RevitCommandId.LookupPostableCommandId(PostableCommand.TileViews));

        if (result.Ignored.Count > 0)
        {
            var report = new TaskDialog(Title)
            {
                MainInstruction = $"Section box created from {result.Basis}.",
                MainContent = $"{result.Ignored.Count} selected item(s) were ignored:\n\n" +
                              string.Join("\n", result.Ignored.Take(15).Select(i => "• " + i)) +
                              (result.Ignored.Count > 15 ? $"\n… and {result.Ignored.Count - 15} more" : string.Empty),
            };
            report.Show();
        }

        return Result.Succeeded;
    }

    /// <summary>Nothing selected: pick in this model, in linked models, or use the active view.</summary>
    private static List<PickedItem> AskForItems(UIDocument uiDoc, View activeView)
    {
        var doc = uiDoc.Document;
        bool viewUsable = activeView is ViewPlan or ViewSection && !activeView.IsTemplate;

        var dialog = new TaskDialog(Title)
        {
            MainInstruction = "Nothing is selected.",
            MainContent = "Tip: select elements before starting. Press Tab to select an element inside a linked model.",
            CommonButtons = TaskDialogCommonButtons.Cancel,
        };
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink1, "Pick elements in this model",
            "Click elements, then Finish on the Options Bar.");
        dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink2, "Pick elements in linked models",
            "Click elements inside one or more linked models, then Finish.");
        if (viewUsable)
            dialog.AddCommandLink(TaskDialogCommandLinkId.CommandLink3, "Use this view's extents",
                $"Box the crop region and depth of '{activeView.Name}'.");

        var items = new List<PickedItem>();
        var seen = new HashSet<string>();
        switch (dialog.Show())
        {
            case TaskDialogResult.CommandLink1:
                foreach (var reference in uiDoc.Selection.PickObjects(ObjectType.Element, "Pick elements for the section box, then click Finish"))
                    SectionBoxBuilder.AddReference(doc, reference, items, seen);
                break;
            case TaskDialogResult.CommandLink2:
                foreach (var reference in uiDoc.Selection.PickObjects(ObjectType.LinkedElement, "Pick elements in linked models for the section box, then click Finish"))
                    SectionBoxBuilder.AddReference(doc, reference, items, seen);
                break;
            case TaskDialogResult.CommandLink3:
                items.Add(new PickedItem(activeView, doc, Transform.Identity, false));
                break;
        }
        return items;
    }

    private static string Summarize(IReadOnlyList<PickedItem> items)
    {
        int linked = items.Count(i => i.IsLinked);
        int host = items.Count - linked;
        if (items.Count == 1)
            return "Boxing " + items[0].Describe() + ".";
        return linked == 0
            ? $"Boxing {host} selected items."
            : $"Boxing {items.Count} selected items: {host} in this model, {linked} in linked models.";
    }

    private static View3D Create3DView(Document doc, string name)
    {
        var type = new FilteredElementCollector(doc).OfClass(typeof(ViewFamilyType)).Cast<ViewFamilyType>()
            .FirstOrDefault(t => t.ViewFamily == ViewFamily.ThreeDimensional)
            ?? throw new InvalidOperationException("The project has no 3D view type.");

        var view = View3D.CreateIsometric(doc, type.Id);
        try
        {
            view.Name = name;
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            throw new InvalidOperationException($"Revit refused the view name '{name}'. Choose another name in Section Box.");
        }
        return view;
    }

    private static void ZoomTo(UIDocument uiDoc, View3D view, BoundingBoxXYZ box)
    {
        var uiView = uiDoc.GetOpenUIViews().FirstOrDefault(v => v.ViewId == view.Id);
        if (uiView is null) return;

        var corners = SectionBoxBuilder.WorldCorners(box).ToList();
        var min = new XYZ(corners.Min(p => p.X), corners.Min(p => p.Y), corners.Min(p => p.Z));
        var max = new XYZ(corners.Max(p => p.X), corners.Max(p => p.Y), corners.Max(p => p.Z));
        try
        {
            uiView.ZoomAndCenterRectangle(min, max);
        }
        catch
        {
            uiView.ZoomToFit();
        }
    }
}
