# 工程架构

> 类型：活文档 ｜ 最后核对：2026-12-26
> 范围：程序分层、启动链、屏幕栈与导航、服务与存档、画布与背景层、扩展入口。玩法规则见 `gameplay.md`，界面规范见 `ui-style.md`。
> 代码：`Assets/Scripts/`、`Assets/Editor/`、`Assets/GameRes/Scenes/Main.unity`

## 1. 技术栈与硬约束

- Unity **6000.3.25f1**（`ProjectSettings/ProjectVersion.txt`），URP 2D，目标平台 Android / IL2CPP。
- 参考分辨率 **1920×1080**，`CanvasScaler` 为 `ScaleWithScreenSize` + `ScreenMatchMode.Expand`（`GameApp.BuildCanvas`）。Expand 保证逻辑宽 ≥1920、逻辑高 ≥1080：20:9（2400×1080）、21:9（2560×1080）等宽屏手机逻辑高恒为 1080、`scaleFactor=1`，多出的逻辑宽由横向拉伸与左右锚定吸收；不要用 `MatchWidthOrHeight=0.5`，它会把 20:9 手机的逻辑高压到约 966，导致底部锚点整体上移压到中部内容。背景 `bgArtImage` 由 `FitBackground` 按 `Root.rect` 实际尺寸 cover 铺满，`GameApp.Update` 检测画布尺寸变化时重算，超宽屏两侧不露黑边。
- **全程序化 UI**：工程里没有任何 `.prefab`；场景 `Assets/GameRes/Scenes/Main.unity` 只挂一个 `Bootstrap` 物体，相机、EventSystem、Canvas、全部界面由代码创建。新界面不要引入 Prefab 或场景对象。
- 动画用自研 `Tween.cs`（`Tween.To / Scale / Punch`，带 `Easing`），不依赖第三方补间库。
- 联网只有 TapTap 登录与成就上报（`TapService`）；存档、玩法全部在本地。
- `Slime.Core` 不引用 UnityEngine（`noEngineReferences: true`），因此可用 `.workbuddy/coretest` 以纯 .NET 跑全量规则测试。

## 2. 目录与程序集

| 路径 | 程序集 | 职责 |
| --- | --- | --- |
| `Assets/Scripts/Core/` | `Slime.Core.asmdef` | 纯 C# 规则层：卡牌定义与卡池、战斗、遭遇发牌、敌人生成、局内状态、图鉴/成就/存档模型、机制词条 |
| `Assets/Scripts/Game/` | `Slime.Game.asmdef`（引用 Core） | 表现与运行时：`GameApp`、`Screen` 基类与各屏、通用 UI、Hollow UI、资源加载、服务、补间、程序化图形 |
| `Assets/Editor/` | 默认 Editor 程序集 | 构建与开发工具：`CliBuild`、`DevPanel`、`Il2CppModuleChecker`、`AndroidSdkPathBootstrap` |
| `Assets/Resources/Configs/` | — | `cards.csv`、`achievements.csv`（运行时经 `ContentService` 读入） |
| `Assets/Resources/Art/`、`Audios/` | — | 美术、音频资源，见 `assets.md` |
| `Assets/GameRes/Scenes/Main.unity` | — | 唯一构建场景 |
| `.workbuddy/` | — | 本地开发资产：工具脚本、核心测试工程、美术生成管线、工作记忆、截图/备份。**不是临时缓存，不要整目录清理** |

Core 关键文件：

| 文件 | 内容 |
| --- | --- |
| `CardDef.cs`、`CardDatabase.cs` | 卡牌/系列/卡种定义；`CardDatabase` 读表；`DeckRules` 管牌组上限、起手、难度、奖励品质、禁选等静态规则 |
| `BattleSession.cs`、`BattleUnit.cs`、`Status.cs`、`SummonDefs.cs`、`EnemyBrain.cs` | 1v1 回合制战斗、状态、召唤物、敌方 AI |
| `ChapterCards.cs` | 遭遇卡 `EncounterCard` 与发牌器 `ChapterCardDealer` |
| `EnemyRoster.cs` | 敌人总表、章节分配、首领/异闻首领、章节生命与血量成长 |
| `RunDirector.cs` | 整局状态机唯一权威：开局、发牌、选卡、战斗、结算、奖励、升级、商店、图鉴记录 |
| `Progression.cs` | `MetaState` 跨局存档与 `v=7` 文本序列化 |
| `Glossary.cs`、`CardRole.cs` | 机制词条（界面与文档共用）、卡牌定位分桶 |

Game 关键文件：

| 文件 | 内容 |
| --- | --- |
| `Bootstrap.cs`、`GameApp.cs` | 场景入口与全局宿主：服务、画布层级、屏幕栈、Toast、转场、背景、存档落盘 |
| `Screen.cs` | 屏幕基类：安全区、自建 UI、可见性、Tick、背景覆盖属性 |
| `Screens/*` | 每个屏一个类，见第 4 节 |
| `Ui.cs`、`Theme.cs`、`HollowUi.cs`、`Tween.cs` | 控件/令牌/布局与交互/补间 |
| `Widgets/CardView.cs`、`CardDrag.cs`、`MechanicPopup.cs` | 真实卡面、拖放出牌、机制说明弹窗 |
| `ArtLib.cs`、`SpriteForge.cs`、`Festival.cs` | 资源加载与回退、程序化图形（渐变/光晕/切角）、节庆窗口 |
| `Services/Services.cs`、`TapService.cs` | 存档、音频、内容读取、TapTap 登录与成就 |

## 3. 启动链

```
Main.unity
└─ Bootstrap.Awake()            创建挂 GameApp 的物体
   └─ GameApp.Awake()           BuildCamera → BuildEventSystem → BuildCanvas → BuildServices
      └─ GameApp.Start()        Push(new BootScreen())
```

- `BuildServices` 顺序：`Tween.Init` → `Save = SaveService.Current` → `Meta = SaveService.ToMeta(Save)` → `ContentService.LoadCards()` → `PruneDiscoveries()`（清掉已不在池中的图鉴/敌人记录）→ 音频、Tap。
- 帧率锁 60（`Application.targetFrameRate`）；`GameApp.Update` 只驱动 `Current.Tick(dt)` 与 Toast。
- 应用切后台与退出时调用 `PersistMeta()`（`OnApplicationPause(true)` / `OnApplicationQuit`）。
- 登录成功后的统一落点 `GameApp.EnterMain()`：首次（`TutorialLesson.NeedsTutorial(Meta)` 为真）进教程战斗，否则 `HomeScreen`。开屏恢复与登录屏都走它，不要在别处另写分支。
- 完整页面流程：`Boot → Login →（首启教程）→ Home → ModeSelect → RunConfirm → Chapter ⇄ 节点屏/战斗 → Reward → 下一层/首领 → Result`。`Home` 菜单项目前为：开始旅程、牌库（`CodexScreen`）、设置、离开。

## 4. 屏幕系统

### 4.1 基类 `Screen`

- `Attach(parent)`：建 `Root` → `Ui.ApplySafeArea(Root, 1920, 1080)`（在子节点之前套，子节点坐标自然避开刘海/手势条）→ `Build()`。
- 子类实现 `Build()`，可选覆盖 `Tick(dt)`、`SetVisible(bool)`、`OnDestroyed()`。
- 背景覆盖属性：`BgKey`（`Art/Bg` 下文件名，null 用 `bg_main`）、`BgTint`、`BgShadeScale`、`BgGlow`，由 `GameApp.SetBackground` 在 Push/Pop/PopTo 时统一应用，屏幕自己不要切背景。
- `App` 是 `GameApp.I` 的快捷访问；`Toast(text)`、`PlaySfx` 等通过 App 走。

### 4.2 屏幕栈（`GameApp`）

| 方法 | 语义 | 注意 |
| --- | --- | --- |
| `Push(screen)` | 旧顶屏 `SetVisible(false)` 保留，新屏压栈并显示 | 返回用 `Pop` 的可逆导航 |
| `Pop()` | 销毁栈顶，恢复下一屏并刷新背景 | 栈空了就不要调；底屏返回要有兜底 |
| `ReplaceTop(screen)` | 只替换栈顶，保留下层 | 用于「重开一局」这类新屏仍需能返回原入口的场景 |
| `Replace(screen)` | **清空整栈**后放入新屏 | 用于 Home / Chapter / 战斗 / Result 等主流程切换 |
| `PopTo<T>()` | 弹到指定类型屏 | — |
| `Depth` / `Current` | 栈深 / 当前顶屏 | — |

入口兜底：`ModeSelectScreen`、`RunConfirmScreen` 在 `Depth <= 1` 时返回 `Replace(new ...)` 而不是 `Pop()`，避免调试跳屏或异常路径下把栈清空导致全屏空白。

### 4.3 界面一览

| 屏 | 作用 | 关键点 |
| --- | --- | --- |
| `BootScreen` / `LoginScreen` | 启动展示、TapTap 登录 | 完成后走 `EnterMain()` |
| `TutorialLesson`（配合 `BattleScreen`） | 首启 Gove 教程 | 完成写 `tutorial_done` 旗标 |
| `HomeScreen` | 主界面 | `HollowMenu` + 牌库/设置入口 + 版本号；节日时挂装饰 |
| `ModeSelectScreen` | 冒险 / 无限年 | 选完进 `RunConfirmScreen(wantEndless)` |
| `RunConfirmScreen` | 难度/起手/禁选与继续/重开 | 两个全屏 Picker；`ConfirmRestart` 用 `ReplaceTop` |
| `ChapterScreen` | 每层三张遭遇卡选一 | 按 `(CardSeed, Chapter, Floor)` 发牌，选后 `Replace` 进节点屏 |
| `NodeScreen` 派生：`BattleScreen`、`RestScreen`、`ShopScreen`、`EventScreen`、`TreasureScreen` | 节点内容 | 各屏结算后 `App.Replace(new ChapterScreen())` 或进 `RewardOverlay` / `ResultScreen` |
| `ResultScreen` | 胜/负结算 | — |
| `CodexScreen` | 图鉴四页签 | 卡牌 / 敌人 / 机制 / 成就 |
| `SettingsScreen` | 设置、清档 | 以 `Push` 叠在调用方之上 |
| `PauseMenuOverlay` | 战斗暂停菜单 | 仅玩家回合且非 busy 可开，`Open` 必调 `menu.SetInteractive(true)` |

### 4.4 转场与门控

- 淡入淡出通过 `FadeLayer` 的 `fadeImage`；带 `transitioning` 门控的屏（`HomeScreen`、`SettingsScreen`、`ResultScreen`）在 `SetVisible(true)` 时必须复位门控，否则从子屏 Pop 回来后会整屏点不动。新屏若引入同类门控，必须照此在 `SetVisible(true)` 复位。
- 覆盖层（暂停、`RewardOverlay`、选择器）直接建在自己的 `Root` 或 `OverlayLayer` 上，用不透明/半透明遮罩挡输入；选择器遮罩规范见 `ui-style.md`。

## 5. 服务与存档

- **存档文件**：`Application.persistentDataPath/slime_save.json`（`SaveService`）。
  - `SaveData`：`version`（当前 4）、`meta`（`MetaState` 文本快照）、`nickname`、`musicVolume`、`sfxVolume`。
  - `MetaState.Serialize()` 写出 `v=7` 的 `key=value` 文本（纯 C#，可被 coretest 验证）；新增字段要同时改 `Progression.cs` 的 `Serialize/Deserialize`、`SaveService.ToMeta/FromMeta`（若跨层）与 `coretest save`。
  - 局内续档字段：`runchapter / runhp / runhpmax / rungold / runfloor / runcardseed / rundeck / rundecklv / rundeckgrowth`；阵亡、通关、放弃走 `Meta.ClearRun()` 清空。
  - 图鉴记录：`cards=`、`enemies=`；`enemies` 在 `RunDirector.CreateBattle` 真正开战时写入（预览不写），`PruneDiscoveries` 清理失效 id。
- **写入时机**：`GameApp.PersistMeta()` 统一把 `Meta` 写回 `Save` 并 `SaveService.Save()`；切后台/退出自动调用；各流程节点（新局、选卡、结算、升级、设置、成就）按需调用。
- **配置内容**：`ContentService.LoadCards()` / `LoadAchievements()` 读 `Resources/Configs/*.csv`。
- **音频**：`AudioService`，音量只调 `AudioSource.volume`；短促反馈音用合成音效，不新增素材文件。
- **TapTap**：`TapService.CanEnterGame` = `IsLoggedIn || LocalDebugMode`；成就经 `GameApp.ReportAchievement` 上报。

## 6. 画布层级与背景

`UICanvas` 下的四个平级层（自底向上）：

1. `Background`：`BgFill` → `BgArt`（按高度 1080 等比放大、横向溢出的 `FitBackground`）→ 顶部 `BgShadeTop`（竖直渐变）→ 底部 `BgShadeBottom` → 斜向 `GlowA` → `Vignette`。
2. `Screens`：每个屏一个 `Root`。
3. `Overlays`：Toast 与需要跨屏常驻的覆盖内容。
4. `Fade`：转场黑幕。

`SetBackground(screen)` 每次读当前屏的 `BgKey/BgTint/BgShadeScale/BgGlow` 应用；缺图回退 `bg_main`。背景表现细则与节庆见 `assets.md`。

## 7. 常见扩展步骤

- **新增一个屏**：继承 `Screen` → 实现 `Build()` → 按 `ui-style.md` 搭结构 → 在调用方用 `Push`（可返回）或 `Replace`（主流程切换）→ 需要跳屏调试就在 `Assets/Editor/DevPanel.cs` 加一个 case → 在 `ui-style.md` 界面清单登记。
- **新增一张卡 / 一个效果**：改 `Assets/Resources/Configs/cards.csv` 与 `CardDatabase` / 效果解析 → 需要新机制时同步 `Glossary.cs` 并跑 `coretest glossary` → 规则影响写进 `gameplay.md`。
- **新增存档字段**：`Progression.cs`（字段、`Serialize/Deserialize`、`ClearRun` 如适用）→ `coretest save` → `gameplay.md` 与本节更新。
- **新增资源**：按 `assets.md` 目录与命名放图 → 缺图路径确认有 `SpriteForge` 回退 → 在 `assets.md` 登记。

## 8. 与本项目工作记忆的关系

`.workbuddy/memory/` 用于会话续接与当日日志；长期事实以本文件及同目录各活文档为准。修改架构后同步更新本文件，不把长期结论只留在日志里。
