# 构建与验证

安装游戏时使用编译好的安装包即可。以下步骤供修改源码和美术后重建使用。构建过程只写项目目录，游戏目录仅用于读取引用。

## 目录

| 位置 | 内容 |
| --- | --- |
| src/Mod.cs、src/Catalog.cs | 配置、家具菜单、中英文、材料、用量、占格和装饰度 |
| src/Buildings.cs、src/Controls.cs | 六个建筑配置、挂件、通断电、窗花选择和复制 |
| src/Dragon.cs、src/LionSuit.cs、src/Visual.cs | 两种外观的绑定、逐帧跟随和清理 |
| src/Rules.cs | 生肖序号、缩放边界、龙头和体节的动作选择 |
| art/ | 四张带透明通道的原始素材表，重建从这里读图 |
| export/ | 30 个分件的导出副本。只修改导出副本不会改变下一次构建 |
| tools/build/ | 分件、图集与 KAnim 写入、导出和预览脚本 |
| ChineseNewYear/ | 发布目录。仓库包含配置和八组动画，构建时重建动画并生成 DLL |
| tests/ | 动画读回、像素核对、行为模拟、编译接口验证 |

## Windows

需要 Node.js、npm 和带 Roslyn 的 .NET SDK。下面的路径以 Steam 默认目录为例。PowerShell 中从源码包解压后的根目录运行。

```powershell
npm install --omit=dev
.\build.ps1 -Managed 'C:\Program Files (x86)\Steam\steamapps\common\OxygenNotIncluded\OxygenNotIncluded_Data\Managed'
```

构建后整份复制 `ChineseNewYear` 目录即可。只要修改 C# 或原始图，都可以执行同一命令重建。构建脚本不会修改游戏存档和安装目录。若需要额外验证动画，安装 Python 3.10 以上版本及 kanimtool 后，加上 `-Test` 参数。该开关运行下方两项资源检查。

```powershell
python -m pip install kanimtool==2024.11.5
python tests/verify.py
node tests/art.cjs
npm run parts
```

## Linux 与 Mono

使用 Mono 6.12、mcs、Node.js 和 npm。将引用目录作为第一个参数。运行完整检查时需要 Python 及 kanimtool，设置 CECIL_DLL 可附加 DLL 元数据核对。

```bash
npm install
python3 -m pip install kanimtool==2024.11.5
TEST=1 CECIL_DLL=/path/to/Mono.Cecil.dll ./build.sh /path/to/Managed
npm run parts
npm run stills
./render.sh
```

直接使用 `./build.sh /path/to/Managed` 不需要 Python 和 Mono.Cecil。入口默认使用 mcs，也可设置 `MCS_EXE` 指向 mcs.exe。生成视频还需要 FFmpeg、ffprobe、libx264 以及可用的 Noto Sans CJK SC 和 Noto Serif CJK SC 字体。预览工具按每秒 24 帧渲染 1600×900 的无声视频。

## 调整美术

`art/decor.png` 的第一行依次为正向福字、中国结、祥云，第二行为熄灯、鞭炮、亮灯。打包时会把福字倒过来。舞狮与龙的素材各为三列两行，窗花为四列三行。详细顺序见 `tools/build/sheet.cjs` 中的 files。每格保留透明边距。改变原画比例后，应同步检查 `tools/build/pack.cjs` 里的宽高、中心点和动作支点。

打包程序输出 BILD 10、ANIM 5 和 RGBA 图集。每格采用 200 个美术单位，图像坐标向下为正。在 `tests/verify.py` 读回安装包之后，`preview/decoded.json` 是预览和分件导出的依据。导出命令会重写 `export/` 的同名文件。

## 本次测试范围

- 使用 Mono 6.12.0.199、C# 7.2 和公开的游戏接口引用完成编译，按警告即错误处理。引用来自 [Sgt-Imalas 项目的 Lib 目录](https://github.com/Sgt-Imalas/Sgt_Imalas-Oni-Mods/tree/582ed7bda2413db152324f607eed64c0bcee6977/Lib)。未随包提供这些 DLL。
- 使用 Mono.Cecil 0.11.1 检查一个模组入口、六个公开建筑配置、240 条成员引用和五处 Harmony 目标的方法名及参数类型。
- 直接运行材料和动作规则测试。使用内存中的模拟事件检查窗花切换、复制、恢复序号、灯笼通断电和卸载解绑。
- 用独立解析器 kanimtool 2024.11.5 读回八组动画文件。检查名称、哈希、贴图区间、尺寸、挂点、片段和帧内容。另检查倒福图集每个像素的方向、头盔面窗中心区域、灯笼两态和十二生肖图案。
- 测试使用 Node.js 24.24.0、pngjs 7.0.0 和 @napi-rs/canvas 0.1.100。视频以 H.264 编码，共 528 帧，并经 FFmpeg 完整解码检查。

这里的引用只含接口，缺少游戏方法体。Mono 的 pedump 完整运行时校验因此无法加载 Assembly-CSharp-firstpass。已完成的程序集检查采用静态元数据解析。当前环境是 Linux，未执行 Windows 构建脚本，也没有启动 Unity 或《缺氧》。真实存档读写、家具面板显示、气压服与果虫的绑定效果仍需实机验收，详见 README.zh-CN.md。
