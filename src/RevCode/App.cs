using Autodesk.Revit.UI;
using RevCode.Core;
using RevCode.UI;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;



namespace RevCode;

public class App : IExternalApplication
{
    internal static ExternalEvent? ExternalEvent { get; private set; }
    internal static CodeExecutionHandler? ExecutionHandler { get; private set; }

    /// <summary>The folder the gallery scripts (.cs files) are read from; the user can change it.</summary>
    internal static Services.GalleryFolder Gallery { get; } =
        new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RevCode"));

    /// <summary>Raised when the gallery requests a script to be loaded into the editor.</summary>
    internal static event Action<string>? ScriptLoadRequested;

    /// <summary>A script asked for before the editor existed; the editor takes it when it opens.</summary>
    private static string? _pendingScript;

    /// <summary>
    /// Load script content into the code editor pane. If the editor hasn't been
    /// opened yet this session, the script waits until it is.
    /// </summary>
    internal static void RequestLoadScript(string code)
    {
        var handlers = ScriptLoadRequested;
        if (handlers is null) _pendingScript = code;
        else handlers(code);
    }

    /// <summary>The script waiting for the editor, if any; cleared once taken.</summary>
    internal static string? TakePendingScript()
    {
        var code = _pendingScript;
        _pendingScript = null;
        return code;
    }

    // Register before any Roslyn types are resolved so that the CLR does not
    // load our bundled copies when Dynamo may already have loaded its own.
    static App()
    {
        AppDomain.CurrentDomain.AssemblyResolve += ResolveRoslynAssembly;
    }

    private static Assembly? ResolveRoslynAssembly(object? sender, ResolveEventArgs args)
    {
        var name = new AssemblyName(args.Name).Name;
        if (name == null ||
            (!name.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal) &&
             !name.Equals("ICSharpCode.AvalonEdit", StringComparison.OrdinalIgnoreCase)))
            return null;

        // Prefer whatever version is already loaded in the process (e.g. Dynamo's copy)
        var loaded = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(a =>
            {
                try { return string.Equals(new AssemblyName(a.FullName!).Name, name, StringComparison.OrdinalIgnoreCase); }
                catch { return false; }
            });
        if (loaded != null)
            return loaded;

        // Fall back to our bundled copy in the libs/ sub-folder
        var dir = Path.GetDirectoryName(typeof(App).Assembly.Location)!;
        var libPath = Path.Combine(dir, "libs", name + ".dll");
        return File.Exists(libPath) ? Assembly.LoadFrom(libPath) : null;
    }

    internal static readonly DockablePaneId EditorPaneId = new(new Guid("B7D4E2A1-C3F5-4A89-9D1E-FA6078BBCCDD"));
    private static LazyEditorPaneProvider? _lazyProvider;

    public Result OnStartup(UIControlledApplication application)
    {
        ExecutionHandler = new CodeExecutionHandler();
        ExternalEvent = ExternalEvent.Create(ExecutionHandler);

        EnsureDefaultScripts();

        // Register a lightweight provider — CodeEditorPage (which loads AvalonEdit)
        // is created lazily the first time the pane is shown, not at Revit startup.
        // This ensures AvalonEdit is never loaded into the Default AssemblyLoadContext
        // before Dynamo has a chance to load its own copy.
        _lazyProvider = new LazyEditorPaneProvider();
        application.RegisterDockablePane(EditorPaneId, "RevCode - C# Editor", _lazyProvider);

        CreateRibbonUI(application);

        return Result.Succeeded;
    }

    internal static void InitializeEditorPage(UIApplication uiApp)
    {
        _lazyProvider?.SetUiApp(uiApp);
    }

    /// <summary>
    /// Puts the samples in the user's own folder. A folder the user chose may be
    /// shared with colleagues, so nothing is ever copied there.
    /// </summary>
    private static void EnsureDefaultScripts()
    {
        Directory.CreateDirectory(Gallery.Default);

        string assemblyDir = Path.GetDirectoryName(typeof(App).Assembly.Location)!;
        string defaultScriptsDir = Path.Combine(assemblyDir, "DefaultScripts");
        if (!Directory.Exists(defaultScriptsDir)) return;

        foreach (var file in Directory.GetFiles(defaultScriptsDir, "*.cs", SearchOption.TopDirectoryOnly))
        {
            string name = Path.GetFileName(file);
            string target = Path.Combine(Gallery.Default, name);
            try
            {
                if (!File.Exists(target))
                    File.Copy(file, target);
                else if (OutdatedDefaultScripts.TryGetValue(name, out var oldHash) && ContentHash(target) == oldHash)
                    File.Copy(file, target, overwrite: true);   // an untouched copy of an old sample: update it
            }
            catch
            {
                // A script that can't be copied must not stop Revit from starting.
            }
        }
    }

    /// <summary>
    /// Sample scripts that were fixed after they first shipped, with the content
    /// hash of the old version. A user's copy is replaced only while it is still
    /// exactly that old version, so scripts the user has edited are never touched.
    /// </summary>
    private static readonly Dictionary<string, string> OutdatedDefaultScripts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["01_Selection_GetSelectedElements.cs"] = "1d2fbdca2a1cf014566f8be9a79bf72b6e1d267ea286e861acb1e63a395386e3",
        ["03_Views_ListViews.cs"] = "9869aa122514fe3029b1124ed5d088d5d48d1bbea8813c849220e2b5bc7d6c65",
        ["04_Selection_SelectByCategory.cs"] = "36dc7c089fa927fb314747bd804ba506040636c23413133cc88393af8619d3fe",
        ["05_Levels_ListLevels.cs"] = "21e7934be514c29330f037269fd2f6b8bf2a96e568375c368c3ddb3d27c5e6f4",
        ["06_Parameters_ListElementParameters.cs"] = "fdb465bd5cdba0d669265839e003d18ccc531cd8f5cd9177056a2314614684cd",
        ["07_Views_ListSheets.cs"] = "8c998cd3699c3a4f4d70294ed252a00384e3dd5e3189cfc7d97e939e11b1fbe9",
        ["08_Document_FindWarnings.cs"] = "6b965c58e822d54479afd50940138872e94e388ac1ab80d4e9d1b49edd34e755",
        ["10_Walls_CombineTwoStackingWall.cs"] = "4491e63b0e39775e8d029805bfafd5950dd879f86bdf0f10f7cfd14568212cb5",
        ["18_Wall_SplitByIntersectingLevels.cs"] = "a5af89d305581bdcd9f0b69f1430193691ddd53f5e3d0d33d9a8f9cf6bac13c3",
    };

    /// <summary>SHA-256 of a text file, ignoring line endings and a byte-order mark.</summary>
    private static string ContentHash(string path)
    {
        var bytes = File.ReadAllBytes(path);
        int start = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
        var text = bytes.Skip(start).Where(b => b != (byte)'\r').ToArray();
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(text)).ToLowerInvariant();
    }

    public Result OnShutdown(UIControlledApplication application)
    {
        ExternalEvent?.Dispose();
        return Result.Succeeded;
    }

    private static RibbonPanel GetOrCreateRibbonPanel(UIControlledApplication application, string tabName, string panelName)
    {
        var existing = application.GetRibbonPanels(tabName)
            .FirstOrDefault(p => string.Equals(p.Name, panelName, StringComparison.Ordinal));
        return existing ?? application.CreateRibbonPanel(tabName, panelName);
    }

    private void CreateRibbonUI(UIControlledApplication application)
    {
        string tabName = "ExyteArchi";

        try
        {
            application.CreateRibbonTab(tabName);
        }
        catch
        {
            // Tab may already exist (shared with other add-ins)
        }

        var panel = GetOrCreateRibbonPanel(application, tabName, "Code Editor");

        string assemblyPath = Assembly.GetExecutingAssembly().Location;

        var buttonData = new PushButtonData(
            "RevCodeEditor",
            "RevCode",
            assemblyPath,
            "RevCode.Commands.ShowEditorCommand")
        {
            ToolTip = "Open C# code editor for Revit API automation",
            LongDescription = "Write and execute C# code directly against the Revit API. Ideal for quick scripts, testing API calls, and automation tasks.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.codeeditor32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.codeeditor16.png")
        };

        panel.AddItem(buttonData);

        // ---- Scripts Gallery panel ----
        try
        {
            CreateScriptsGalleryPanel(application, tabName, assemblyPath);
        }
        catch (Exception ex)
        {
            // Surface the failure as a Revit task dialog so it is not swallowed silently
            TaskDialog.Show("RevCode – Gallery Setup Error",
                $"The Scripts Gallery panel could not be created.\n\n{ex.Message}\n\nThe Code Editor is still available.");
        }

        // ---- View panel ----
        try
        {
            CreateViewPanel(application, tabName, assemblyPath);
        }
        catch (Exception ex)
        {
            TaskDialog.Show("ExyteArchi – View Setup Error",
                $"The View panel could not be created.\n\n{ex.Message}");
        }

        // ---- Elements panel ----
        try
        {
            CreateElementsPanel(application, tabName, assemblyPath);
        }
        catch (Exception ex)
        {
            TaskDialog.Show("ExyteArchi – Elements Setup Error",
                $"The Elements panel could not be created.\n\n{ex.Message}");
        }

        // ---- Sheets panel ----
        try
        {
            CreateSheetsPanel(application, tabName, assemblyPath);
        }
        catch (Exception ex)
        {
            TaskDialog.Show("ExyteArchi – Sheets Setup Error",
                $"The Sheets panel could not be created.\n\n{ex.Message}");
        }
    }

    // ── View panel ────────────────────────────────────────────────────────────

    private static void CreateViewPanel(UIControlledApplication application, string tabName, string assemblyPath)
    {
        var viewPanel = GetOrCreateRibbonPanel(application, tabName, "View");

        viewPanel.AddItem(new PushButtonData(
            "ExyteArchiSectionBox",
            "Section Box",
            assemblyPath,
            "RevCode.Commands.SectionBoxCommand")
        {
            ToolTip = "Open a 3D view with a section box around the selected elements, including elements in linked models",
            LongDescription = "Select elements in any view (press Tab to select inside a linked model), then click Section Box. " +
                              "Choose the 3D view to use and the buffer around the selection. A single wall, beam, duct, pipe, " +
                              "grid, scope box or view gives a box aligned with it; levels set the height; a section, elevation " +
                              "or callout marker on its own gives a box from that view's extents.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.sectionbox32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.sectionbox16.png"),
        });

        viewPanel.AddStackedItems(
            new PushButtonData("ExyteArchiQuickSectionBox", "Quick Section Box", assemblyPath,
                               "RevCode.Commands.QuickSectionBoxCommand")
            {
                ToolTip = "Section Box without the options dialog, using the settings you chose last time",
                Image = LoadEmbeddedImage("RevCode.Resources.quicksectionbox16.png"),
            },
            new PushButtonData("ExyteArchiToggleSectionBox", "Toggle Section Box", assemblyPath,
                               "RevCode.Commands.ToggleSectionBoxCommand")
            {
                ToolTip = "Switch the active 3D view between its section box and the full model",
                Image = LoadEmbeddedImage("RevCode.Resources.togglesectionbox16.png"),
            });

        viewPanel.AddItem(new PushButtonData(
            "ExyteArchiZoomSelected",
            "Zoom Selected\nto Fit",
            assemblyPath,
            "RevCode.Commands.ZoomSelectedCommand")
        {
            ToolTip = "Zoom the active view to the selected elements",
            LongDescription = "Works in plans, sections, elevations, 3D views and sheets, and with elements " +
                              "selected inside linked models (press Tab to select them).",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.zoomselected32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.zoomselected16.png"),
        });

        // Filter Manager: one pulldown with the view filter tools.
        if (viewPanel.AddItem(new PulldownButtonData("ExyteArchiFilterManager", "Filter\nManager")
            {
                ToolTip = "Tools for view filters: select, copy, find, purge, replace, review, quick filters and bulk rename",
                LargeImage = LoadEmbeddedImage("RevCode.Resources.filtermanager32.png"),
                Image = LoadEmbeddedImage("RevCode.Resources.filtermanager16.png"),
            }) is PulldownButton filterMenu)
        {
            (string Name, string Text, string Command, string Icon, string Tip)[] tools =
            [
                ("SelectByFilters", "Select By Filters", "SelectByFiltersCommand", "filterselect",
                    "Select the elements that pass chosen filters, in the active view or the whole project"),
                ("CopyFilters", "Copy Filters", "CopyFiltersCommand", "filtercopy",
                    "Copy filters and their overrides from the active view to other views and view templates (append or replace)"),
                ("FindFilters", "Find Filters", "FindFiltersCommand", "filterfind",
                    "Click an element to see which of the view's filters affect it, and change their overrides"),
                ("PurgeFilters", "Purge Filters", "PurgeFiltersCommand", "filterpurge",
                    "Delete filters that are unused, turned off everywhere, or match no elements"),
                ("ReplaceFilters", "Replace Filters", "ReplaceFiltersCommand", "filterreplace",
                    "Swap one filter for another across views and view templates"),
                ("FilterTargets", "Filter Targets", "FilterTargetsCommand", "filtertargets",
                    "See every view and view template that uses a filter, and change or remove it there"),
                ("QuickFilters", "Quick Filters", "QuickFiltersCommand", "filterquick",
                    "Build a one-rule filter on the fly to select, isolate or colour elements, then save it if you want to keep it"),
                ("BulkRenameFilters", "Bulk Rename", "BulkRenameFiltersCommand", "filterrename",
                    "Rename many filters at once with find and replace, prefix and suffix"),
            ];
            foreach (var tool in tools)
            {
                filterMenu.AddPushButton(new PushButtonData(
                    "ExyteArchi" + tool.Name, tool.Text, assemblyPath, "RevCode.Commands." + tool.Command)
                {
                    ToolTip = tool.Tip,
                    LargeImage = LoadEmbeddedImage($"RevCode.Resources.{tool.Icon}32.png"),
                    Image = LoadEmbeddedImage($"RevCode.Resources.{tool.Icon}16.png"),
                });
            }
        }
    }

    // ── Elements panel ────────────────────────────────────────────────────────

    private static void CreateElementsPanel(UIControlledApplication application, string tabName, string assemblyPath)
    {
        var elementsPanel = GetOrCreateRibbonPanel(application, tabName, "Elements");

        elementsPanel.AddItem(new PushButtonData(
            "ExyteArchiCulprit",
            "Culprit",
            assemblyPath,
            "RevCode.Commands.CulpritCommand")
        {
            ToolTip = "Click an element to see who created it, who owns it now, and its element ID",
            LongDescription = "Works for elements in this model and in linked models; for a linked element the " +
                              "linked file name is shown too. Creator and owner come from worksharing, so they " +
                              "are only available in workshared models.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.culprit32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.culprit16.png"),
        });

        elementsPanel.AddItem(new PushButtonData(
            "ExyteArchiColumnsSplitter",
            "Columns\nSplitter",
            assemblyPath,
            "RevCode.Commands.ColumnsSplitterCommand")
        {
            ToolTip = "Split vertical columns by levels, picked points or reference planes",
            LongDescription = "Works on architectural and structural columns. Select the columns first (or pick them " +
                              "when asked), choose how to split them, and optionally leave a gap above and below each " +
                              "cut. Each piece keeps the column's type and parameters.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.columnssplitter32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.columnssplitter16.png"),
        });

        elementsPanel.AddItem(new PushButtonData(
            "ExyteArchiWallsSplitter",
            "Walls\nSplitter",
            assemblyPath,
            "RevCode.Commands.WallsSplitterCommand")
        {
            ToolTip = "Split walls by height at levels, picked points or reference planes",
            LongDescription = "Works on vertical basic walls. Select the walls first (or pick them when asked), choose " +
                              "how to split them, and optionally leave a gap above and below each cut. Each piece keeps " +
                              "the wall's type and parameters; doors and windows stay in the piece that holds them.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.wallssplitter32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.wallssplitter16.png"),
        });

        // Selection Filter: one pulldown with the selection tools. A null row is a separator.
        if (elementsPanel.AddItem(new PulldownButtonData("ExyteArchiSelectionFilter", "Selection\nFilter")
            {
                ToolTip = "Filter, expand, pre-filter, save and restore selections",
                LongDescription = "Filter the selection by category, family and type, by parameter values or by warnings; " +
                                  "expand it to related elements; pick only chosen categories; and keep a saved selection " +
                                  "per model that you can restore later.",
                LargeImage = LoadEmbeddedImage("RevCode.Resources.selectionfilter32.png"),
                Image = LoadEmbeddedImage("RevCode.Resources.selectionfilter16.png"),
            }) is PulldownButton selectionMenu)
        {
            (string Name, string Text, string Command, string Icon, string Tip)?[] tools =
            [
                ("FilterSelection", "Filter Selection", "FilterSelectionCommand", "selfilter",
                    "Keep only the elements you tick in a tree of the selection by category, family and type " +
                    "(with nothing selected, the active view's elements are listed)"),
                ("FilterByParameters", "Filter by Parameters", "FilterByParametersCommand", "selparams",
                    "Select elements of the selection by their instance parameter values, as shown in the Properties palette"),
                ("FilterByWarnings", "Filter by Warnings", "FilterByWarningsCommand", "selwarnings",
                    "Group the selection by warning and keep the elements that have the warnings you tick " +
                    "(with nothing selected, every warning in the model is listed)"),
                null,
                ("ExpandSelection", "Expand Selection", "ExpandSelectionCommand", "selexpand",
                    "Add elements related to the selection: same category, family, type or workset; host, hosted, nested, " +
                    "joined, supercomponent, dependent or intersecting. Shift+click to reuse the last settings."),
                ("ExpandSelectionLast", "Expand (Last Settings)", "ExpandSelectionLastCommand", "selexpandlast",
                    "Expand the selection again with the options you chose last time, without the dialog"),
                ("PreFilterSelect", "Pre-Filter Select", "PreFilterSelectCommand", "selprefilter",
                    "Choose categories first, then click or drag a window in the view: only those categories are selected"),
                null,
                ("SaveSelection", "Save Selection", "SaveSelectionCommand", "selsave",
                    "Remember the current selection for this model, even after closing Revit"),
                ("AddToSavedSelection", "Add to Saved Selection", "AddToSavedSelectionCommand", "seladd",
                    "Add the current selection to the saved one. Shift+click to remove it instead."),
                ("RemoveFromSavedSelection", "Remove from Saved Selection", "RemoveFromSavedSelectionCommand", "selremove",
                    "Take the current selection out of the saved one"),
                ("RestoreSelection", "Restore Selection", "RestoreSelectionCommand", "selrestore",
                    "Select this model's saved selection again"),
            ];
            foreach (var entry in tools)
            {
                if (entry is not { } tool)
                {
                    selectionMenu.AddSeparator();
                    continue;
                }
                selectionMenu.AddPushButton(new PushButtonData(
                    "ExyteArchi" + tool.Name, tool.Text, assemblyPath, "RevCode.Commands." + tool.Command)
                {
                    ToolTip = tool.Tip,
                    LargeImage = LoadEmbeddedImage($"RevCode.Resources.{tool.Icon}32.png"),
                    Image = LoadEmbeddedImage($"RevCode.Resources.{tool.Icon}16.png"),
                });
            }
        }
    }

    // ── Sheets panel ──────────────────────────────────────────────────────────

    private static void CreateSheetsPanel(UIControlledApplication application, string tabName, string assemblyPath)
    {
        var sheetsPanel = GetOrCreateRibbonPanel(application, tabName, "Sheets");

        sheetsPanel.AddItem(new PushButtonData(
            "ExyteArchiAssignTitleblock",
            "Assign Titleblock\nfor Sheet Set",
            assemblyPath,
            "RevCode.Commands.AssignTitleblockCommand")
        {
            ToolTip = "Set a title block type on many sheets at once, optionally with per-sheet instance parameter values",
            LongDescription = "Pick sheets (all sheets, a print sheet set or a sheet collection), pick a title block type, " +
                              "and optionally fill in title block instance parameters per sheet in a grid that accepts " +
                              "Excel copy and paste. Each sheet is updated separately and a report lists any that failed. " +
                              "The whole change is one Undo step.",
            LargeImage = LoadEmbeddedImage("RevCode.Resources.titleblock32.png"),
            Image = LoadEmbeddedImage("RevCode.Resources.titleblock16.png"),
        });
    }

    // ── Scripts Gallery panel ─────────────────────────────────────────────────

    /// <summary>Maps ComboBoxMember.Name → file path (since Revit's ComboBoxMember has no AssociatedData).</summary>
    private static readonly Dictionary<string, string> _comboMemberPaths = new(StringComparer.Ordinal);

    /// <summary>The ribbon ComboBox used as the scripts dropdown. Kept for runtime reload.</summary>
    internal static ComboBox? ScriptsComboBox { get; private set; }

    private void CreateScriptsGalleryPanel(UIControlledApplication application, string tabName, string assemblyPath)
    {
        var galleryPanel = GetOrCreateRibbonPanel(application, tabName, "RevCode Scripts Gallery");

        // ── ComboBox: dropdown list of saved scripts ──
        var combo = (ComboBox)galleryPanel.AddItem(new ComboBoxData("RevCodeScriptsCombo"));
        combo.ToolTip = "Select a saved script to load its code into the editor";
        ScriptsComboBox = combo;
        PopulateScriptsCombo(combo);
        combo.CurrentChanged += OnScriptSelected;

        // ── Three stacked action buttons ──
        galleryPanel.AddStackedItems(
            new PushButtonData("RevCodeGalleryNew", "New Script", assemblyPath,
                               "RevCode.Commands.NewScriptCommand")
            {
                ToolTip = "Open the code editor with a blank script",
                Image = LoadEmbeddedImage("RevCode.Resources.newscript16.png"),
            },
            new PushButtonData("RevCodeGalleryReload", "Reload Scripts", assemblyPath,
                               "RevCode.Commands.ReloadScriptsCommand")
            {
                ToolTip = "Refresh the dropdown with the latest scripts from the gallery folder",
                Image = LoadEmbeddedImage("RevCode.Resources.reloadscripts16.png"),
            },
            new PushButtonData("RevCodeGalleryManage", "Manage Gallery", assemblyPath,
                               "RevCode.Commands.ShowScriptsGalleryCommand")
            {
                ToolTip = "Open Scripts Gallery to run, load, or delete saved scripts, or to choose the folder they come from",
                Image = LoadEmbeddedImage("RevCode.Resources.managegallery16.png"),
            });
    }

    /// <summary>Populates (or refreshes) the ComboBox from the gallery folder.</summary>
    internal static Services.GalleryListing PopulateScriptsCombo(ComboBox combo)
    {
        var listing = Gallery.List();
        var scripts = listing.Files;

        // Update slot map
        for (int i = 0; i < ScriptSlots.Length; i++)
            ScriptSlots[i] = i < scripts.Length ? scripts[i] : null;

        // Build set of names already in the combo so we skip duplicates
        var existingNames = new HashSet<string>(
            combo.GetItems().Select(m => m.Name), StringComparer.Ordinal);

        // Revit can't take members out of a ComboBox, so ones that aren't in the
        // gallery any more are hidden, and labelled in case Revit still shows them.
        var live = new HashSet<string>(scripts, StringComparer.OrdinalIgnoreCase);
        foreach (var member in combo.GetItems())
        {
            if (!_comboMemberPaths.TryGetValue(member.Name, out var p)) continue;
            var label = Path.GetFileNameWithoutExtension(p);
            bool isLive = live.Contains(p);
            member.ItemText = isLive ? label
                : !Gallery.Contains(p) ? $"(other folder) {label}"
                : listing.Reachable ? $"(removed) {label}"
                : $"(unavailable) {label}";
            try { member.Visible = isLive; }
            catch { /* the label still says why it's there */ }
        }

        // Add newly discovered scripts that don't yet have a member
        var trackedPaths = new HashSet<string>(_comboMemberPaths.Values, StringComparer.OrdinalIgnoreCase);
        foreach (var path in scripts.Where(p => !trackedPaths.Contains(p)))
        {
            var baseName = Path.GetFileNameWithoutExtension(path);
            var memberName = $"RCS_{baseName}";

            // Ensure unique member name (append counter if collides)
            int suffix = 0;
            while (existingNames.Contains(memberName))
                memberName = $"RCS_{baseName}_{++suffix}";

            try
            {
                combo.AddItem(new ComboBoxMemberData(memberName, baseName));
                _comboMemberPaths[memberName] = path;
                existingNames.Add(memberName);
            }
            catch { /* ignore, already added */ }
        }

        return listing;
    }

    /// <summary>Reloads the scripts ComboBox from the gallery folder and returns what was found.</summary>
    internal static Services.GalleryListing ReloadScripts()
        => ScriptsComboBox is not null ? PopulateScriptsCombo(ScriptsComboBox) : Gallery.List();

    /// <summary>Fired when the user selects an item in the scripts ComboBox.</summary>
    private static void OnScriptSelected(object? sender, EventArgs e)
    {
        if (sender is not ComboBox combo) return;
        var memberName = combo.Current?.Name;
        if (memberName is null) return;
        if (!_comboMemberPaths.TryGetValue(memberName, out var path) || !File.Exists(path)) return;

        try
        {
            var code = File.ReadAllText(path);
            RequestLoadScript(code);

            // Show the editor so the script appears straight away.
            if (e is Autodesk.Revit.UI.Events.RibbonItemEventArgs args && args.Application is { } uiApp)
            {
                InitializeEditorPage(uiApp);
                var pane = uiApp.GetDockablePane(EditorPaneId);
                if (pane != null && !pane.IsShown()) pane.Show();
            }
        }
        catch { /* silently ignore read errors */ }
    }


    /// <summary>Stores script file paths assigned to pulldown button slots at startup.</summary>
    internal static readonly string?[] ScriptSlots = new string?[12];

    /// <summary>Executes the script at the given slot index (called by RunScriptSlotNN commands).</summary>
    internal static void RunScriptAtSlot(int slot, UIApplication uiApp, Action<string, bool> callback)
    {
        var path = slot < ScriptSlots.Length ? ScriptSlots[slot] : null;
        if (path == null || !File.Exists(path))
        {
            callback("Script file not found. Reopen Revit to refresh the gallery.", false);
            return;
        }

        InitializeEditorPage(uiApp);
        var code = File.ReadAllText(path);

        var handler = ExecutionHandler;
        var externalEvent = ExternalEvent;
        if (handler == null || externalEvent == null) { callback("Execution handler not initialized.", false); return; }

        handler.SetCode(code, callback);
        externalEvent.Raise();
    }

    private static BitmapImage? LoadEmbeddedImage(string resourceName)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream == null) return null;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.StreamSource = stream;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>
/// Lightweight dockable-pane provider that defers creation of CodeEditorPage
/// (and therefore the loading of ICSharpCode.AvalonEdit.dll) until the pane
/// is first shown. This ensures AvalonEdit is never loaded into the Default
/// AssemblyLoadContext before Dynamo has a chance to load its own copy.
/// </summary>
internal class LazyEditorPaneProvider : IDockablePaneProvider
{
    private UIApplication? _pendingUiApp;
    private RevCode.UI.CodeEditorPage? _page;

    /// <summary>Called by ShowEditorCommand to pass the live UIApplication.</summary>
    internal void SetUiApp(UIApplication uiApp)
    {
        _pendingUiApp = uiApp;
        _page?.Initialize(uiApp);   // no-op if already initialized
    }

    public void SetupDockablePane(DockablePaneProviderData data)
    {
        // Revit calls this the first time the pane is displayed.
        // At this point AvalonEdit can be loaded safely (Dynamo has already
        // had its chance to register its copy via PreloadDynamoCoreDlls).
        if (_page == null)
        {
            _page = new RevCode.UI.CodeEditorPage();
            if (_pendingUiApp != null)
                _page.Initialize(_pendingUiApp);
        }

        _page.SetupDockablePane(data);
    }
}
