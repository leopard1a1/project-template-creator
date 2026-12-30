param(
    [string]$ExePath = ''
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$root = Split-Path -Parent $PSScriptRoot
$config = Read-TemplateConfig -ProjectRoot $root
$paths = Get-TemplatePaths -ProjectRoot $root -Config $config

if ([string]::IsNullOrWhiteSpace($ExePath)) { $ExePath = $paths.InstallExe }
if (-not (Test-Path -LiteralPath $ExePath)) {
    throw "可执行文件不存在：$ExePath。请先运行 install-local.ps1。"
}
$ExePath = (Resolve-Path -LiteralPath $ExePath).Path
$exeDir = Split-Path -Parent $ExePath

$ownedTargets = @()
foreach ($candidate in @($ExePath, $paths.InstallExe, $paths.DistExe)) {
    try {
        if ($candidate -and (Test-Path -LiteralPath $candidate)) {
            $ownedTargets += [System.IO.Path]::GetFullPath($candidate)
        }
    } catch {
    }
}

$shell = New-Object -ComObject WScript.Shell

function New-OrUpdate-TemplateShortcut {
    param(
        [Parameter(Mandatory = $true)][string]$Directory,
        [Parameter(Mandatory = $true)][string]$LinkPath
    )
    if (-not (Test-Path -LiteralPath $Directory)) {
        throw "快捷方式目录不存在：$Directory"
    }
    $isUpdate = Test-Path -LiteralPath $LinkPath
    if ($isUpdate) {
        $existing = $shell.CreateShortcut($LinkPath)
        $existingTarget = ''
        try {
            if ($existing.TargetPath) {
                $existingTarget = [System.IO.Path]::GetFullPath($existing.TargetPath)
            }
        } catch {
            $existingTarget = ''
        }
        $isOwned = $false
        foreach ($owned in $ownedTargets) {
            if ([string]::Equals($existingTarget, $owned, [System.StringComparison]::OrdinalIgnoreCase)) {
                $isOwned = $true
                break
            }
        }
        if (-not $existingTarget -or -not $isOwned) {
            Write-Warning ("跳过同名但指向其他目标的快捷方式：" + $LinkPath + " -> " + $existing.TargetPath)
            return $false
        }
    }

    $shortcut = $shell.CreateShortcut($LinkPath)
    $shortcut.TargetPath = $ExePath
    $shortcut.WorkingDirectory = $exeDir
    $shortcut.IconLocation = $ExePath + ',0'
    $shortcut.Description = [string]$config.displayName
    $shortcut.Save()
    if ($isUpdate) {
        Write-Host ('已更新快捷方式: ' + $LinkPath)
    } else {
        Write-Host ('已创建快捷方式: ' + $LinkPath)
    }
    return $true
}

$ok = $true
$created = 0

if ([bool]$config.createProjectShortcut) {
    if (New-OrUpdate-TemplateShortcut -Directory $root -LinkPath $paths.ProjectShortcut) {
        $created++
    } else {
        $ok = $false
    }
}

if ([bool]$config.createDesktopShortcut) {
    if (-not $paths.DesktopDirectory -or -not (Test-Path -LiteralPath $paths.DesktopDirectory)) {
        throw '找不到当前用户的桌面目录。'
    }
    if (New-OrUpdate-TemplateShortcut -Directory $paths.DesktopDirectory -LinkPath $paths.DesktopShortcut) {
        $created++
    } else {
        $ok = $false
    }
}

if (-not $ok) {
    throw '一个或多个快捷方式因与现有同名项冲突而未创建；请先手动处理冲突项。'
}
if ($created -eq 0) {
    Write-Host '未启用任何快捷方式创建（createProjectShortcut / createDesktopShortcut 均为 false）。'
}
