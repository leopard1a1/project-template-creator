$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csc = @(
    'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe',
    'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw '.NET Framework 4.x csc.exe was not found.' }
$bin = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$testExe = Join-Path $bin 'ProjectTemplateCreatorUiTests.exe'
$sources = @(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Recurse -Filter '*.cs' |
    Where-Object { $_.Name -ne 'Program.cs' } | ForEach-Object { $_.FullName })
$sources += (Join-Path $PSScriptRoot 'UiSmokeTests.cs')
$icon = Join-Path $root 'assets\app.ico'
$manifest = Join-Path $root 'src\app.manifest'
$resources = @("/resource:$icon,ProjectTemplateCreator.app.ico", "/win32icon:$icon", "/win32manifest:$manifest")
$resources += "/resource:$(Join-Path $root 'assets\app-icon-256.png'),ProjectTemplateCreator.icons.app.png"
foreach ($iconFile in Get-ChildItem -LiteralPath (Join-Path $root 'assets\ui-icons') -Filter '*.png') {
    $resources += "/resource:$($iconFile.FullName),ProjectTemplateCreator.icons.$($iconFile.BaseName).png"
}
$builtinRoot = Join-Path $root 'builtin-sources\ai-app'
foreach ($file in Get-ChildItem -LiteralPath $builtinRoot -Recurse -File -Force) {
    $relative = $file.FullName.Substring($builtinRoot.Length + 1).Replace('\', '/')
    $resources += "/resource:$($file.FullName),ProjectTemplateCreator.Builtin.ai-app~$relative"
}
$compilerArgs = @(
    '/nologo', '/target:exe', '/optimize+', '/platform:anycpu', '/codepage:65001', "/out:$testExe",
    '/reference:System.dll', '/reference:System.Core.dll', '/reference:System.Drawing.dll',
    '/reference:System.Windows.Forms.dll', '/reference:System.Runtime.Serialization.dll'
) + $resources + $sources
& $csc @compilerArgs
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $testExe (Join-Path $bin 'ui-screens')
exit $LASTEXITCODE
