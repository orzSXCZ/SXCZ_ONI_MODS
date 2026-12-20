# 舞狮气压服设计参考

[原版套装对照](01-ONI-Atmo-Suits.png) · [舞狮参考](02-Lion-Dance-References.png) · [新设计与等高对照](03-Lion-Atmo-Suits.png)

三张图用于比较原版装备的部件、舞狮的形状和新设计的穿戴比例。前两张是资料汇编，第三张包含新绘制的设计稿和用于等高对照的 Klei 宣传图局部。第三方游戏图像、摄影和邮票的权利归各自权利人所有，不适用仓库的代码许可。游戏运行和编译不依赖这些对照图。

## 图片来源

| 内容 | 出处 |
| --- | --- |
| 霸王鹦、树鼠、哈奇气压服的五个部件 | Klei Entertainment，[《缺氧》Wiki 供应柜](https://oxygennotincluded.wiki.gg/zh/wiki/供应柜) 和 [Atmo Suit](https://oxygennotincluded.wiki.gg/wiki/Atmo_Suit) |
| 飞鱼气压服 | Klei Entertainment，[Klei Fest 2023](https://steamdb.info/patchnotes/11480245/) 宣传图及 [Classic Critter Cosmetics Pack](https://store.steampowered.com/app/5315880/) 游戏截图 |
| 红黑醒狮 | 光明之行摄，[佛山南海醒狮贺宗祠重光](https://dp.pconline.com.cn/dphoto/list_3451476.html) |
| 白色狮头 | [香港《文汇报》2024 年 10 月 3 日狮头扎作展报道](https://www.wenweipo.com/epaper/view/newsDetail/mobile/1841544343106752512.html) |
| 黄狮 | 香港邮政 2021 年龙狮文化系列中的 2 元邮票，见 [Eric Chan Design](https://ericchandesignworkshop.com/) |

## 可选的对照图排版

需要重排时，安装 package.json 中的开发依赖。将已有使用权限的参考图放在项目的 `local-reference/`，然后在项目根目录运行 `node tools/build/boards.cjs`。排版脚本使用以下输入。

- 三套图标按霸王鹦、树鼠、哈奇分别命名为 `oni18-0.png` 到 `oni18-4.png`、`oni28-0.png` 到 `oni28-4.png`、`oni29-0.png` 到 `oni29-4.png`。每套的顺序为头盔、连体服、手套、腰带和靴子。
- `wearer.png` 为 530×581 的飞鱼宣传图局部，`puftscene.png` 为 504×247 的游戏截图局部。
- `l1_3.jpg`、`l4_2.jpg` 和 `stampgold.png` 分别对应上述三张舞狮参考。
- `SCRegular.otf` 和 `SCBold.otf` 为 Noto Sans CJK SC 字体的常规和粗体字重。
- 两张新设计稿由脚本直接从 `concepts/lion/` 加载。
