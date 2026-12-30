$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$distExe = Join-Path $root 'dist\ProjectTemplateCreator.exe'
$installedExe = Join-Path $env:LOCALAPPDATA 'Programs\ProjectTemplateCreator\ProjectTemplateCreator.exe'
$ico = Join-Path $root 'assets\app.ico'
$infoPath = Join-Path $env:LOCALAPPDATA 'ProjectTemplateCreator\signing\local-signing-info.json'
$failures = 0
function Check {
    param([bool]$Condition, [string]$Name)
    if ($Condition) { Write-Host ('  [通过] ' + $Name) }
    else { $script:failures++; Write-Host ('  [失败] ' + $Name) }
}

Write-Host '== 新程序签名与版本 =='
Check (Test-Path -LiteralPath $infoPath) '本机签名信息存在'
if (Test-Path -LiteralPath $infoPath) {
    $info = Get-Content -LiteralPath $infoPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $cert = Get-Item -LiteralPath ('Cert:\CurrentUser\My\' + $info.Thumbprint) -ErrorAction SilentlyContinue
    Check ($null -ne $cert) '证书存在于当前用户个人存储'
    if ($cert) {
        Check $cert.HasPrivateKey '证书含当前用户私钥'
        Check (@($cert.EnhancedKeyUsageList.ObjectId) -contains '1.3.6.1.5.5.7.3.3') '证书具有代码签名用途'
        $chain = New-Object System.Security.Cryptography.X509Certificates.X509Chain
        $chain.ChainPolicy.RevocationMode = [System.Security.Cryptography.X509Certificates.X509RevocationMode]::NoCheck
        Check ($chain.Build($cert)) '本机证书链验证通过'
        $chain.Dispose()
    }
    Check ($null -ne (Get-ChildItem Cert:\CurrentUser\Root -ErrorAction SilentlyContinue | Where-Object Thumbprint -eq $info.Thumbprint | Select-Object -First 1)) '证书位于当前用户受信任根'
    Check ($null -ne (Get-ChildItem Cert:\CurrentUser\TrustedPublisher -ErrorAction SilentlyContinue | Where-Object Thumbprint -eq $info.Thumbprint | Select-Object -First 1)) '证书位于当前用户受信任发布者'
    foreach ($path in @($distExe, $installedExe)) {
        Check (Test-Path -LiteralPath $path) ('程序存在：' + $path)
        if (Test-Path -LiteralPath $path) {
            $signature = Get-AuthenticodeSignature -LiteralPath $path
            Check ($signature.Status -eq 'Valid') ('签名状态为 Valid：' + $path)
            Check ($signature.SignerCertificate -and $signature.SignerCertificate.Thumbprint -eq $info.Thumbprint) ('签名证书匹配：' + $path)
            Check ((Get-Item -LiteralPath $path).VersionInfo.FileVersion -eq '1.0.1.0') ('文件版本为 1.0.1.0：' + $path)
        }
    }
    if ((Test-Path -LiteralPath $distExe) -and (Test-Path -LiteralPath $installedExe)) {
        Check ((Get-FileHash -LiteralPath $distExe -Algorithm SHA256).Hash -eq (Get-FileHash -LiteralPath $installedExe -Algorithm SHA256).Hash) '安装副本与构建产物哈希一致'
    }
}

Write-Host ''
Write-Host '== 图标与快捷方式 =='
Check (Test-Path -LiteralPath $ico) 'assets\app.ico 存在'
if (Test-Path -LiteralPath $ico) {
    $bytes = [IO.File]::ReadAllBytes($ico)
    $count = [int]$bytes[4] + ([int]$bytes[5] -shl 8)
    $sizes = @()
    for ($i = 0; $i -lt $count; $i++) {
        $width = [int]$bytes[6 + ($i * 16)]
        if ($width -eq 0) { $width = 256 }
        $sizes += $width
    }
    foreach ($expected in 16, 20, 24, 32, 40, 48, 64, 128, 256) { Check ($sizes -contains $expected) ('ICO 包含 ' + $expected + ' 像素') }
}
if (Test-Path -LiteralPath $installedExe) {
    try {
        $icon = [System.Drawing.Icon]::ExtractAssociatedIcon($installedExe)
        Check ($null -ne $icon) '可从安装副本提取关联图标'
        if ($icon) { $icon.Dispose() }
    } catch { Check $false ('提取图标失败：' + $_.Exception.Message) }
}
$desktop = [Environment]::GetFolderPath('Desktop')
$shell = New-Object -ComObject WScript.Shell
foreach ($link in @((Join-Path $root '工程模板创建器.lnk'), (Join-Path $desktop '工程模板创建器.lnk'))) {
    Check (Test-Path -LiteralPath $link) ('快捷方式存在：' + $link)
    if (Test-Path -LiteralPath $link) {
        $shortcut = $shell.CreateShortcut($link)
        Check ([string]::Equals([IO.Path]::GetFullPath($shortcut.TargetPath), [IO.Path]::GetFullPath($installedExe), [StringComparison]::OrdinalIgnoreCase)) ('快捷方式指向安装副本：' + $link)
        Check ([string]::Equals([IO.Path]::GetFullPath($shortcut.WorkingDirectory), [IO.Path]::GetDirectoryName($installedExe), [StringComparison]::OrdinalIgnoreCase)) ('工作目录正确：' + $link)
        Check (($shortcut.IconLocation -like ($installedExe + '*')) -or ($shortcut.IconLocation -like (Join-Path (Split-Path -Parent $installedExe) 'ProjectTemplateCreator.ico*'))) ('图标路径正确：' + $link)
        Check ($shortcut.Description -eq '工程模板创建器') ('描述正确：' + $link)
    }
}
Write-Host ''
if ($failures -eq 0) { Write-Host '本机签名、版本、图标和快捷方式验收全部通过。'; exit 0 }
Write-Host ('本机验收失败 ' + $failures + ' 项。')
exit 1
