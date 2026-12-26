# 美术、音频与资源

> 类型：活文档 ｜ 最后核对：2026-12-26
> 范围：`Assets/Resources` 资源目录与命名、缺图回退、美术生成管线、程序化图形、背景与节庆表现、音频约定。界面排版见 `ui-style.md`。
> 代码：`Assets/Scripts/Game/ArtLib.cs`、`SpriteForge.cs`、`Festival.cs`、`GameApp.cs`（背景层）、`.workbuddy/artgen/`

## 1. 资源目录

| 路径 | 内容 | 规格 / 约定 |
| --- | --- | --- |
| `Assets/Resources/Art/Cards/Card_<卡名>.png` | 卡面插画，文件名与 `cards.csv` 的「名称」列一致 | 384×512，索引色 PNG，≤255 不透明色 |
| `Assets/Resources/Art/Monsters/<sprite>.png` | 敌人立绘，key 为 `EnemyDef.Sprite` | 512×512，索引色 PNG |
| `Assets/Resources/Art/Node/node_<key>.png` | 非战斗遭遇卡海报与节点插画，key 为 `event` / `shop` / `rest` / `treasure` / `treasure_closed` | 512×450（比例约 1.139:1，对齐遭遇卡海报框），索引色 PNG ≤255 色 |
| `Assets/Resources/Art/Summons/<sprite>.png` | 召唤物立绘，key 为 `SummonDef.Sprite` | 512×512，索引色 PNG |
| `Assets/Resources/Art/Char/hero.png` | 主角立绘（仅此一张） | 512×512 |
| `Assets/Resources/Art/Bg/<key>.png` | 场景背景；默认主城图 `bg_main` 兜底 | 1440×810 或同比例，索引色 PNG |
| `Assets/Resources/Art/Decor/` | 节庆装饰（`couplet` 春联、`fu` 福字等） | 透明底，按需缩放 |
| `Assets/Resources/Art/Icon/`、`Ui/` | 小图标（`blood/level/...`）与 UI 贴图 | 透明底 |
| `Assets/Resources/Audios/Music/`、`Sound/` | 音乐 mp3、音效 wav | 音效名与 `AudioService.PlaySfx(name)` 调用一致 |
| `Assets/Resources/Configs/` | `cards.csv`、`achievements.csv` | 运行时由 `ContentService` 读取 |
| `Assets/Resources/Fonts/` | TMP 字体与符号表 | 文本字体统一从 `Ui.Font` 取，不各自指定字体资产 |

- **不存在的素材**：本工程没有 LOGO 图；缺少的素材不要新建占位图，走第 3 节程序化回退。
- **索引色 PNG 调色板 ≤255 不透明色**（加 1 个透明项）。超了 PLTE 会非法，Unity 报 `Could not create asset ... File could not be read`，整张图加载失败。
- 新增图片后让 Unity 导入并生成 / 校对 `.meta`（`python .workbuddy/artgen/metas.py <monsters|cards|summons|bg|nodes|all>` 可按既有模板写 meta）。

## 2. 读取入口 `ArtLib`

| 方法 | 路径 | 缺图时 |
| --- | --- | --- |
| `ArtLib.Card(卡名)` | `Art/Cards/Card_<卡名>` | 返回 null，调用方回退程序化卡面 |
| `ArtLib.Monster(sprite)` | `Art/Monsters/<sprite>` | 返回 null，回退 `SpriteForge.Slime` 等 |
| `ArtLib.Node(key)` | `Art/Node/node_<key>`（`event`/`shop`/`rest`/`treasure`/`treasure_closed`） | 返回 null：遭遇卡回退 `NodeKinds.Glyph` 大字，宝箱屏回退另一张宝箱插画或文字 |
| `ArtLib.Summon(sprite)` | `Art/Summons/<sprite>` | 返回 null，回退 `SpriteForge.Summon` |
| `ArtLib.Bg(key)` / `ArtLib.BgMain` | `Art/Bg/<key>` / `Art/Bg/bg_main` | 返回 null，`GameApp.SetBackground` 回退 `bg_main` |
| `ArtLib.Decor(key)`、`Hero`、`Mana`、`Blood`、`Trophy`、`Score` | 对应目录 | 返回 null，调用方自行程序化 |

`ArtLib.Load` 按 `Resources.Load<Sprite>(path)` 显式路径加载并缓存；取不到时输出一次 warning 并返回 null。**所有缺图路径都必须有程序化回退**，不允许出现空白贴图或粉色方块。

## 3. 程序化图形 `SpriteForge`

所有无素材的图形都用 `SpriteForge` 现场生成 `Sprite` 并缓存（`ClearCache` 可清）：
- 圆角面板 / 切角票券：`RoundedRect`、`Panel`、`CutPanel`、`Circle`、`Bar`、`Gem`
- 光与压暗：`Scrim`（竖直渐变）、`ScrimH`（水平渐变）、`Glow`、`Vignette`
- 系列与装饰：`SeriesArt`、`SeriesGlyph`、`ElementSeal`、`Ornament`、`Lantern`、`Slime`、`Summon`
- 纯色：`Solid`

界面需要底板/渐变/图标而美术没有对应素材时，优先在这里加构造器，而不是在某个屏里手拼临时贴图。

## 4. 美术生成管线（`.workbuddy/artgen`）

用 Agnes 出图再后处理成游戏内资产；入口是 `gen.py`：

```bash
python .workbuddy/artgen/gen.py monsters [--only id1,id2] [--force] [--jobs 3] [--dry]
python .workbuddy/artgen/gen.py cards    [--only 卡名1,卡名2] [--force] [--jobs 3] [--dry]
python .workbuddy/artgen/gen.py summons  [--only id1,id2] [--force]
python .workbuddy/artgen/gen.py bg       [--only key1,key2] [--force]
python .workbuddy/artgen/gen.py nodes    [--only event,shop] [--force]   # 非战斗遭遇卡插画（manifest_nodes.json）
python .workbuddy/artgen/gen.py hero     [--only a,b] [--pick <候选>]
python .workbuddy/artgen/metas.py <monsters|cards|summons|bg|nodes|all>
```

- 输出直接写进 `Assets/Resources/Art/` 对应目录；清单在 `manifest_*.json`，提示词与风格约束在 `gen.py` 顶部（厚黑线、平涂赛璐璐、DQ 式 RPG 怪物画风；卡面禁止出现人手/人物/文字/边框）。
- **`cards` 必须用 `--only` 精确列出新卡名**。它的 manifest 里保留过与现役同名的旧卡条目，全量跑会把旧图重生成覆盖现役卡面。
- 后处理统一为：出图 → 抠图/裁切居中 → 目标尺寸 → 索引色量化 → 写 PNG。量化调色板必须 ≤255 不透明色（`artpipe.quantize_rgba` 已在 `encode_png_indexed` 校验）。
- Agnes 凭据放在 `~/.workbuddy/skills/agnes-media/.env`，不写进仓库。
- 生成脚本、缓存、manifest 都受 `.workbuddy` 管理，属于本地开发资产，不要提交缓存目录；产物 PNG 与 `.meta` 才进 `Assets/Resources`。

## 5. 背景与节庆

### 5.1 背景层（`GameApp.BuildCanvas` / `SetBackground`）

- 层级（自底向上）：`BgFill` → `BgArt` → `BgShadeTop`（顶部竖直渐变压暗）→ `BgShadeBottom` → `GlowA`（斜向椭圆柔光）→ `Vignette`。
- `BgArt` 的铺法由 `GameApp.FitBackground` 按当前 `Root.rect` 做 **cover 等比铺满**（短边铺满、长边溢出居中，不拉伸变形，画布尺寸变化时在 `Update` 里重算）；背景图按 16:9（1440×810）出图最省事，在 20:9 / 21:9 超宽屏下左右自然延伸不露黑边。
- 每屏可通过 `Screen` 属性覆盖：`BgKey`（默认 null = 主城）、`BgTint`（叠加色，默认冷调 0.86/0.90/0.92）、`BgShadeScale`（顶部压暗强度 0–1，默认 1）、`BgGlow`（氛围补光，默认 `Accent` 10%）。
- 背景图已压暗/去掉多余光源（如 `bg_main` 的月亮已修掉），不要再叠全屏圆形遮罩去「补压暗」；需要按屏压暗用 `BgShadeScale` 或在屏内叠 `Veil`。

### 5.2 节庆（`Festival.cs` + `HomeScreen.BuildFestival`）

- 时间窗：1 月 20 日 – 2 月 28 日自动开启；`MetaState.FestivalPref`：0 跟随日期、1 常开、2 关闭（设置屏可改）。
- 节日主界面：背景用 `bg_main_spring`，暖色轻压暗 + 朱红补光；挂灯笼、春联（`Decor/couplet`）、福字（`Decor/fu`）装饰，由 `HomeScreen` 按 `HollowUi.Binding.offsetX` 定位；缺装饰图时回退程序化 `SpriteForge.Lantern` 等。

## 6. 音频约定

- 音乐与音效由 `AudioService` 统一管理；音量只写 `AudioSource.volume`，不引入 AudioMixer 资产。
- 界面反馈音效名：`ui_click`（选项/按钮）、`ui_back`（取消/返回）、`reward`（领奖/升级）、`play_card`（打牌/删牌）等，调用处与 `Resources/Audios/Sound` 下文件对应。
- 短促瞬态音效优先用代码合成（见 `.workbuddy/tools/gen_sfx.py`、`synth_sfx.py`），不额外找素材；正式音效文件放 `Audios/Sound` 或 `Audios/Music` 并带 `.meta`。

## 7. 新增素材检查清单

1. 文件名符合第 1 节约定，放到对应目录（卡图名与 `cards.csv` 的「名称」逐字一致）。
2. 尺寸/格式正确，索引色 PNG 调色板 ≤255 色；`.meta` 存在且 `spriteMode` 与同目录其他图一致。
3. 代码走 `ArtLib` 读取并保留程序化回退（新图缺图时不能崩/不能空白）。
4. `shadowcheck` 通过；实机跳对应屏（见 `tooling.md` 的 DevPanel 跳屏）确认显示。
5. 若新增了目录或加载约定，更新本篇第 1、2 节。
