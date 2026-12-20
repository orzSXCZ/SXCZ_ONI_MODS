param(
    [string]$GameManaged = 'D:\steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed',
    [switch]$Tests
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.dll')
Add-Type -Path (Join-Path $PSHOME 'Microsoft.CodeAnalysis.CSharp.dll')
$trees = [Collections.Generic.List[Microsoft.CodeAnalysis.SyntaxTree]]::new()
$options = [Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default.WithLanguageVersion([Microsoft.CodeAnalysis.CSharp.LanguageVersion]::Latest)
$source = Join-Path $root $(if ($Tests) { 'tests' } else { 'src' })
foreach ($file in Get-ChildItem -LiteralPath $source -Filter '*.cs') {
    $trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName), $options, $file.FullName))
}
$attributes = '[assembly: System.Reflection.AssemblyVersion("1.0.0.0")] [assembly: System.Runtime.Versioning.TargetFramework(".NETStandard,Version=v2.1")]'
$trees.Add([Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($attributes, $options))
$references = [Collections.Generic.List[Microsoft.CodeAnalysis.MetadataReference]]::new()
foreach ($file in Get-ChildItem -LiteralPath $GameManaged -Filter '*.dll') {
    $stream = [IO.File]::OpenRead($file.FullName)
    $pe = [Reflection.PortableExecutable.PEReader]::new($stream)
    try { if ($pe.HasMetadata) { $references.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName)) } }
    finally { $pe.Dispose(); $stream.Dispose() }
}
$runtime = Join-Path $root 'dist/ChristmasDecorations'
if ($Tests) { $references.Add([Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile((Join-Path $runtime 'gingerbread.dll'))) }
$kind = if ($Tests) { [Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication } else { [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary }
$name = if ($Tests) { 'Gingerbread.Tests' } else { 'gingerbread' }
$compileOptions = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new($kind).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($name, $trees, $references, $compileOptions)
$output = if ($Tests) { Join-Path $root 'test-output' } else { $runtime }
if (!$Tests -and (Test-Path -LiteralPath $runtime)) {
    $resolved = (Resolve-Path -LiteralPath $runtime).Path
    $expected = [IO.Path]::GetFullPath((Join-Path $root 'dist/ChristmasDecorations'))
    if ($resolved -ne $expected -or ((Get-Item -LiteralPath $runtime).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw 'Refusing to clean outside the runtime build directory.'
    }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
New-Item -ItemType Directory -Path $output -Force | Out-Null
$dll = Join-Path $output ($name + '.dll')
$dllStream = [IO.File]::Create($dll)
try { $result = $compilation.Emit($dllStream) } finally { $dllStream.Dispose() }
foreach ($diagnostic in $result.Diagnostics) {
    if ($diagnostic.Severity -ge [Microsoft.CodeAnalysis.DiagnosticSeverity]::Warning) { Write-Output $diagnostic.ToString() }
}
if (!$result.Success) { throw 'Compilation failed.' }
if (!$Tests) {
    Copy-Item -LiteralPath (Join-Path $root 'mod/mod.yaml'), (Join-Path $root 'mod/mod_info.yaml') -Destination $output -Force
    Copy-Item -LiteralPath (Join-Path $root 'mod/anim') -Destination $output -Recurse -Force
    Copy-Item -LiteralPath (Join-Path $root 'mod/translations') -Destination $output -Recurse -Force
}
Write-Output "Built $dll"
