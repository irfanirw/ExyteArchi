# ExyteArchi — Revit 2025 Tools

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Revit 2025](https://img.shields.io/badge/Revit-2025-blue)](https://www.autodesk.com/products/revit/)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)

ExyteArchi is a set of **Autodesk Revit 2025** tools on its own **ExyteArchi** ribbon tab. They ship as one add-in, **RevCode**, which is why the files, folders and installer scripts carry that name.

---

## 🧭 Ribbon Layout

| Panel | Icon | Button | What it does |
|---|:---:|---|---|
| **Code Editor** | <img src="src/RevCode/Resources/codeeditor32.png" width="32" height="32" alt="RevCode"> | RevCode | Opens the C# editor pane |
| **RevCode Scripts Gallery** | | Scripts dropdown | Loads the chosen saved script into the editor |
| | <img src="src/RevCode/Resources/newscript16.png" width="16" height="16" alt="New Script"> | New Script | Opens the editor with a blank script |
| | <img src="src/RevCode/Resources/reloadscripts16.png" width="16" height="16" alt="Reload Scripts"> | Reload Scripts | Refreshes the dropdown from the scripts folder |
| | <img src="src/RevCode/Resources/managegallery16.png" width="16" height="16" alt="Manage Gallery"> | Manage Gallery | Opens the Scripts Gallery to run, load or delete scripts |
| **Sheets** | <img src="src/RevCode/Resources/titleblock32.png" width="32" height="32" alt="Assign Titleblock for Sheet Set"> | Assign Titleblock for Sheet Set | Sets a title block type, and optionally its parameters, on many sheets at once |

The RevCode and gallery icons share one style: a dark editor window in the same colours as the code editor, with a symbol for each action.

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
        ├── RevCode.csproj         # .NET 8.0, Roslyn
        ├── RevCode.addin          # Revit add-in manifest
        ├── App.cs                 # Ribbon setup (ExyteArchi tab and its panels)
        ├── Commands/              # Ribbon commands
        ├── Sheets/                # Title block assignment logic
        ├── Core/                  # ExternalEvent execution handler
        ├── Services/              # Roslyn code compiler
        ├── UI/                    # Editor and scripts gallery
        │   └── Sheets/            # Sheets windows (pickers, parameter grid, report)
        ├── Resources/             # Ribbon icons (PNG, 32 px for large buttons, 16 px for small)
        └── DefaultScripts/        # Template scripts copied to %APPDATA%\RevCode\Scripts
```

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
%APPDATA%\Autodesk\Revit\Addins\2025\RevCode\v1.0.0_<yyyyMMdd-HHmmss>\   ← plugin files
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

---

## 🛠️ Troubleshooting

- **Remote installer says "Installer not found after extraction"**
  You're running an old copy of the command that points at `irfanirw/RevCode`. The repository is now `irfanirw/ExyteArchi`; use the command under [Quick Install](#-quick-install-remote).

- **`CS0246`/`CS0518` errors mentioning `System` types (e.g. `Predefined type 'System.Object' is not defined`)**
  The Roslyn compiler couldn't resolve core .NET runtime assemblies. `CodeCompiler` falls back to referencing `System.Private.CoreLib.dll` and related assemblies from the runtime directory when `TRUSTED_PLATFORM_ASSEMBLIES` is unavailable. Rebuild and reinstall if you see this on an older build.

---

## 📄 License

MIT — see [LICENSE](LICENSE).

## 👤 Author

**Irfan Irwanuddin**
