param([string]$ExePath = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $ExePath) { $ExePath = Join-Path $root 'dist\ProjectTemplateCreator.exe' }
if (-not (Test-Path -LiteralPath $ExePath)) { throw "Executable not found: $ExePath. Build the application first." }
$ExePath = (Resolve-Path -LiteralPath $ExePath).Path
$distDirectory = Split-Path -Parent $ExePath
$shortcutIcon = Join-Path $distDirectory 'ProjectTemplateCreator.ico'
if (-not (Test-Path -LiteralPath $shortcutIcon)) { $shortcutIcon = Join-Path $root 'assets\app.ico' }
$ownedTargets = @()
foreach ($candidate in @($ExePath, (Join-Path $root 'dist\ProjectTemplateCreator.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\ProjectTemplateCreator\ProjectTemplateCreator.exe'))) {
    try { if ($candidate -and (Test-Path -LiteralPath $candidate)) { $ownedTargets += [IO.Path]::GetFullPath($candidate) } } catch { }
}
$desktop = [Environment]::GetFolderPath('Desktop')
if (-not $desktop -or -not (Test-Path -LiteralPath $desktop)) { throw 'The current user Desktop folder could not be located.' }
$shell = New-Object -ComObject WScript.Shell

function New-OrUpdate-Shortcut {
    param([string]$Directory)
    $linkPath = Join-Path $Directory '工程模板创建器.lnk'
    $isUpdate = Test-Path -LiteralPath $linkPath
    if ($isUpdate) {
        $existing = $shell.CreateShortcut($linkPath)
        $existingTarget = ''
        try { if ($existing.TargetPath) { $existingTarget = [IO.Path]::GetFullPath($existing.TargetPath) } } catch { }
        $isOwned = $false
        foreach ($owned in $ownedTargets) {
            if ([string]::Equals($existingTarget, $owned, [StringComparison]::OrdinalIgnoreCase)) { $isOwned = $true; break }
        }
        if (-not $isOwned) {
            Write-Warning ('Skip existing shortcut that points to another target: ' + $linkPath + ' -> ' + $existing.TargetPath)
            return $false
        }
    }
    $shortcut = $shell.CreateShortcut($linkPath)
    $shortcut.TargetPath = $ExePath
    $shortcut.WorkingDirectory = $distDirectory
    if (Test-Path -LiteralPath $shortcutIcon) { $shortcut.IconLocation = $shortcutIcon + ',0' }
    else { $shortcut.IconLocation = $ExePath + ',0' }
    $shortcut.Description = '工程模板创建器'
    $shortcut.Save()
    $verb = 'Created'
    if ($isUpdate) { $verb = 'Updated' }
    Write-Host ($verb + ' shortcut: ' + $linkPath)
    return $true
}
$ok = $true
if (-not (New-OrUpdate-Shortcut -Directory $root)) { $ok = $false }
if (-not (New-OrUpdate-Shortcut -Directory $desktop)) { $ok = $false }
if (-not $ok) { throw 'One or more shortcuts were not created because an unrelated item already used the same name.' }
