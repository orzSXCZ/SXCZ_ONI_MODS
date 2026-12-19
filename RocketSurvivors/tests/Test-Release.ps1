param([string]$GameManaged = 'D:\steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$workspace = Split-Path $root -Parent
. (Join-Path $root 'Build.ps1') -GameManaged $GameManaged
$testDir = Join-Path $root 'test-output'
New-Item -ItemType Directory -Path $testDir -Force | Out-Null
$refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $runtime 'RocketSurvivors.dll')))
$tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'NativeTests.cs')))
$testOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication)
$tests = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('RocketSurvivors.Tests',[Microsoft.CodeAnalysis.SyntaxTree[]]@($tree), $refs, $testOptions)
$testDll = Join-Path $testDir 'RocketSurvivors.Tests.dll'
$stream = [IO.File]::Create($testDll)
try { $result = $tests.Emit($stream) } finally { $stream.Dispose() }
if (!$result.Success) { throw ($result.Diagnostics -join [Environment]::NewLine) }
Copy-Item -LiteralPath (Join-Path $workspace '.tools/harmony-test/lib/net8.0/0Harmony.dll') -Destination $testDir -Force
'{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.22"}}}' | Set-Content -LiteralPath (Join-Path $testDir 'RocketSurvivors.Tests.runtimeconfig.json') -Encoding utf8
& (Join-Path $workspace '.tools/dotnet8/dotnet.exe') $testDll $GameManaged $runtime
if ($LASTEXITCODE -ne 0) { throw 'Native tests failed' }
& python -B (Join-Path $PSScriptRoot 'CheckAnimations.py') $GameManaged
if ($LASTEXITCODE -ne 0) { throw 'Game animation check failed' }
$testLocal = Join-Path $testDir 'Local'
$mockTarget = Join-Path $testLocal 'RocketSurvivors'
New-Item -ItemType Directory -Path $mockTarget -Force | Out-Null
foreach ($obsolete in 'RocketSurvivors.dll.previous','TEST_RESULTS.md','README.md') {
    Set-Content -LiteralPath (Join-Path $mockTarget $obsolete) -Value 'test'
}
& (Join-Path $root 'Install.ps1') -ModsRoot $testLocal | Out-Null
$unpacked = Join-Path $testDir 'unpacked'
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$unpacked,$true)
$archiveCheck = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    if (Compare-Object @($expected | ForEach-Object {"RocketSurvivors/$_"}) @($archiveCheck.Entries.FullName)) { throw 'Archive manifest' }
} finally { $archiveCheck.Dispose() }
foreach ($directory in $mockTarget,(Join-Path $unpacked 'RocketSurvivors')) {
    $entries = @(Get-ChildItem -LiteralPath $directory -File -Force -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($directory,$_.FullName).Replace('\','/') })
    if (Compare-Object $entries $expected) { throw "Unexpected files in $directory" }
    foreach ($name in $entries) {
        if ((Get-FileHash -LiteralPath (Join-Path $runtime $name)).Hash -ne (Get-FileHash -LiteralPath (Join-Path $directory $name)).Hash) { throw "Content mismatch $name" }
    }
}
Write-Output 'PASS ZIP and staged upgrade match the four runtime files byte for byte'
$setupTest = Join-Path $testDir 'SetupTests.exe'
& $frameworkCompiler /nologo /target:exe /codepage:65001 "/out:$setupTest" /reference:System.Web.Extensions.dll (Join-Path $PSScriptRoot 'SetupTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Could not compile installer tests' }
& $setupTest
if ($LASTEXITCODE -ne 0) { throw 'Installer test failed' }
