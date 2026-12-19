param([string]$ModsRoot = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei/OxygenNotIncluded/mods/Local'))
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'dist/RocketSurvivors'
$destination = [IO.Path]::GetFullPath((Join-Path $ModsRoot 'RocketSurvivors'))
$runtime = @('mod.yaml','mod_info.yaml','RocketSurvivors.dll','translations/zh.po')
foreach ($file in $runtime) {
    if (!(Test-Path -LiteralPath (Join-Path $source $file) -PathType Leaf)) { throw "Missing runtime file $file" }
}
foreach ($folder in @($destination,(Join-Path $destination 'translations'))) {
    if ((Test-Path -LiteralPath $folder) -and ((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unexpected link $folder"
    }
}
$metadata = Join-Path $destination 'mod.yaml'
if ((Test-Path -LiteralPath $metadata) -and !(Select-String -LiteralPath $metadata -Pattern '^staticID:\s*RocketSurvivors\s*$' -Quiet)) {
    throw 'A different mod is already in the target folder.'
}
New-Item -ItemType Directory -Path (Join-Path $destination 'translations') -Force | Out-Null
foreach ($name in $runtime) {
    $target = Join-Path $destination $name
    $original = Join-Path $source $name
    if ((Test-Path -LiteralPath $target) -and ((Get-Item -LiteralPath $target -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Unexpected link $target"
    }
    Copy-Item -LiteralPath $original -Destination $target -Force
    if ((Get-FileHash -LiteralPath $original).Hash -ne (Get-FileHash -LiteralPath $target).Hash) { throw "File verification failed for $name" }
}
Get-ChildItem -LiteralPath $destination -File | Where-Object {
    $_.Name -in @('README.md','TEST_RESULTS.md','ENGLISH_REVIEW.txt','RocketSurvivors.Tests.dll') -or
    $_.Name -like 'RocketSurvivors*.dll.previous' -or $_.Name -like 'RocketSurvivors-[0-9]*.dll'
} | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
Write-Output "Installed $destination"
Get-ChildItem -LiteralPath $destination -Recurse -File | ForEach-Object { Write-Output $_.FullName }
