using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevCode.ViewTools;

namespace RevCode.Commands;

/// <summary>
/// View ▸ Zoom Selected to Fit: zooms the active view to the current
/// selection, including elements Tab-selected inside linked models.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class ZoomSelectedCommand : IExternalCommand
{
    private const string Title = "Zoom Selected to Fit";

    /// <summary>Space around the selection, as a share of its size on each side.</summary>
    private const double MarginRatio = 0.1;

    /// <summary>Smallest margin, in feet, so a single small element isn't filled edge to edge.</summary>
    private const double MinimumMargin = 1.0;

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiDoc = commandData.Application.ActiveUIDocument;
        if (uiDoc is null)
        {
            TaskDialog.Show(Title, "Open a project first.");
            return Result.Cancelled;
        }

        var view = uiDoc.ActiveView;
        var uiView = uiDoc.GetOpenUIViews().FirstOrDefault(v => v.ViewId == view.Id);
        if (uiView is null || view is ViewSchedule || view.ViewType is ViewType.ProjectBrowser or ViewType.SystemBrowser)
        {
            TaskDialog.Show(Title, "Switch to a plan, section, elevation, 3D view or sheet, then try again.");
            return Result.Cancelled;
        }

        try
        {
            var items = SectionBoxBuilder.FromSelection(uiDoc);
            if (items.Count == 0)
            {
                TaskDialog.Show(Title,
                    "Select one or more elements first. Press Tab to select an element inside a linked model.");
                return Result.Cancelled;
            }

            double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
            int found = 0;

            foreach (var item in items)
            {
                if (item.Element is View) continue;  // views picked in the Project Browser

                // Annotation belongs to one view: measure it there. Model elements: in the model.
                var box = !item.IsLinked && item.Element.OwnerViewId != ElementId.InvalidElementId
                    ? item.Element.get_BoundingBox(view)
                    : item.Element.get_BoundingBox(null);
                if (box is null) continue;

                foreach (var x in new[] { box.Min.X, box.Max.X })
                foreach (var y in new[] { box.Min.Y, box.Max.Y })
                foreach (var z in new[] { box.Min.Z, box.Max.Z })
                {
                    var p = item.ToHost.OfPoint(box.Transform.OfPoint(new XYZ(x, y, z)));
                    if (!double.IsFinite(p.X) || !double.IsFinite(p.Y) || !double.IsFinite(p.Z)) continue;
                    minX = Math.Min(minX, p.X); minY = Math.Min(minY, p.Y); minZ = Math.Min(minZ, p.Z);
                    maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y); maxZ = Math.Max(maxZ, p.Z);
                }
                found++;
            }

            if (found == 0)
            {
                TaskDialog.Show(Title, "The selected items have no extents to zoom to.");
                return Result.Cancelled;
            }

            double margin = Math.Max(MinimumMargin,
                MarginRatio * Math.Max(maxX - minX, Math.Max(maxY - minY, maxZ - minZ)));
            var min = new XYZ(minX - margin, minY - margin, minZ - margin);
            var max = new XYZ(maxX + margin, maxY + margin, maxZ + margin);

            uiView.ZoomAndCenterRectangle(min, max);
            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}
