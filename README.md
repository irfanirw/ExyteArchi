# RevCode — C# Code Editor for Revit 2025

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Revit 2025](https://img.shields.io/badge/Revit-2025-blue)](https://www.autodesk.com/products/revit/)
[![.NET 8.0](https://img.shields.io/badge/.NET-8.0-purple)](https://dotnet.microsoft.com/)

RevCode is an **Autodesk Revit 2025** add-in that lets you write, compile and run C# against the Revit API directly inside Revit.

---

## ✨ Features

- **Built-in C# editor** — write and run Revit API code directly
- **Immediate execution** — press **F5** to compile and run
- **Line numbers & output panel** — track your position and see results in real time
- **Flexible entry points** — use `GeneratedCommand.Execute`, any `Execute(UIApplication)`, or `Run(UIApplication)` method
- **Template default scripts** — all sample scripts in `%APPDATA%\RevCode\Scripts` are treated as reusable templates
- **Script gallery** — browse, load, run, and manage saved scripts from the Revit ribbon
- Runtime C# compilation via **Roslyn** (Microsoft.CodeAnalysis)
- Thread-safe execution through Revit's `ExternalEvent` mechanism
- Lives under the **"Code & Automations"** ribbon tab
- No admin privileges required for installation

---

## 🗂️ Project Structure

```
├── Install-RevCode.ps1            # Local installer / uninstaller (uses src/RevCode/bin/Release)
├── Install-RevCode-Remote.ps1     # Remote installer (downloads this repo, runs the packaged installer)
├── RevCode_v1.0.0/                # Ready-to-install package (binaries + installer)
└── src/
    └── RevCode/
        ├── RevCode.sln
        ├── RevCode.csproj         # .NET 8.0, Roslyn
        ├── RevCode.addin          # Revit add-in manifest
        ├── App.cs                 # Ribbon setup
        ├── Commands/              # Ribbon commands
        ├── Core/                  # ExternalEvent execution handler
        ├── Services/              # Roslyn code compiler
        ├── UI/                    # Editor and scripts gallery
        └── DefaultScripts/        # Template scripts copied to %APPDATA%\RevCode\Scripts
```

---

## 🚀 Getting Started

### ⚡ Quick Install (Remote)

```powershell
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/RevCode/main/Install-RevCode-Remote.ps1').Content))"
```

> The remote installer downloads this repository's archive, so it only works while the repository is **public**.

You don't need to close Revit to install or update. Revit windows that are already open keep the version they loaded; any Revit window opened afterwards loads the new version.

### Prerequisites (for building from source)

| Requirement | Version |
|---|---|
| [Autodesk Revit](https://www.autodesk.com/products/revit/) | 2025 |
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0+ |
| [Visual Studio](https://visualstudio.microsoft.com/) (optional) | 2022 17.0+ |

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
powershell -ExecutionPolicy Bypass -Command "& ([scriptblock]::Create((Invoke-WebRequest -Uri 'https://raw.githubusercontent.com/irfanirw/RevCode/main/Install-RevCode-Remote.ps1').Content)) -Uninstall"
```

---

## 🎹 Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| **F5** | Run code |
| **Ctrl + C / V / A** | Copy / Paste / Select All |

---

## 🛠️ Troubleshooting

- **`CS0246`/`CS0518` errors mentioning `System` types (e.g. `Predefined type 'System.Object' is not defined`)**
  The Roslyn compiler couldn't resolve core .NET runtime assemblies. `CodeCompiler` falls back to referencing `System.Private.CoreLib.dll` and related assemblies from the runtime directory when `TRUSTED_PLATFORM_ASSEMBLIES` is unavailable. Rebuild and reinstall if you see this on an older build.

---

## 📄 License

MIT — see [LICENSE](LICENSE).

## 👤 Author

**Irfan Irwanuddin**
