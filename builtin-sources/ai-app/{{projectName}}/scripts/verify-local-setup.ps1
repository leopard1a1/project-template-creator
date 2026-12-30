$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'common.ps1')

$root = Split-Path -Parent $PSScriptRoot
$config = Read-TemplateConfig -ProjectRoot $root
$paths = Get-TemplatePaths -ProjectRoot $root -Config $config

$script:failures = 0
$script:checks = 0

function Test-TemplateCheck {
    param(
        [bool]$Condition,
        [string]$Name,
        [string]$Detail = ''
    )
    $script:checks++
    if ($Condition) {
        Write-Host ('  [通过] ' + $Name)
    } else {
        $script:failures++
        if ($Detail) {
            Write-Host ('  [失败] ' + $Name + '：' + $Detail)
        } else {
            Write-Host ('  [失败] ' + $Name)
        }
    }
}

Write-Host ('== 本地安装校验：' + $config.displayName + ' ==')

$installedExists = Test-Path -LiteralPath $paths.InstallExe
$distExists = Test-Path -LiteralPath $paths.DistExe
Test-TemplateCheck $installedExists ('安装副本存在：' + $paths.InstallExe)
Test-TemplateCheck $distExists ('构建产物存在：' + $paths.DistExe)

if ($installedExists -and $distExists) {
    $installedHash = Get-TemplateSha256 -Path $paths.InstallExe
    $distHash = Get-TemplateSha256 -Path $paths.DistExe
    Test-TemplateCheck ($installedHash -eq $distHash) '安装副本与构建产物 SHA-256 一致' ('dist=' + $distHash + '；installed=' + $installedHash)
}

if ($installedExists) {
    $installedHash = Get-TemplateSha256 -Path $paths.InstallExe
    Write-Host ('  SHA-256: ' + $installedHash)
    $version = ''
    try {
        $version = (Get-Item -LiteralPath $paths.InstallExe).VersionInfo.FileVersion
    } catch {
    }
    if ($version) {
        Write-Host ('  文件版本: ' + $version)
    } else {
        Write-Host '  文件版本: (无文件版本信息)'
    }

    try {
        $label = Get-TemplateFileLabel -Path $paths.InstallExe
        Test-TemplateCheck ($label -ne 'Low' -and $label -notlike 'Unknown*') ('安装副本不带 Low 完整性标签（实际：' + $label + '）')
    } catch {
        Test-TemplateCheck $false '可读取安装副本的完整性标签' $_.Exception.Message
    }

    $signature = Get-AuthenticodeSignature -LiteralPath $paths.InstallExe
    if ([bool]$config.requireValidSignature) {
        Test-TemplateCheck ($signature.Status -eq 'Valid') ('签名状态为 Valid（实际：' + $signature.Status + '）')
    } else {
        Test-TemplateCheck ($signature.Status -eq 'Valid' -or $signature.Status -eq 'NotSigned') ('签名状态正常（实际：' + $signature.Status + '；未强制要求签名）')
    }
}

$shell = New-Object -ComObject WScript.Shell

function Test-TemplateShortcut {
    param(
        [string]$LinkPath,
        [string]$Kind
    )
    Test-TemplateCheck (Test-Path -LiteralPath $LinkPath) ($Kind + '快捷方式存在：' + $LinkPath)
    if (-not (Test-Path -LiteralPath $LinkPath)) { return }

    $shortcut = $shell.CreateShortcut($LinkPath)

    $expectedTarget = [System.IO.Path]::GetFullPath($paths.InstallExe)
    $actualTarget = ''
    try {
        if ($shortcut.TargetPath) {
            $actualTarget = [System.IO.Path]::GetFullPath($shortcut.TargetPath)
        }
    } catch {
    }
    Test-TemplateCheck ([string]::Equals($actualTarget, $expectedTarget, [System.StringComparison]::OrdinalIgnoreCase)) ($Kind + '快捷方式指向安装副本') ('实际：' + $shortcut.TargetPath)

    $expectedDir = [System.IO.Path]::GetFullPath($paths.InstallDir)
    $actualDir = ''
    try {
        if ($shortcut.WorkingDirectory) {
            $actualDir = [System.IO.Path]::GetFullPath($shortcut.WorkingDirectory)
        }
    } catch {
    }
    Test-TemplateCheck ([string]::Equals($actualDir, $expectedDir, [System.StringComparison]::OrdinalIgnoreCase)) ($Kind + '快捷方式工作目录正确') ('实际：' + $shortcut.WorkingDirectory)

    Test-TemplateCheck ($shortcut.IconLocation -like ($paths.InstallExe + '*')) ($Kind + '快捷方式图标路径正确') ('实际：' + $shortcut.IconLocation)
    Test-TemplateCheck ($shortcut.Description -eq [string]$config.displayName) ($Kind + '快捷方式描述正确') ('实际：' + $shortcut.Description)
}

if ([bool]$config.createProjectShortcut) {
    Test-TemplateShortcut -LinkPath $paths.ProjectShortcut -Kind '项目根目录'
}
if ([bool]$config.createDesktopShortcut) {
    if (-not $paths.DesktopShortcut) {
        Test-TemplateCheck $false '桌面目录存在'
    } else {
        Test-TemplateShortcut -LinkPath $paths.DesktopShortcut -Kind '桌面'
    }
}

Write-Host ''
if ($script:failures -eq 0) {
    Write-Host ('本地安装验收通过（共 ' + $script:checks + ' 项检查）。')
    Write-Host ('请由用户通过快捷方式启动安装副本进行人工验收：' + $paths.InstallExe)
    exit 0
} else {
    Write-Host ('本地安装验收失败 ' + $script:failures + ' 项（共 ' + $script:checks + ' 项检查）。')
    exit 1
}
