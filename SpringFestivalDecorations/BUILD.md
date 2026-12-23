# 构建与验证

原始图集及帧数据在 art/wardrobe 中。使用 Node.js 24 或以上版本运行 node tools/build/pack.cjs 生成四组服装 KAnim 和一组空白红纸（art/window_paper_v3.png）及八组窗花 KAnim（源图为 art/grubgrub.png 和 art/papercuts/*.png），无需安装 npm 依赖。node tests/art.cjs 验证贴图和文件结构。

Windows 使用 .NET SDK，在 PowerShell 运行 .\build.ps1 -Managed "游戏目录\OxygenNotIncluded_Data\Managed" -Test。Linux 使用 Mono，执行 TEST=1 bash build.sh /path/to/Managed。可通过 CECIL_DLL 指定 Mono.Cecil.dll 执行接口检查。

使用 Python 3 运行 python tools/archive.py 生成安装包和源码包。安装包仅包含十六组动画、模组 DLL、配置、元数据和中文说明。

七款窗花使用 384×384 RGBA 原稿，保留透明边距。哈奇 V4、毛鳞壁虎 V2、帕库鱼 V3、抛壳蟹 V8、锹环田鼠 V6、毛绒树鼠 V3、释气海牛 V18 对称版。每款成品的 BILD 将 ui 映射到图集左半（浅金色），cut 映射到右半（朱红色和深红细线，四周透明），选图保留原稿透明度。成品逻辑尺寸 212×212，空白纸 216×216。ui 居中，place、on、off 的纵向偏移为 -100。

2×2 试作使用 art/painting_blank.png、art/painting_rim.png（原版 painting_off 的 off 状态完整画布和最上层画框）和 art/papercuts/hatch.png 生成空框、白底红剪、红底金剪三组图集。每组为 512×512，逻辑尺寸 381.6×381.6（原版 424 单位取景范围的 90%），场景中心偏移 (0, -200)。
