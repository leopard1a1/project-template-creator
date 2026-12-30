param(
    [switch]$SkipBuild,
    [switch]$SkipTests,
    [switch]$SkipInstall,
    [switch]$SkipVerify,
    [switch]$Run
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$root = Split-Path -Parent $PSScriptRoot
$config = Read-TemplateConfig -ProjectRoot $root
$paths = Get-TemplatePaths -ProjectRoot $root -Config $config

$hostExe = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
if (-not (Test-Path -LiteralPath $hostExe)) {
    $hostExe = (Get-Process -Id $PID).Path
}

function Invoke-TemplateScript {
    param(
        [Parameter(Mandatory = $true)][string]$ScriptPath,
        [string[]]$Arguments = @()
    )
    if (-not (Test-Path -LiteralPath $ScriptPath)) {
        throw "脚本不存在：$ScriptPath"
    }
    Write-Host ''
    Write-Host ('>>> ' + (Split-Path -Leaf $ScriptPath))
    & $hostExe -NoProfile -ExecutionPolicy Bypass -File $ScriptPath @Arguments
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw ("脚本失败（退出码 {0}）：{1}" -f $exitCode, $ScriptPath)
    }
}

Write-Host ('=== ' + $config.displayName + ' 本地发布：构建 → 测试 → 安装 → 校验 ===')

if ($SkipBuild) {
    Write-Host '已跳过构建（-SkipBuild）。'
} else {
    $buildScriptPath = Join-Path $root ([string]$config.buildScript)
    $buildArgs = @()
    $configuredArgs = Get-TemplateProperty -Object $config -Name 'buildArgs' -Default @()
    if ($null -ne $configuredArgs) {
        $buildArgs = @($configuredArgs | ForEach-Object { [string]$_ })
    }
    Invoke-TemplateScript -ScriptPath $buildScriptPath -Arguments $buildArgs
}

if ($SkipTests) {
    Write-Host '已跳过自动测试（-SkipTests）。'
} else {
    $testRelative = [string](Get-TemplateProperty -Object $config -Name 'testScript' -Default '')
    if ([string]::IsNullOrWhiteSpace($testRelative)) {
        Write-Host '未配置 testScript，跳过自动测试。'
    } else {
        Invoke-TemplateScript -ScriptPath (Join-Path $root $testRelative)
    }
}

if ($SkipInstall) {
    Write-Host '已跳过安装（-SkipInstall）。'
} else {
    Invoke-TemplateScript -ScriptPath (Join-Path $PSScriptRoot 'install-local.ps1')
}

if ($SkipVerify) {
    Write-Host '已跳过校验（-SkipVerify）。'
} else {
    Invoke-TemplateScript -ScriptPath (Join-Path $PSScriptRoot 'verify-local-setup.ps1')
}

Write-Host ''
Write-Host '=== 收尾结果 ==='
if (Test-Path -LiteralPath $paths.InstallExe) {
    Write-Host ('安装副本: ' + $paths.InstallExe)
    Write-Host ('SHA-256 : ' + (Get-TemplateSha256 -Path $paths.InstallExe))
    $version = ''
    try { $version = (Get-Item -LiteralPath $paths.InstallExe).VersionInfo.FileVersion } catch { }
    if ($version) { Write-Host ('文件版本: ' + $version) }
} else {
    Write-Host '未找到安装副本。'
}

if ($Run) {
    if (-not (Test-Path -LiteralPath $paths.InstallExe)) {
        throw '无法启动：安装副本不存在。'
    }
    Start-Process -FilePath $paths.InstallExe -WorkingDirectory $paths.InstallDir | Out-Null
    Write-Host '已请求启动安装副本（-Run）。若本脚本在 DSH 沙箱内运行，启动的进程仍可能继承低完整性；最终验收请由用户通过快捷方式启动。'
}

Write-Host '下一步：关闭旧窗口，由用户通过桌面或项目根目录快捷方式启动安装副本，确认版本号、图标/托盘和核心功能。'
