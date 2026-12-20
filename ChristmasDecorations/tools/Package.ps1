$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$runtime = Join-Path $root 'dist/ChristmasDecorations'
$expected = @('gingerbread.dll', 'mod.yaml', 'mod_info.yaml', 'translations/zh.po',
    'anim/assets/gingerbread/gingerbread_0.png', 'anim/assets/gingerbread/gingerbread_build.bytes', 'anim/assets/gingerbread/gingerbread_anim.bytes',
    'anim/assets/redvelvetcake/redvelvetcake_0.png', 'anim/assets/redvelvetcake/redvelvetcake_build.bytes', 'anim/assets/redvelvetcake/redvelvetcake_anim.bytes',
    'anim/assets/christmassnowglobe/christmassnowglobe_0.png', 'anim/assets/christmassnowglobe/christmassnowglobe_build.bytes', 'anim/assets/christmassnowglobe/christmassnowglobe_anim.bytes',
    'anim/assets/christmaswreath/christmaswreath_0.png', 'anim/assets/christmaswreath/christmaswreath_build.bytes', 'anim/assets/christmaswreath/christmaswreath_anim.bytes',
    'anim/assets/christmaswallpaper/christmaswallpaper_0.png', 'anim/assets/christmaswallpaper/christmaswallpaper_build.bytes', 'anim/assets/christmaswallpaper/christmaswallpaper_anim.bytes',
    'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_0.png', 'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_build.bytes', 'anim/assets/gingerbreadwallpaper/gingerbreadwallpaper_anim.bytes',
    'anim/assets/christmashat/christmashat_0.png', 'anim/assets/christmashat/christmashat_build.bytes', 'anim/assets/christmashat/christmashat_anim.bytes',
    'anim/assets/christmascot/christmascot_0.png', 'anim/assets/christmascot/christmascot_1.png', 'anim/assets/christmascot/christmascot_build.bytes', 'anim/assets/christmascot/christmascot_anim.bytes',
    'anim/assets/christmascottagecot/christmascottagecot_0.png', 'anim/assets/christmascottagecot/christmascottagecot_1.png', 'anim/assets/christmascottagecot/christmascottagecot_build.bytes', 'anim/assets/christmascottagecot/christmascottagecot_anim.bytes') | Sort-Object
$actual = Get-ChildItem -LiteralPath $runtime -File -Recurse | ForEach-Object { [IO.Path]::GetRelativePath($runtime, $_.FullName).Replace('\', '/') } | Sort-Object
if (Compare-Object $expected $actual) { throw 'Runtime directory contains missing or unexpected files.' }
$zip = Join-Path $root 'ChristmasDecorations-1.0.0.zip'
Compress-Archive -LiteralPath $runtime -DestinationPath $zip -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $entries = $archive.Entries | Where-Object { $_.Name } | ForEach-Object { $_.FullName.Replace('\', '/') -replace '^ChristmasDecorations/', '' } | Sort-Object
    if (Compare-Object $expected $entries) { throw 'ZIP contents do not match the runtime allowlist.' }
} finally { $archive.Dispose() }
Get-FileHash -LiteralPath $zip -Algorithm SHA256
Write-Output "Packaged $zip"
