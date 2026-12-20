param([string]$GameManaged = 'D:\steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$workspace = Split-Path $root -Parent
& (Join-Path $PSScriptRoot 'Build.ps1') -GameManaged $GameManaged -Tests
$testDirectory = Join-Path $root 'test-output'
Copy-Item -LiteralPath (Join-Path $workspace '.tools/harmony-test/lib/net8.0/0Harmony.dll') -Destination $testDirectory -Force
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.22"}}}' | Set-Content -LiteralPath (Join-Path $testDirectory 'Gingerbread.Tests.runtimeconfig.json') -Encoding utf8
& (Join-Path $workspace '.tools/dotnet8/dotnet.exe') (Join-Path $testDirectory 'Gingerbread.Tests.dll') $GameManaged (Join-Path $root 'dist/ChristmasDecorations')
if ($LASTEXITCODE -ne 0) { throw 'Native integration checks failed.' }
