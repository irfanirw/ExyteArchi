# ExyteArchi — Revit 2025 Tools

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Revit 2025](https://img.shields.io/badge/Revit-2025-blue)](https://www.autodesk.com/products/revit/)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)

ExyteArchi is a set of **Autodesk Revit 2025** tools on its own **ExyteArchi** ribbon tab. They ship as one add-in, `ExyteArchi.dll`. The add-in is registered in Revit as **RevCode**, which is why the manifest, install folder, project and installer scripts still carry that name.

---

## 🧭 Ribbon Layout

| Panel | Icon | Button | What it does |
|---|:---:|---|---|
| **Code Editor** | <img src="src/RevCode/Resources/codeeditor32.png" width="32" height="32" alt="RevCode"> | RevCode | Opens the C# editor pane |
| **RevCode Scripts Gallery** | | Scripts dropdown | Loads the chosen saved script into the editor |
| | <img src="src/RevCode/Resources/newscript16.png" width="16" height="16" alt="New Script"> | New Script | Opens the editor with a blank script |
| | <img src="src/RevCode/Resources/reloadscripts16.png" width="16" height="16" alt="Reload Scripts"> | Reload Scripts | Refreshes the dropdown from the scripts folder |
| | <img src="src/RevCode/Resources/managegallery16.png" width="16" height="16" alt="Manage Gallery"> | Manage Gallery | Opens the Scripts Gallery to run, load or delete scripts, or choose the folder they come from |
| **View** | <img src="src/RevCode/Resources/sectionbox32.png" width="32" height="32" alt="Section Box"> | Section Box | Opens a 3D view with a section box around the selection, including linked elements |
| | <img src="src/RevCode/Resources/quicksectionbox16.png" width="16" height="16" alt="Quick Section Box"> | Quick Section Box | Section Box without the options dialog, using the last settings |
| | <img src="src/RevCode/Resources/togglesectionbox16.png" width="16" height="16" alt="Toggle Section Box"> | Toggle Section Box | Switches the active 3D view between its section box and the full model |
| | <img src="src/RevCode/Resources/zoomselected32.png" width="32" height="32" alt="Zoom Selected to Fit"> | Zoom Selected to Fit | Zooms the active view to the selected elements, including linked elements |
| | <img src="src/RevCode/Resources/filtermanager32.png" width="32" height="32" alt="Filter Manager"> | Filter Manager ▾ | Pulldown with the eight view filter tools below |
| | <img src="src/RevCode/Resources/filterselect16.png" width="16" height="16" alt="Select By Filters"> | &nbsp;&nbsp;↳ Select By Filters | Selects the elements that pass chosen filters, in the view or the whole project |
| | <img src="src/RevCode/Resources/filtercopy16.png" width="16" height="16" alt="Copy Filters"> | &nbsp;&nbsp;↳ Copy Filters | Copies filters and their settings to other views and view templates |
| | <img src="src/RevCode/Resources/filterfind16.png" width="16" height="16" alt="Find Filters"> | &nbsp;&nbsp;↳ Find Filters | Lists the view's filters that affect an element, and edits them |
| | <img src="src/RevCode/Resources/filterpurge16.png" width="16" height="16" alt="Purge Filters"> | &nbsp;&nbsp;↳ Purge Filters | Deletes unused, turned-off or empty filters |
| | <img src="src/RevCode/Resources/filterreplace16.png" width="16" height="16" alt="Replace Filters"> | &nbsp;&nbsp;↳ Replace Filters | Swaps one filter for another across views and templates |
| | <img src="src/RevCode/Resources/filtertargets16.png" width="16" height="16" alt="Filter Targets"> | &nbsp;&nbsp;↳ Filter Targets | Shows and edits every view that uses a filter |
| | <img src="src/RevCode/Resources/filterquick16.png" width="16" height="16" alt="Quick Filters"> | &nbsp;&nbsp;↳ Quick Filters | One-rule filter to select, isolate, colour or save |
| | <img src="src/RevCode/Resources/filterrename16.png" width="16" height="16" alt="Bulk Rename"> | &nbsp;&nbsp;↳ Bulk Rename | Renames many filters with find/replace, prefix and suffix |
| **Elements** | <img src="src/RevCode/Resources/culprit32.png" width="32" height="32" alt="Culprit"> | Culprit | Click an element to see who created it, who owns it now and its element ID, in this model or a linked model |
| | <img src="src/RevCode/Resources/columnssplitter32.png" width="32" height="32" alt="Columns Splitter"> | Columns Splitter | Splits vertical columns by levels, picked points or reference planes, with optional gaps at each cut |
| | <img src="src/RevCode/Resources/wallssplitter32.png" width="32" height="32" alt="Walls Splitter"> | Walls Splitter | Splits walls by height at levels, picked points or reference planes, with optional gaps at each cut |
| | <img src="src/RevCode/Resources/selectionfilter32.png" width="32" height="32" alt="Selection Filter"> | Selection Filter ▾ | Pulldown with the ten selection tools below |
| | <img src="src/RevCode/Resources/selfilter16.png" width="16" height="16" alt="Filter Selection"> | &nbsp;&nbsp;↳ Filter Selection | Keeps the elements you tick in a category ▸ family ▸ type tree |
| | <img src="src/RevCode/Resources/selparams16.png" width="16" height="16" alt="Filter by Parameters"> | &nbsp;&nbsp;↳ Filter by Parameters | Selects elements by their instance parameter values |
| | <img src="src/RevCode/Resources/selwarnings16.png" width="16" height="16" alt="Filter by Warnings"> | &nbsp;&nbsp;↳ Filter by Warnings | Groups elements by warning and selects the ones you tick |
| | <img src="src/RevCode/Resources/selexpand16.png" width="16" height="16" alt="Expand Selection"> | &nbsp;&nbsp;↳ Expand Selection | Adds related elements: same category, family, type or workset, host, hosted, nested, joined and more |
| | <img src="src/RevCode/Resources/selexpandlast16.png" width="16" height="16" alt="Expand (Last Settings)"> | &nbsp;&nbsp;↳ Expand (Last Settings) | Expands again with the last options, no dialog |
| | <img src="src/RevCode/Resources/selprefilter16.png" width="16" height="16" alt="Pre-Filter Select"> | &nbsp;&nbsp;↳ Pre-Filter Select | Choose categories, then pick or drag: only those categories are selected |
| | <img src="src/RevCode/Resources/selsave16.png" width="16" height="16" alt="Save Selection"> | &nbsp;&nbsp;↳ Save Selection | Remembers the selection for this model, across sessions |
| | <img src="src/RevCode/Resources/seladd16.png" width="16" height="16" alt="Add to Saved Selection"> | &nbsp;&nbsp;↳ Add to Saved Selection | Adds the selection to the saved one (Shift+click removes) |
| | <img src="src/RevCode/Resources/selremove16.png" width="16" height="16" alt="Remove from Saved Selection"> | &nbsp;&nbsp;↳ Remove from Saved Selection | Takes the selection out of the saved one |
| | <img src="src/RevCode/Resources/selrestore16.png" width="16" height="16" alt="Restore Selection"> | &nbsp;&nbsp;↳ Restore Selection | Selects the saved selection again |
| **Sheets** | <img src="src/RevCode/Resources/titleblock32.png" width="32" height="32" alt="Assign Titleblock for Sheet Set"> | Assign Titleblock for Sheet Set | Sets a title block type, and optionally its parameters, on many sheets at once |

The RevCode and gallery icons share one style: a dark editor window in the same colours as the code editor, with a symbol for each action. The View and Sheets tools use light icons in the style of Revit's own view and sheet tools: a blue section box cube for Section Box (with a lightning bolt for Quick, and a switch for Toggle), a dashed selection box with a magnifying glass for Zoom Selected to Fit, a grey funnel with a blue symbol for each Filter Manager tool, a person under a magnifying glass for Culprit, a column or a wall cut by a dashed line for Columns Splitter and Walls Splitter, a selection box and cursor with a blue symbol for each Selection Filter tool, and a sheet with a title block strip.

---

## ✨ RevCode Code Editor

RevCode lets you write C# against the Revit API and run it straight away inside Revit: no Visual Studio, no add-in to build, no restart. Scripts you want to keep go into a gallery you can open from the ribbon.

It uses two panels on the **ExyteArchi** tab:

| | Button | Panel | Use it to |
|:---:|---|---|---|
| <img src="src/RevCode/Resources/codeeditor32.png" width="24" height="24" alt=""> | **RevCode** | Code Editor | Show or hide the editor pane |
| | **Scripts dropdown** | RevCode Scripts Gallery | Load a saved script into the editor |
| <img src="src/RevCode/Resources/newscript16.png" width="16" height="16" alt=""> | **New Script** | RevCode Scripts Gallery | Open the editor with a blank script |
| <img src="src/RevCode/Resources/reloadscripts16.png" width="16" height="16" alt=""> | **Reload Scripts** | RevCode Scripts Gallery | Pick up scripts added to the scripts folder since Revit started |
| <img src="src/RevCode/Resources/managegallery16.png" width="16" height="16" alt=""> | **Manage Gallery** | RevCode Scripts Gallery | Search, run, load and delete saved scripts, and choose the gallery folder |

### Opening the editor

1. Click **RevCode**. The editor opens as a dockable pane, first as a tab next to the **Properties** palette.
2. Drag its tab to dock it elsewhere or float it, like any Revit pane. Click **RevCode** again to hide it.

The pane has three parts:

- **Toolbar** across the top (below).
- **Code area** with C# colouring and line numbers. Tab inserts four spaces.
- **Output** at the bottom: each run adds a timed line, ✅ with the script's result or ❌ with the error. The status bar shows *Ready*, *Executing…* or the outcome, and the cursor's line and column.

| Button | What it does |
|---|---|
| **▶ Run (F5)** | Compile and run the code. **F5** in the code area does the same |
| **📋 Paste** | Replace everything in the code area with the clipboard text |
| **⭐ Gallery** | Save the code as a script in the gallery |
| **Clear Out** | Empty the output |
| **Clear Code** | Put back the blank template and empty the output |
| **💾 Save** | Save the code to a `.cs` file anywhere |
| **📂 Load** | Open a `.cs` file into the code area |
| **↵ Wrap** | Turn word wrap on or off |

### Writing a script

The blank template is a working script:

```csharp
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public static class GeneratedCommand
{
    public static string Execute(UIApplication uiApp)
    {
        Document doc = uiApp.ActiveUIDocument.Document;

        // Write your code here

        return "Done.";
    }
}
```

**Entry point.** RevCode runs the first of these it finds:

1. `GeneratedCommand.Execute(UIApplication)`, as in the template.
2. Any `public static Execute(UIApplication)` method in a public class.
3. Any `public static Run(UIApplication)` method in a public class.

The method must be `public static` and take a `UIApplication`. A class implementing `IExternalCommand` can't be run, because RevCode has no `ExternalCommandData` to give it; the error shows how to rewrite it in the template's form.

**What you get back.** Whatever the method returns is written to the output, so return a `string` with your results (for example a list built with `StringBuilder`). A method that returns nothing shows *Command executed successfully (no output)*.

**`using` lines.** If your code has no `using` lines of its own, RevCode adds these for you:

```csharp
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;
```

If it has any `using` lines (even after a comment at the top), nothing is added: list every namespace you need yourself. A common slip is calling LINQ (`.Select`, `.Where`, `.Cast<T>()`) without `using System.Linq;`, which fails with error CS1061.

**Changing the model.** The editor doesn't open a transaction for you. Wrap anything that changes the model in your own:

```csharp
using (var t = new Transaction(doc, "My change"))
{
    t.Start();
    // change the model here
    t.Commit();
}
```

Each committed transaction is one step in Revit's Undo, under the name you give it.

**References.** Scripts can use the Revit API (`RevitAPI.dll`, `RevitAPIUI.dll`) and the .NET 8 libraries Revit has loaded. Other DLLs, such as NuGet packages, can't be added.

### Running a script

1. Open a project and click **▶ Run** or press **F5**.
2. The code is compiled in memory and run inside Revit. A progress bar shows while it runs. Only one script runs at a time; pressing Run again meanwhile does nothing.
3. The output shows the result, or the error:
   - **Compile errors** list each problem as `(line,column): error CSxxxx: message`. If RevCode added the `using` lines for you, those nine lines and a blank line come first, so subtract 10 from the line number.
   - **Runtime errors** show the exception type, message and stack trace.

You can work in Revit while the pane is open; the script runs on the model that is active when you click Run.

### Scripts Gallery

Saved scripts are plain `.cs` files in one folder: `%APPDATA%\RevCode\Scripts`, unless you choose another. The gallery is just that folder, so you can also copy scripts in or out with File Explorer.

**Choosing the folder.** In **Manage Gallery**, click **Change Folder…** and pick any folder, such as a shared network folder with your team's scripts. The gallery, the ribbon dropdown and **⭐ Gallery** in the editor all use it from then on, and RevCode remembers it for your Windows user (in `%APPDATA%\RevCode\Gallery.json`). **Use Default** goes back to your own folder.

- Only `.cs` files directly in the folder are listed, not those in subfolders.
- Changing the folder doesn't move or copy any scripts. The samples stay in the default folder.
- If the folder can't be opened, for example because the network drive is disconnected, the gallery says so and keeps your choice. Reconnect, then click **Refresh** in the gallery and **Reload Scripts** on the ribbon.
- Scripts run with full access to your model and your PC, so only use a folder whose editors you trust.

**Saving.** Click **⭐ Gallery** in the editor, type a name and click **Save**. The file name is the script's name in the gallery, so use something descriptive, like `Walls_ListByType`.

**From the ribbon:**

- **Scripts dropdown:** pick a script to load it into the editor; the scripts are listed newest first, and the editor opens if it's hidden.
- **New Script:** opens the editor with the blank template.
- **Reload Scripts:** adds scripts saved or copied into the folder since Revit started, and says how many there are. Revit can't take items out of a ribbon dropdown, so scripts that are no longer in the gallery may stay listed as *(removed)* or *(other folder)* until Revit restarts.

**Manage Gallery** opens a window listing every script, newest first, with when it was last changed and its size:

- **Search** by name.
- **▶ Run** closes the gallery and runs the script without opening it in the editor. A dialog then shows what the script returned, or the error. Because the gallery is closed first, scripts that ask you to pick elements in the view work too.
- **✏ Load** puts the script in the editor and shows the pane.
- **🗑** deletes the script file, after asking. This can't be undone, and in a shared folder it deletes the script for everyone.
- **New Script**, **Open Folder** (opens the gallery folder in File Explorer) and **Refresh** are at the top.

### Sample scripts

The installer puts these in the default gallery folder the first time, and RevCode adds any that are missing when Revit starts. Your own copies are never overwritten, so edit them freely; delete one to get the original back next time Revit starts. When a sample is corrected in a new version, your copy is updated at the next Revit start, but only if you haven't edited it.

| Area | Scripts |
|---|---|
| Getting started | `01_Selection_GetSelectedElements`, `02_Basic_GetDocumentInfo`, `03_Views_ListViews`, `04_Selection_SelectByCategory`, `05_Levels_ListLevels`, `06_Parameters_ListElementParameters`, `07_Views_ListSheets`, `08_Document_FindWarnings` |
| Walls | `10_Walls_CombineTwoStackingWall`, `18_Wall_SplitByIntersectingLevels` |
| Rooms and areas | `11_Area_ComputeTotalCurtainWallArea`, `12_Room_CUPRoomVentilationTypeAssignment`, `15_Room_ListAllRooms`, `16_Room_CheckGeometry` |
| Views and links | `13_View_FlipGridBubble`, `14_Link_GetElementIDFromLinkedModel`, `17_View_SectionBoxOnLinkedFileObject`, `21_VisibilityGraphic Batch Setting` |
| Sheets | `20_Sheets_RevisionOnSheetSet` |
| Cleanup and audit | `09_Cleanup_DuplicatedIfcParamsArea`, `19_Audit_WhoCreatedThat` |

Read a sample before running it on a real project: some of them change the model.

### How it works

- Code is compiled with **Roslyn** (Microsoft.CodeAnalysis) into a temporary assembly in memory, which is unloaded again after each run.
- It runs through Revit's `ExternalEvent`, which is the supported way for a pane to call the Revit API safely.
- RevCode loads its editor (AvalonEdit) and Roslyn only when needed, and reuses Dynamo's copies if Dynamo has already loaded them, so the two add-ins don't clash.

---

## 🗂️ Project Structure

```
├── README.md
├── LICENSE
├── Install-RevCode.ps1            # Local installer / uninstaller (uses src/RevCode/bin/Release)
├── Install-RevCode-Remote.ps1     # Remote installer (downloads this repo, runs the packaged installer)
├── RevCode_v1.0.0/                # Ready-to-install package (binaries + installer)
└── src/
    └── RevCode/
        ├── RevCode.sln
        ├── RevCode.csproj         # .NET 8.0, Roslyn; builds ExyteArchi.dll
        ├── RevCode.addin          # Revit add-in manifest
        ├── App.cs                 # Ribbon setup (ExyteArchi tab and its panels)
        ├── Commands/              # Ribbon commands
        ├── Sheets/                # Title block assignment logic
        ├── ViewTools/             # Section Box logic and settings
        ├── Elements/              # Culprit, Columns Splitter and Walls Splitter logic
        ├── Selection/             # Selection Filter trees, Expand Selection and saved selections
        ├── Filters/               # Filter Manager helpers and Quick Filters model
        ├── Core/                  # ExternalEvent execution handler
        ├── Services/              # Roslyn code compiler
        ├── UI/                    # Editor and scripts gallery
        │   ├── Sheets/            # Sheets windows (pickers, parameter grid, report)
        │   ├── ViewTools/         # Section Box options window
        │   ├── Elements/          # Culprit and splitter windows
        │   ├── Selection/         # Selection Filter tree and Expand Selection windows
        │   └── Filters/           # Filter Manager windows
        ├── Resources/             # Ribbon icons (PNG, 32 px for large buttons, 16 px for small)
        └── DefaultScripts/        # Template scripts copied to %APPDATA%\RevCode\Scripts
```

---

## 👁️ View Panel

On the **ExyteArchi** tab, the **View** panel holds the tools for looking at the model: section boxes, zooming to a selection, and managing view filters.

| | Button | Use it to |
|:---:|---|---|
| <img src="src/RevCode/Resources/sectionbox32.png" width="24" height="24" alt=""> | **Section Box** | Open a 3D view boxed around the selection, with options for the view, buffer and alignment |
| <img src="src/RevCode/Resources/quicksectionbox16.png" width="16" height="16" alt=""> | **Quick Section Box** | Do the same with your last options, without the dialog |
| <img src="src/RevCode/Resources/togglesectionbox16.png" width="16" height="16" alt=""> | **Toggle Section Box** | Switch the active 3D view between its section box and the full model |
| <img src="src/RevCode/Resources/zoomselected32.png" width="24" height="24" alt=""> | **Zoom Selected to Fit** | Zoom the active view to the selected elements, including linked ones |
| <img src="src/RevCode/Resources/filtermanager32.png" width="24" height="24" alt=""> | **Filter Manager ▾** | Select, copy, find, purge, replace, review, quick-build and rename view filters (eight tools) |

Section Box and Zoom Selected to Fit also work with elements inside linked models: press **Tab** to select one. Filter Manager works on the filters in this model.

### 📦 Section Box

Puts a section box around a selection, in a 3D view. Three buttons: **Section Box** (with options), **Quick Section Box** (last options, no dialog) and **Toggle Section Box**.

1. **Select** one or more elements in any view: plan, section, elevation or 3D. Press **Tab** to select elements inside a linked model; host and linked elements can be mixed. With nothing selected, you can pick elements in this model, pick elements in linked models, or use the active view's extents.
2. **Choose options**:
   - **3D view**: the active 3D view, or a named 3D view that is created if it doesn't exist. The default is `Section Box - <your Revit user name>`, so each team member gets their own view and its visibility settings are kept between uses.
   - **Buffer**: space added on every side, in project units (default 300 mm).
   - **Align**: one wall, beam, duct, pipe or other linear element, grid, scope box or view on its own gives a box rotated to follow it.
   - **Tile windows**: shows the original view and the 3D view side by side.
3. Revit opens the 3D view with the section box set and zooms to it. Selected items that can't be boxed are listed afterwards.

What a selection gives:

| Selected | Section box |
|---|---|
| Elements (host and/or linked) | Around all of them, plus the buffer |
| A single linear element, grid or scope box | Aligned with it |
| Levels with other elements | Stretched to reach the levels |
| One level only | The storey from that level to the next one up, across the whole model |
| Two or more levels only | Between the lowest and highest, across the whole model |
| A section, elevation or callout marker, an elevation marker with one view, or a plan/section view in the Project Browser, on its own | The view's crop region and depth (or view range, for plans) |

**Quick Section Box** skips the dialog and reuses your last settings, which are saved per Windows user in `%APPDATA%\RevCode\SectionBox.json`. The first time you use it, it shows the dialog so there are settings to reuse.

**Toggle Section Box** works on the active 3D view. It switches the box off to show the whole model, and back on with the same extents. The extents are remembered until Revit closes; after a restart, switching the box back on uses whatever Revit kept.

The section box is one step in Undo: **Ctrl+Z** puts the 3D view back as it was, and also removes the 3D view if Section Box had just created it. Otherwise a created view stays in the project and is reused next time.

#### Limitations

- Boxes only rotate about the vertical axis, as Revit's own section boxes do. A sloped element gets a box that follows its plan direction.
- A box from a section or elevation view with no far clip is made 30 ft (about 9 m) deep.
- Picking elements in linked models works in any view where the link is visible; the elements' positions come from the link's placement, so moved and rotated links are handled.
- Annotation (tags, text, dimensions) has no 3D extents and is ignored, apart from view markers, grids and levels.

### 🔎 Zoom Selected to Fit

Zooms the active view so the selected elements fill it.

1. Select one element or many: click, Ctrl+click, drag a window, or press Tab to select an element inside a linked model.
2. Click **Zoom Selected to Fit**.
3. The view zooms and centres on everything selected, with a margin of 10% of the selection's size (at least 1 ft) so nothing sits on the edge.

- **Multiple elements:** the zoom fits one box around all of them, even when they are far apart or on different levels.
- **Host and linked together:** you can mix host elements and Tab-selected linked elements in one selection. Linked elements are placed using the link's position in the host model.
- **Annotation:** tags, text, dimensions and other annotation are fitted to where they appear in the current view.
- **Views:** works in plans, sections, elevations, 3D views and sheets. Schedules and browsers aren't supported.
- **Nothing selected:** you'll see a message asking you to select something first. Views picked in the Project Browser are ignored.
- **Read-only:** it changes only the zoom, so there's nothing to undo.

### 🧰 Filter Manager

Click the **Filter Manager** arrow to open its eight tools. They work on view filters: both rule-based filters and selection filters.

Two things apply to every tool:

- **One Undo per run.** Each tool that changes the model does it in a single step, so **Ctrl+Z** reverses the whole change.
- **View templates win.** When a view's filters are controlled by its view template, they can only be changed through the template. The tools leave such views out of their lists, or show them as *Locked*, so change the template instead.

#### <img src="src/RevCode/Resources/filterselect32.png" width="24" height="24" alt=""> Select By Filters

Selects every element that passes any of the filters you choose.

1. Click **Select By Filters**.
2. Tick the filters. Use **Show** to list only the filters in the active view, and the search box to find one by name. Click **Next**.
3. Choose **In the active view** (only elements visible there) or **In the whole project**.
4. The elements are selected and a message says how many. Elements selected outside the active view still work with the Properties palette and Modify tools.

#### <img src="src/RevCode/Resources/filtercopy32.png" width="24" height="24" alt=""> Copy Filters

Copies filters from the active view to other views and view templates, along with their overrides, visibility and on/off state.

1. Open the view whose filters you want to copy, and click **Copy Filters**. If that view's filters come from its view template, they're copied from the template.
2. Tick the filters to copy (all are ticked to start). Click **Next**.
3. Tick the views and view templates to copy them to. Use **Show** to narrow the list to views, templates, or one view type such as Floor Plans. Views controlled by a template aren't listed; copy to the template instead. Click **Next**.
4. Choose how to copy:
   - **Append** adds the filters and keeps the views' other filters. A filter that's already there takes the copied settings.
   - **Replace** removes the views' current filters first, so they end up with exactly the copied ones.
5. A summary lists any view that couldn't be updated, and why.

#### <img src="src/RevCode/Resources/filterfind32.png" width="24" height="24" alt=""> Find Filters

Answers "why does this element look like that?" by listing the active view's filters that affect an element.

1. Select one element, or click **Find Filters** with nothing selected and then click the element.
2. A window lists each filter that applies to the element, with its **Enabled** and **Visible** state, its overrides, and a status.
3. Change what you need:
   - Tick or untick **Enabled** and **Visible**.
   - **Edit Overrides…** opens the overrides editor for the selected rows (see below).
   - **Clear Overrides** removes the selected rows' overrides.
   - **Remove from View** takes the selected filters out of the view.
   - **Undo Row Changes** puts the selected rows back as they were.
4. Click **Apply Changes**. Nothing changes in the model until you do.

If no filter affects the element, a message says so and lists the view's filters. When the view's filters come from its template, the window says so, and changes are made to the template.

#### <img src="src/RevCode/Resources/filterpurge32.png" width="24" height="24" alt=""> Purge Filters

Finds filters you probably don't need, and deletes the ones you choose.

1. Click **Purge Filters**. Each candidate shows why it's listed:
   - **Not used in any view**: no view or view template has it.
   - **Turned off in all the views that use it**: it's applied, but *Enable Filter* is off everywhere.
   - **No elements match it**: nothing in the whole project passes it, including elements that aren't shown in any view.
2. Unused filters are ticked for you. Use **Show** to see one group at a time, and tick or untick as needed.
3. Click **Delete** and confirm. The filters are removed from every view and template that uses them.

If every filter is in use, enabled and matches something, it says there's nothing to purge.

#### <img src="src/RevCode/Resources/filterreplace32.png" width="24" height="24" alt=""> Replace Filters

Swaps one filter for another across views and view templates, for example to move a project onto a new standard filter.

1. Click **Replace Filters** and pick the filter to replace. The list shows how many views use each filter.
2. Pick the filter to put in its place.
3. Untick any views or templates to leave unchanged (all are ticked to start). Views controlled by a template aren't listed; their template is, if it uses the filter.
4. Choose:
   - **Keep the settings**: the new filter takes the old one's overrides, visibility and on/off state.
   - **Use default settings**: the new filter is added on and visible, with no overrides.

   Tick **Delete the old filter if no view uses it any more** to tidy up as you go.
5. The new filter is added at the bottom of each view's filter list. If filters overlap, check its position in Visibility/Graphics.

#### <img src="src/RevCode/Resources/filtertargets32.png" width="24" height="24" alt=""> Filter Targets

Shows everywhere one filter is used, so you can review or change it in one place.

1. Click **Filter Targets** and pick a filter. The list shows how many views use each one.
2. A window lists every view and view template that uses it, with its **Enabled** and **Visible** state, overrides and status. Rows for views controlled by a template show *Locked* and the template's name.
3. Edit the rows the same way as in Find Filters (Enabled, Visible, **Edit Overrides…**, **Clear Overrides**, **Remove from Views**), then click **Apply Changes**.

An unused filter gets a message pointing you to Purge Filters or Copy Filters instead.

#### <img src="src/RevCode/Resources/filterquick32.png" width="24" height="24" alt=""> Quick Filters

Builds a one-rule filter on the fly, without opening Revit's Filters dialog.

1. Optionally select some elements first: their categories are ticked for you. Click **Quick Filters**.
2. Tick one or more **categories** from those shown in the active view (each shows its element count). The search box narrows the list.
3. Set the **rule**:
   - **Parameter**: those shared by all the ticked categories. Choose *(No rule)* to match every element of those categories.
   - **Condition**: for text, *equals*, *contains*, *begins with*, *ends with* and their opposites. For numbers, *equals*, *greater than*, *less than* and so on. Every type also has *has a value* and *has no value*.
   - **Value**: pick from the values found in the view, or type one. Numbers use project units, for example 3000 or 3000 mm. Yes/No parameters take Yes or No. Element parameters such as Level or Type must be picked from the list.
4. Choose what to do:
   - **Select** selects the matching elements in the active view.
   - **Isolate** temporarily isolates them. Reset it with *Reset Temporary Hide/Isolate* on the view control bar.
   - **Colour in View** colours them in the active view with the colour on the colour button (click it to change it). This uses one filter named "Quick Filter (temporary)", reused each time.
   - **Save as Filter** keeps the rule as a real filter with the name you type, and adds it to the active view if **Also add it to the active view** is ticked.
   - **Remove Temporary Filter** deletes the "Quick Filter (temporary)" filter.

If something's missing, such as a category, a value in the right format, or a unique name, the window says what and stays open.

#### <img src="src/RevCode/Resources/filterrename32.png" width="24" height="24" alt=""> Bulk Rename

Renames many filters at once.

1. Click **Bulk Rename**. Every filter in the project is listed.
2. Tick the filters to rename. **All** and **None** tick or untick the filters shown, and **Show** narrows the list.
3. Fill in any of the following:
   - **Find** and **Replace with** (tick **Match case** if needed).
   - **Prefix** and **Suffix**.
4. The **New name** column previews each result, and **Status** flags names that would be duplicates or contain characters Revit doesn't allow (`` \ : { } [ ] | ; < > ? ` ~ ``). **Rename** is enabled only when every ticked filter has a usable new name.
5. Click **Rename**. Names can be swapped between filters, for example renaming A to B and B to A.

#### Overrides editor

Used by **Edit Overrides…** in Find Filters and Filter Targets. With several rows selected, it applies the same settings to all of them.

| Setting | Options |
|---|---|
| Projection lines | Colour (Revit's colour picker, or ✕ for no override) and weight 1–16 |
| Surface pattern | Colour, and *Solid fill* or no pattern override. Picking a colour turns on solid fill. |
| Cut lines | Colour and weight |
| Cut pattern | Colour, and *Solid fill* or no pattern override |
| Surface transparency | 0–100% |
| Halftone | On or off |

**Reset All** clears these settings. Line patterns and background patterns already set on a filter are kept; change those in Visibility/Graphics.

---

## 🧩 Elements Panel

On the **ExyteArchi** tab, the **Elements** panel holds the tools for working with elements: finding out who made them, splitting columns and walls by height, and building selections.

| | Button | Use it to |
|:---:|---|---|
| <img src="src/RevCode/Resources/culprit32.png" width="24" height="24" alt=""> | **Culprit** | Click an element to see who created it, who owns it now and its element ID, in this model or a linked model |
| <img src="src/RevCode/Resources/columnssplitter32.png" width="24" height="24" alt=""> | **Columns Splitter** | Split vertical columns at levels, picked points or reference planes, with optional gaps at each cut |
| <img src="src/RevCode/Resources/wallssplitter32.png" width="24" height="24" alt=""> | **Walls Splitter** | Split walls by height in the same way, keeping doors and windows in the right piece |
| <img src="src/RevCode/Resources/selectionfilter32.png" width="24" height="24" alt=""> | **Selection Filter ▾** | Filter, expand, pre-filter, save and restore selections (ten tools) |

Which tools change the model:

- **Columns Splitter** and **Walls Splitter** change the model. Each run is one step in Undo, so **Ctrl+Z** reverses the whole split.
- **Culprit** and the **Selection Filter** tools only read the model or change what is selected, so there is nothing to undo.

Culprit also works on elements inside linked models. The splitters and Selection Filter work on elements in this model only.

### 🔍 Culprit

Shows who created an element and who is working on it now.

1. Click **Culprit**.
2. Click an element in the view. Elements inside linked models can be clicked directly; no Tab needed.
3. A window shows:
   - **Created by**
   - **Current owner**: the user who has the element borrowed, or "Nobody (not borrowed)"
   - **Element ID**: for a linked element, its ID inside the linked file
   - **Linked file**: the linked file's name and link instance, for linked elements
   - **Last changed by** and **Workset**, when available

**Pick Another** checks the next element straight away; **Copy** puts all the details on the clipboard; **Esc** while picking ends the tool.

Notes:

- Creator and owner come from worksharing, so they're only recorded in workshared (central) models. In other models the window says so.
- For linked elements, ownership comes from the copy of the link Revit has loaded. Reload the link to refresh it.
- You pick by clicking an element's surface or edge, which is how a single click reaches into linked models. Annotation such as tags and text has no surface to click, so it can't be picked.

### ✂️ Columns Splitter

Splits vertical architectural and structural columns into pieces, the way you would by hand with Revit's Split Element tool, but for many columns and cuts at once.

1. Select the columns to split. Other selected elements are ignored. If nothing is selected, Revit asks you to pick columns; click **Finish** when done.
2. Click **Columns Splitter** and choose how to split:
   - **Levels**: tick the levels to cut at. The list only shows levels that pass through the selected columns, and how many of them each one cuts. Each ticked level cuts every column it passes through.
   - **Points**: click points on the columns, then **Finish**. Each point cuts the column it's on, at that height. Use an elevation, section or 3D view (a plan doesn't show heights).
   - **Reference planes**: pick horizontal or sloped reference planes in an elevation or section, then **Finish**. Each plane cuts every selected column it passes through, at the height where it crosses the column.
3. Optionally set the **gaps at each cut**, in project units:
   - **Above the cut**: the upper piece starts this much higher.
   - **Below the cut**: the lower piece stops this much lower.

   Leave both at 0 for a clean cut. The method and gaps are remembered for next time.
4. Click **Split** (or **Pick Points** / **Pick Planes**, then pick). The pieces are selected afterwards, and a summary lists any columns that were skipped and why.

How the pieces are set up:

- Each cut uses Revit's own column split, so every piece keeps the column's type and instance parameters (Mark, Comments and so on).
- At each cut, the new ends are set on the nearest level with an offset. A cut at a level with no gap gives a clean "Level 2, offset 0".
- The tool doesn't change the column's original base and top.
- The whole split is one **Undo** (Ctrl+Z).

Columns that are skipped:

- Slanted columns, since only vertical ones can be split.
- Columns in a group, which Revit won't split in place. Ungroup them or edit the group first.
- Columns that a cut doesn't pass through, or where the gaps would leave a piece shorter than 10 mm.
- With **Points**, columns you didn't click are simply left as they are.

Cuts are measured against the column's base and top levels and offsets. On a column attached to a floor or roof, a cut in the part beyond its base or top constraint is ignored.

### 🧱 Walls Splitter

The same tool as Columns Splitter, for walls: it splits walls **by height**, for example a wall that runs through several floors into one wall per storey. (Revit's own Split Element tool cuts walls along their length instead.)

1. Select the walls, or click **Walls Splitter** with nothing selected and pick them, then click **Finish**.
2. Choose **Levels**, **Points** or **Reference planes**, and the gaps above and below each cut, exactly as in Columns Splitter. For a sloped reference plane, the height is measured at the middle of the wall.
3. Click **Split** (or **Pick Points** / **Pick Planes**, then pick). The pieces are selected afterwards, and a summary lists anything skipped or worth checking.

How the pieces are set up:

- The original wall becomes the bottom piece; each piece above it is a copy of the wall made in place. Every piece keeps the wall's type, location line and instance parameters (including Mark, so the pieces share it).
- At each cut, the new top and base are set on the nearest level with an offset. A wall with an unconnected height keeps its overall top.
- **Doors, windows and openings** stay only in the piece that holds their middle. Ones above the first cut are copies in the upper pieces, so their tags (and anything else that pointed at the originals) need re-adding; the summary tells you when this happens. An insert that crosses a cut is listed so you can check it.
- **Attached tops and bases**: the bottom piece keeps the wall's base attachment and the top piece its top attachment; the pieces in between are detached. This needs Revit 2025.2 or later; on earlier 2025 builds attached walls are skipped.
- The whole split is one **Undo** (Ctrl+Z).

Walls that are skipped: curtain walls, stacked walls, slanted or tapered walls, walls with an edited profile, walls in a group, and walls where a cut would leave a piece shorter than 10 mm. Cuts are measured against the wall's base and top constraints.

### 🎯 Selection Filter

Click the **Selection Filter** arrow to open its ten tools. They help you build a selection: narrow it down, grow it, pick only certain categories, and keep it for later.

| | Tool | Use it to |
|:---:|---|---|
| <img src="src/RevCode/Resources/selfilter16.png" width="16" height="16" alt=""> | **Filter Selection** | Keep only the elements you tick in a category ▸ family ▸ type ▸ element tree |
| <img src="src/RevCode/Resources/selparams16.png" width="16" height="16" alt=""> | **Filter by Parameters** | Select elements by their instance parameter values |
| <img src="src/RevCode/Resources/selwarnings16.png" width="16" height="16" alt=""> | **Filter by Warnings** | Find and select the elements behind the model's warnings |
| <img src="src/RevCode/Resources/selexpand16.png" width="16" height="16" alt=""> | **Expand Selection** | Add related elements: same category, family, type or workset, host, hosted, nested, joined and more |
| <img src="src/RevCode/Resources/selexpandlast16.png" width="16" height="16" alt=""> | **Expand (Last Settings)** | Expand again with the options you used last, without the dialog |
| <img src="src/RevCode/Resources/selprefilter16.png" width="16" height="16" alt=""> | **Pre-Filter Select** | Choose categories first, then click or drag: only those categories are selected |
| <img src="src/RevCode/Resources/selsave16.png" width="16" height="16" alt=""> | **Save Selection** | Remember the current selection for this model |
| <img src="src/RevCode/Resources/seladd16.png" width="16" height="16" alt=""> | **Add to Saved Selection** | Add the current selection to the saved one (Shift+click removes instead) |
| <img src="src/RevCode/Resources/selremove16.png" width="16" height="16" alt=""> | **Remove from Saved Selection** | Take the current selection out of the saved one |
| <img src="src/RevCode/Resources/selrestore16.png" width="16" height="16" alt=""> | **Restore Selection** | Select the saved elements again, even after closing Revit |

Good to know before you start:

- **Nothing is changed in the model.** The tools only change what is selected, so there is nothing to undo. Press **Esc** to clear a selection you don't want.
- **Nothing selected?** Filter Selection and Filter by Parameters then list the elements in the active view, and Filter by Warnings lists every warning in the model. Expand Selection asks you to pick elements first.
- **Elements in this model only.** Elements inside linked models aren't listed or selected.
- The tools work in any view that shows elements: plans, sections, elevations and 3D views. Views that can't list their elements show a message instead.

#### The selection tree

Filter Selection, Filter by Parameters and Filter by Warnings share one window: a tree of tick boxes.

- **Tick a row** to tick everything under it. A row whose contents are only partly ticked shows a filled box.
- **Search box:** type to show only rows whose name contains the text. The rows above and below a match stay visible, and groups with matches open.
- **Expand all** / **Collapse all** open or close every group.
- **All** / **None** tick or untick the rows the search is showing, so you can search for something and tick just those. **Invert** swaps ticked and unticked elements across the whole tree.
- The footer counts the ticked elements (*12 of 340 element(s) ticked*). **Select** is greyed out until at least one is ticked.
- Tick **Zoom to the result** to zoom the view to the elements once they are selected.
- Click **Select** to replace the selection with the ticked elements, or **Cancel** to leave it as it was.

#### <img src="src/RevCode/Resources/selfilter32.png" width="24" height="24" alt=""> Filter Selection

Like Revit's own **Filter** button, but it goes down to single elements and lets you tick families and types, not just categories.

1. Select elements, for example with a window around part of a floor plan. Or select nothing to work with everything in the active view.
2. Click **Filter Selection**. The tree lists **category ▸ family ▸ type ▸ element**, with a count on each group. Element rows show the element's name and ID, for example *Single-Flush  [384512]*.
3. Everything starts ticked. Untick what you don't want: a whole category, one family, one type, or single elements.
4. Click **Select**.

> **Example:** window-select a floor, untick every category except **Doors**, then under **Doors** untick the types you don't need. Only the remaining doors stay selected.

#### <img src="src/RevCode/Resources/selparams32.png" width="24" height="24" alt=""> Filter by Parameters

Selects elements by the values in their Properties palette.

1. Select elements, or nothing to work with everything in the active view.
2. Click **Filter by Parameters**. The tree lists every **instance parameter** the elements have, then each **value** it takes, then the elements with that value (with their category). Each parameter row says how many values it has, or *same value* when they all match. Empty parameters are grouped as *(empty)*.
3. Nothing is ticked at first. Use the search box to find a parameter, open it and tick the values you want.
4. Click **Select**.

If you tick values under more than one parameter, an element ticked in any of them is selected (*or*, not *and*). To narrow down by two parameters, run the tool twice: select by the first, then run it again on the result.

> **Example:** select a 3D view's worth of elements, search for *Comments*, tick *Demolish*, and click **Select** to get everything marked for demolition.

Type parameters aren't listed; use **Filter Selection** to choose by type.

#### <img src="src/RevCode/Resources/selwarnings32.png" width="24" height="24" alt=""> Filter by Warnings

Finds the elements behind the model's warnings (the ones in **Manage ▸ Review Warnings**).

- **With elements selected**, the selected elements that have warnings are grouped by warning; elements without warnings are left out. Everything starts ticked, so **Select** keeps just the warned elements.
- **With nothing selected**, every warning in the model that names elements is listed. Nothing starts ticked: tick a warning to select all its elements.

Warnings with the same text are grouped, the most frequent first, and each group says how many warnings it holds. Element rows read *category: family: type  [ID]*. A warning's elements include both the elements it is about and any others it names (for example both overlapping walls).

> **Example:** with nothing selected, tick *Highlighted walls overlap…*, tick **Zoom to the result**, and click **Select** to go straight to the overlapping walls.

#### <img src="src/RevCode/Resources/selexpand32.png" width="24" height="24" alt=""> Expand Selection

Grows the selection with elements related to it.

1. Select one or more elements. If nothing is selected, you are asked to pick some; click **Finish** on the Options Bar when done.
2. Click **Expand Selection** and tick one or more options:

| Option | Adds |
|---|---|
| Same category | Elements of the same category as any selected element |
| Same family | Elements of the same family, loadable or system (for example all *Basic Wall* walls) |
| Same type | Elements of the same type as any selected element |
| Same workset | Model elements on the same worksets (workshared models only; otherwise greyed out) |
| Host of elements | The wall, floor, roof, ceiling or face that hosts a selected door, window, fixture or opening |
| Hosted elements | Doors, windows, openings and other elements hosted by the selected elements |
| Nested elements | Shared nested family instances inside the selected instances, at every depth |
| Supercomponent | The family instance that a selected nested instance belongs to, up to the top |
| Joined elements | Elements geometry-joined to the selection (Join Geometry), and walls joined at their ends |
| Dependent elements | Elements Revit would delete along with the selection, such as tags and hosted elements |
| Intersecting elements | Elements whose solid geometry overlaps the selection. Can be slow in large models. |

3. Choose where to **Look in**:
   - **The active view:** only elements shown in the view.
   - **The whole model:** everywhere, including elements in no open view.
4. Choose what to do **Then**:
   - **Add them to the selection:** the selection grows.
   - **Select only them:** the found elements replace the selection, without the original elements.
5. Click **Expand**.

With several options ticked, elements found by any of them are added. If nothing is found, a message says so and the selection is unchanged. A short note appears when something was left out. For example, related elements outside the active view are counted, so you know to try **The whole model**. Selected elements with no solid geometry are skipped for *Intersecting* and counted too.

Your choices are saved in `%APPDATA%\RevCode\ExpandSelection.json`. The first time, the default is *Same type*, in the active view, added to the selection.

#### <img src="src/RevCode/Resources/selexpandlast32.png" width="24" height="24" alt=""> Expand (Last Settings)

Runs Expand Selection straight away with the options you used last, without the dialog. **Shift+click** on **Expand Selection** does the same.

> **Example:** set Expand Selection to *Hosted elements*, in the active view, added to the selection. From then on, select a wall and click **Expand (Last Settings)** to add its doors and windows.

#### <img src="src/RevCode/Resources/selprefilter32.png" width="24" height="24" alt=""> Pre-Filter Select

Choose the categories first, then select in the view. Elements of other categories can't be picked, so a window across a busy plan takes only what you want.

1. Click **Pre-Filter Select**. The categories in the active view are listed with how many elements each has there.
2. Tick the categories. Use **Show:** to list only model categories or only annotation and other categories, and the search box to find one.
3. Click **Select in view**.
4. Click elements, or drag a window around them.
5. Click **Finish** on the Options Bar. The picked elements replace the selection.

The categories you ticked are ticked again next time, until Revit closes.

> **Example:** tick only **Room Tags** and **Rooms**, then drag a window across the whole plan to select just the rooms and their tags.

#### <img src="src/RevCode/Resources/selsave32.png" width="24" height="24" alt=""> Saved selection

Each model has one saved selection that you can come back to. It survives closing the model and Revit.

| | Tool | What happens |
|:---:|---|---|
| <img src="src/RevCode/Resources/selsave16.png" width="16" height="16" alt=""> | **Save Selection** | The saved selection becomes exactly the current selection |
| <img src="src/RevCode/Resources/seladd16.png" width="16" height="16" alt=""> | **Add to Saved Selection** | The current selection is added to it. **Shift+click** removes it instead |
| <img src="src/RevCode/Resources/selremove16.png" width="16" height="16" alt=""> | **Remove from Saved Selection** | The current selection is taken out of it |
| <img src="src/RevCode/Resources/selrestore16.png" width="16" height="16" alt=""> | **Restore Selection** | The saved elements are selected again |

- Save, Add and Remove need a selection, and confirm how many elements the saved selection now holds.
- Restore replaces the current selection. Elements deleted since they were saved are skipped, and a message says how many.
- The saved selection is stored in `%APPDATA%\RevCode\SavedSelections.json`, under the model's file path. For a workshared model the central model's path is used, so every local copy shares one saved selection on your PC. A model that has never been saved is stored under its title.
- Elements are stored by their unique ID, which doesn't change when the model is saved, synchronised or reopened.
- The file is per Windows user, so saved selections aren't shared with other people.

> **Example:** save the furniture you are working on, use other tools that change the selection, then click **Restore Selection** to get back to it.

---

## 📄 Sheets Panel

On the **ExyteArchi** tab, the **Sheets** panel holds the tools for working with sheets.

| | Button | Use it to |
|:---:|---|---|
| <img src="src/RevCode/Resources/titleblock32.png" width="24" height="24" alt=""> | **Assign Titleblock for Sheet Set** | Set a title block type, and optionally its instance parameters, on many sheets at once |

### 🗂️ Assign Titleblock for Sheet Set

Swaps the title block on a batch of sheets, for example all the sheets in a print set or a sheet collection. It can also fill in title block parameters, one value per sheet, pasted from Excel.

It works in projects, not in the Family Editor. You need at least one sheet and one title block type loaded in the project.

#### Step 1: Select sheets

- The list shows every sheet as *number - name*, sorted so that A2 comes before A10.
- Sheets you selected in the Project Browser before clicking the button start ticked.
- Use **Show:** to list only the sheets in one **print sheet set** (from Print ▸ Selected views/sheets) or one **sheet collection**. Each choice shows how many sheets it holds.
- Type in the search box to find sheets by number or name. **Check All** and **Check None** act on the sheets the list is showing.
- Click **Next**. Only ticked sheets in the current **Show:** list are used, so pick the list first, then tick.

#### Step 2: Pick a title block type

- The list shows every title block type in the project as *family : type*.
- Click one and click **Next**, or double-click it.
- Sheets that already have a title block get it changed to this type, keeping its position. Sheets without one get it placed at the sheet's origin (0,0).

#### Step 3: Instance parameters (optional)

You're asked: **Set instance parameters for individual sheets?**

- **No** (the default): only the title block type changes. Go to step 4.
- **Yes**: fill in parameter values per sheet:
  1. Tick the parameters to fill in. The list shows the title block's writable instance parameters (text, whole numbers, numbers with units, Yes/No and element IDs). Each shows its storage type and parameter ID, so two parameters with the same name can be told apart.
  2. A grid opens with one row per sheet and one column per parameter. Fill it in:
     - **Leave a cell empty** to keep the sheet's current value.
     - Type `<clear>` to empty a text parameter.
     - **Numbers with units** are read in the project's units, as Revit's Properties palette reads them (for example `10 mm`).
     - **Yes/No** parameters accept `yes`, `no`, `true`, `false`, `1` or `0`.
     - **Element ID** parameters take the element's ID number.
  3. Click **Apply**.

**Working with Excel:** select cells in Excel and press **Ctrl+C**, then click the first cell in the grid and press **Ctrl+V**. The range is pasted from that cell down and to the right; it has to fit in the grid. To put one value in many cells, copy one value, select the cells and press **Ctrl+V**. **Ctrl+C** in the grid copies the selected cells back to Excel. The Sheet column is read-only.

> **Tip:** list the sheets in Excel in the same order as the grid (by sheet number), with one column per parameter, such as *Drawn By* or *Revision Status*. Then copy the whole block and paste it into the first cell.

#### Step 4: Review the report

- Each sheet is updated on its own, so one sheet that fails doesn't stop the others.
- The report lists the **updated** sheets and the ones **not updated**, with the reason for each (for example a value Revit wouldn't accept).
- **Copy Report** puts the list on the clipboard.
- The whole run is one step in Undo, so **Ctrl+Z** reverses every sheet at once.

#### What's skipped or reported

- **Placeholder sheets** aren't listed.
- **Sheets with more than one title block** are reported and left unchanged, since it isn't clear which one to change.
- **Warnings** Revit raises along the way are dismissed so they don't pop up for every sheet. **Errors** cancel the change on that sheet only, and the report gives Revit's message.
- **Parameters that belong to the sheet** and show up on the title block, such as **Sheet Number** or **Sheet Name**, change the sheet itself. A duplicate sheet number is reported as a failure for that sheet.

---

## 🚀 Getting Started

### 🪜 Step-by-step installation (Windows)

No admin rights or developer tools are needed. The whole install takes about two minutes.

**1. Close Revit.** Save your work and close every Revit window. Revit locks the add-in's files while it runs.

**2. Open the Command Prompt.**
   1. Click **Start** (the Windows button at the bottom left of the screen), or press the <kbd>Windows</kbd> key.
   2. Type `CMD`.
   3. Press <kbd>Enter</kbd>. A black **Command Prompt** window opens.

**3. Copy the install command.** Select the whole line below, or click the copy button at its right-hand end:

```powershell
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/ExyteArchi/main/Install-RevCode-Remote.ps1').Content))"
```

**4. Paste it into the Command Prompt.** Right-click inside the Command Prompt window, or press <kbd>Ctrl</kbd>+<kbd>V</kbd>. Check that the command is all on one line, then press <kbd>Enter</kbd>.

**5. Let the installer download the package.** You will see:

```
  [1/3] Downloading package from GitHub...
  [OK]  Download complete.
  [2/3] Extracting package...
  [OK]  Extraction complete.
  [3/3] Running installer...
```

If Revit is still open, the installer says so and waits: close Revit, go back to the Command Prompt and press <kbd>Enter</kbd> (or type `Q` and press <kbd>Enter</kbd> to cancel).

**6. Confirm the install.** When the installer shows the install location and asks `Proceed with installation? (Y/n)`, press <kbd>Enter</kbd> (or type `Y` and press <kbd>Enter</kbd>).

**7. Wait for "Installation complete!".** The installer lists each step with `[OK]`, then shows:

```
  ======================================
    Installation complete!
  ======================================

  Launch Revit 2025 to use ExyteArchi v1.0.0.
  The plugin will appear under the 'ExyteArchi' tab.
```

Lines starting with `[--]`, such as `Code signing skipped`, are information only, not errors. Press <kbd>Enter</kbd> to close the installer, then close the Command Prompt window.

**8. Start Revit 2025.** Open Revit as usual.

**9. Allow the add-in to load.** The first time, Revit shows a **Security** message about the ExyteArchi add-in, because it isn't from Autodesk. Click **Always Load**, so Revit doesn't ask again. (**Load Once** works too, but Revit will ask at every start.)

**10. Open a project and find the ExyteArchi tab.** Open or create a project. The **ExyteArchi** tab appears on the ribbon at the top of the Revit window, next to tabs like **Architecture**, **Annotate** and **View**. Click it to see the **Code Editor**, **View**, **Elements** and **Sheets** panels.

**No ExyteArchi tab?**
- Make sure you started **Revit 2025**: the add-in is for that version only.
- Make sure you didn't click **Do Not Load** in step 9. If you did, close Revit and run the install command again (steps 2 to 7).
- If the installer showed `[ERROR]`, read the line under it, fix what it says, then run the command again.

**To update** later, repeat steps 1 to 8: the installer replaces the old version. **To uninstall**, see [Uninstall](#uninstall) below.

### ⚡ Quick Install (Remote)

```powershell
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/ExyteArchi/main/Install-RevCode-Remote.ps1').Content))"
```

> The remote installer downloads this repository's archive, so it only works while the repository is **public**.

No admin rights are needed. **Close Revit before you install or update:** Revit locks the add-in's files while it runs. If Revit is open, the installer asks you to close it and waits; nothing is changed until you do. Start Revit again once the install has finished.

### Prerequisites (for building from source)

| Requirement | Version |
|---|---|
| [Autodesk Revit](https://www.autodesk.com/products/revit/) | 2025 |
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0+ |
| [Visual Studio](https://visualstudio.microsoft.com/) (optional) | 2022 17.0+ |

The project references the Revit API from `C:\Program Files\Autodesk\Revit 2025`. If Revit is installed elsewhere, pass `-p:RevitInstallDir="<path>"` to `dotnet build`.

### Build

```bash
dotnet build src/RevCode/RevCode.sln -c Release
```

### Install (local)

```powershell
powershell -ExecutionPolicy Bypass -File Install-RevCode.ps1
```

The installer always puts the add-in in the same folder and points the `.addin` manifest at it:

```
%APPDATA%\Autodesk\Revit\Addins\2025\RevCode.addin    ← manifest
%APPDATA%\Autodesk\Revit\Addins\2025\RevCode\        ← plugin files (ExyteArchi.dll and dependencies)
```

The new files are first copied to `RevCode.new` next to it and swapped in only when complete, so a failed update leaves the previous install working. Updating also removes the dated `RevCode\v1.0.0_<date>` folders that earlier versions of the installer created.

Default script templates are seeded into `%APPDATA%\RevCode\Scripts\`.

### Uninstall

```powershell
powershell -ExecutionPolicy Bypass -File Install-RevCode.ps1 -Uninstall
```

Remote uninstall:

```powershell
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/ExyteArchi/main/Install-RevCode-Remote.ps1').Content)) -Uninstall"
```

---

## 🎹 Keyboard Shortcuts

**Code editor**

| Shortcut | Action |
|---|---|
| **F5** | Run the code |
| **Ctrl + Z / Y** | Undo / redo typing |
| **Ctrl + C / X / V / A** | Copy / cut / paste / select all |
| **Tab** / **Shift + Tab** | Indent / unindent (four spaces) |

**Assign Titleblock for Sheet Set**

| Shortcut | Action |
|---|---|
| **Ctrl + C** | Copy the selected cells (pastes into Excel as a range) |
| **Ctrl + V** | Paste a range from Excel at the current cell, or one value into every selected cell |
| **Space** | Check or uncheck the highlighted item in the pickers |

**Section Box**

| Shortcut | Action |
|---|---|
| **Tab** | Before starting: cycle to an element inside a linked model, then click to select it |
| **Esc** | While picking: cancel (click **Finish** on the Options Bar to confirm the pick) |
| **Ctrl + Z** | Undo the section box |

---

## 🛠️ Troubleshooting

- **Section Box says nothing in the selection could be boxed**
  Nothing selected has 3D extents: for example only annotation, or several views or view markers (a view only gives a box when it is picked on its own). The message lists each item and why it was skipped.

- **Section Box can't select elements in a linked model**
  Hover over the element and press **Tab** until the linked element highlights, then click. Or start Section Box with nothing selected and choose **Pick elements in linked models**.

- **"Revit refused the view name"**
  Open **Section Box** (not Quick) and choose a different 3D view name. Names can't contain ``\ : { } [ ] | ; < > ? ` ~``.

- **"Revit cannot run the external application" with "Could not load file or assembly … ExyteArchi.dll. The system cannot find the path specified"**
  The `.addin` manifest points at a folder that no longer exists, usually an old dated `RevCode\v1.0.0_<date>` folder from an earlier installer. Close Revit and run the installer again: it rewrites the manifest to point at `RevCode\ExyteArchi.dll`. If the error comes back after you sign in again, something (such as a roaming profile) is restoring an old copy of `%APPDATA%\Autodesk\Revit\Addins\2025\RevCode.addin`.

- **Remote installer says "Installer not found after extraction"**
  You're running an old copy of the command that points at `irfanirw/RevCode`. The repository is now `irfanirw/ExyteArchi`; use the command under [Quick Install](#-quick-install-remote).

- **`CS0246`/`CS0518` errors mentioning `System` types (e.g. `Predefined type 'System.Object' is not defined`)**
  The Roslyn compiler couldn't resolve core .NET runtime assemblies. `CodeCompiler` falls back to referencing `System.Private.CoreLib.dll` and related assemblies from the runtime directory when `TRUSTED_PLATFORM_ASSEMBLIES` is unavailable. Rebuild and reinstall if you see this on an older build.

---

## 📄 License

MIT — see [LICENSE](LICENSE).

## 👤 Author

**Irfan Irwanuddin**
