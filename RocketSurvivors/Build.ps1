param([string]$GameManaged = 'D:\steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed')
$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.CSharp.dll')
$trees = [Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
foreach ($file in (Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File | Sort-Object Name)) {
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName), $null, $file.FullName))
}
$version = [regex]::Match([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'mod/mod_info.yaml')), '(?m)^version: ([0-9.]+)').Groups[1].Value
if (!$version) { throw 'Missing mod version' }
$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText('[assembly: System.Reflection.AssemblyVersion("' + $version + '.0")]'))
$refs = [Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach ($file in Get-ChildItem -LiteralPath $GameManaged -Filter '*.dll') {
    $inputStream = [IO.File]::OpenRead($file.FullName)
    $pe = [Reflection.PortableExecutable.PEReader]::new($inputStream)
    try { if ($pe.HasMetadata) { $refs.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName)) } }
    finally { $pe.Dispose(); $inputStream.Dispose() }
}
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$assembly = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('RocketSurvivors', $trees, $refs, $options)
$memory = [IO.MemoryStream]::new()
try {
    $result = $assembly.Emit($memory)
    foreach ($d in $result.Diagnostics) {
        if ($d.Severity -ge [Microsoft.CodeAnalysis.DiagnosticSeverity]::Warning) { Write-Host $d.ToString() }
    }
    if (!$result.Success) { throw 'The mod did not compile' }
    $runtime = Join-Path $PSScriptRoot 'dist/RocketSurvivors'
    New-Item -ItemType Directory -Path (Join-Path $runtime 'translations') -Force | Out-Null
    [IO.File]::WriteAllBytes((Join-Path $runtime 'RocketSurvivors.dll'), $memory.ToArray())
    foreach ($item in 'mod.yaml','mod_info.yaml','translations/zh.po') {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot "mod/$item") -Destination (Join-Path $runtime $item) -Force
    }
    $expected = @('RocketSurvivors.dll','mod.yaml','mod_info.yaml','translations/zh.po')
    $actual = @(Get-ChildItem -LiteralPath $runtime -File -Recurse -Force | ForEach-Object { [IO.Path]::GetRelativePath($runtime,$_.FullName).Replace('\','/') })
    if (Compare-Object $expected $actual) { throw 'Unexpected files in the runtime directory' }
    $zip = Join-Path $PSScriptRoot "RocketSurvivors-$version.zip"
    $zipStream = [IO.File]::Create($zip)
    $archive = [IO.Compression.ZipArchive]::new($zipStream,[IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $expected) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, (Join-Path $runtime $item), "RocketSurvivors/$item")
        }
    } finally { $archive.Dispose() }
    Write-Host "Built $zip"
} finally { $memory.Dispose() }

# Keep the optional interactive Windows installer outside the game and the ZIP.
$frameworkCompiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$installer = Join-Path $PSScriptRoot 'RocketSurvivors-Setup.exe'
& $frameworkCompiler /nologo /target:winexe /optimize+ /codepage:65001 "/out:$installer" "/resource:$zip,payload" /reference:System.IO.Compression.dll /reference:System.Web.Extensions.dll /reference:System.Windows.Forms.dll (Join-Path $PSScriptRoot 'installer/Setup.cs')
if ($LASTEXITCODE -ne 0) { throw 'Could not compile Windows installer' }
Write-Host "Built $installer"
