# Windows. Use -Managed to point directly at the game's Managed directory.
[CmdletBinding()]
param(
    [string]$Managed = "${env:ProgramFiles(x86)}\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed",
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $Managed = (Resolve-Path -LiteralPath $Managed).Path
    $names = @('mscorlib', 'System', 'System.Core', 'netstandard',
        'Assembly-CSharp', 'Assembly-CSharp-firstpass', '0Harmony',
        'UnityEngine', 'UnityEngine.CoreModule', 'UnityEngine.ImageConversionModule',
        'UnityEngine.UI', 'UnityEngine.UIModule', 'UnityEngine.Physics2DModule',
        'Newtonsoft.Json', 'Unity.TextMeshPro')
    $references = foreach ($name in $names) {
        $dll = Join-Path $Managed "$name.dll"
        if (!(Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Missing $dll" }
        "/reference:$dll"
    }
    $sdk = (& dotnet --list-sdks | Select-Object -Last 1)
    if (!$sdk -or $sdk -notmatch '^([^ ]+) \[([^\]]+)\]') { throw 'Install a .NET SDK with Roslyn' }
    $compiler = Join-Path (Join-Path $Matches[2] $Matches[1]) 'Roslyn\bincore\csc.dll'
    if (!(Test-Path -LiteralPath $compiler)) { throw "Compiler missing at $compiler" }
    & node tools/build/pack.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Art compilation failed. Run npm install first.' }
    $sources = @(Get-ChildItem -LiteralPath 'src' -Filter '*.cs' -File | ForEach-Object { $_.FullName })
    & dotnet $compiler /noconfig /nostdlib /nologo /target:library /optimize+ /langversion:7.3 /codepage:65001 /out:ChineseNewYear/ChineseNewYear.dll @references @sources
    if ($LASTEXITCODE -ne 0) { throw 'C# compilation failed' }
    if ($Test) {
        & python tests/verify.py
        if ($LASTEXITCODE -ne 0) { throw 'KAnim verification failed' }
        & node tests/art.cjs
        if ($LASTEXITCODE -ne 0) { throw 'Texture verification failed' }
    }
    Write-Output "Local mod ready in $PSScriptRoot\ChineseNewYear"
} finally {
    Pop-Location
}
