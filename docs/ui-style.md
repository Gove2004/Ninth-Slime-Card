# UI 风格规范（Hollow）

> 类型：活文档 ｜ 最后核对：2026-12-26
> 范围：所有界面的视觉与交互形态规范、界面清单与禁止项。工程结构见 `architecture.md`，文档系统约定见 `README.md`。
> 代码：`Assets/Scripts/Game/Theme.cs`、`Ui.cs`、`HollowUi.cs`、`Widgets/`

本文件是界面实现的唯一风格依据。新增界面、改造界面、评审截图都按这里判断；令牌在 `Theme.cs`，构造器在 `Ui.cs` 与 `HollowUi.cs`。

## 1. 取向

墨黑底、纸白字、朱红只作印记、金色只标货币与强调。界面靠**排版、细线、留白、大号淡色序号**建立层次，不靠卡片底板、圆角矩形、居中徽章横幅。

判断一个新界面怎么写，先回答一个问题：**用户在做的动作是哪一类？**

| 动作 | 形态 | 代表 |
| --- | --- | --- |
| 在几个命名选项里挑一个（进菜单、选模式、选祝福、选事件分支、调设置） | **纯文字单列行**：透明命中区 + 左缘色条/大序号 + 标题 + 读数 + 行底细线 + 右端箭头 | Home、Settings、Pause、ModeSelect、Rest 选项、Event 选项、Result |
| 展开一个参数去改（难度、起手、禁选） | **不透明全屏 Picker**：`PickerHeader` + 纵向滚动文字行 + 底部确定/取消 | RunConfirm |
| 从牌组里挑一张具体的牌（锻造升级、商店删牌、奖励满牌组替换） | **真实卡面网格**（5 列），不看名字看卡面 | Rest/Shop/RewardOverlay |
| 查看/挑选一件有独立美术的实体（遭遇卡、奖励候选卡、商店货架、图鉴条目、宝箱） | 卡面/立绘/插画海报**仅作内容载体**（`Ui.Ticket` 只给卡面与遭遇卡，宝箱插画用 `Ui.Flat` 细金边装裱），外层页面仍守本规范 | Chapter、Reward 候选、Shop 货架、Codex、Treasure、Battle |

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

不透明只给弹层底和 Picker；其余一律半透明叠在背景上（见第 5.5 节）。

## 3. 字阶与间距

```
Display 108 / H1 68 / H2 54 / H3 42 / H4 36 / Body 32 / Caption 28 / Micro 24 / CardText 24
GapS 6 / GapM 12 / GapL 20 / GapXl 32
```

- 字号按**物理像素**估算可读性：20:9 手机在 Expand 下逻辑高 1080、`scaleFactor=1`，逻辑字号 ≈ 物理 px；6.7 寸 2400×1080 屏幕高边约 382dpi，`dp ≈ 字号 × 160 / 382 ≈ 字号 × 0.42`。
- **常规信息最小用 `Caption 28`**（约 11.7dp）；`Micro 24`（约 10dp）只给版权、版本号、卡面角签、结算元信息等非操作文字，不给按钮或说明正文。
- 卡面（`CardView` 逻辑 216×312）：卡名 32（autoSize 25–32），描述 `CardText 24`（autoSize 下限 20，框高 74），费用 38。卡面被缩放（手牌 `HandScale=0.95`、网格约 1.4 倍、奖励 1.5 倍）时按 `fontSize × localScale` 核算有效字号。
- 标题拉开字距（`characterSpacing` 2–5），读数与说明不拉或只拉 1。字距加大会增加总宽，窄框必须配 `NoWrap` 或加宽框。
- 竖排标题用 `Ui.Vert("选择模式")`（字间加空格），Label 必须设 `textWrappingMode = TextWrappingModes.NoWrap`，否则窄框里会折成两列并排。页签、单行标题同样加 `NoWrap` 防折行。
- 文本容器高度要留足：`Caption` 给 ≥38px，`Body` 给 ≥42px，`H4` 给 ≥48px（`Ui.MeasureTextHeight` 可测复行高度）。
- 传给 `HollowUi.Top(..., label, baseFont)` / `Bottom(...)` 的 `baseFont` 必须等于该 Label 的目标字号：`ScreenLayoutBinder` 会按 `H / 1080` 把字号重设为 `baseFont × s`。

## 4. 布局基准（手机 Expand 与横向自适应）

- 画布参考分辨率 1920×1080，`CanvasScaler` 用 `ScreenMatchMode.Expand`（不设 `matchWidthOrHeight`）。逻辑宽 = `max(1920, 1080 × 屏幕宽高比)`，逻辑高恒 ≥1080（20:9 为 2400×1080、21:9 为 2560×1080）。
- **横向宽出来的部分靠拉伸与右锚吸收，不写死 1920/1660 通栏**：
  - 顶栏/分组底线/整行底板/行底细线：左右锚 `anchorMin.x=0, anchorMax.x=1`，`offsetMin.x=左留边`、`offsetMax.x=-右留边`（如 Picker 左 80、右 -80；列表内行相对 content 左右各 0）。
  - 右上读数/右上按钮/右端箭头/勾选 `√`：右锚 `anchorMin=anchorMax=(1,1)`（或行内 `(1,0.5)`），`pivot=(1, …)`，`anchoredPosition.x` 给负偏移。不要按 `1920 - margin` 写固定 x。
  - 成组居中内容（卡牌网格、`RewardOverlay` 三张候选卡、`HomeScreen` 中轴菜单）保持中心锚，组宽固定，让两侧余量对称变宽。
  - 背景图由 `GameApp.FitBackground` 按 `Root.rect` cover 铺满，无需在每屏自己拉背景。
- **通栏选择器左缘** `HollowUi.PickerLeft = 80`；`PickerWidth = 1660` 只用于固定内容组或网格参考宽，通栏线/滚动视口要用 `Ui.Stretch` 写左右留边。
- **内容列**（Home、Settings、Result、Pause 等单列菜单）：中轴约 768–860 宽，由 `ScreenLayoutBinder` 落位（`HollowUi.Top / Bottom / Bind`）；菜单顶与字号按第 6 节清单配置，避免菜单底压住版本号。
- **长列表一律滚动**，不写死内容总高度：用 `Ui.VerticalScroll` 拿 `content`，再 `Ui.Stretch(list.GetComponent<RectTransform>(), left, topFromTop, right, bottomGapFromBottom)`，其中 `topFromTop` ≥132（让开 Picker 细线），`bottomGapFromBottom` ≥132–152（让开底部确定/取消按钮，按钮区高 72–76 放 y=30 一带）。
- `Ui.VerticalScroll` 的 content 开了 `VerticalLayoutGroup(childControlHeight=true, childForceExpandHeight=false)`：**自定义高度的行必须挂 `LayoutElement(minHeight=h, preferredHeight=h)`（或用 `Ui.FixedSize`）**，否则行会被压扁。行内子元素相对行高垂直居中或固定 y 偏移，底线放在行底。
- `Ui.Fixed(rt, anchor, pivot, pos, size)`：`pos` 是 pivot 点相对 anchor 的位置；两个维度都给实宽高，某维为 0 会不可见。
- 重绘一律先 `Ui.ClearChildren(parent)`，不要复用旧节点做增量改文案。
- 新脚本的 `.meta` 要有 32 位十六进制 guid；字体缺 `✓ ▶ ✗` 字形，用 `√` 代替。

## 5. 组件规范

### 5.1 纵向文字菜单 `HollowMenu`

全屏主菜单与暂停菜单用。透明整行命中区 + 居中/左对齐文字，无底板。
未选中 alpha 0.70，选中 1.0 并加 `SelectedSpacing` 字距，切换用 0.10s 补间。
`HollowInput` 统一处理 ↑↓/回车/Esc 与手柄，`Tick()` 在屏的 Update 里调用。
`Open()` 之后必须 `SetInteractive(true)`，否则键鼠都不响应。

构造参数 `HollowMenu(parent, name, spacing, rowHeight, fontSize)` 现行取值：
- Home：`spacing=102, rowHeight=72, fontSize=40`，菜单根 `Top(..., -590, 380)`。
- Settings：`spacing=84, rowHeight=62, fontSize=32`，菜单根 `Top(..., -540, 420)`。
- Pause：`spacing=96, rowHeight=68, fontSize=38`，菜单根 `Top(..., -590, 360)`。

### 5.2 全屏 Picker（改参数）与滚动列表

`RunConfirmScreen` 的起手/禁选选择器是模板：

- 底：`Ui.Solid(..., Theme.BgDeep, true)` 完全覆盖背后的屏幕，不留半透明。
- 顶栏：`HollowUi.PickerHeader(parent, 标题, 右上读数, 读数色)` = 左上 6×52 朱红短杠（`(PickerLeft, -50)`）+ `Theme.H2` 标题（`(PickerLeft+24, -44)` 高 64）+ 右上右锚 Caption（`(-PickerLeft, -66)` 720×40）+ 左右拉伸底线（`y=-125` 到 `-123.5`）。
- 滚动视口：`Ui.VerticalScroll` + `Ui.Stretch(rt, PickerLeft, 132f, PickerLeft, 152f)`，`VerticalLayoutGroup.spacing=0, padding=0`。
- Picker 文字行（`AddPickerRow`）：行高 `PickerRowH = 66`（挂 `LayoutElement` 66×66），未选中 alpha 0.72，选中 1.0，选中行左缘色条 + 右侧右锚 `√`（`Theme.H4`）；序号 `Theme.H3`（x=26）、名称 `Theme.H4`（x=118，宽 220，`NoWrap`）、说明 `Theme.Caption`（`offsetMin.x=372, offsetMax.x=-88`，`NoWrap + Ellipsis`）。
- 底部左下（顶锚 y 正方向即距底）：确定 `PrimaryButton`（280×72，`Theme.H4`，`(PickerLeft, 30)`）+ 取消 `GhostButton`（240×72，`(PickerLeft+296, 30)`）；`Tick` 接 ↑↓、回车确认、Esc 取消。选中变化调 `EnsurePickerRowVisible` 保证滚入视野。

### 5.3 文字选项行（整行可点）

模式选择、事件分支、休息选项、难度分段、值行都用这一套：

```
Row(左缘 x=PickerLeft，右缘右锚 -PickerLeft，h≈100~116)
├─ 左缘色条 5×34（系列色/Seal；禁用行不加）
├─ 序号或箭头（粗体）
├─ 标题 H3 / H4（字距 2~4，NoWrap）
├─ 说明 Caption（TextDim，NoWrap + Ellipsis，横向拉伸）
├─ 右端箭头 "→"（右锚，44 号，纸白 0.38）
└─ 行底 1px~1.5px 细线（横向拉伸，Paper 0.14~0.18）
```

- 命中区：`HollowUi.RowHit(row, onClick, onHover, sfx)`（透明 Image + `Button(Transition.None)`）。
- 悬停：标题 alpha `0.72 → 1.0`，箭头左移并提亮；离开复位。
- 禁用行：不挂 `RowHit`，序号/说明用 `TextFaint`。
- 值行（`BuildValueRow`，如「难度 / 起手 / 禁选」）：相对 `loadoutRoot` 横向拉伸、高 100，标签左起点 190（`Theme.H4`），右侧读数右锚右对齐（`Theme.Caption` 高 42），箭头右锚 `x=-48`。不可编辑时不挂命中并清掉箭头。
- 存档/进度摘要（`RunConfirmScreen.BuildContinue`）：左缘 80 起，章节名 + 两块大数字读数（进度框高 132、生命 `72pt` 框高 90）+ 三格小读数（`BuildMiniStat`，横向排列间距 340）+ 横向拉伸细线；再下面两条行动行（`ActionRow`：整行横向拉伸，标题框高 62 `Theme.H3`，说明框高 42 `Theme.Caption`）。整屏不套纸色底板，读数直接压在 `Veil 0.62 + ScrimLeft` 的暗底上。
- 新局配置（`BuildConfigure`）：`loadoutRoot` 横向拉伸（`offsetMin=(80,-520)`、`offsetMax=(80,-176)`）；CTA 顶 `ctaTop` 在有存档时 `-636`、无存档 `-560`；覆盖警告 `Theme.H4` `Theme.Danger` 单行（`章节名 + " · 第 N 层 存 档 将 被 放 弃"`，框高 48）放在 CTA 上方 56 处；开始 `PrimaryButton` 560×108（`Theme.H3`），返回按钮紧跟其右 48px（180×56）。

### 5.4 卡牌网格（选牌唯一形态）

**凡是要从牌组里挑一张牌，必须摊开完整卡面（卡图、费用、卡名、当前数值描述），不允许只列卡名。** 5 列，一格 `CardCellW×CardCellH`（302×437），间距 16，整行居中（`CardGrid` 已设 `UpperCenter`）。

```csharp
var list = Ui.VerticalScroll("List", body, out var content);
Ui.Stretch(list.GetComponent<RectTransform>(), HollowUi.PickerLeft, 152f, HollowUi.PickerLeft, 132f);

var grid = HollowUi.CardGrid(content, cards.Count);       // 只建 5 列格壳与总尺寸（1664 宽）
foreach (var card in cards)
{
    HollowUi.CardCell(grid, card, view => { /* 选中这张 */ });   // 一格一壳，内置 CardView
}
HollowUi.PadCardGrid(grid, cards.Count);                    // 必须在填完卡之后补行尾空位
```

约定：

- `HollowUi.CardCell` 内部先建空壳 `Cell`，再 `CardView.Create`，然后 `Root.localScale = CardScale`（约 1.4 倍）。**不要直接把 `CardView.Root` 拉伸进格子**，会撑坏内部分区。
- 补位 `PadCardGrid` 一定在最后调用：`GridLayoutGroup` 按子节点顺序排位，空位节点若在卡牌之前会把空位顶到下一行行首。
- 分组头/页签下方说明头宽度要与 5 列网格总宽一致（**1664**，`5×320 + 4×16` 或对应 `CardGrid` 计算值），不要用 1660，否则两边差几像素不对齐。
- 状态标记用 `HollowUi.CardCellTag(view.Root, text, color)`：卡面右上 116×40 直角角签（文字 `Theme.Micro` 24；`已 升 级` 金、`×2` 纸白）。
- 已升级/不可选的牌：`view.SetDimmed(true); view.SetInteractive(false);`。
- 选完的收尾：列表统一从 `DeckComposition` 或牌组构造，同名牌合并时取牌组里最高等级的那张做展示样本，角签标 `×持有数`；点击后销毁弹层、播 `reward` 或 `play_card`、Toast 说明、重建屏。

现有三处：`RestScreen.ShowUpgradePicker`（锻造升级）、`ShopScreen.showRemovePicker`（商店删牌）、`RewardOverlay.ShowReplacePrompt`（牌组满时替换）。三者滚动区都按上面的 `Ui.Stretch` 写法，底部取消按钮放在左下 `(PickerLeft, 32)`（600×76 或 280×76，`Theme.Body`）；休息屏锻造网格相对 `body` 拉伸 `(0, 96, 0, 116)`，跳过按钮底中 `(0, 26)` 480×76。

### 5.5 弹层（Overlay）

- 遮罩：内容型弹层（卡牌详情、机制说明、暂停菜单）`Theme.BgDeep` alpha 0.86–0.97（暂停菜单目标值 0.96）；选择型全屏弹层直接 alpha 1 不透明（`RewardOverlay` 的 Dim 也是不透明 `BgDeep`，避免底下的遭遇卡与奖励文字重影）。
- 选择型弹层结构统一：不透明底 → `PickerHeader` 式顶栏（左 `PickerLeft` 起，底线横向拉伸）→ 滚动列表（上下边界让开顶栏与底栏）→ 底部左侧按钮。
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

右下角不放无依托悬浮小字按钮：战斗中「结束回合」是右下锚 `(-64, 344)` 的 320×84 `Ui.Flat` 面板（`Theme.H4` 居中 + 底部 3px 色线）；「暂停 Esc」固定在**右上角**角落（顶右锚 `(-80, -28)` 的 228×64 `Ui.Flat` 面板，`Theme.Body`，右缘与敌方信息对齐），位于敌方名字上方，与右下角结束回合纵向相隔半屏，互不紧邻也不悬浮在立绘旁。同屏主 CTA 不超过一个。按钮文字用两字间隔（`确 定`）只在色块按钮与 Ghost 按钮上使用，列表标题照常写。

**界面构件一律用 `Ui.Flat`**（`SpriteForge.RoundedRect(radius=0)`）：直角平涂底板，无切角、无浮雕渐变。按钮、二次确认面板、图鉴分组头/详情面板、Toast、机制弹层、教程气泡、开机印章、卡面角签、宝箱插画衬框都走它。`Ui.Ticket`（`SpriteForge.CutPanel`）只保留给卡面本体、费用角签、遭遇卡海报这些实体载体。

### 5.7 背景与节庆

`Screen` 可覆盖 `BgKey / BgTint / BgShadeScale / BgGlow`，由 `GameApp.SetBackground` 应用。默认背景已压暗；节庆（如新春）用 `bg_main_spring` + 暖色轻度压暗 + 朱红补光 + 灯笼/春联/福字装饰，不再额外加全屏遮罩。主界面月亮已从底图修掉。顶部与底部压暗条在 `GameApp` 中均为横向拉伸，超宽屏不会露出未压暗的两侧。

## 6. 界面清单

| 界面 | 形态 |
| --- | --- |
| `BootScreen` / `LoginScreen` | 全屏品牌页，无选择器；竖排标题 `NoWrap`，印记文字 `Theme.Micro` |
| `HomeScreen` | 背景舞台 + 80pt 标题 + `HollowMenu` 纵向文字菜单（102/72/40）+ 底部 `LinkButton`；版本/版权用 `Theme.Micro`；节庆装饰走 `Festival` |
| `ModeSelectScreen` | 两行文字选项（01 冒险 / 02 无限年）+ 竖排标题（`NoWrap` 单列），左缘系列色条、大序号、标题、副文、箭头；`Veil` 0.62 + 左侧压暗 |
| `RunConfirmScreen` | 顶栏 `PickerHeader`；`BuildContinue` 继续局为章节名 + 进度/生命大数字 + 三格小读数 + 两条横向拉伸行动文字行 + 底部返回；`BuildConfigure` 新局为难度三档文字分段 + 横向拉伸起手/禁选值行（读数右锚）+ 朱红覆盖警告 + 560×108 开始按钮 + 右侧返回。行点击进滚动式不透明 Picker（行高 66） |
| `ChapterScreen` | 三张遭遇卡海报选一：上半 61% 海报区——战斗/精英/首领直接放该卡 `EnemyId` 对应敌人立绘（色块衬底，缺图回退 `SpriteForge.Slime`），事件/商人/篝火/宝箱放 `ArtLib.Node` 专属插画（四边留色纸边避开切角；缺图回退 `NodeKinds.Glyph` 大字）；左上角深色半透明 `01/02/03` 序号角签（`Theme.Caption`）；下半 Tag 框高 38、标题在其下 44 处（高 80），不叠 Tag。首领单卡放大居中 |
| `NodeScreen` / `TreasureScreen` | 节点骨架：竖排标题 `NoWrap` + 右侧内容 `body`。宝箱屏不用程序化几何箱：未开启 = 左侧 `ArtLib.Node("treasure_closed")` 大幅插画（`Ui.Flat` 墨色衬框 536×474 细金边、可点击开启）+ 右栏标题/收益/`H1` 主标题与 480×104「打开宝箱」；已开启 = 左 `ArtLib.Node("treasure")` 插画（436×387）+ 中奖励卡（1.16 倍）+ 右金币大读数（`Theme.Display`）/卡名/收入与放弃按钮。内容区自带向右渐强的 `RightVeil` 压暗保证右栏小字对比度 |
| `RestScreen` | 两行文字选项（01 锻造 / 02 休息）+ 锻造卡面网格（相对 body 横向拉伸）+ 底部跳过 Ghost（`Theme.Body` 480×76） |
| `ShopScreen` | 货架为真实卡面，价格用下方纯文字读数；删牌走横向拉伸滚动卡面网格 + 左下取消按钮 |
| `EventScreen` | 事件正文 + 文字选项行（不可用行无命中） |
| `RewardOverlay` | 不透明 `BgDeep` 底 + `PickerHeader` 式顶栏 + 1.5 倍候选卡（底边 y=250、间距 76）+ `Tag`（y=182 高 42，宽 200）+ 底部 `Skip`（340×76）；满牌组走替换卡面网格（`(80,152,80,132)` + 左下 600×76 取消） |
| `BattleScreen` | 手牌扇形（`HandScale=0.95`、`HandBottom=28`、最大宽 1280）居中；右上角「暂停 Esc」面板（顶右锚 `(-80,-28)` 228×64，`Body`），其下敌方名 `H4`(-114)/意图 `Body`(-164)/血 `Body`(-212)/520 宽血线(-260)/状态 `Caption`(-272) 均右锚 `x=-80`；左上玩家血 `H3`/能量 `Body`/增益 `Caption`/召唤物区（y 随教程气泡偏移 244 或 44）；顶部层数/回合 `Caption`、横幅 `Body`；右下「结束回合」面板（底锚 `(-64,344)` 320×84） |
| `PauseMenuOverlay` | `HollowMenu` 纵向文字菜单（96/68/38）+ 目标 alpha 0.96 的 `BgDeep` 遮罩 |
| `ResultScreen` / `SettingsScreen` | `HollowMenu` + 文字行；Result 重试 `Theme.Body` 高 44 宽 280 不折行，meta 用 `Micro`；Settings 菜单 84/62/32 |
| `CodexScreen` | 四页签紧凑单行文案（`NoWrap`、`Theme.Body` 高 44、位置宽 0/376/752/988 分别宽 360/360/220/360）+ 横向拉伸 `TabRule` + 纯文字页签选中态；竖排标题 `NoWrap`；`content` 从顶 82 到底 8 拉伸；卡面网格与分组头统一宽 1664；滚动列表挂 `ViewportRaycastFilter` |

## 7. 禁止清单

- 不用圆角卡片做选项容器，不用居中横幅/徽章条做标题。
- 不用 `Ui.Ticket` 做界面构件（按钮、弹层、页签、分组条）；它只给卡面本体、遭遇卡这类实体载体。
- 不用只写卡名的列表替代选牌；选牌必须是完整卡面网格。
- 不在一屏内放多个纸白主 CTA。
- 不全屏铺 `Seal` 朱红；朱红只做短杠、强调、选中标记。
- **不写死 1920 / 1660 宽的通栏线、整行底、左锚右文**：超宽屏下会断头或右端悬空；通栏元素横向 `Ui.Stretch` 或右锚。
- 不新开 `VerticalScroll` 后手写固定 `sizeDelta` 高度了事；视口必须上下留足顶栏与底栏位置，自定义行高必须挂 `LayoutElement`。
- 不给窄框标题、页签、竖排标题省略 `NoWrap`。
- 不靠给内容套 `ContentSizeFitter` 横向无限撑开来做排版；横向宽度由画布拉伸决定，只有滚动 content 高度用纵向 `ContentSizeFitter`。
- 不在注释里写「旧实现/曾经/之前」这类历史叙述；写清为什么现在这样。

## 8. 代码入口

- 颜色、字号、间距：`Theme`（`Theme.H2`、`Theme.Body`、`Theme.Caption`、`Theme.Micro`、`Theme.Seal`、`Theme.SeriesColor` 等）。
- 基础控件：`Ui.Node / Fixed / Stretch / Solid / Label / Flat / Ticket / TextButton / GhostButton / LinkButton / PrimaryButton / VerticalScroll / Vert / ClearChildren / MeasureTextHeight / Grid / FixedSize`；`Flat` 是构件底板，`Ticket` 是实体载体。
- 视口点击过滤：`ViewportRaycastFilter`（挂在滚动视口节点上，调 `Bind(scrollRect)`）。`Ui.VerticalScroll` 已自动挂载；手写滚动容器（如 `CodexScreen.MakeScroll`）要手动挂。**`RectMask2D` 只裁像素不裁按钮射线**，视口外的行不关掉 `CanvasGroup.blocksRaycasts` 会挡住底部按钮周围的点击。**`content` 下直接放 `GridLayoutGroup` 卡网格（选牌网格）时，过滤器自动下钻逐个 `Cell` 判定射线，容器本身强制保持可点**——不能把整张 Grid 当一行判定，否则 Grid 比视口高时中心落在视口外会关掉整片网格的点击。
- Hollow 结构：`HollowUi.Top / Bottom / Bind / Group / FadeGroup / PickerHeader / RowHit / TextAction / CardGrid / PadCardGrid / CardCell / CardCellTag`，`HollowMenu`，`HollowInput`，`HollowPointer`。
- 卡面：`CardView.Create(parent, card, onClick)`（216×312 逻辑尺寸，网格由 `CardCell` 放大）。
- 排版辅助：`ScreenLayoutBinder`（百分比落位，`HollowUi.Top/Bottom` 生成其绑定）。

## 9. 自检

1. 静态校验：`python .workbuddy/tools/shadowcheck.py`（应为 0 错 0 警）与 `python .workbuddy/tools/docscheck.py`。
2. 编辑器内三档分辨率自动审计（工具用法见 `tooling.md` 的 `LayoutAudit`）：`1920×1080`、`2400×1080`（20:9）、`2560×1080`（21:9）。每档用 `DevPanel` 跳屏或 `eval` 打开目标屏与弹层，跑 `Slime.DevTools.LayoutAudit.Report(tag)`，要求除手牌 `Hand` 内部扇形叠牌外 `overlaps=0`、`btnOver=0`，常规字号不低于 `Caption 28`（`Micro` 仅限非操作文字）。
3. 视觉实拍：用 `ucli.py`（`supersize=1`）在上述分辨率下截图人工核对：无切角/圆角选项底、标题左上短杠、通栏细线左右贯通不露黑边、5 列卡格居中且空位在行尾、页签单行不折行、底部按钮不压列表也不被视口外行误触、超宽屏右侧不空荡断头。
