using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;

namespace RevCode.Commands;

[Transaction(TransactionMode.ReadOnly)]
[Regeneration(RegenerationOption.Manual)]
public class ReloadScriptsCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            var listing = App.ReloadScripts();
            int count = listing.Files.Length;
            var folder = App.Gallery.Current;

            TaskDialog.Show("RevCode — Scripts Gallery",
                !listing.Reachable
                    ? $"The gallery folder can't be opened:\n{folder}\n\nCheck the network connection, or choose another folder in Manage Gallery."
                : count == 0
                    ? $"No scripts found in:\n{folder}\n\nUse '⭐ Gallery' in the code editor to save a script."
                    : $"{count} script{(count == 1 ? "" : "s")} loaded from:\n{folder}");

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }
}
