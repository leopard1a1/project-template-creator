param(
    [string]$ExePath = '',
    [string]$Thumbprint = '',
    [string]$PfxPath = '',
    [string]$TimestampServer = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $ExePath) { $ExePath = Join-Path $root 'dist\ProjectTemplateCreator.exe' }
if (-not (Test-Path -LiteralPath $ExePath)) { throw "Executable not found: $ExePath" }
$ExePath = (Resolve-Path -LiteralPath $ExePath).Path
$subject = 'CN=Project Template Creator (Local)'
$codeSigningEku = '1.3.6.1.5.5.7.3.3'
$cert = $null
if ($PfxPath) {
    if (-not (Test-Path -LiteralPath $PfxPath)) { throw "PFX certificate not found: $PfxPath" }
    $passwordText = $env:PTC_SIGN_PFX_PASSWORD
    if ($passwordText) { $secure = ConvertTo-SecureString -String $passwordText -AsPlainText -Force }
    else { $secure = Read-Host -Prompt 'PFX password' -AsSecureString }
    $cert = New-Object System.Security.Cryptography.X509Certificates.X509Certificate2($PfxPath, $secure, [System.Security.Cryptography.X509Certificates.X509KeyStorageFlags]::EphemeralKeySet)
} else {
    if (-not $Thumbprint) {
        $infoPath = Join-Path $env:LOCALAPPDATA 'ProjectTemplateCreator\signing\local-signing-info.json'
        if (Test-Path -LiteralPath $infoPath) {
            $info = Get-Content -LiteralPath $infoPath -Raw -Encoding UTF8 | ConvertFrom-Json
            $Thumbprint = [string]$info.Thumbprint
        }
    }
    if ($Thumbprint) {
        $cert = Get-ChildItem -Path Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq $Thumbprint } | Select-Object -First 1
    } else {
        $cert = Get-ChildItem -Path Cert:\CurrentUser\My | Where-Object {
            $_.Subject -eq $subject -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) -and
            (@($_.EnhancedKeyUsageList.ObjectId) -contains $codeSigningEku)
        } | Sort-Object NotAfter -Descending | Select-Object -First 1
    }
    if (-not $cert) { throw 'No local code signing certificate found. Run scripts\setup-local-signing.ps1 first.' }
}
if (-not $cert.HasPrivateKey) { throw 'The selected code signing certificate has no accessible private key.' }
if (-not (@($cert.EnhancedKeyUsageList.ObjectId) -contains $codeSigningEku)) { throw 'The selected certificate is not a code signing certificate.' }
$now = Get-Date
if ($cert.NotBefore -gt $now -or $cert.NotAfter -le $now) { throw 'The selected code signing certificate is not currently valid.' }
$signParameters = @{ FilePath = $ExePath; Certificate = $cert; HashAlgorithm = 'SHA256' }
if ($TimestampServer) { $signParameters.TimestampServer = $TimestampServer }
$result = Set-AuthenticodeSignature @signParameters
if ($result.Status -ne 'Valid') { throw ('Signing failed: ' + $result.Status + ' ' + $result.StatusMessage) }
$verification = Get-AuthenticodeSignature -LiteralPath $ExePath
if ($verification.Status -ne 'Valid') { throw 'Signature verification failed.' }
if (-not $verification.SignerCertificate -or $verification.SignerCertificate.Thumbprint -ne $cert.Thumbprint) { throw 'Unexpected signer certificate.' }
Write-Host ('Signed and verified: ' + $ExePath)
Write-Host ('  Signer: ' + $verification.SignerCertificate.Subject)
Write-Host ('  Status: ' + $verification.Status)
