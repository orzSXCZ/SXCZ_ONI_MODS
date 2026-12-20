# Christmas Decorations · 圣诞装扮

**[Download 1.0.0 · 下载安装包 (ZIP)](https://github.com/orzSXCZ/SXCZ_ONI_MODS/raw/refs/heads/main/ChristmasDecorations/releases/ChristmasDecorations-1.0.0.zip)**

![Christmas in the colony · 殖民地里的圣诞节](preview.png)

Hang a wreath above a cot and pick out a knitted hat for a Duplicant. By the time the gingerbread is out of the oven, it’ll be snowing again inside the snow globe.

在床头挂一只花环，给复制人戴上圣诞帽。等烤炉里的姜饼人出炉，雪景球里又下起了雪。

| Where to look | 在哪里找到 | What's included · 内容 |
| --- | --- | --- |
| Furniture | 家具 | Wreath and Snow Globe · 花环、雪景球 |
| Cot and Drywall skins | 床铺与干板墙外观 | Two cot skins and two wallpapers · 两款床铺皮肤、两款壁纸 |
| Skills | 技能 | Christmas Hat · 圣诞帽 |
| Gas Range | 燃气烤炉 | Gingerbread and Red Velvet Cake · 姜饼人、红丝绒蛋糕 |

## Installation · 安装

1. Close the game. Extract the ZIP into `Documents\Klei\OxygenNotIncluded\mods\Local`. You should see `Local\ChristmasDecorations\mod.yaml`. If you already have a `gingerbread` folder, update that folder and keep only one copy.
2. Enable **Christmas Decorations** in the Mods menu and restart when prompted.

1. 关闭游戏，把压缩包里的 `ChristmasDecorations` 文件夹解压到 `文档\Klei\OxygenNotIncluded\mods\Local`。如果已有 `gingerbread` 文件夹，请用新版文件更新原目录，只保留一份。
2. 在模组菜单启用 **圣诞装扮**，按提示重启游戏。

## Build · 构建

Run PowerShell 7 in this directory. Adjust the path to your game's Managed directory. The ZIP contains the compiled mod, animations and Chinese translation.

在本目录打开 PowerShell 7，将路径改为本机游戏的 Managed 目录。构建脚本会使用随源码提供的动画和中文翻译。

```powershell
$managed = 'D:\steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'
.\tools\Build.ps1 -GameManaged $managed
.\tools\Package.ps1
```

For offline tests, extract the .NET 8.0.22 Windows x64 runtime to `.tools/dotnet8/` and the Lib.Harmony 2.4.2 NuGet package to `.tools/harmony-test/` at the repository root. After building, run `.\tools\Test.ps1 -GameManaged $managed`.

离线测试需在仓库根目录的 `.tools/dotnet8/` 解压 Windows x64 的 .NET 8.0.22 运行时，并在 `.tools/harmony-test/` 解压 Lib.Harmony 2.4.2 的 NuGet 包。构建后运行 `.\tools\Test.ps1 -GameManaged $managed`。

## Artwork · 美术说明

The cover is an in-game screenshot. Generative AI helped create or edit much of the artwork, code and bilingual text. The mod uses no AI services during gameplay.

封面是游戏实机截图。开发时使用生成式 AI 制作或修改了多项美术素材，也用于辅助编程和润色中英文文案。游玩时模组不会调用 AI 服务。
