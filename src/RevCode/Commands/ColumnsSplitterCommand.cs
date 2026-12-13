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
    private const string Title = "Columns Splitter";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiApp = commandData.Application;
        var uiDoc = uiApp.ActiveUIDocument;
        if (uiDoc is null || uiDoc.Document.IsFamilyDocument)
        {
            TaskDialog.Show(Title, "Open a project first. Columns Splitter works in projects, not in the Family Editor.");
            return Result.Cancelled;
        }

        var doc = uiDoc.Document;
        var view = uiDoc.ActiveView;

        try
        {
            // ── 1. The columns ──────────────────────────────────────────────
            var columns = uiDoc.Selection.GetElementIds()
                .Select(doc.GetElement)
                .Where(ColumnSplitter.IsColumn)
                .Cast<FamilyInstance>()
                .ToList();

            if (columns.Count == 0)
            {
                var picked = uiDoc.Selection.PickObjects(
                    ObjectType.Element,
                    new ColumnFilter(),
                    "Columns Splitter: select the columns to split, then click Finish");
                columns = picked.Select(r => doc.GetElement(r)).OfType<FamilyInstance>().ToList();
                if (columns.Count == 0) return Result.Cancelled;
            }

            var skipped = new List<string>();
            var splittable = new List<(FamilyInstance Column, (double Base, double Top) Extent)>();
            foreach (var column in columns)
            {
                var reason = ColumnSplitter.CannotSplitReason(column);
                if (reason is null) splittable.Add((column, ColumnSplitter.GetExtent(column)!.Value));
                else skipped.Add($"{Describe(column)}: {reason}");
            }

            if (splittable.Count == 0)
            {
                ShowReport("None of the selected columns can be split.", 0, 0, skipped);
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
                TaskDialog.Show(Title, "The project has no levels.");
                return Result.Cancelled;
            }

            var levelChoices = new List<LevelChoice>();
            foreach (var level in levels)
            {
                double z = level.ProjectElevation;
                int crossing = splittable.Count(c => z > c.Extent.Base + ColumnSplitter.MinimumPieceLength
                                                     && z < c.Extent.Top - ColumnSplitter.MinimumPieceLength);
                if (crossing == 0) continue;
                var detail = $"   {Format(level.Elevation)} · {(crossing == splittable.Count ? "all columns" : $"{crossing} of {splittable.Count} columns")}";
                levelChoices.Add(new LevelChoice(level.Id.Value, level.Name, detail));
            }

            bool pointsAllowed = view is View3D
                                 || view.ViewType is ViewType.Elevation or ViewType.Section or ViewType.Detail;

            var settings = ColumnsSplitterSettings.Load();
            var window = new ColumnsSplitterWindow(
                settings,
                Summarize(splittable.Count, skipped.Count),
                levelChoices,
                pointsAllowed,
                Format,
                text => UnitFormatUtils.TryParse(units, SpecTypeId.Length, text ?? string.Empty, out double value) ? value : null);
            if (uiApp.MainWindowHandle != IntPtr.Zero)
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
            if (window.ShowDialog() != true)
                return Result.Cancelled;
            settings.Save();

            // ── 3. Where to cut each column ─────────────────────────────────
            var cutsByColumn = new Dictionary<ElementId, List<double>>();
            foreach (var (column, _) in splittable) cutsByColumn[column.Id] = new List<double>();

            switch (settings.Method)
            {
                case SplitMethod.Levels:
                {
                    var chosen = window.CheckedLevelIds.ToHashSet();
                    var zs = levels.Where(l => chosen.Contains(l.Id.Value)).Select(l => l.ProjectElevation).ToList();
                    foreach (var list in cutsByColumn.Values) list.AddRange(zs);
                    break;
                }

                case SplitMethod.Points:
                {
                    var points = uiDoc.Selection.PickObjects(
                        ObjectType.PointOnElement,
                        new IdFilter(cutsByColumn.Keys),
                        "Columns Splitter: click points on the selected columns where they should be cut, then click Finish");
                    foreach (var reference in points)
                    {
                        if (reference.GlobalPoint is { } point && cutsByColumn.TryGetValue(reference.ElementId, out var list))
                            list.Add(point.Z);
                    }
                    break;
                }

                case SplitMethod.ReferencePlanes:
                {
                    var picked = uiDoc.Selection.PickObjects(
                        ObjectType.Element,
                        new PlaneFilter(),
                        "Columns Splitter: pick horizontal or sloped reference planes to cut at, then click Finish");
                    var planes = picked.Select(r => doc.GetElement(r)).OfType<ReferencePlane>().ToList();
                    foreach (var (column, _) in splittable)
                    {
                        var at = ((LocationPoint)column.Location).Point;
                        foreach (var plane in planes)
                        {
                            if (ColumnSplitter.PlaneElevationAt(plane, at) is { } z)
                                cutsByColumn[column.Id].Add(z);
                        }
                    }
                    break;
                }
            }

            // ── 4. Split ────────────────────────────────────────────────────
            var allPieces = new List<ElementId>();
            int splitCount = 0;

            using (var transaction = new Transaction(doc, "Split Columns"))
            {
                var options = transaction.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(new WarningSwallower());
                transaction.SetFailureHandlingOptions(options);
                transaction.Start();

                foreach (var (column, extent) in splittable)
                {
                    var label = Describe(column);
                    var (cuts, problem) = ColumnSplitter.PlanCuts(
                        extent, cutsByColumn[column.Id], settings.UpperGapFeet, settings.LowerGapFeet);
                    if (cuts is null)
                    {
                        // A column with no picked point was simply left out.
                        if (!(settings.Method == SplitMethod.Points && cutsByColumn[column.Id].Count == 0))
                            skipped.Add($"{label}: {problem}");
                        continue;
                    }

                    using var sub = new SubTransaction(doc);
                    sub.Start();
                    try
                    {
                        var pieces = ColumnSplitter.Split(column, cuts, settings.UpperGapFeet, settings.LowerGapFeet, levels);
                        sub.Commit();
                        allPieces.AddRange(pieces.Select(p => p.Id));
                        splitCount++;
                    }
                    catch (Exception ex)
                    {
                        sub.RollBack();
                        skipped.Add($"{label}: {ex.Message}");
                    }
                }

                if (splitCount == 0)
                {
                    transaction.RollBack();
                    ShowReport("No columns were split.", 0, 0, skipped);
                    return Result.Cancelled;
                }

                if (transaction.Commit() != TransactionStatus.Committed)
                {
                    TaskDialog.Show(Title, "Revit didn't accept the split, so nothing was changed.");
                    return Result.Cancelled;
                }
            }

            var stillThere = allPieces.Where(id => doc.GetElement(id) is not null).ToList();
            uiDoc.Selection.SetElementIds(stillThere);
            ShowReport(null, splitCount, stillThere.Count, skipped);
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

    private static string Summarize(int splittable, int skipped)
    {
        var text = splittable == 1 ? "1 column selected" : $"{splittable} columns selected";
        if (skipped > 0)
            text += skipped == 1 ? " (1 more can't be split)" : $" ({skipped} more can't be split)";
        return text;
    }

    private static string Describe(FamilyInstance column)
        => $"{column.Symbol?.FamilyName}: {column.Name} (ID {column.Id.Value})";

    private static void ShowReport(string? headline, int columns, int pieces, IReadOnlyList<string> skipped)
    {
        var dialog = new TaskDialog(Title)
        {
            MainInstruction = headline
                ?? (columns == 1 ? $"Split 1 column into {pieces} pieces." : $"Split {columns} columns into {pieces} pieces."),
        };

        if (headline is null)
            dialog.MainContent = "The pieces are selected. Undo (Ctrl+Z) reverses the whole split.";

        if (skipped.Count > 0)
        {
            var sb = new StringBuilder();
            foreach (var line in skipped.Take(15)) sb.AppendLine(line);
            if (skipped.Count > 15) sb.AppendLine($"…and {skipped.Count - 15} more.");
            dialog.ExpandedContent = sb.ToString();
            dialog.MainContent = (dialog.MainContent is { Length: > 0 } content ? content + "\n\n" : string.Empty)
                + (skipped.Count == 1 ? "1 column was skipped." : $"{skipped.Count} columns were skipped.")
                + " Expand for details.";
        }
        dialog.Show();
    }

    private sealed class ColumnFilter : ISelectionFilter
    {
        public bool AllowElement(Element elem) => ColumnSplitter.IsColumn(elem);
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
        public bool AllowElement(Element elem) => ColumnSplitter.IsCuttingPlane(elem);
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
