$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$distExe = Join-Path $root 'dist\ProjectTemplateCreator.exe'
if (-not (Test-Path -LiteralPath $distExe)) { throw "Built executable not found: $distExe" }
$installDir = Join-Path $env:LOCALAPPDATA 'Programs\ProjectTemplateCreator'
$installExe = Join-Path $installDir 'ProjectTemplateCreator.exe'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
$hotSwapped = $false
try {
    Copy-Item -LiteralPath $distExe -Destination $installExe -Force
} catch {
    # Windows allows a running exe to be renamed. Move the old image aside, then install the new one at the normal path.
    $oldExe = Join-Path $installDir ('ProjectTemplateCreator.old-' + (Get-Date).ToString('yyyyMMdd-HHmmss') + '.exe')
    try {
        Move-Item -LiteralPath $installExe -Destination $oldExe -Force
        Copy-Item -LiteralPath $distExe -Destination $installExe -Force
        $hotSwapped = $true
    } catch {
        if ((Test-Path -LiteralPath $oldExe) -and -not (Test-Path -LiteralPath $installExe)) {
            try { Move-Item -LiteralPath $oldExe -Destination $installExe -Force } catch { }
        }
        throw ('Could not replace the installed executable. Close running instances of 工程模板创建器 first. ' + $_.Exception.Message)
    }
}
$sourceHash = (Get-FileHash -LiteralPath $distExe -Algorithm SHA256).Hash
$installedHash = (Get-FileHash -LiteralPath $installExe -Algorithm SHA256).Hash
if ($sourceHash -ne $installedHash) { throw 'Installed executable hash does not match the built executable.' }
$iconSource = Join-Path $root 'assets\app.ico'
$iconTarget = Join-Path $installDir 'ProjectTemplateCreator.ico'
if (Test-Path -LiteralPath $iconSource) { Copy-Item -LiteralPath $iconSource -Destination $iconTarget -Force }
$sums = Join-Path $root 'dist\SHA256SUMS.txt'
if (Test-Path -LiteralPath $sums) { Copy-Item -LiteralPath $sums -Destination (Join-Path $installDir 'SHA256SUMS.txt') -Force }
& (Join-Path $PSScriptRoot 'create-shortcut.ps1') -ExePath $installExe
Write-Host ('Installed: ' + $installExe)
Write-Host ('SHA-256  : ' + $installedHash.ToLowerInvariant())
if ($hotSwapped) { Write-Warning 'An older running instance was left untouched. Close all old windows, then start again from the shortcut to use the new version.' }
