# 第九张史莱姆牌 · 文档系统

`docs/` 是本项目长期知识的唯一档案：代码回答「是什么」，文档回答「为什么这样、边界在哪、改哪里还要连带改哪里」。

## 怎么用

- **刚接手 / 回归**：先读本页文档地图 → `architecture.md` → 本次要碰的领域文档。
- **改代码前**：查下面的「改动区域 → 要同步的文档」，改完在同一个提交里把文档改到与代码一致。
- **找需求原文**：7.0 与新春×一周年 的原始方案在 `specs/`，属于冻结稿，只读不改。

## 文档地图

| 文档 | 类型 | 写什么 | 何时必须更新 |
| --- | --- | --- | --- |
| [`architecture.md`](architecture.md) | 活文档 | 工程分层、启动链、屏幕栈与导航、服务与存档、背景层、扩展步骤 | 新增/调整程序集、屏幕、服务、存档字段或启动流程时 |
| [`gameplay.md`](gameplay.md) | 活文档 | 模式与流程、层次与遭遇卡、战斗与抽牌、难度/起手/禁选、卡池品质、奖励、首领、图鉴与成就记录 | 改 `Slime.Core` 里任何规则、常量、卡表或存档键时 |
| [`ui-style.md`](ui-style.md) | 活文档 | 视觉取向与令牌、字阶、落位基准、文字行/选择器/卡牌网格/弹层/按钮规范、界面清单、禁止项 | 改 `Ui` / `Theme` / `HollowUi` / `Widgets` 或任何屏的界面形态时 |
| [`assets.md`](assets.md) | 活文档 | 资源目录、命名、缺图回退、美术生成管线、背景表现、音频约定 | 增删资源目录、回退规则、生成脚本入口或背景配置时 |
| [`tooling.md`](tooling.md) | 活文档 | 编译校验、核心自检、编辑器实机调试、DevPanel 跳屏、工程常见坑 | 改工具脚本、`coretest`、`DevPanel` 或踩到新的工程坑时 |
| [`release.md`](release.md) | 活文档 | 发行主体与包信息、版本号、构建方式、上线口径、git 纪律 | 改版本号、包名、TapTap 信息、构建链或发布口径时 |
| [`specs/review-7.0-design.md`](specs/review-7.0-design.md) | 冻结规格 | 7.0.0 唯一需求源 v4.0（难度/成长/卡池/首领/开局/供给） | 不改写；新需求另开规格文件 |
| [`specs/spring-anniversary-plan.md`](specs/spring-anniversary-plan.md) | 冻结规格 | 新春×一周年特别版方案 v3（2027-02-01 目标） | 不改写；新需求另开规格文件 |

## 维护约定

1. **代码与文档同一提交**。凡是映射表里列出的改动，不允许「先改代码，文档以后补」。提交信息写清改了哪些规则/界面，方便按提交找文档同步。
2. **只写现状**。文档和代码注释都不写「曾经 / 旧实现 / 之前 / 现已 / 已废弃」这类历史叙述——后来者没见过旧版本，写出来只会让人怀疑哪句才是真的。需要保留的是两类：① **为什么现在这样**（技术因果、实测数字）；② **别改成 X，否则会 Y**（面向未来的警示）。历史差异交给 `git log`。
3. **事实必须可复核**。提到机制、常量、API 时写出文件路径或符号名（如 `Assets/Scripts/Core/CardDatabase.cs` 的 `DeckRules.DeckCap`、`HollowUi.CardGrid`）；不写「大概」「可能」「比较快」这类无法验证的结论。
4. **规格冻结**。`specs/` 下的文件保持原样，不改写、不批注。实现与规格有出入时，在对应活文档写「实现现状」并标注规格编号（如 R1/R3），由人决定是改实现还是另起规格版本。
5. **文档前先登记**。`docs/` 下新增任何 `.md`，必须在上面地图里加一行（`docscheck` 会检查是否有未登记文档）；文档过时就直接改写或删除，不设「归档/废弃」文件夹。
6. **与工作记忆分工**。`.workbuddy/memory/` 是会话工作记忆与当日日志，用于续接上下文；`docs/` 是长期权威。两者冲突时以代码与 `docs/` 为准，并把结论落回 `docs/`。
7. **自检**。每次改完文档跑：

   ```bash
   python .workbuddy/tools/docscheck.py
   ```

   它检查：地图是否登记了 `docs/` 下全部文档、文档间相对链接是否都存在、活文档是否有头部元信息。

## 活文档头部格式

每篇活文档开头固定三行，方便判断新鲜度与归属：

```markdown
> 类型：活文档 ｜ 最后核对：YYYY-MM-DD
> 范围：这篇文档覆盖什么、不覆盖什么
> 代码：主要对应的代码路径
```

`最后核对` 是最近一次对照代码逐条确认事实的日期；只改措辞不改事实时不用动它，改了行为或常量就更新为当天。

## 改动区域 → 要同步的文档

| 改动区域 | 必须同步更新 |
| --- | --- |
| `Assets/Scripts/Core/`（`RunDirector`、`BattleSession`、`CardDatabase`、`EnemyRoster`、`ChapterCards`、`Glossary`、`Progression`、`CardDef` 等） | `gameplay.md`；涉及接口或存档键变动时加 `architecture.md` |
| `Assets/Scripts/Game/GameApp.cs`、`Screen.cs`、`Screens/`（导航、新屏、背景覆盖） | `architecture.md`；界面形态变化加 `ui-style.md` |
| `Assets/Scripts/Game/Ui.cs`、`Theme.cs`、`HollowUi.cs`、`Widgets/` | `ui-style.md` |
| `Assets/Resources/Art/`、`Assets/Resources/Audios/`、`.workbuddy/artgen/` | `assets.md` |
| `.workbuddy/tools/`、`.workbuddy/coretest/`、`Assets/Editor/` | `tooling.md` |
| `ProjectSettings/`（版本、包名、场景）、构建脚本、TapTap 后台口径 | `release.md` |
| 新需求 / 新版本规格 | 新建 `specs/<名称>.md`，并在本页地图登记；不要改旧规格 |

## 新增文档流程

1. 在 `docs/` 或 `docs/specs/` 下建文件，活文档按上面的头部格式写。
2. 在本页「文档地图」加一行：文档链接、类型、写什么、何时必须更新。
3. 跑 `python .workbuddy/tools/docscheck.py` 确认链接与登记齐全。
