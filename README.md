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
| | <img src="src/RevCode/Resources/managegallery16.png" width="16" height="16" alt="Manage Gallery"> | Manage Gallery | Opens the Scripts Gallery to run, load or delete scripts |
| **View** | <img src="src/RevCode/Resources/sectionbox32.png" width="32" height="32" alt="Section Box"> | Section Box | Opens a 3D view with a section box around the selection, including linked elements |
| | <img src="src/RevCode/Resources/quicksectionbox16.png" width="16" height="16" alt="Quick Section Box"> | Quick Section Box | Section Box without the options dialog, using the last settings |
| | <img src="src/RevCode/Resources/togglesectionbox16.png" width="16" height="16" alt="Toggle Section Box"> | Toggle Section Box | Switches the active 3D view between its section box and the full model |
| | <img src="src/RevCode/Resources/zoomselected32.png" width="32" height="32" alt="Zoom Selected to Fit"> | Zoom Selected to Fit | Zooms the active view to the selected elements, including linked elements |
| **Elements** | <img src="src/RevCode/Resources/culprit32.png" width="32" height="32" alt="Culprit"> | Culprit | Click an element to see who created it, who owns it now and its element ID, in this model or a linked model |
| | <img src="src/RevCode/Resources/columnssplitter32.png" width="32" height="32" alt="Columns Splitter"> | Columns Splitter | Splits vertical columns by levels, picked points or reference planes, with optional gaps at each cut |
| | <img src="src/RevCode/Resources/wallssplitter32.png" width="32" height="32" alt="Walls Splitter"> | Walls Splitter | Splits walls by height at levels, picked points or reference planes, with optional gaps at each cut |
| | <img src="src/RevCode/Resources/filtermanager32.png" width="32" height="32" alt="Filter Manager"> | Filter Manager ▾ | Pulldown of view filter tools: Select By Filters, Copy Filters, Find Filters, Purge Filters, Replace Filters, Filter Targets, Quick Filters, Bulk Rename |
| **Sheets** | <img src="src/RevCode/Resources/titleblock32.png" width="32" height="32" alt="Assign Titleblock for Sheet Set"> | Assign Titleblock for Sheet Set | Sets a title block type, and optionally its parameters, on many sheets at once |

The RevCode and gallery icons share one style: a dark editor window in the same colours as the code editor, with a symbol for each action. The View and Sheets tools use light icons in the style of Revit's own view and sheet tools: a blue section box cube for Section Box (with a lightning bolt for Quick, and a switch for Toggle), a dashed selection box with a magnifying glass for Zoom Selected to Fit, a person under a magnifying glass for Culprit, a column or a wall cut by a dashed line for Columns Splitter and Walls Splitter, a grey funnel with a blue symbol for each Filter Manager tool, and a sheet with a title block strip.

---

## ✨ RevCode Code Editor

- **Built-in C# editor** — write and run Revit API code directly
- **Immediate execution** — press **F5** to compile and run
- **Line numbers & output panel** — track your position and see results in real time
- **Flexible entry points** — use `GeneratedCommand.Execute`, any `Execute(UIApplication)`, or `Run(UIApplication)` method
- **Template default scripts** — all sample scripts in `%APPDATA%\RevCode\Scripts` are treated as reusable templates
- **Script gallery** — browse, load, run, and manage saved scripts from the Revit ribbon
- Runtime C# compilation via **Roslyn** (Microsoft.CodeAnalysis)
- Thread-safe execution through Revit's `ExternalEvent` mechanism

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
        ├── Filters/               # Filter Manager helpers and Quick Filters model
        ├── Core/                  # ExternalEvent execution handler
        ├── Services/              # Roslyn code compiler
        ├── UI/                    # Editor and scripts gallery
        │   ├── Sheets/            # Sheets windows (pickers, parameter grid, report)
        │   ├── ViewTools/         # Section Box options window
        │   ├── Elements/          # Culprit and splitter windows
        │   └── Filters/           # Filter Manager windows
        ├── Resources/             # Ribbon icons (PNG, 32 px for large buttons, 16 px for small)
        └── DefaultScripts/        # Template scripts copied to %APPDATA%\RevCode\Scripts
```

---

## 📦 Section Box

On the **ExyteArchi** tab, **View** panel. Modelled on COINS Auto Section Box.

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

### Limitations

- Boxes only rotate about the vertical axis, as Revit's own section boxes do. A sloped element gets a box that follows its plan direction.
- A box from a section or elevation view with no far clip is made 30 ft (about 9 m) deep.
- Picking elements in linked models works in any view where the link is visible; the elements' positions come from the link's placement, so moved and rotated links are handled.
- Annotation (tags, text, dimensions) has no 3D extents and is ignored, apart from view markers, grids and levels.

### Zoom Selected to Fit

Zooms the active view so the selected elements fill it.

1. Select one element or many: click, Ctrl+click, drag a window, or press Tab to select an element inside a linked model.
2. Click **Zoom Selected to Fit** (View panel).
3. The view zooms and centres on everything selected, with a margin of 10% of the selection's size (at least 1 ft) so nothing sits on the edge.

- **Multiple elements:** the zoom fits one box around all of them, even when they are far apart or on different levels.
- **Host and linked together:** you can mix host elements and Tab-selected linked elements in one selection. Linked elements are placed using the link's position in the host model.
- **Annotation:** tags, text, dimensions and other annotation are fitted to where they appear in the current view.
- **Views:** works in plans, sections, elevations, 3D views and sheets. Schedules and browsers aren't supported.
- **Nothing selected:** you'll see a message asking you to select something first. Views picked in the Project Browser are ignored.
- **Read-only:** it changes only the zoom, so there's nothing to undo.

---

## 🔍 Culprit

On the **ExyteArchi** tab, **Elements** panel.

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

---

## ✂️ Columns Splitter

On the **ExyteArchi** tab, **Elements** panel. Splits vertical architectural and structural columns into pieces, the way you would by hand with Revit's Split Element tool, but for many columns and cuts at once.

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

- Each cut uses Revit's own column split, so every piece keeps the column's type, instance parameters (Mark, Comments and so on).
- At each cut, the new ends are set on the nearest level with an offset. A cut at a level with no gap gives a clean "Level 2, offset 0".
- The tool doesn't change the column's original base and top.
- The whole split is one **Undo** (Ctrl+Z).

Columns that are skipped:

- Slanted columns, since only vertical ones can be split.
- Columns in a group, which Revit won't split in place. Ungroup them or edit the group first.
- Columns that a cut doesn't pass through, or where the gaps would leave a piece shorter than 10 mm.
- With **Points**, columns you didn't click are simply left as they are.

Cuts are measured against the column's base and top levels and offsets. On a column attached to a floor or roof, a cut in the part beyond its base or top constraint is ignored.

---

## 🧱 Walls Splitter

On the **ExyteArchi** tab, **Elements** panel. The same tool as Columns Splitter, for walls: it splits walls **by height**, for example a wall that runs through several floors into one wall per storey. (Revit's own Split Element tool cuts walls along their length instead.)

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

---

## 🧰 Filter Manager

On the **ExyteArchi** tab, **Elements** panel: a **Filter Manager** pulldown with eight tools for view filters (rule-based and selection filters). Every tool that changes the model does it in one step, so one **Undo** (Ctrl+Z) reverses it.

| Tool | What it does |
|---|---|
| **Select By Filters** | Tick filters, then choose *in the active view* or *in the whole project*. Every element that passes any ticked filter is selected. |
| **Copy Filters** | Copies filters from the active view (or its view template, if the template controls filters) to other views and view templates, with their overrides, visibility and on/off state. **Append** adds them and updates any already there; **Replace** removes the targets' other filters first. |
| **Find Filters** | Click an element (or have one selected) to list the active view's filters that affect it. Turn them on or off, show or hide them, edit or clear their overrides, or remove them from the view. |
| **Purge Filters** | Lists filters that are not used in any view, turned off everywhere they're used, or match no elements. Unused ones are ticked for you; the ticked filters are deleted after you confirm. |
| **Replace Filters** | Pick the filter to replace and its replacement, then the views and templates to change. Keep the old filter's settings or start from defaults, and optionally delete the old filter once nothing uses it. |
| **Filter Targets** | Pick a filter to see every view and view template that uses it, with its on/off state, visibility and overrides in each. Change them, or remove the filter from chosen views, in one place. |
| **Quick Filters** | Tick categories in the active view and set one rule (parameter, condition, value; the value list shows what's in the view). Then **Select** or **Isolate** the matching elements, **Colour in View**, or **Save as Filter** to keep it. |
| **Bulk Rename** | Tick filters, then find and replace text and add a prefix or suffix. A preview shows each new name and flags duplicates or names Revit doesn't allow. |

Notes:

- **Views controlled by a view template**: their filters can only be changed through the template. The tools say so, and leave those views out of the lists or show them as locked; change the template instead.
- **The overrides editor** (Find Filters and Filter Targets) sets projection and cut line colour and weight, surface and cut fill colour (solid fill), surface transparency and halftone. Colours use Revit's own colour picker. Line patterns and background patterns already on a filter are kept.
- **Quick Filters**: *Colour in View* uses one filter named "Quick Filter (temporary)", which it reuses each time; *Remove Temporary Filter* deletes it. *Isolate* is Revit's temporary isolate; reset it from the view control bar. Rules on Yes/No, text, number and element parameters (such as Level or Type) are supported.
- **Replace Filters** adds the new filter at the bottom of each view's filter list. If filters overlap, check its position in Visibility/Graphics.
- **Purge Filters**: "no matching elements" counts elements in the whole project, including ones not shown in any view.

---

## 📄 Assign Titleblock for Sheet Set

On the **ExyteArchi** tab, **Sheets** panel:

1. **Select sheets.** Use the dropdown to list all sheets, one print sheet set, or one sheet collection, then check the sheets to update. Sheets already selected in the Project Browser start checked.
2. **Pick a title block type.** It replaces the title block on each sheet, or is placed at the origin on sheets that have none.
3. **Optionally set instance parameters.** Choose the parameters, then fill in a grid with one row per sheet. Ctrl+C and Ctrl+V copy and paste ranges to and from Excel. Leave a cell empty to keep the current value, or type `<clear>` to empty a text parameter. Numbers with units use the project's units (for example `10 mm`).
4. **Review the report.** Each sheet is updated separately, so one failure doesn't stop the rest. The report lists updated sheets and why any others were not. The whole change is a single Undo step.

Sheets with more than one title block, and placeholder sheets, are skipped.

> Writable title block parameters that belong to the sheet, such as **Sheet Number** or **Sheet Name**, change the sheet itself. A duplicate sheet number is reported as a failure for that sheet.

---

## 🚀 Getting Started

### ⚡ Quick Install (Remote)

```powershell
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/ExyteArchi/main/Install-RevCode-Remote.ps1').Content))"
```

> The remote installer downloads this repository's archive, so it only works while the repository is **public**.

No admin rights are needed. You don't need to close Revit to install or update. Revit windows that are already open keep the version they loaded; any Revit window opened afterwards loads the new version.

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

The installer copies the built DLLs into a new versioned folder and points the `.addin` manifest at it:

```
%APPDATA%\Autodesk\Revit\Addins\2025\RevCode.addin                       ← manifest
%APPDATA%\Autodesk\Revit\Addins\2025\RevCode\v1.0.0_<yyyyMMdd-HHmmss>\   ← plugin files (ExyteArchi.dll and dependencies)
```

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
| **F5** | Run code |
| **Ctrl + C / V / A** | Copy / Paste / Select All |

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

- **Remote installer says "Installer not found after extraction"**
  You're running an old copy of the command that points at `irfanirw/RevCode`. The repository is now `irfanirw/ExyteArchi`; use the command under [Quick Install](#-quick-install-remote).

- **`CS0246`/`CS0518` errors mentioning `System` types (e.g. `Predefined type 'System.Object' is not defined`)**
  The Roslyn compiler couldn't resolve core .NET runtime assemblies. `CodeCompiler` falls back to referencing `System.Private.CoreLib.dll` and related assemblies from the runtime directory when `TRUSTED_PLATFORM_ASSEMBLIES` is unavailable. Rebuild and reinstall if you see this on an older build.

---

## 📄 License

MIT — see [LICENSE](LICENSE).

## 👤 Author

**Irfan Irwanuddin**
