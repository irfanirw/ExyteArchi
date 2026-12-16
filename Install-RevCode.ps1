# ============================================================
#  ExyteArchi - Revit 2025 tools  |  No-Admin Installer
#  Author: Irfan Irwanuddin
# ============================================================
#
#  Usage:   Right-click -> "Run with PowerShell"
#           or:  powershell -ExecutionPolicy Bypass -File Install-RevCode.ps1
#
#  To uninstall:  powershell -ExecutionPolicy Bypass -File Install-RevCode.ps1 -Uninstall
#
#  Close Revit first. The add-in always goes into the same folder
#  (Addins\<year>\RevCode), so the .addin manifest always points at a
#  folder that exists. The new files are copied next to it first and
#  swapped in only once they are complete; if anything fails, the
#  previous install is left as it was.
#
# ============================================================

param(
    [switch]$Uninstall,
    [switch]$Silent
)

$ErrorActionPreference = "Stop"

# ---- Configuration ----
$AppName        = "RevCode"      # folder and manifest name (kept so updates replace earlier installs)
$DisplayName    = "ExyteArchi"   # name shown to the user
$DllName        = "ExyteArchi"   # the add-in assembly; folder and manifest keep the RevCode name
$AppVersion     = "1.0.0"
$RevitVersion   = "2025"
$AddinsRoot     = Join-Path $env:APPDATA "Autodesk\Revit\Addins\$RevitVersion"
$PluginFolder   = Join-Path $AddinsRoot $AppName
$StagingFolder  = Join-Path $AddinsRoot "$AppName.new"
$AddinManifest  = Join-Path $AddinsRoot "$AppName.addin"
$ScriptDir      = Split-Path -Parent $MyInvocation.MyCommand.Definition
$SourceDir      = Join-Path $ScriptDir "src\RevCode\bin\Release"
$SourceAddin    = Join-Path $ScriptDir "src\RevCode\RevCode.addin"
# Earlier uninstallers could leave a sign-in cleanup that deletes the plugin folder.
$CleanupKey     = "HKCU:\Software\Microsoft\Windows\CurrentVersion\RunOnce"
$CleanupValue   = "$AppName-Cleanup"

# ---- Helpers ----
function Write-Banner {
    Write-Host ""
    Write-Host "  ======================================" -ForegroundColor Cyan
    Write-Host "    $DisplayName v$AppVersion"              -ForegroundColor Cyan
    Write-Host "    Tools for Revit"                        -ForegroundColor Cyan
    Write-Host "    Installer for Revit $RevitVersion"      -ForegroundColor Cyan
    Write-Host "  ======================================" -ForegroundColor Cyan
    Write-Host ""
}

function Test-RevitRunning {
    return [bool](Get-Process -Name "Revit" -ErrorAction SilentlyContinue)
}

function Exit-Installer([int]$Code) {
    Write-Host ""
    if (-not $Silent) { Read-Host "  Press Enter to exit" }
    exit $Code
}

# Revit locks the add-in's files while it runs, so wait until it is closed.
function Wait-RevitClosed([string]$Action) {
    while (Test-RevitRunning) {
        Write-Host "  [!] Revit is running. Save your work and close every Revit window to $Action." -ForegroundColor Yellow
        if ($Silent) {
            Write-Host "      Run this again once Revit is closed." -ForegroundColor Yellow
            Exit-Installer 1
        }
        $answer = Read-Host "      Press Enter when Revit is closed, or type Q to cancel"
        if ($answer -in @("Q", "q")) {
            Write-Host "  Cancelled. Nothing was changed." -ForegroundColor Yellow
            Exit-Installer 0
        }
        Start-Sleep -Seconds 2   # give Revit a moment to release its files
    }
}

# Writes the .addin manifest pointing at $AssemblyPath. The file is written
# next to the target and swapped in, so it is never left half-written.
function Write-AddinManifest([string]$Template, [string]$AssemblyPath) {
    $xml = New-Object System.Xml.XmlDocument
    $xml.Load($Template)
    $node = $xml.SelectSingleNode('/RevitAddIns/AddIn/Assembly')
    if (-not $node) { throw "No <Assembly> element in $Template" }
    $node.InnerText = $AssemblyPath

    $tmp = "$AddinManifest.tmp"
    $settings = New-Object System.Xml.XmlWriterSettings
    $settings.Indent = $true
    $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
    $writer = [System.Xml.XmlWriter]::Create($tmp, $settings)
    try { $xml.Save($writer) } finally { $writer.Close() }

    if (Test-Path -LiteralPath $AddinManifest) {
        [System.IO.File]::Replace($tmp, $AddinManifest, [NullString]::Value)
    } else {
        [System.IO.File]::Move($tmp, $AddinManifest)
    }
}

# ---- Uninstall ----
if ($Uninstall) {
    Write-Banner
    Wait-RevitClosed "uninstall $DisplayName"
    Write-Host "  Uninstalling $DisplayName..." -ForegroundColor Yellow
    Write-Host ""

    $removed = $false
    if (Test-Path -LiteralPath $AddinManifest) {
        Remove-Item -LiteralPath $AddinManifest -Force
        Write-Host "  [OK] Removed addin manifest" -ForegroundColor Green
        $removed = $true
    }
    foreach ($folder in @($PluginFolder, $StagingFolder)) {
        if (Test-Path -LiteralPath $folder) {
            Remove-Item -LiteralPath $folder -Recurse -Force
            $removed = $true
        }
    }
    Remove-ItemProperty -Path $CleanupKey -Name $CleanupValue -ErrorAction SilentlyContinue
    if ($removed) { Write-Host "  [OK] Removed plugin files" -ForegroundColor Green }

    Write-Host ""
    if ($removed) {
        Write-Host "  $DisplayName has been uninstalled." -ForegroundColor Green
    } else {
        Write-Host "  $DisplayName was not installed." -ForegroundColor Yellow
    }
    Exit-Installer 0
}

# ---- Install ----
Write-Banner

# Validate source exists
if (-not (Test-Path (Join-Path $SourceDir "$DllName.dll"))) {
    Write-Host "  [ERROR] Build output not found at:" -ForegroundColor Red
    Write-Host "          $SourceDir" -ForegroundColor Red
    Write-Host ""
    Write-Host "  Please build the solution first:" -ForegroundColor Yellow
    Write-Host "    dotnet build src\RevCode\RevCode.sln -c Release" -ForegroundColor White
    Write-Host "  or:  msbuild src\RevCode\RevCode.sln /p:Configuration=Release" -ForegroundColor White
    Exit-Installer 1
}

$template = $SourceAddin
if (-not (Test-Path -LiteralPath $template)) { $template = Join-Path $SourceDir "$AppName.addin" }
if (-not (Test-Path -LiteralPath $template)) {
    Write-Host "  [ERROR] $AppName.addin manifest not found in the package." -ForegroundColor Red
    Exit-Installer 1
}

$InstallDll = Join-Path $PluginFolder "$DllName.dll"

# Show install info
Write-Host "  Install location:"
Write-Host "    Plugin:   $PluginFolder" -ForegroundColor Gray
Write-Host "    Manifest: $AddinManifest" -ForegroundColor Gray
Write-Host ""

if (-not $Silent) {
    $confirm = Read-Host "  Proceed with installation? (Y/n)"
    if ($confirm -and $confirm -notin @("Y", "y", "yes", "")) {
        Write-Host "  Installation cancelled." -ForegroundColor Yellow
        exit 0
    }
    Write-Host ""
}

Wait-RevitClosed "install $DisplayName"

# A cleanup left by an earlier uninstall must not delete this new install.
Remove-ItemProperty -Path $CleanupKey -Name $CleanupValue -ErrorAction SilentlyContinue

# Step 1: Copy the new files into a staging folder next to the plugin folder
if (Test-Path -LiteralPath $StagingFolder) {
    Remove-Item -LiteralPath $StagingFolder -Recurse -Force
}
New-Item -ItemType Directory -Path $StagingFolder -Force | Out-Null
try {
    Copy-Item "$SourceDir\*" -Destination $StagingFolder -Recurse -Force
} catch {
    Remove-Item -LiteralPath $StagingFolder -Recurse -Force -ErrorAction SilentlyContinue
    Write-Host "  [ERROR] Could not copy the plugin files: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "          Nothing was changed." -ForegroundColor Red
    Exit-Installer 1
}
Write-Host "  [OK] Copied plugin files" -ForegroundColor Green

# Step 2: Sign the DLL if a code signing certificate is available
$StagedDll = Join-Path $StagingFolder "$DllName.dll"
$cert = $null
try {
    $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert -ErrorAction SilentlyContinue |
        Where-Object { $_.Subject -like "*Design Automation Initiatives*" -or $_.Subject -like "*Design Digitalisation Initiatives*" -or $_.Subject -like "*Irfan Irwanuddin*" } |
        Select-Object -First 1
} catch {
    $cert = $null   # no certificate store available: install unsigned
}

if ($cert) {
    $sig = Set-AuthenticodeSignature -FilePath $StagedDll -Certificate $cert -HashAlgorithm SHA256 -TimestampServer "http://timestamp.digicert.com" -ErrorAction SilentlyContinue
    if ($sig.Status -eq "Valid") {
        Write-Host "  [OK] Code-signed $DllName.dll" -ForegroundColor Green
    } else {
        Write-Host "  [--] Code signing skipped (cert not fully trusted)" -ForegroundColor DarkGray
    }
} else {
    Write-Host "  [--] Code signing skipped (no certificate found)" -ForegroundColor DarkGray
}

# Step 3: Swap the staged files in. This also clears out older installs,
# including the dated version folders earlier installers created.
if (Test-Path -LiteralPath $PluginFolder) {
    try {
        Remove-Item -LiteralPath $PluginFolder -Recurse -Force
    } catch {
        Remove-Item -LiteralPath $StagingFolder -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host "  [ERROR] The previous install could not be removed: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host "          A program may still be using it. Restart Windows, then run this again." -ForegroundColor Red
        Exit-Installer 1
    }
}
Move-Item -LiteralPath $StagingFolder -Destination $PluginFolder
Write-Host "  [OK] Installed plugin files" -ForegroundColor Green

# Step 4: Point the .addin manifest at the plugin folder
Write-AddinManifest $template $InstallDll
Write-Host "  [OK] Installed addin manifest" -ForegroundColor Green

# Step 5: Seed default script gallery files into the user script folder
$defaultScriptDir = Join-Path $ScriptDir 'src\RevCode\DefaultScripts'
$scriptUserFolder = Join-Path $env:APPDATA 'RevCode\Scripts'
if (-not (Test-Path $scriptUserFolder)) {
    New-Item -ItemType Directory -Path $scriptUserFolder -Force | Out-Null
}

if (Test-Path $defaultScriptDir) {
    # Copy any default scripts the user does not have yet; never overwrite existing files.
    # (Revit updates untouched copies of samples that were later corrected.)
    $added = 0
    foreach ($file in Get-ChildItem -Path $defaultScriptDir -Filter '*.cs' -File) {
        $target = Join-Path $scriptUserFolder $file.Name
        if (-not (Test-Path -LiteralPath $target)) {
            Copy-Item -LiteralPath $file.FullName -Destination $target
            $added++
        }
    }
    if ($added -gt 0) {
        Write-Host "  [OK] Added $added default script(s) to $scriptUserFolder" -ForegroundColor Green
    } else {
        Write-Host "  [--] Default scripts already present; existing user scripts preserved" -ForegroundColor DarkGray
    }
} else {
    Write-Host "  [--] Default scripts folder not found; gallery will start empty" -ForegroundColor DarkGray
}

# Done
Write-Host ""
Write-Host "  ======================================" -ForegroundColor Green
Write-Host "    Installation complete!" -ForegroundColor Green
Write-Host "  ======================================" -ForegroundColor Green
Write-Host ""
Write-Host "  Launch Revit $RevitVersion to use $DisplayName v$AppVersion." -ForegroundColor White
Write-Host "  The plugin will appear under the 'ExyteArchi' tab." -ForegroundColor White
Exit-Installer 0
