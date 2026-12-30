$ErrorActionPreference = 'Stop'
$subject = 'CN=Project Template Creator (Local)'
$signingDir = Join-Path $env:LOCALAPPDATA 'ProjectTemplateCreator\signing'
$infoPath = Join-Path $signingDir 'local-signing-info.json'
$cerPath = Join-Path $signingDir 'local-code-signing.cer'
$codeSigningEku = '1.3.6.1.5.5.7.3.3'
New-Item -ItemType Directory -Force -Path $signingDir | Out-Null

function Find-Cert {
    $now = Get-Date
    Get-ChildItem -Path Cert:\CurrentUser\My | Where-Object {
        $_.Subject -eq $subject -and $_.HasPrivateKey -and $_.NotBefore -le $now -and $_.NotAfter -gt $now -and
        (@($_.EnhancedKeyUsageList.ObjectId) -contains $codeSigningEku)
    } | Sort-Object NotAfter -Descending | Select-Object -First 1
}

$cert = Find-Cert
if (-not $cert) {
    Write-Host 'Creating current-user code signing certificate...'
    $cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject $subject -KeyAlgorithm RSA -KeyLength 3072 `
        -HashAlgorithm SHA256 -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(5)
    if (-not $cert) { throw 'Failed to create the local code signing certificate.' }
}
Export-Certificate -Cert $cert -FilePath $cerPath -Type CERT -Force | Out-Null
foreach ($store in @('Root', 'TrustedPublisher')) {
    $existing = Get-ChildItem -Path ('Cert:\CurrentUser\' + $store) -ErrorAction SilentlyContinue |
        Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
    if (-not $existing) {
        Write-Host ('Installing the public certificate into CurrentUser\' + $store + '...')
        Import-Certificate -FilePath $cerPath -CertStoreLocation ('Cert:\CurrentUser\' + $store) -ErrorAction Stop | Out-Null
    }
}
$rootCert = Get-ChildItem Cert:\CurrentUser\Root | Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
$publisherCert = Get-ChildItem Cert:\CurrentUser\TrustedPublisher | Where-Object { $_.Thumbprint -eq $cert.Thumbprint } | Select-Object -First 1
if (-not $rootCert -or -not $publisherCert) { throw 'The local certificate is not trusted in both current-user stores.' }
$sha = [System.Security.Cryptography.SHA256]::Create()
try { $fingerprint = -join ($sha.ComputeHash($cert.RawData) | ForEach-Object { $_.ToString('x2') }) } finally { $sha.Dispose() }
[ordered]@{
    Subject = $cert.Subject; Thumbprint = $cert.Thumbprint; Sha256Fingerprint = $fingerprint
    NotBefore = $cert.NotBefore.ToString('o'); NotAfter = $cert.NotAfter.ToString('o')
    CertificatePath = $cerPath; TrustedRoot = $true; TrustedPublisher = $true
} | ConvertTo-Json | Set-Content -LiteralPath $infoPath -Encoding UTF8
Write-Host ('Local code signing certificate is ready: ' + $cert.Subject)
Write-Host ('Thumbprint: ' + $cert.Thumbprint)
Write-Host 'Private key remains in Cert:\CurrentUser\My and is not exported.'
