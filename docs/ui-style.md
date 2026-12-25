# UI 风格规范（Hollow）

> 类型：活文档 ｜ 最后核对：2026-12-25
> 范围：所有界面的视觉与交互形态规范、界面清单与禁止项。工程结构见 `architecture.md`，文档系统约定见 `README.md`。
> 代码：`Assets/Scripts/Game/Theme.cs`、`Ui.cs`、`HollowUi.cs`、`Widgets/`

本文件是界面实现的唯一风格依据。新增界面、改造旧界面、评审截图都按这里判断；令牌在 `Theme.cs`，构造器在 `Ui.cs` 与 `HollowUi.cs`。

## 1. 取向

墨黑底、纸白字、朱红只作印记、金色只标货币与强调。界面靠**排版、细线、留白、大号淡色序号**建立层次，不靠卡片底板、圆角矩形、居中徽章横幅。

判断一个新界面怎么写，先回答一个问题：**用户在做的动作是哪一类？**

| 动作 | 形态 | 代表 |
| --- | --- | --- |
| 在几个命名选项里挑一个（进菜单、选模式、选祝福、选事件分支、调设置） | **纯文字单列行**：透明命中区 + 左缘色条/大序号 + 标题 + 读数 + 行底细线 + 右端箭头 | Home、Settings、Pause、ModeSelect、Rest 选项、Event 选项、Result |
| 展开一个参数去改（难度、起手、禁选） | **不透明全屏 Picker**：`PickerHeader` + 单列文字行 + 底部确定/取消 | RunConfirm |
| 从牌组里挑一张具体的牌（锻造升级、商店删牌、奖励满牌组替换） | **真实卡面网格**（5 列），不看名字看卡面 | Rest/Shop/RewardOverlay |
| 查看/挑选一件有独立美术的实体（遭遇卡、奖励候选卡、商店货架、图鉴条目、宝箱） | 卡面/立绘/切角票券**仅作内容载体**（`Ui.Ticket` 只给卡面、遭遇卡、宝箱），外层页面仍守本规范 | Chapter、Reward 候选、Shop 货架、Codex、Treasure、Battle |

核心分歧点：**「选项」不加框，「内容」才给容器**。给选项套票券底板、给卡名列表代替卡面，都是错的方向。

## 2. 色彩令牌（`Theme`）

| 角色 | 值 | 用法 |
| --- | --- | --- |
| `Bg` / `BgDeep` | `#0B0D10` / `#06080A` | 页面底 / 不透明弹层与 Picker 底 |
| `Panel` / `PanelRaised` / `PanelSunken` | `#121519` / `#1C2026` / `#0A0C0F` | 内容容器底 |
| `Border` / `BorderSoft` | `#2E333A` / `#1D2228` | 容器描边 |
| `Paper` / `Text` | `#F2EBDD` | 正文、标题、主 CTA 底板 |
| `Ink` | `#0A0B0D` | 纸白色块上的字、角签底 |
| `TextDim` / `TextFaint` | `#A69C8B` / `#6A6255` | 次级说明 / 禁用与占位 |
| `Seal` | `#D9503A` | 标题左上短杠、选中标记、警示；不做大面积底色 |
| `Accent` / `AccentDeep` | `#5FE08A` / `#2E8F54` | 可交互/生命恢复一类正向读数 |
| `Gold` | `#EEB94D` | 金币、升级与「已升级」等强调；**不是**通用标题色 |
| `Danger` / `Hp` / `Mana` / `Shield` | `#FF6157` / `#E8556B` / `#4EA8FF` / `#9FB4CC` | 战斗读数 |
| 品质五档 `QualityColor(rarity)` | 白/绿/蓝/紫/金 | 卡框描边 |
| 系列 14 色 `SeriesColor(series)` | 见 `Theme.cs` | 系列、选项左缘色条、行内分类 |

不透明只给弹层底和 Picker；其余一律半透明叠在背景上（见第 6 节）。

## 3. 字阶与间距

```
Display 96 / H1 56 / H2 44 / H3 34 / H4 28 / Body 26 / Caption 24 / CardText 21
GapS 6 / GapM 12 / GapL 20 / GapXl 32
```

- 最小字号 24：手机横屏约 10dp，是中文正文可读下限；卡面描述用 21（`CardText`）。
- 标题拉开字距（`characterSpacing` 3–6），读数与说明不拉。
- 竖排标题用 `Ui.Vert("选择模式")`（字间加空格），不旋转文字。
- 文本容器高度要留足：`Caption` 给 ≥28px，`H2` 给 ≥56px（`Ui.MeasureTextHeight` 可测复行高度）。

## 4. 布局基准

- 画布 1920×1080，`CanvasScaler` 以高度匹配。所有固定落位都在这个坐标系里写死，不做响应式流。
- **通栏选择器/长列表**：左缘 `HollowUi.PickerLeft = 80`，宽 `PickerWidth = 1660`（左右各留 80）。
- **内容列**（Home、Settings、Result、Pause 等单列菜单）：中轴 768 宽，由 `ScreenLayoutBinder` 按屏高百分比落位（`HollowUi.Top / Bottom / Bind`）。
- 重绘一律先 `Ui.ClearChildren(parent)`，不要复用旧节点做增量改文案。
- `Ui.Fixed(rt, anchor, pivot, pos, size)`：`pos` 是 pivot 点相对 anchor 的位置；两个维度都给实宽高，某维为 0 会不可见。
- 底边对齐的弹出菜单用 `pivot(0.5,1)` 向上长；固定尺寸的列表底边到按钮至少留 10px。
- `GridLayoutGroup` 会覆写 `sizeDelta`，只有容器本身要靠 `Ui.FixedSize` 明确尺寸。
- 新脚本的 `.meta` 要有 32 位十六进制 guid；字体缺 `✓ ▶ ✗` 字形，用 `√` 代替。

## 5. 组件规范

### 5.1 纵向文字菜单 `HollowMenu`

全屏主菜单与暂停菜单用。透明整行命中区 + 居中/左对齐文字，无底板。
未选中 alpha 0.70，选中 1.0 并加 `SelectedSpacing` 字距，切换用 0.10s 补间。
`HollowInput` 统一处理 ↑↓/回车/Esc 与手柄，`Tick()` 在屏的 Update 里调用。
`Open()` 之后必须 `SetInteractive(true)`，否则键鼠都不响应。

### 5.2 全屏 Picker（改参数）

`RunConfirmScreen` 的起手/禁选选择器是模板：

- 底：`Ui.Solid(..., Theme.BgDeep, true)` 完全覆盖背后的屏幕，不留半透明。
- 顶栏：`HollowUi.PickerHeader(parent, 标题, 右上读数, 读数色)` = 左上 6×46 朱红短杠 + H2 字距 5 标题 + 右上 Caption + `-124` 处通栏 1.5px 细线。
- 列表落位：带 `PickerHeader` 的弹层用 `(80,-152)` 1660×780；休息屏的锻造列表没有右上读数，用 `(0,-96)` 1600×700（相对 `NodeScreen` 内容面板的左上角）。
- 行高 52，起始 152；未选中 alpha 0.72，选中 1.0，选中行左缘 6px 朱红条 + 右侧 `√`。
- 底部左下：确定 `PrimaryButton`（240×62，纸白直角块）+ 取消 `GhostButton`（200×62，深色直角细框）；`Tick` 接 ↑↓、回车确认、Esc 取消。

### 5.3 文字选项行（整行可点）

模式选择、事件分支、休息选项、难度分段、值行都用这一套：

```
Row(x=80, w=1660, h≈112~116)
├─ 左缘色条 5×(h-96)（系列色/强调色；禁用行不加）
├─ 序号 112 粗体（01 / 02）或 44 粗体
├─ 标题 56 / H2（字距 4）
├─ 说明 Caption / H4（TextDim）
├─ 右端箭头 "→"（58~70 号，纸白 0.5→1.0）
└─ 行底 1px 细线（Paper 0.14~0.18）
```

- 命中区：`HollowUi.RowHit(row, onClick, onHover, sfx)`（透明 Image + `Button(Transition.None)`）。
- 悬停：标题 alpha `0.72 → 1.0`，箭头左移 12–18px 并提亮；离开复位。
- 禁用行：不挂 `RowHit`，序号/说明用 `TextFaint`，色条降 alpha。
- 值行（如「难度 / 起手 / 禁选」）：右侧箭头 0.38，点击打开对应 Picker；不可编辑时整行无命中。
- 存档/进度摘要（`RunConfirmScreen.BuildContinue`）：左缘 80 起，`ChapterNo` Caption → 章节名 H1 → 两块大数字读数（进度 `Display 96` 粗体 + 单位 H4 + 说明 Caption；生命 64 粗体 + 8px 血条 `Seal` 填充），中间 1.5px 竖线分隔；下方三格小读数（难度/起手/禁选，`BuildMiniStat`）与通栏细线；再下面两条行动行（`ActionRow`，大序号 56/40 + 标题 + 说明 + 箭头）。整屏不套纸色底板，读数直接压在 `Veil 0.62 + ScrimLeft` 的暗底上。

### 5.4 卡牌网格（选牌唯一形态）

**凡是要从牌组里挑一张牌，必须摊开完整卡面（卡图、费用、卡名、当前数值描述），不允许只列卡名。** 5 列，一格 302×437，间距 16，整行居中。

```csharp
var list = Ui.VerticalScroll("List", body, out var content);
Ui.Fixed(list.gameObject.GetComponent<RectTransform>(), new Vector2(0, 1), new Vector2(0, 1),
    new Vector2(HollowUi.PickerLeft, -152), new Vector2(HollowUi.PickerWidth, 780));

var grid = HollowUi.CardGrid(content, cards.Count);       // 只建 5 列格壳与总尺寸
foreach (var card in cards)
{
    HollowUi.CardCell(grid, card, view => { /* 选中这张 */ });   // 一格一壳，内置 CardView
}
HollowUi.PadCardGrid(grid, cards.Count);                    // 必须在填完卡之后补行尾空位
```

约定：

- `HollowUi.CardCell` 内部先建空壳 `Cell`，再 `CardView.Create`，然后 `Root.localScale = 216→302`（约 1.4 倍）。**不要直接把 `CardView.Root` 拉伸进格子**，会撑坏内部分区。
- 补位 `PadCardGrid` 一定在最后调用：`GridLayoutGroup` 按子节点顺序排位，空位节点若在卡牌之前会把空位顶到下一行行首。
- 状态标记用 `HollowUi.CardCellTag(view.Root, text, color)`：卡面右上 96×32 角签（`已 升 级` 金、`×2` 纸白）。
- 已升级/不可选的牌：`view.SetDimmed(true); view.SetInteractive(false);`。
- 选完的收尾：列表统一从 `DeckComposition` 或牌组构造，同名牌合并时取牌组里最高等级的那张做展示样本，角签标 `×持有数`；点击后销毁弹层、播 `reward` 或 `play_card`、Toast 说明、重建屏。

现有三处：`RestScreen.ShowUpgradePicker`（锻造升级）、`ShopScreen.showRemovePicker`（商店删牌）、`RewardOverlay.ShowReplacePrompt`（牌组满时替换）。

### 5.5 弹层（Overlay）

- 遮罩：内容型弹层（卡牌详情、机制说明、暂停菜单）`Theme.BgDeep` alpha 0.86–0.97；选择型全屏弹层直接 alpha 1 不透明。
- 选择型弹层结构统一：不透明底 → `PickerHeader` → 滚动列表 → 底部左侧 `GhostButton`「取消 / 保留」。
- 二次确认弹层（`GameApp.ShowConfirm`）：`BgDeep` 0.82 遮罩 + 860×340 `Ui.Flat` 直角面板（`PanelRaised`），左上 72×5 朱红短杠 + H3 说明；右下 `GhostButton` 取消与 `TextButton` 朱红确认各 240×64。
- 底栏距屏幕底 ≥ 10px，按钮不要压住列表最后一行。
- 弹层内点击完成后先 `Destroy(overlay)` 再 `Render()`；不要留空遮罩挡住后续输入。
- 标题左上短杠是弹层与 Picker 的统一标记，别用居中大横幅。

### 5.6 按钮

| 类型 | 视觉 | 用途 |
| --- | --- | --- |
| `PrimaryButton`（`Ui.Flat` 纸白直角块） | 纸白底 + 墨黑粗字，无切角、无边框 | 每屏/每弹层唯一主 CTA（确定、开始、重开） |
| `GhostButton` / `TextButton`（`Ui.Flat`） | 深色直角细框 / 实色直角块 + 1px 亮边 | 次动作（取消、跳过、不升级）；`TextButton` 可传 `Seal` 做确认 |
| `LinkButton` | 仅文字 + 细下划线 | 低权重入口（图鉴、牌库、返回） |
| 纯文字行 / `TextAction` | 无底、无框，悬停提亮 | 任何列表式选择 |

右下角不放悬浮按钮；同屏主 CTA 不超过一个。按钮文字用两字间隔（`确 定`、`不 升 级`）只在色块按钮与 Ghost 按钮上使用，列表标题照常写。

**界面构件一律用 `Ui.Flat`**（`SpriteForge.RoundedRect(radius=0)`）：直角平涂底板，无切角、无浮雕渐变。按钮、二次确认面板、图鉴分组头/详情面板、Toast、机制弹层、教程气泡、开机印章、卡面角签都走它。`Ui.Ticket`（`SpriteForge.CutPanel`）只保留给卡面本体、费用角签、遭遇卡海报、宝箱盖板这些有实体美术的载体。

### 5.7 背景与节庆

`Screen` 可覆盖 `BgKey / BgTint / BgShadeScale / BgGlow`，由 `GameApp.SetBackground` 应用。默认背景已压暗；节庆（如新春）用 `bg_main_spring` + 暖色轻度压暗 + 朱红补光 + 灯笼/春联/福字装饰，不再额外加全屏遮罩。主界面月亮已从底图修掉。

## 6. 界面清单

| 界面 | 形态 |
| --- | --- |
| `BootScreen` / `LoginScreen` | 全屏品牌页，无选择器 |
| `HomeScreen` | 背景舞台 + `HollowMenu` 纵向文字菜单 + 底部 `LinkButton`；节庆装饰走 `Festival` |
| `ModeSelectScreen` | 两行文字选项（01 冒险 / 02 无限年），左缘系列色条、大序号、标题、副文、箭头；`Veil` 0.62 + 左侧压暗 |
| `RunConfirmScreen` | 顶栏 `PickerHeader`（模式名 + `存档进程 · NO.`/`新的 一局`）；`BuildContinue` 继续局为章节名 + 进度/生命大数字 + 三格小读数 + 两条行动文字行（01 继续冒险 / 02 重开一局）+ 底部 `LinkButton` 返回；`BuildConfigure` 新局为难度三档文字分段 + 起手/禁选值行 + 朱红覆盖警告 + `PrimaryButton` 开始 + 侧边返回。行点击进不透明 Picker |
| `ChapterScreen` | 三张遭遇卡面海报选一（卡面即内容） |
| `NodeScreen` / `TreasureScreen` | 展示节点/宝箱与卡面，无选项列表 |
| `RestScreen` | 两行文字选项（01 锻造 / 02 休息）+ 锻造卡面网格 + 底部跳过 Ghost |
| `ShopScreen` | 货架为真实卡面，价格用下方纯文字读数（`已 售 出` / `N 金 币`）；删牌走卡面网格 |
| `EventScreen` | 事件正文 + 文字选项行（不可用行无命中） |
| `RewardOverlay` | 奖励候选卡面 + 角色文字标签 + 跳过；满牌组走替换卡面网格 |
| `BattleScreen` | 手牌/敌人/意图 HUD，保持既有战斗布局 |
| `PauseMenuOverlay` | `HollowMenu` 纵向文字菜单 |
| `ResultScreen` / `SettingsScreen` | `HollowMenu` + 文字行 |
| `CodexScreen` | 四页签资料库；页签为纯文字行 + 选中项左缘 5px 朱红短杠（`TabButton` + `HollowUi.RowHit`）；卡面网格 + 章节/敌人/机制分组。分组头、条目行、详情面板用 `Ui.Flat` 直角底板作**内容容器**（非选择器） |

## 7. 禁止清单

- 不用圆角卡片做选项容器，不用居中横幅/徽章条做标题。
- 不用 `Ui.Ticket` 做界面构件（按钮、弹层、页签、分组条）；它只给卡面本体、遭遇卡、宝箱这类实体载体。
- 不用只写卡名的列表替代选牌；选牌必须是完整卡面网格。
- 不在一屏内放多个纸白主 CTA。
- 不全屏铺 `Seal` 朱红；朱红只做短杠、强调、选中标记。
- 不写响应式流式布局 / 自动 `ContentSizeFitter` 撑出不确定高度。
- 不在注释里写「旧实现/曾经/之前」这类历史叙述；写清为什么现在这样。

## 8. 代码入口

- 颜色、字号、间距：`Theme`（`Theme.H2`、`Theme.Paper`、`Theme.Seal`、`Theme.Gold`、`Theme.SeriesColor`、`Theme.QualityColor`）。
- 基础控件：`Ui.Node / Fixed / Stretch / Solid / Label / Flat / Ticket / TextButton / GhostButton / LinkButton / PrimaryButton / VerticalScroll / Vert / ClearChildren / MeasureTextHeight / Grid / FixedSize`；`Flat` 是构件底板，`Ticket` 是实体载体。
- Hollow 结构：`HollowUi.Top / Bottom / Bind / Group / FadeGroup / PickerHeader / RowHit / TextAction / CardGrid / PadCardGrid / CardCell / CardCellTag`，`HollowMenu`，`HollowInput`，`HollowPointer`。
- 卡面：`CardView.Create(parent, card, onClick)`（216×312 逻辑尺寸，网格由 `CardCell` 放大到 302 宽）。
- 排版辅助：`ScreenLayoutBinder`（百分比落位，`HollowUi.Top/Bottom` 生成其绑定）。

## 9. 自检

改完 UI 跑一次 `python .workbuddy/tools/shadowcheck.py`（应为 0 错 0 警）与 `python .workbuddy/tools/docscheck.py`。实机用 `ucli.py`：`stop` → `script.recompile` → `play` → `jump <key>` 或 `eval` 打开目标屏 → `shot <名>`，核对：无切角/圆角选项底、标题左上短杠、通栏细线对齐 80/1660、卡牌网格 5 列且空位在行尾、底部按钮不压列表。
