# 通用函数库：由同目录脚本点源（. common.ps1）引用。
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-TemplateProperty {
    param(
        [AllowNull()]$Object,
        [Parameter(Mandatory = $true)][string]$Name,
        $Default = $null
    )
    if ($null -eq $Object) { return $Default }
    $property = $Object.PSObject.Properties[$Name]
    if ($null -eq $property) { return $Default }
    return $property.Value
}

function Read-TemplateConfig {
    param([Parameter(Mandatory = $true)][string]$ProjectRoot)

    $configPath = Join-Path $ProjectRoot 'project.config.json'
    if (-not (Test-Path -LiteralPath $configPath)) {
        throw "未找到项目配置文件：$configPath"
    }
    try {
        $config = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
    } catch {
        throw "project.config.json 不是有效的 JSON：$($_.Exception.Message)"
    }

    foreach ($name in @('appName','displayName','exeName','distDir','installRoot','installSubdir','shortcutName','buildScript','createProjectShortcut','createDesktopShortcut','requireValidSignature')) {
        $value = Get-TemplateProperty -Object $config -Name $name
        if ($null -eq $value) {
            throw "project.config.json 缺少必填项：$name"
        }
    }

    foreach ($name in @('appName','displayName','exeName','distDir','installRoot','installSubdir','shortcutName','buildScript')) {
        $value = [string](Get-TemplateProperty -Object $config -Name $name)
        if ([string]::IsNullOrWhiteSpace($value) -or $value -match '__[A-Z0-9_]+__') {
            throw "project.config.json 的 `"$name`" 尚未填写（模板占位符需替换为实际值）。"
        }
    }

    foreach ($name in @('appName','exeName','installSubdir','shortcutName')) {
        $value = [string](Get-TemplateProperty -Object $config -Name $name)
        if ($value.IndexOfAny([System.IO.Path]::GetInvalidFileNameChars()) -ge 0) {
            throw "project.config.json 的 `"$name`" 不能包含文件名非法字符或路径分隔符：$value"
        }
        if ($value -eq '.' -or $value -eq '..') {
            throw "project.config.json 的 `"$name`" 不能为 . 或 .."
        }
    }

    foreach ($name in @('distDir','buildScript')) {
        $value = [string](Get-TemplateProperty -Object $config -Name $name)
        if ([System.IO.Path]::IsPathRooted($value)) {
            throw "project.config.json 的 `"$name`" 必须是项目内的相对路径。"
        }
        if ($value -match '(^|[\\/])\.\.([\\/]|$)') {
            throw "project.config.json 的 `"$name`" 不能跳出项目目录。"
        }
    }

    $installRoot = [string](Get-TemplateProperty -Object $config -Name 'installRoot')
    if (-not [System.IO.Path]::IsPathRooted($installRoot)) {
        throw 'project.config.json 的 "installRoot" 必须是绝对路径，例如 D:\Works。'
    }
    try {
        [System.IO.Path]::GetFullPath($installRoot) | Out-Null
    } catch {
        throw "project.config.json 的 `"installRoot`" 不是有效路径：$installRoot"
    }

    $testScript = [string](Get-TemplateProperty -Object $config -Name 'testScript' -Default '')
    if (-not [string]::IsNullOrWhiteSpace($testScript)) {
        if ($testScript -match '__[A-Z0-9_]+__') {
            throw 'project.config.json 的 "testScript" 尚未填写（如不需要自动测试请留空字符串）。'
        }
        if ([System.IO.Path]::IsPathRooted($testScript) -or $testScript -match '(^|[\\/])\.\.([\\/]|$)') {
            throw 'project.config.json 的 "testScript" 必须是项目内的相对路径。'
        }
    }

    return $config
}

function Get-TemplatePaths {
    param(
        [Parameter(Mandatory = $true)][string]$ProjectRoot,
        [Parameter(Mandatory = $true)]$Config
    )

    $distDir = Join-Path $ProjectRoot ([string]$Config.distDir)
    $installDir = Join-Path ([string]$Config.installRoot) ([string]$Config.installSubdir)
    $desktop = [Environment]::GetFolderPath('Desktop')
    $desktopLink = ''
    if (-not [string]::IsNullOrWhiteSpace($desktop)) {
        $desktopLink = Join-Path $desktop ([string]$Config.shortcutName + '.lnk')
    }

    [pscustomobject]@{
        DistDir          = $distDir
        DistExe          = Join-Path $distDir ([string]$Config.exeName)
        InstallDir       = $installDir
        InstallExe       = Join-Path $installDir ([string]$Config.exeName)
        ProjectShortcut  = Join-Path $ProjectRoot ([string]$Config.shortcutName + '.lnk')
        DesktopDirectory = $desktop
        DesktopShortcut  = $desktopLink
    }
}

function Get-TemplateSha256 {
    param([Parameter(Mandatory = $true)][string]$Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

$script:TemplateIntegritySource = @'
using System;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace AppTemplate
{
    public static class Integrity
    {
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetNamedSecurityInfoW")]
        private static extern int GetNamedSecurityInfo(string objectName, int objectType, int securityInfo, IntPtr owner, IntPtr group, IntPtr dacl, IntPtr sacl, out IntPtr securityDescriptor);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "ConvertSecurityDescriptorToStringSecurityDescriptorW")]
        private static extern bool ConvertSecurityDescriptorToStringSecurityDescriptor(IntPtr securityDescriptor, int revision, int securityInfo, out IntPtr stringSecurityDescriptor, out int length);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);

        public static string GetLabelSddl(string path)
        {
            IntPtr sd;
            int err = GetNamedSecurityInfo(path, 1, 0x10, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out sd);
            if (err != 0) throw new Win32Exception(err);
            try
            {
                IntPtr sddl;
                int length;
                if (!ConvertSecurityDescriptorToStringSecurityDescriptor(sd, 1, 0x10, out sddl, out length))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                try { return Marshal.PtrToStringUni(sddl) ?? ""; }
                finally { LocalFree(sddl); }
            }
            finally { LocalFree(sd); }
        }
    }
}
'@

function Get-TemplateFileLabel {
    param([Parameter(Mandatory = $true)][string]$Path)

    if (-not ('AppTemplate.Integrity' -as [type])) {
        try {
            Add-Type -TypeDefinition $script:TemplateIntegritySource -Language CSharp -ErrorAction Stop
        } catch {
            $compileError = $_.Exception.Message
        }
    }

    if ('AppTemplate.Integrity' -as [type]) {
        try {
            $sddl = [AppTemplate.Integrity]::GetLabelSddl($Path)
        } catch {
            throw "无法读取完整性标签：$Path（$($_.Exception.Message)）"
        }
    } else {
        $icaclsOutput = @(& icacls.exe $Path 2>&1)
        $icaclsExit = $LASTEXITCODE
        if ($icaclsExit -ne 0) {
            throw "无法读取完整性标签：$Path（编译检测组件失败：$compileError；icacls 退出码：$icaclsExit）。请改用普通 PowerShell 运行，或在 DSH 中申请完整权限后重试。"
        }
        $sddl = ($icaclsOutput | Out-String)
    }

    if ([string]::IsNullOrWhiteSpace($sddl)) { return 'Medium' }
    if ($sddl -match 'Low Mandatory Level' -or $sddl -match 'S-1-16-4096') { return 'Low' }
    if ($sddl -match 'Medium Mandatory Level' -or $sddl -match 'S-1-16-8192') { return 'Medium' }
    if ($sddl -match 'High Mandatory Level' -or $sddl -match 'S-1-16-12288') { return 'High' }
    if ($sddl -match 'System Mandatory Level' -or $sddl -match 'S-1-16-16384') { return 'System' }

    $labelMatches = [regex]::Matches($sddl, '\(ML;[^)]*;(?<sid>[^;)]+)\)')
    if ($labelMatches.Count -gt 0) {
        $sid = $labelMatches[$labelMatches.Count - 1].Groups['sid'].Value
        switch ($sid) {
            'LW' { return 'Low' }
            'ME' { return 'Medium' }
            'HI' { return 'High' }
            'SI' { return 'System' }
            'S-1-16-4096' { return 'Low' }
            'S-1-16-8192' { return 'Medium' }
            'S-1-16-12288' { return 'High' }
            'S-1-16-16384' { return 'System' }
        }
    }

    # 没有显式 Mandatory Label ACE 的对象按 Windows 默认值视为 Medium。
    if ($sddl -notmatch '\(ML;' -and $sddl -notmatch 'Mandatory Level') { return 'Medium' }
    return ('Unknown(' + $sddl + ')')
}
