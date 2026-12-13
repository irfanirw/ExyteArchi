using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Linq;

public static class GeneratedCommand
{
    public static string Execute(UIApplication uiApp)
    {
        Document doc = uiApp.ActiveUIDocument.Document;

        var levels = new FilteredElementCollector(doc)
            .OfClass(typeof(Level))
            .Cast<Level>()
            .OrderBy(l => l.Elevation)
            .Select(l => $"{l.Name}: {UnitFormatUtils.Format(doc.GetUnits(), SpecTypeId.Length, l.Elevation, false)}");

        return "Levels:\n" + string.Join("\n", levels);
    }
}
