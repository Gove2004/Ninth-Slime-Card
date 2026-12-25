# 玩法规则

> 类型：活文档 ｜ 最后核对：2026-12-25
> 范围：局外模式、局内流程、层次与遭遇卡、战斗与抽牌、难度、起手与禁选、卡池品质、奖励与商店、首领与异闻、图鉴/成就记录、存档字段。需求原文见 `specs/`，本文记录的是当前实现。
> 代码：`Assets/Scripts/Core/`（`RunDirector.cs`、`BattleSession.cs`、`CardDatabase.cs`、`ChapterCards.cs`、`EnemyRoster.cs`、`Progression.cs`、`Glossary.cs`）

## 1. 两种模式

| 模式 | 入口 | 结构 | 起手 | 进度终点 |
| --- | --- | --- | --- | --- |
| 冒险 | `ModeSelectScreen` 01 冒险 | 4 章 × 12 层（含首领层），共 48 层 | 13 套预置流派任选 | 击败第四章首领结算通关 |
| 无限年 | `ModeSelectScreen` 02 无限年 | 不封顶；每 10 层一个首领段，首领层必为第 10 层 | 固定新春构筑 `DeckRules.EndlessStarterDeck` | 无；记录到达的 `BestFloor` |

- 冒险每章首领固定在章内最后一层（`EnemyRoster.FloorsPerChapter = 12`）；首领层只发 1 张首领遭遇卡。
- 无限年每 10 层段终击败首领：`HpMax += 5`、回复 30% 最大生命，然后直接进下一段；非首领层胜利后走奖励。`EnemyRoster.EndlessBossFor(floor)` 轮换段首领；敌人按 `VirtualChapter` 缩放（`RunDirector`），能量与手牌上限随虚拟章节成长（见第 4 节）。
- 无限年奖励池 `DeckRules.EndlessRewardPool` 按全局层数每 8 层开一档品质（0–7 白、8–15 绿、16–23 蓝、24–31 紫、32+ 金），精英 +1 档、困难 +1 档；新春系列每档提前解锁，且候选里锁定一个新春系列位置。
- `MetaState.RunMode`：0 冒险 / 1 无限年。

## 2. 一局流程

```
ModeSelect（选模式）
→ RunConfirm（难度/起手/禁选 → 开始 / 继续 / 重开）
→ ChapterScreen（每层发 3 张遭遇卡选 1；首领层 1 张）
→ 节点屏：BattleScreen / RestScreen / ShopScreen / EventScreen / TreasureScreen
→ 战斗胜利 → RewardOverlay（选 1 张牌；牌组满走替换）
→ Advance 下一层 → ChapterScreen … → 首领 → 下一章 / Result
```

- `RunDirector` 是整局唯一权威；界面层只调用它的方法并读它的状态。
- `ChooseCard(slot)` **只选定本层遭遇，不推进层数**；结算完成后由 `Advance()` 把 `Floor + 1` 并重新发牌。战斗、事件、商店等节点屏结束后用 `App.Replace(new ChapterScreen())` 回到发牌屏。
- 阵亡、通关、主动放弃都会 `Meta.ClearRun()` 清局内续档；已解锁卡牌/成就/统计保留。
- 存档续档字段：`RunChapter / RunHp / RunHpMax / RunGold / RunFloor / RunCardSeed / RunDeck / RunDeckLevels / RunDeckGrowth`。读档后发牌结果必须与读档前一致：只允许由 `(CardSeed, Chapter, Floor)` 决定（`ChapterCardDealer.Deal`），不要引入未持久化的随机源。
- 难度、起手、禁选存在 `Meta`（`DifficultyPref / RunStarter / RunBan` 等），由 `RunConfirmScreen` 修改后进入 `RunDirector.SetLoadout / StartNewRun`。
- 「重开一局」替换当前确认屏时必须保留下层屏幕（`GameApp.ReplaceTop`），否则返回会落空。

## 3. 层次与遭遇卡

- 每层发 3 张遭遇卡，两张战斗系（普通/精英）+ 一张补给/功能（宝箱/篝火/商店/事件）；首领层只发首领卡（`ChapterCardDealer.Deal`）。
- 精英出现率按难度：简单 15%、普通 30%、困难 45%。
- 遭遇卡的卡面写什么，进去就是什么：战斗卡绑定 `EnemyId`，选中后 `BuildEnemy` 直接取该敌人，不做二次抽取；非战斗卡的 `Seed` 决定事件脚本/商店库存，读档不重 roll。
- 节点类型 `NodeKind`：Battle / Elite / Treasure / Rest / Shop / Event / Boss。
- 卡面文案与展示在 `ChapterScreen`；遭遇卡数据结构 `EncounterCard`（Slot/Kind/Seed/EnemyId/Title）。

## 4. 战斗与抽牌

`BattleSession` 是 1v1 回合制对决：玩家回合出牌（耗能量）、结束回合后敌方按 `EnemyBrain` 行动。默认规则 `BattleRules.Default()`：

| 规则 | 默认值 | 说明 |
| --- | --- | --- |
| `StartingHand` | 3 | 第 1 回合手牌数 |
| `HandRampPerTurn` | 1 | 每回合目标手牌 +1，直到上限 |
| `HandTarget` | 5（`RunDirector.CreateBattle` 在 `VirtualChapter >= 3` 时改为 6） | 每回合开始**补齐**到这个张数（补牌式抽牌，不固定抽 N 张） |
| `HandLimit` | 10 | 单张牌效果能把抽牌推到的最多张数 |
| `EnergyPerTurn` | 3（`CreateBattle` 设为 `min(3 + VirtualChapter - 1, 10)`） | 每回合能量 |
| `SoftTurnLimit` | 30 | 超过后双方开始流失生命，防止无限拉锯 |

- 实际起手节奏：3 → 4 → 5（第三章起 3 → 4 → 5 → 6）；`TurnHandTarget(turn)` 计算，`Blind` 状态会按层数压低当回合上限。
- `RunDirector.CreateBattle` 还会把跨层生命带进战斗（`session.Player.Hp = clamp(Hp, 1, HpMax)`）、写入 `Chapter/Floor/IsElite/IsBoss`，并在此刻调用 `Meta.DiscoverEnemy(enemy.Id)`（预览不记录）。
- 战斗结束后：`SettleVictory` 回收血量与成长、发金币、累计成就事实；`SettleDefeat` 判负并清局。`Glossary.cs` 的机制词条必须与 `BattleSession` 的实现一致（`coretest glossary` 校验）。

## 5. 难度

三档：简单 0 / 普通 1 / 困难 2（`DeckRules.ClampDifficulty`），在 `RunConfirmScreen` 选择；跨局记住上次选择。当前实现差异：

| 项 | 简单 | 普通 | 困难 | 代码 |
| --- | --- | --- | --- | --- |
| 每轮奖励候选数 | 2 | 3 | 4 | `DeckRules.RewardChoiceCount` |
| 击杀金币倍率 | 80% | 100% | 130% | `DeckRules.GoldPercent` |
| 敌方生命倍率 | 85% | 100% | 125% | `RunDirector.ApplyDifficultyHp` |
| 敌方伤害倍率 | 85% | 100% | 115% | `RunDirector.ApplyDifficultyDamage` |
| 奖励品质档加成 | 0 | 0 | +1 | `DeckRules.RewardPool / EndlessRewardPool` |
| 精英出现率 | 15% | 30% | 45% | `ChapterCardDealer.Deal` |

异闻首领的额外金币（+40）不乘难度倍率。

## 6. 起手与禁选

- **起手**：冒险 13 套预置流派（`DeckRules.StarterDecks / StarterNames`）：均衡、战技、剑技、炎咒、冰咒、雷咒、光咒、暗咒、秘术、磨砺、余烬、咒缚、唤灵；每套 10 张。无限年忽略起手选择，固定用新春构筑。
- **禁选**：15 个选项 = 不禁（0）+ 14 个系列各禁 1（1–14，对应 `CardSeries` 枚举）。禁选系列不进奖励池、商店货架与宝箱池（`DeckRules.Usable`），起手牌组不受影响。
- 两者都在 `RunConfirmScreen` 用不透明的全屏 Picker 选择，规范见 `ui-style.md`。

## 7. 卡池与品质

- 当前卡表 `Assets/Resources/Configs/cards.csv` 共 127 行：**126 张可获取卡 + 1 张不可获取的诅咒「咒印」**（`CardKind.Curse`，不计入图鉴可获取数）。
- 14 个系列 × 每系列 9 张；品质分布每系列 3 白 / 2 绿 / 2 蓝 / 1 紫 / 1 金（全局 42/28/28/14/14）。系列：战技、剑技、炎咒、冰咒、雷咒、光咒、暗咒、秘术、新春、一周年、磨砺、余烬、咒缚、唤灵。
- 卡牌类型 `CardKind`：攻击 / 技能 / 能力 / 咒文 / 诅咒。
- 品质颜色与系列颜色统一走 `Theme.QualityColor / Theme.SeriesColor`，不在单个界面写色值。
- 奖励池 `DeckRules.RewardPool`：冒险按章节限制最高品质（`min(4, 章节+1)`，精英与困难各 +1 档）；池空时回退到全品质池（仍过滤禁选）。
- CSV 列：`id / 名称 / 种类 / 系列 / 费用 / 数值1-3 / 描述 / 效果 / 升级1-3 / 目标 / 稀有度 / 趣闻 / 消耗`。

## 8. 奖励、商店、篝火、宝箱与事件

- **战斗金币**（`SettleVictory`）：普通 `20 + Floor×2`、精英 45、首领 80，再乘难度金币倍率（保底 1）；异闻首领额外 +40。
- **奖励选牌**：胜利后进 `RewardOverlay`，候选数 = 难度对应 2/3/4；候选尽量来自不同系列（`BuildRewardChoices` 按系列分组抽）。选 1 张加入牌组并标记图鉴 `Meta.Discover`。牌组上限 `DeckRules.DeckCap = 40`；满员时进入替换模式（`RemoveFromDeck` 换入，或保留原牌组放弃本次奖励）。
- **篝火**（`RestScreen`）：二选一——回复生命 `max(26, HpMax×45%)`（`RestHealPreview` 与实际 `RestHeal` 共用）；或升级牌组里 1 张牌（`UpgradeCard`，每张牌只能升 1 级，已升级的牌不可再选）。
- **商店**（`ShopScreen`）：货架由 `DeckRules.RollShop(Cards, Chapter, seed, Ban)` 生成，价格 `DeckRules.PriceOf(Rarity, Chapter)`；可花金币购入；每店一次删牌，价格 `70 + 章节×15`，牌组至少保留 1 张。所有扣款前要检查金币并 Toast 提示。
- **宝箱**（`TreasureScreen`）：给 1 张本章蓝以上、遵守禁选的牌（`RollTreasureCard → DeckRules.TreasurePool`）。
- **事件**（`EventScreen`）：选项脚本由遭遇卡 `Seed` 决定；选项是否可用与效果由事件数据/`RunDirector` 提供，不可用选项不接命中。

## 9. 首领、异闻与难度曲线

- 四章玩家生命上限：100 / 115 / 130 / 150（`EnemyRoster.PlayerHpForChapter`）；章节交界回满并提高上限，章节内不自动回满。
- 首领在残血阶段通过条件招式切换行动（`EnemyMove.OnlyBelowHpPct`，见 `EnemyBrain` 与敌人定义）。
- 两条异闻首领（`ChapterCardDealer.Deal` 在首领层替换）：
  - 第二章：牌组张数 ≤ 9 → 九世（`EnemyRoster.HiddenSlimeNineId`）。
  - 第三章：金币 ≥ 150 → 年兽（`EnemyRoster.HiddenNianId`）。
  - 击败异闻首领额外 +40 金币并写 `hidden_boss` 旗标；进度/图鉴照常记录。
- 敌人总表在 `EnemyRoster`；图鉴按 `EnemyRoster.All` 分章节 / 特别篇 / 异闻分组。未遭遇的敌人在图鉴显示 ？？？。

## 10. 图鉴、成就与局外统计

- `MetaState`（`Progression.cs`，序列化 `v=7`）保存：`Trophy`、`RunsPlayed/RunsCleared/Wins/Losses`、`BestChapter/BestFloor`、`RunMode`、`DifficultyPref/RunDifficulty`、`RunBan/RunStarter`、续档字段、`FestivalPref`、`DiscoveredCards`（`cards=`）、`DiscoveredEnemies`（`enemies=`）、`Unlocked`（`unlocked=`）、`Flags`（`flags=`）、`Counters`（`counters=`）。
- 图鉴卡牌页只统计可获取的 126 张（`Kind == Curse` 不进系列列表与发现数）；敌人页只统计 `EnemyRoster.All` 内且在开战时记录过的敌人。
- 成就定义在 `Assets/Resources/Configs/achievements.csv`，由 `RunDirector.MeetsRequirement / Progress / TryPurchase / CollectNewlyReady` 判定与结算，`GameApp.ReportAchievement` 上报 TapTap 并持久化。
- 清档（`SettingsScreen` 的清档入口）会清空统计、图鉴、成就、旗标与续档，同时 `GameApp.PruneDiscoveries` 清理失效记录。

## 11. 相关自检

- 规则测试：`.workbuddy/coretest`（命令 `all` 及分项 `run / endless / battle / balance / duel / save / glossary / difficulty / hiddenboss / ban / starter / growth / exhaust / curse / summon / role / quality / synergy / power / probe / path / map / smoke`）。
- 改动后至少跑 `coretest all`；改 `Glossary` 跑 `coretest glossary`；改存档字段跑 `coretest save`。工具用法见 `tooling.md`。
- 实现与冻结规格有出入时，以本篇为准记录现状，并在提交说明里写清规格编号（R1–R7）。
