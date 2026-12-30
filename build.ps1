param(
    [switch]$SkipSign,
    [switch]$RequireSignature,
    [string]$Thumbprint = '',
    [string]$PfxPath = '',
    [string]$TimestampServer = ''
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw '.NET Framework 4.x csc.exe was not found.' }
if ($SkipSign -and $RequireSignature) { throw '-SkipSign and -RequireSignature cannot be used together.' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$out = Join-Path $dist 'ProjectTemplateCreator.exe'
$iconPath = Join-Path $root 'assets\app.ico'
$manifestPath = Join-Path $root 'src\app.manifest'
$builtinRoot = Join-Path $root 'builtin-sources\ai-app'
if (-not (Test-Path -LiteralPath $iconPath)) { throw "Application icon not found: $iconPath" }
if (-not (Test-Path -LiteralPath $builtinRoot)) { throw "Built-in AI template content not found: $builtinRoot" }
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })
$resources = @(
    "/resource:$iconPath,ProjectTemplateCreator.app.ico",
    "/resource:$(Join-Path $root 'assets\app-icon-256.png'),ProjectTemplateCreator.icons.app.png"
)
foreach ($iconFile in Get-ChildItem -LiteralPath (Join-Path $root 'assets\ui-icons') -Filter '*.png') {
    $resources += "/resource:$($iconFile.FullName),ProjectTemplateCreator.icons.$($iconFile.BaseName).png"
}
foreach ($file in Get-ChildItem -LiteralPath $builtinRoot -Recurse -File -Force) {
    $relative = $file.FullName.Substring($builtinRoot.Length + 1).Replace('\', '/')
    $logical = 'ProjectTemplateCreator.Builtin.ai-app~' + $relative
    $resources += "/resource:$($file.FullName),$logical"
}

$compilerArgs = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    '/codepage:65001',
    '/debug-',
    "/out:$out",
    "/win32icon:$iconPath",
    "/win32manifest:$manifestPath",
    '/reference:System.dll',
    '/reference:System.Core.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Runtime.Serialization.dll'
) + $resources + $sources

& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) { throw "Build failed. csc exit code: $LASTEXITCODE" }

$signed = $false
if ($SkipSign) {
    Write-Warning 'Signing skipped as requested (-SkipSign). The output executable is unsigned.'
} else {
    $infoPath = Join-Path $env:LOCALAPPDATA 'ProjectTemplateCreator\signing\local-signing-info.json'
    $subject = 'CN=Project Template Creator (Local)'
    $hasSigningInput = (Test-Path -LiteralPath $infoPath) -or $Thumbprint -or $PfxPath
    if (-not $hasSigningInput) {
        $localCert = Get-ChildItem -Path Cert:\CurrentUser\My -ErrorAction SilentlyContinue | Where-Object {
            $_.Subject -eq $subject -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) -and
            (@($_.EnhancedKeyUsageList.ObjectId) -contains '1.3.6.1.5.5.7.3.3')
        } | Select-Object -First 1
        if ($localCert) { $hasSigningInput = $true }
    }
    if ($hasSigningInput) {
        $signScript = Join-Path $root 'scripts\sign.ps1'
        $signArgs = @{ ExePath = $out }
        if ($Thumbprint) { $signArgs.Thumbprint = $Thumbprint }
        if ($PfxPath) { $signArgs.PfxPath = $PfxPath }
        if ($TimestampServer) { $signArgs.TimestampServer = $TimestampServer }
        & $signScript @signArgs
        if ($LASTEXITCODE -ne 0) { throw "Signing script failed with exit code $LASTEXITCODE" }
        $verification = Get-AuthenticodeSignature -LiteralPath $out
        if ($verification.Status -ne 'Valid') { throw ('Signing verification failed: ' + $verification.Status + ' ' + $verification.StatusMessage) }
        $signed = $true
    } else {
        Write-Warning 'No local signing certificate or signing parameters were found. The output executable is unsigned; run scripts\setup-local-signing.ps1 first.'
    }
}
if ($RequireSignature -and -not $signed) { throw 'A valid code signature is required, but signing was not performed.' }

$hash = (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'), $hash + '  ProjectTemplateCreator.exe' + [Environment]::NewLine, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "Built: $out"
Write-Host "SHA256: $hash"
if ($signed) {
    $final = Get-AuthenticodeSignature -LiteralPath $out
    Write-Host ('Signature: ' + $final.Status + ' (' + $final.SignerCertificate.Subject + ')')
}
