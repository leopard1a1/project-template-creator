$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$root = Split-Path -Parent $PSScriptRoot
$config = Read-TemplateConfig -ProjectRoot $root
$paths = Get-TemplatePaths -ProjectRoot $root -Config $config

if (-not (Test-Path -LiteralPath $paths.DistExe)) {
    throw "未找到构建产物：$($paths.DistExe)。请先运行构建脚本。"
}

# 安装目录不能与源码项目目录相同或互相包含，避免把构建产物混入源码目录。
$projectFull = [System.IO.Path]::GetFullPath($root).TrimEnd('\')
$installFull = [System.IO.Path]::GetFullPath($paths.InstallDir).TrimEnd('\')
$separator = [System.IO.Path]::DirectorySeparatorChar
if ([string]::Equals($projectFull, $installFull, [System.StringComparison]::OrdinalIgnoreCase) -or
    $projectFull.StartsWith($installFull + $separator, [System.StringComparison]::OrdinalIgnoreCase) -or
    $installFull.StartsWith($projectFull + $separator, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "安装目录与源码项目目录重叠：$($paths.InstallDir)。请修改 project.config.json 的 installRoot 或 installSubdir，使用独立的安装文件夹。"
}

# 首次安装时目标不应是已有其它内容的目录；重复安装时必须有本样板的安装标记且应用标识一致。
$markerPath = Join-Path $paths.InstallDir '.template-install.json'
if (Test-Path -LiteralPath $paths.InstallDir) {
    $existingItems = @(Get-ChildItem -LiteralPath $paths.InstallDir -Force -ErrorAction Stop)
    if ($existingItems.Count -gt 0) {
        if (-not (Test-Path -LiteralPath $markerPath)) {
            throw "安装目录已存在且不是空目录，也没有本样板的安装标记：$($paths.InstallDir)。请修改 project.config.json 的 installSubdir，避免覆盖或混入其他目录。"
        }
        try {
            $existingMarker = Get-Content -LiteralPath $markerPath -Raw -Encoding UTF8 | ConvertFrom-Json
        } catch {
            throw "安装目录中的安装标记无法读取：$markerPath"
        }
        if ([string]$existingMarker.appName -ne [string]$config.appName) {
            throw "安装目录已被其他应用使用（标记 appName=$($existingMarker.appName)）：$($paths.InstallDir)"
        }
    }
}

try {
    New-Item -ItemType Directory -Force -Path $paths.InstallDir -ErrorAction Stop | Out-Null
} catch {
    throw "无法创建安装目录：$($paths.InstallDir)。$($_.Exception.Message) 如果当前在 DSH 沙箱内运行，请申请完整权限或在普通 PowerShell 中运行本脚本。"
}

$marker = [ordered]@{
    appName     = [string]$config.appName
    exeName     = [string]$config.exeName
    sourceHash  = ''
    installedAt = (Get-Date).ToString('o')
}
$marker | ConvertTo-Json | Set-Content -LiteralPath $markerPath -Encoding UTF8

try {
    Get-ChildItem -LiteralPath $paths.DistDir -Force -ErrorAction Stop | ForEach-Object {
        if ($_.PSIsContainer) {
            Copy-Item -LiteralPath $_.FullName -Destination $paths.InstallDir -Recurse -Force -ErrorAction Stop
        } else {
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $paths.InstallDir $_.Name) -Force -ErrorAction Stop
        }
    }
} catch {
    throw "复制构建产物到安装目录失败：$($_.Exception.Message) 请先完全退出正在运行的应用，再重试。"
}

if (-not (Test-Path -LiteralPath $paths.InstallExe)) {
    throw "安装目录中未找到可执行文件：$($paths.InstallExe)"
}

$sourceHash = Get-TemplateSha256 -Path $paths.DistExe
$installedHash = Get-TemplateSha256 -Path $paths.InstallExe
if ($sourceHash -ne $installedHash) {
    throw '安装副本与构建产物的 SHA-256 不一致。'
}

$label = $null
try {
    $label = Get-TemplateFileLabel -Path $paths.InstallExe
} catch {
    Write-Warning ('无法读取完整性标签：' + $_.Exception.Message + ' 请在普通 PowerShell 中运行 verify-local-setup.ps1 完成校验。')
}
if ($label -eq 'Low') {
    throw "安装副本仍带 Low 完整性标签：$($paths.InstallExe)。安装目录可能位于低完整性位置，请更换到普通用户目录后再试。"
}
if ($label) {
    Write-Host ('完整性标签: ' + $label + '（非 Low）')
}

$marker['sourceHash'] = $installedHash
$marker['installedAt'] = (Get-Date).ToString('o')
$marker | ConvertTo-Json | Set-Content -LiteralPath $markerPath -Encoding UTF8

& (Join-Path $PSScriptRoot 'create-shortcut.ps1') -ExePath $paths.InstallExe

Write-Host ('已安装: ' + $paths.InstallExe)
Write-Host ('SHA-256: ' + $installedHash)
