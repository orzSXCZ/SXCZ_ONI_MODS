param([string]$LocalMods = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'Klei\OxygenNotIncluded\mods\Local'))
$ErrorActionPreference = 'Stop'
if (Get-Process -Name OxygenNotIncluded -ErrorAction SilentlyContinue) { throw 'Close Oxygen Not Included before installing.' }
$source = Join-Path $PSScriptRoot 'dist/ChristmasDecorations'
$parent = [IO.Path]::GetFullPath($LocalMods).TrimEnd('\', '/')
$folder = if (Test-Path -LiteralPath (Join-Path $parent 'gingerbread') -PathType Container) { 'gingerbread' } else { 'ChristmasDecorations' }
$destination = [IO.Path]::GetFullPath((Join-Path $parent $folder))
if ([IO.Path]::GetDirectoryName($destination) -ne $parent -or [IO.Path]::GetFileName($destination) -ne $folder) {
    throw 'Refusing an installation outside the selected mod directory.'
}
$files = @('gingerbread.dll', 'mod.yaml', 'mod_info.yaml', 'translations/zh.po',
    'anim/assets/gingerbread/gingerbread_0.png', 'anim/assets/gingerbread/gingerbread_build.bytes', 'anim/assets/gingerbread/gingerbread_anim.bytes',
    'anim/assets/redvelvetcake/redvelvetcake_0.png', 'anim/assets/redvelvetcake/redvelvetcake_build.bytes', 'anim/assets/redvelvetcake/redvelvetcake_anim.bytes',
    'anim/assets/christmassnowglobe/christmassnowglobe_0.png', 'anim/assets/christmassnowglobe/christmassnowglobe_build.bytes', 'anim/assets/christmassnowglobe/christmassnowglobe_anim.bytes',
    'anim/assets/christmaswreath/christmaswreath_0.png', 'anim/assets/christmaswreath/christmaswreath_build.bytes', 'anim/assets/christmaswreath/christmaswreath_anim.bytes',
    'anim/assets/christmaswallpaper/christmaswallpaper_0.png', 'anim/assets/christmaswallpaper/christmaswallpaper_build.bytes', 'anim/assets/christmaswallpaper/christmaswallpaper_anim.bytes',
    'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_0.png', 'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_build.bytes', 'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_anim.bytes',
    'anim/assets/christmashat/christmashat_0.png', 'anim/assets/christmashat/christmashat_build.bytes', 'anim/assets/christmashat/christmashat_anim.bytes',
    'anim/assets/christmascot/christmascot_0.png', 'anim/assets/christmascot/christmascot_1.png', 'anim/assets/christmascot/christmascot_build.bytes', 'anim/assets/christmascot/christmascot_anim.bytes',
    'anim/assets/christmascottagecot/christmascottagecot_0.png', 'anim/assets/christmascottagecot/christmascottagecot_1.png', 'anim/assets/christmascottagecot/christmascottagecot_build.bytes', 'anim/assets/christmascottagecot/christmascottagecot_anim.bytes')
foreach ($relative in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $source $relative) -PathType Leaf)) { throw "Missing runtime file: $relative" }
}
if (Test-Path -LiteralPath $destination) {
    $existing = Get-Item -LiteralPath $destination
    if ($existing.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Refusing to replace a linked mod directory.' }
    $children = Get-ChildItem -LiteralPath $destination -Recurse -Force
    if ($children | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }) { throw 'Refusing to change linked mod contents.' }
    $backupDirectory = Join-Path $PSScriptRoot 'backups'
    New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
    Compress-Archive -LiteralPath $destination -DestinationPath (Join-Path $backupDirectory ($folder + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.zip'))
    foreach ($item in $children | Where-Object { !$_.PSIsContainer }) {
        $relative = [IO.Path]::GetRelativePath($destination, $item.FullName).Replace('\', '/')
        $isConfiguration = $relative -match '^config(/|\.)' -or $relative -match '\.(json|yaml|yml)$'
        if ($relative -notin $files -and !$isConfiguration) { Remove-Item -LiteralPath $item.FullName -Force }
    }
}
New-Item -ItemType Directory -Path $destination -Force | Out-Null
foreach ($relative in $files) {
    $target = Join-Path $destination $relative
    New-Item -ItemType Directory -Path (Split-Path $target -Parent) -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $source $relative) -Destination $target -Force
    if ((Get-FileHash -LiteralPath $target).Hash -ne (Get-FileHash -LiteralPath (Join-Path $source $relative)).Hash) { throw "Installation verification failed: $relative" }
}
Get-ChildItem -LiteralPath $destination -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($destination, $_.FullName) }
Write-Output "Installed Christmas Decorations to $destination. Enable it in the Mods menu."
