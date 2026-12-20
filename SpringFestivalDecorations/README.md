# Spring Festival Decorations · 新春装扮包

[简体中文说明](README.zh-CN.md) · [构建和测试](BUILD.md) · [分件与动作](ANIMATION.md) · [设计参考](docs/REFERENCES.md)

This Oxygen Not Included mod adds six furnishings, a lion dance Atmo Suit appearance and a Chinese dragon appearance for adult Grubgrubs. The furnishings include an upside-down Fu sign, twelve switchable zodiac paper cuts, a Chinese knot, a powered lantern, decorative firecrackers and a reversible auspicious cloud.

The 0.1.0 prototype was compiled and checked offline. It still needs in-game testing. The [offline preview](docs/ChineseNewYear-Preview.mp4) shows the original prototype.

## Art and implementation

The three designs below are a later visual study. The build still uses the [initial lion sheet](art/lion.png). Changing the images in the concepts folder leaves the runtime art unchanged.

![Three lion dance Atmo Suit concepts](concepts/lion/Lion-Atmo-Suits.png)

- [New suit parts](concepts/lion/Lion-Atmo-Parts.png) show the helmet, coverall, gloves, belt and boots.
- [Dragon studies](concepts/dragon/) include the first segmented sheet and the character concept.
- [Source artwork](art/) contains the four sheets loaded by the build. [Individual PNGs](export/) are the 30 cutouts exported from them.
- [Runtime animations](ChineseNewYear/anim/assets/) contain eight KAnim sets with textures.
- [C# sources](src/), [build tools](tools/build/) and [tests](tests/) are included. The artwork uses generative AI. See [study credits](docs/REFERENCES.md) for the original reference images.

## Build

From this directory, install Node.js and the .NET SDK on Windows. Run the following commands in PowerShell. Replace the example directory with the Managed folder in your game installation.

```powershell
npm install --omit=dev
.\build.ps1 -Managed 'C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'
```

On Linux with Mono and Node.js, use `npm install` and `./build.sh /path/to/Managed`. The build regenerates the animations and compiles the mod DLL in `ChineseNewYear/`. Copy the built folder to the game's local mods directory. To create the install and source ZIP files, run `python tools/archive.py` after building.

## 新版美术稿与当前版本

三款舞狮气压服上身图和五件套分件图保存在 [concepts/lion](concepts/lion/)。0.1.0 仍使用初版素材，尚未接入新版。安装前请先按[构建说明](BUILD.md)编译。仓库没有附带游戏程序集、开发工具或已编译的 DLL。
