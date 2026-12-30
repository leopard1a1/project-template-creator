$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw '.NET Framework 4.x csc.exe was not found.' }
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$testExe = Join-Path $bin 'ProjectTemplateCreatorCoreTests.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src\Core') -Filter '*.cs' | ForEach-Object { $_.FullName })
$sources += (Join-Path $PSScriptRoot 'CoreTests.cs')
$resources = @()
$builtinRoot = Join-Path $root 'builtin-sources\ai-app'
foreach ($file in Get-ChildItem -LiteralPath $builtinRoot -Recurse -File -Force) {
    $relative = $file.FullName.Substring($builtinRoot.Length + 1).Replace('\', '/')
    $resources += "/resource:$($file.FullName),ProjectTemplateCreator.Builtin.ai-app~$relative"
}
$args = @(
    '/nologo', '/target:exe', '/optimize+', '/platform:anycpu', '/codepage:65001', "/out:$testExe",
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Runtime.Serialization.dll'
) + $resources + $sources
& $csc @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $testExe
exit $LASTEXITCODE
