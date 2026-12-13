using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using RevCode.UI;
using System.IO;
using System.Windows.Interop;

namespace RevCode.Commands;

[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
public class ShowScriptsGalleryCommand : IExternalCommand
{
    public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
    {
        try
        {
            var uiApp = commandData.Application;
            App.InitializeEditorPage(uiApp);

            var window = new ScriptsGalleryWindow(uiApp);
            if (uiApp.MainWindowHandle != IntPtr.Zero)
                new WindowInteropHelper(window).Owner = uiApp.MainWindowHandle;
            window.ShowDialog();

            // Run picked in the gallery: the window is closed now, so the script
            // runs here, inside this command, where the Revit API is available.
            if (window.ScriptToRun is { } path)
                RunScript(uiApp, path);

            return Result.Succeeded;
        }
        catch (Exception ex)
        {
            message = ex.Message;
            return Result.Failed;
        }
    }

    private static void RunScript(UIApplication uiApp, string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        string result;
        bool ok;
        try
        {
            result = new Services.CodeCompiler().CompileAndExecute(File.ReadAllText(path), uiApp);
            ok = true;
        }
        catch (Exception ex)
        {
            result = ex.Message;
            ok = false;
        }

        // Long output goes under "Show details" so the dialog stays on screen.
        const int Shown = 2000;
        var dialog = new TaskDialog("RevCode — " + name)
        {
            MainInstruction = ok ? $"{name} ran" : $"{name} failed",
            MainContent = result.Length > Shown ? result[..Shown] + "\n…" : result,
            MainIcon = ok ? TaskDialogIcon.TaskDialogIconInformation : TaskDialogIcon.TaskDialogIconWarning,
        };
        if (result.Length > Shown) dialog.ExpandedContent = result;
        dialog.Show();
    }
}
