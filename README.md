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

Puts a section box around a selection, in a 3D view. Modelled on COINS Auto Section Box. Three buttons: **Section Box** (with options), **Quick Section Box** (last options, no dialog) and **Toggle Section Box**.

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

## 🎯 Selection Filter

On the **ExyteArchi** tab, **Elements** panel, click the **Selection Filter** arrow to open its ten tools. They only change what is selected, never the model, so there is nothing to undo.

### <img src="src/RevCode/Resources/selfilter32.png" width="24" height="24" alt=""> Filter Selection

Like Revit's own **Filter**, but down to the single element.

1. Select elements (a window selection is fine). With nothing selected, the elements in the active view are listed.
2. The window shows them as a tree: **category ▸ family ▸ type ▸ element** (name and element ID), with a count on each row.
3. Untick what you don't want. Ticking a row ticks everything under it. Use the search box to show only matching rows, and **All**, **None** and **Invert** to tick quickly (All and None act on the rows shown).
4. Click **Select**. Tick **Zoom to the result** to zoom to the elements as well.

### <img src="src/RevCode/Resources/selparams32.png" width="24" height="24" alt=""> Filter by Parameters

1. Select elements (or none, for the active view's elements).
2. The tree lists each **instance parameter**, as the Properties palette shows it, then each **value** it has, then the elements with that value. Each parameter row says how many different values there are.
3. Nothing is ticked at first: tick the values you want (for example *Comments ▸ Demolish*, or *Level ▸ Level 2*), then click **Select**. An element ticked under any value is selected.

### <img src="src/RevCode/Resources/selwarnings32.png" width="24" height="24" alt=""> Filter by Warnings

- **With elements selected**, the selected elements that have warnings are grouped by warning; the ones without warnings are left out. Everything starts ticked.
- **With nothing selected**, every warning in the model that names elements is listed, most frequent first. Nothing starts ticked.

Each group shows how many warnings it holds, and each element row shows *category: family: type [ID]*. Tick what you want and click **Select**.

### <img src="src/RevCode/Resources/selexpand32.png" width="24" height="24" alt=""> Expand Selection

Grows the selection with related elements. Select some elements (or pick them when asked), then choose:

| Option | Adds |
|---|---|
| Same category / family / type | Elements of the same category, family or type as any selected element |
| Same workset | Model elements on the same worksets (workshared models only) |
| Host of elements | The wall, floor, roof, ceiling or face hosting a selected door, window, fixture or opening |
| Hosted elements | Doors, windows, openings and other elements hosted by the selected elements |
| Nested elements | Shared nested family instances inside the selected instances, at every depth |
| Supercomponent | The family instance a selected nested instance belongs to |
| Joined elements | Elements geometry-joined to the selection, and walls joined at their ends |
| Dependent elements | Elements Revit would delete with the selection, such as tags and hosted elements |
| Intersecting elements | Elements whose solid geometry overlaps the selection (can be slow in large models) |

**Look in** the active view or the whole model, **then** add the elements to the selection or select only them. Related elements outside the active view are left out unless you choose the whole model; a note says how many.

The options are remembered. **Expand (Last Settings)**, or **Shift+click** on Expand Selection, runs again with them and no dialog.

### <img src="src/RevCode/Resources/selprefilter32.png" width="24" height="24" alt=""> Pre-Filter Select

Choose the categories first, then select. Tick categories (those in the active view are listed, with counts; use **Show:** for model or annotation categories), click **Select in view**, then click elements or drag a window. Only elements of the ticked categories are taken. Click **Finish** on the Options Bar. The categories you ticked are remembered until Revit closes.

### <img src="src/RevCode/Resources/selsave32.png" width="24" height="24" alt=""> Saved selection

One saved selection per model, kept in `%APPDATA%\RevCode\SavedSelections.json` so it survives closing Revit. It is stored by element unique ID, under the model's path (the central model's path for workshared models).

- **Save Selection** replaces the saved selection with the current one.
- **Add to Saved Selection** adds the current selection. **Shift+click** removes it instead, the same as **Remove from Saved Selection**.
- **Restore Selection** selects the saved elements again. Elements deleted since are skipped, and you're told how many.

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
