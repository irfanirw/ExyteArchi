using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Linq;

public static class GeneratedCommand
{
    public static string Execute(UIApplication uiApp)
    {
        Document doc = uiApp.ActiveUIDocument.Document;

        var walls = new FilteredElementCollector(doc)
            .OfCategory(BuiltInCategory.OST_Walls)
            .WhereElementIsNotElementType()
            .Cast<Element>()
            .Take(20)
            .Select(e => e.Id.Value + " - " + e.Name);

        return "Sample wall IDs:\n" + string.Join("\n", walls);
    }
}
