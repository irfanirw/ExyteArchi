using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using RevCode.Elements;
using RevCode.UI.Elements;
using System.Windows.Interop;

namespace RevCode.Commands;

/// <summary>
/// Elements ▸ Culprit: click an element (in this model or a linked model) to
/// see who created it, who owns it now and its element ID.
/// </summary>
[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class CulpritCommand : IExternalCommand
{
    private const string Title = "Culprit";

    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        var uiApp = commandData.Application;
        var uiDoc = uiApp.ActiveUIDocument;
        if (uiDoc is null || uiDoc.Document.IsFamilyDocument)
        {
            TaskDialog.Show(Title, "Open a project first. Culprit works in projects, not in the Family Editor.");
            return Result.Cancelled;
        }

        var doc = uiDoc.Document;
        string currentUser = uiApp.Application.Username;

        try
        {
            while (true)
            {
                // A point pick reaches into linked models: the reference then names
                // both the link instance and the element inside the linked file.
                var reference = uiDoc.Selection.PickObject(
                    ObjectType.PointOnElement,
                    "Culprit: click an element in this model or in a linked model (Esc to cancel)");

                var (element, link) = Resolve(doc, reference);
                if (element is null)
                {
                    TaskDialog.Show(Title, "Couldn't read that element. If it's in a linked model, check the link is loaded.");
                    continue;
                }

                var info = ElementCulprit.Read(element, link, currentUser);
                var window = new CulpritWindow(info);
                if (uiApp.MainWindowHandle != IntPtr.Zero)
                    new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
                window.ShowDialog();

                if (!window.PickAnother)
                    return Result.Succeeded;
            }
        }
        catch (Autodesk.Revit.Exceptions.OperationCanceledException)
        {
            return Result.Succeeded;  // Esc ends picking
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    /// <summary>The picked element and, for a linked element, its link instance.</summary>
    private static (Element? Element, RevitLinkInstance? Link) Resolve(Document doc, Reference reference)
    {
        var hostElement = doc.GetElement(reference.ElementId);

        if (reference.LinkedElementId != ElementId.InvalidElementId && hostElement is RevitLinkInstance link)
        {
            var linkDoc = link.GetLinkDocument();
            return (linkDoc?.GetElement(reference.LinkedElementId), link);
        }

        return (hostElement, null);
    }
}
