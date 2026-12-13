using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevCode.Elements;
using RevCode.UI.Elements;
using System.Text;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>
/// Elements ▸ Columns Splitter: splits vertical architectural and structural
/// columns by levels, picked points or reference planes, optionally leaving a
/// gap above and below each cut.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class ColumnsSplitterCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SplitterRunner.Run(commandData, ColumnSplitter.Instance, ref message);
}

/// <summary>
/// Elements ▸ Walls Splitter: splits vertical basic walls by height at levels,
/// picked points or reference planes, optionally leaving a gap above and
/// below each cut.
/// </summary>
[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class WallsSplitterCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        => SplitterRunner.Run(commandData, WallSplitter.Instance, ref message);
}

/// <summary>The flow shared by the column and wall splitters.</summary>
internal static class SplitterRunner
{
    public static Result Run(ExternalCommandData commandData, ISplitKind kind, ref string message)
    {
        var uiApp = commandData.Application;
        var uiDoc = uiApp.ActiveUIDocument;
        if (uiDoc is null || uiDoc.Document.IsFamilyDocument)
        {
            TaskDialog.Show(kind.Title, $"Open a project first. {kind.Title} works in projects, not in the Family Editor.");
            return Result.Cancelled;
        }

        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        try
        {
            // ── 1. The elements ─────────────────────────────────────────────
            var targets = uiDoc.Selection.GetElementIds()
                .Select(doc.GetElement)
                .Where(e => e is not null && kind.IsCandidate(e))
                .ToList();

            if (targets.Count == 0)
            {
                var picked = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new KindFilter(kind),
                    $"{kind.Title}: select the {kind.Plural} to split, then click Finish");
                targets = picked.Select(r => doc.GetElement(r)).Where(e => e is not null).ToList();
                if (targets.Count == 0) return Result.Cancelled;
            }

            var skipped = new List<string>();
            var splittable = new List<(Element Element, (double Base, double Top) Extent)>();
            foreach (var target in targets)
            {
                var reason = kind.CannotSplitReason(target);
                if (reason is null && kind.GetExtent(target) is { } extent) splittable.Add((target, extent));
                else skipped.Add($"{Describe(target)}: {reason ?? "its base or top couldn't be read"}");
            }

            if (splittable.Count == 0)
            {
                ShowReport(kind, $"None of the selected {kind.Plural} can be split.", 0, 0, skipped, []);
                return Result.Cancelled;
            }

            // ── 2. Options ──────────────────────────────────────────────────
            var units = doc.GetUnits();
            string Format(double feet) => UnitFormatUtils.Format(units, SpecTypeId.Length, feet, false);

            var levels = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(l => l.ProjectElevation)
                .ToList();
            if (levels.Count == 0)
            {
                TaskDialog.Show(kind.Title, "The project has no levels.");
                return Result.Cancelled;
            }

            var levelChoices = new List<LevelChoice>();
            foreach (var level in levels)
            {
                double z = level.ProjectElevation;
                int crossing = splittable.Count(c => z > c.Extent.Base + SplitMath.MinimumPieceLength
                                                     && z < c.Extent.Top - SplitMath.MinimumPieceLength);
                if (crossing == 0) continue;
                var which = crossing == splittable.Count ? $"all {kind.Plural}" : $"{crossing} of {splittable.Count} {kind.Plural}";
                levelChoices.Add(new LevelChoice(level.Id.Value, level.Name, $"   {Format(level.Elevation)} · {which}"));
            }

            bool pointsAllowed = view is View3D
                                 || view.ViewType is ViewType.Elevation or ViewType.Section or ViewType.Detail;

            var settings = SplitterSettings.Load(kind.SettingsFile);
            var window = new SplitterWindow(
                kind,
                settings,
                Summarize(kind, splittable.Count, skipped.Count),
                levelChoices,
                pointsAllowed,
                Format,
                text => UnitFormatUtils.TryParse(units, SpecTypeId.Length, text ?? string.Empty, out double value) ? value : null);
            if (uiApp.MainWindowHandle != IntPtr.Zero)
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
            if (window.ShowDialog() != true)
                return Result.Cancelled;
            settings.Save(kind.SettingsFile);

            // ── 3. Where to cut each element ────────────────────────────────
            var cutsById = new Dictionary<ElementId, List<double>>();
            foreach (var (target, _) in splittable) cutsById[target.Id] = new List<double>();

            switch (settings.Method)
            {
                case SplitMethod.Levels:
                {
                    var chosen = window.CheckedLevelIds.ToHashSet();
                    var zs = levels.Where(l => chosen.Contains(l.Id.Value)).Select(l => l.ProjectElevation).ToList();
                    foreach (var list in cutsById.Values) list.AddRange(zs);
                    break;
                }

                case SplitMethod.Points:
                {
                    var points = uiDoc.Selection.PickObjects(
                        ObjectType.PointOnElement,
                        new IdFilter(cutsById.Keys),
                        $"{kind.Title}: click points on the selected {kind.Plural} where they should be cut, then click Finish");
                    foreach (var reference in points)
                    {
                        if (reference.GlobalPoint is { } point && cutsById.TryGetValue(reference.ElementId, out var list))
                            list.Add(point.Z);
                    }
                    break;
                }

                case SplitMethod.ReferencePlanes:
                {
                    var picked = uiDoc.Selection.PickObjects(
                        ObjectType.Element,
                        new PlaneFilter(),
                        $"{kind.Title}: pick horizontal or sloped reference planes to cut at, then click Finish");
                    var planes = picked.Select(r => doc.GetElement(r)).OfType<ReferencePlane>().ToList();
                    foreach (var (target, _) in splittable)
                    {
                        var at = kind.PlanePoint(target);
                        foreach (var plane in planes)
                        {
                            if (SplitMath.PlaneElevationAt(plane, at) is { } z)
                                cutsById[target.Id].Add(z);
                        }
                    }
                    break;
                }
            }

            // ── 4. Split ────────────────────────────────────────────────────
            var allPieces = new List<ElementId>();
            var notes = new List<string>();
            int splitCount = 0;

            using (var transaction = new Transaction(doc, kind.TransactionName))
            {
                var options = transaction.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(new WarningSwallower());
                transaction.SetFailureHandlingOptions(options);
                transaction.Start();

                foreach (var (target, extent) in splittable)
                {
                    var label = Describe(target);
                    var (cuts, problem) = SplitMath.PlanCuts(
                        extent, cutsById[target.Id], settings.UpperGapFeet, settings.LowerGapFeet);
                    if (cuts is null)
                    {
                        // With Points, an element nobody clicked on is simply left out.
                        if (!(settings.Method == SplitMethod.Points && cutsById[target.Id].Count == 0))
                            skipped.Add($"{label}: {problem}");
                        continue;
                    }

                    using var sub = new SubTransaction(doc);
                    sub.Start();
                    var itemNotes = new List<string>();
                    try
                    {
                        var pieces = kind.Split(target, cuts, settings.UpperGapFeet, settings.LowerGapFeet, levels, itemNotes);
                        sub.Commit();
                        allPieces.AddRange(pieces);
                        notes.AddRange(itemNotes);
                        splitCount++;
                    }
                    catch (Exception ex) when (ex is not Autodesk.Revit.Exceptions.OperationCanceledException)
                    {
                        sub.RollBack();
                        skipped.Add($"{label}: {ex.Message}");
                    }
                }

                if (splitCount == 0)
                {
                    transaction.RollBack();
                    ShowReport(kind, $"No {kind.Plural} were split.", 0, 0, skipped, []);
                    return Result.Cancelled;
                }

                if (transaction.Commit() != TransactionStatus.Committed)
                {
                    TaskDialog.Show(kind.Title, "Revit didn't accept the split, so nothing was changed.");
                    return Result.Cancelled;
                }
            }

            var stillThere = allPieces.Where(id => doc.GetElement(id) is not null).ToList();
            uiDoc.Selection.SetElementIds(stillThere);
            ShowReport(kind, null, splitCount, stillThere.Count, skipped, notes);
            return Result.Succeeded;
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

    private static string Summarize(ISplitKind kind, int splittable, int skipped)
    {
        var text = splittable == 1 ? $"1 {kind.Singular} selected" : $"{splittable} {kind.Plural} selected";
        if (skipped > 0)
            text += skipped == 1 ? " (1 more can't be split)" : $" ({skipped} more can't be split)";
        return text;
    }

    private static string Describe(Element element)
        => element is FamilyInstance instance
            ? $"{instance.Symbol?.FamilyName}: {instance.Name} (ID {instance.Id.Value})"
            : $"{element.Name} (ID {element.Id.Value})";

    private static void ShowReport(
        ISplitKind kind, string? headline, int split, int pieces, IReadOnlyList<string> skipped, IReadOnlyList<string> notes)
    {
        var dialog = new TaskDialog(kind.Title)
        {
            MainInstruction = headline
                ?? (split == 1
                    ? $"Split 1 {kind.Singular} into {pieces} pieces."
                    : $"Split {split} {kind.Plural} into {pieces} pieces."),
        };

        var content = new List<string>();
        if (headline is null)
            content.Add("The pieces are selected. Undo (Ctrl+Z) reverses the whole split.");
        if (skipped.Count > 0)
            content.Add((skipped.Count == 1 ? $"1 {kind.Singular} was skipped." : $"{skipped.Count} {kind.Plural} were skipped.")
                        + " Expand for details.");
        if (notes.Count > 0)
            content.Add(notes.Count == 1 ? "1 note to check. Expand for details." : $"{notes.Count} notes to check. Expand for details.");
        dialog.MainContent = string.Join("\n\n", content);

        var sb = new StringBuilder();
        if (skipped.Count > 0)
        {
            sb.AppendLine("Skipped:");
            foreach (var line in skipped.Take(15)) sb.AppendLine("• " + line);
            if (skipped.Count > 15) sb.AppendLine($"…and {skipped.Count - 15} more.");
        }
        if (notes.Count > 0)
        {
            if (sb.Length > 0) sb.AppendLine();
            sb.AppendLine("To check:");
            foreach (var line in notes.Take(15)) sb.AppendLine("• " + line);
            if (notes.Count > 15) sb.AppendLine($"…and {notes.Count - 15} more.");
        }
        if (sb.Length > 0) dialog.ExpandedContent = sb.ToString();
        dialog.Show();
    }

    private sealed class KindFilter(ISplitKind kind) : ISelectionFilter
    {
        public bool AllowElement(Element elem) => kind.IsCandidate(elem);
        public bool AllowReference(Reference reference, XYZ position) => false;
    }

    private sealed class IdFilter(IEnumerable<ElementId> ids) : ISelectionFilter
    {
        private readonly HashSet<ElementId> _ids = ids.ToHashSet();
        public bool AllowElement(Element elem) => _ids.Contains(elem.Id);
        public bool AllowReference(Reference reference, XYZ position) => _ids.Contains(reference.ElementId);
    }

    private sealed class PlaneFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem) => SplitMath.IsCuttingPlane(elem);
        public bool AllowReference(Reference reference, XYZ position) => false;
    }

    /// <summary>Hides warnings (such as pieces briefly overlapping) so the split isn't interrupted.</summary>
    private sealed class WarningSwallower : IFailuresPreprocessor
    {
        public FailureProcessingResult PreprocessFailures(FailuresAccessor failuresAccessor)
        {
            foreach (var failure in failuresAccessor.GetFailureMessages())
            {
                if (failure.GetSeverity() == FailureSeverity.Warning)
                    failuresAccessor.DeleteWarning(failure);
            }
            return FailureProcessingResult.Continue;
        }
    }
}
