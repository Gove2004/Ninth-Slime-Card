using System;
using System.Collections.Generic;

namespace Slime.Core
{
    /// <summary>
    /// 卡池。数据来自 Resources/Configs/cards.csv，纯 C# 解析。
    ///
    /// CSV 列序：
    /// id,名称,种类,系列,费用,数值1,数值2,数值3,描述,效果,升级1,升级2,升级3,目标,稀有度,趣闻
    /// </summary>
    public sealed class CardDatabase
    {
        private readonly Dictionary<int, CardDef> byId = new Dictionary<int, CardDef>();
        private readonly List<CardDef> all = new List<CardDef>();
        private readonly Dictionary<CardSeries, List<CardDef>> bySeries = new Dictionary<CardSeries, List<CardDef>>();
        private readonly Dictionary<CardKind, List<CardDef>> byKind = new Dictionary<CardKind, List<CardDef>>();

        public IReadOnlyList<CardDef> All { get { return all; } }

        public int Count { get { return all.Count; } }

        public CardDef Get(int id)
        {
            CardDef def;
            return byId.TryGetValue(id, out def) ? def : null;
        }

        public void Add(CardDef def)
        {
            if (def == null || byId.ContainsKey(def.Id))
            {
                return;
            }

            byId[def.Id] = def;
            all.Add(def);

            List<CardDef> bucket;
            if (!bySeries.TryGetValue(def.Series, out bucket))
            {
                bucket = new List<CardDef>();
                bySeries[def.Series] = bucket;
            }

            bucket.Add(def);

            if (!byKind.TryGetValue(def.Kind, out bucket))
            {
                bucket = new List<CardDef>();
                byKind[def.Kind] = bucket;
            }

            bucket.Add(def);
        }

        public List<CardDef> OfSeries(CardSeries series)
        {
            List<CardDef> bucket;
            return bySeries.TryGetValue(series, out bucket) ? new List<CardDef>(bucket) : new List<CardDef>();
        }

        public List<CardDef> OfKind(CardKind kind)
        {
            List<CardDef> bucket;
            return byKind.TryGetValue(kind, out bucket) ? new List<CardDef>(bucket) : new List<CardDef>();
        }

        /// <summary>按稀有度筛选。</summary>
        public List<CardDef> OfRarity(int maxRarity)
        {
            var result = new List<CardDef>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Rarity <= maxRarity)
                {
                    result.Add(all[i]);
                }
            }

            return result;
        }

        public static CardDatabase FromCsv(string csv)
        {
            var db = new CardDatabase();
            var rows = CsvTable.Parse(csv);

            for (int i = 0; i < rows.Count; i++)
            {
                var cells = rows[i];
                if (cells.Length < 10)
                {
                    continue;
                }

                int id;
                if (!int.TryParse(cells[0].Trim(), out id))
                {
                    continue; // 表头或空行
                }

                var def = new CardDef
                {
                    Id = id,
                    Name = cells[1].Trim(),
                    Kind = ParseKind(cells[2]),
                    Series = Series.FromName(cells[3]),
                    Cost = ParseInt(cells[4], 0),
                    V1 = ParseInt(cells[5], 0),
                    V2 = ParseInt(cells[6], 0),
                    V3 = ParseInt(cells[7], 0),
                    Raw = cells[8].Trim(),
                    Script = cells[9].Trim()
                };

                if (cells.Length > 10) def.UpV1 = ParseInt(cells[10], 0);
                if (cells.Length > 11) def.UpV2 = ParseInt(cells[11], 0);
                if (cells.Length > 12) def.UpV3 = ParseInt(cells[12], 0);
                if (cells.Length > 13) def.Target = ParseTarget(cells[13]);
                if (cells.Length > 14) def.Rarity = ParseInt(cells[14], 0);
                if (cells.Length > 15) def.Flavor = cells[15].Trim();
                if (cells.Length > 16)
                {
                    string ex = cells[16].Trim();
                    def.Exhaust = ex == "1" || ex == "消耗";
                }

                def.Ops = EffectScript.Parse(def.Script, def.V1, def.V2, def.V3);
                db.Add(def);
            }

            return db;
        }

        private static CardKind ParseKind(string raw)
        {
            switch ((raw ?? string.Empty).Trim())
            {
                case "攻击": case "attack": return CardKind.Attack;
                case "技能": case "skill": return CardKind.Skill;
                case "咒文": case "spell": return CardKind.Spell;
                case "能力": case "power": return CardKind.Power;
                case "诅咒": case "curse": return CardKind.Curse;
                default: return CardKind.Attack;
            }
        }

        private static CardTarget ParseTarget(string raw)
        {
            switch ((raw ?? string.Empty).Trim())
            {
                case "自身": case "self": return CardTarget.Self;
                case "全体": case "all": return CardTarget.AllEnemies;
                case "无": case "none": return CardTarget.None;
                default: return CardTarget.Enemy;
            }
        }

        private static int ParseInt(string raw, int fallback)
        {
            int value;
            return int.TryParse((raw ?? string.Empty).Trim(), out value) ? value : fallback;
        }

        /// <summary>内置兜底卡池：CSV 缺失时保证游戏仍能开局。</summary>
        public static CardDatabase CreateFallback()
        {
            var db = new CardDatabase();

            db.Add(Make(1, "斩击", CardKind.Attack, CardSeries.Strike, 1, 6, 3, "造成[数值1]点伤害", "dmg:v1"));
            db.Add(Make(2, "格挡", CardKind.Skill, CardSeries.Light, 1, 5, 3, "获得[数值1]点护盾", "shield:v1"));
            db.Add(Make(3, "火球", CardKind.Spell, CardSeries.Fire, 1, 7, 3, "造成[数值1]点伤害", "spdmg:v1"));
            db.Add(Make(4, "治疗", CardKind.Spell, CardSeries.Light, 1, 6, 3, "恢复[数值1]点生命", "heal:v1"));
            db.Add(Make(5, "冥想", CardKind.Skill, CardSeries.Arcane, 0, 1, 0, "抽[数值1]张牌", "draw:v1"));

            return db;
        }

        private static CardDef Make(int id, string name, CardKind kind, CardSeries series, int cost,
            int v1, int up1, string text, string script)
        {
            var def = new CardDef
            {
                Id = id,
                Name = name,
                Kind = kind,
                Series = series,
                Cost = cost,
                V1 = v1,
                UpV1 = up1,
                Raw = text,
                Script = script
            };
            def.Ops = EffectScript.Parse(script, def.V1, def.V2, def.V3);
            return def;
        }
    }

    /// <summary>起始牌组与奖励规则。</summary>
    public static class DeckRules
    {
        public const int DeckCap = 40;
        public const int StarterDeckSize = 10;
        public const int DifficultyEasy = 0;
        public const int DifficultyNormal = 1;
        public const int DifficultyHard = 2;

        public static int ClampDifficulty(int difficulty)
        {
            return difficulty < DifficultyEasy ? DifficultyEasy
                : (difficulty > DifficultyHard ? DifficultyHard : difficulty);
        }

        public static int ClampBan(int ban)
        {
            return ban < 0 ? 0 : (ban > 14 ? 14 : ban);
        }

        /// <summary>该难度下每轮奖励的候选张数：简单 2，普通 3，困难 4。</summary>
        public static int RewardChoiceCount(int difficulty)
        {
            switch (ClampDifficulty(difficulty))
            {
                case DifficultyEasy: return 2;
                case DifficultyHard: return 4;
                default: return 3;
            }
        }

        /// <summary>该难度下击杀金币的百分比倍率：简单 80，普通 100，困难 130。</summary>
        public static int GoldPercent(int difficulty)
        {
            switch (ClampDifficulty(difficulty))
            {
                case DifficultyEasy: return 80;
                case DifficultyHard: return 130;
                default: return 100;
            }
        }

        /// <summary>冒险 13 套预置流派起手，索引即存档里的 runstarter。</summary>
        public static readonly int[][] StarterDecks =
        {
            // 0 均衡
            new[] { 1, 1, 1, 1, 1, 129, 129, 129, 129, 33 },
            // 1 战技
            new[] { 1, 1, 1, 3, 3, 7, 11, 5, 129, 129 },
            // 2 剑技
            new[] { 17, 17, 17, 29, 29, 31, 26, 18, 129, 129 },
            // 3 炎咒
            new[] { 33, 33, 33, 36, 36, 42, 43, 40, 129, 129 },
            // 4 冰咒
            new[] { 49, 49, 49, 55, 55, 59, 59, 58, 129, 129 },
            // 5 雷咒
            new[] { 65, 65, 65, 75, 75, 72, 72, 70, 129, 129 },
            // 6 光咒
            new[] { 91, 81, 81, 129, 129, 129, 129, 1, 1, 1 },
            // 7 暗咒
            new[] { 144, 144, 144, 97, 97, 105, 106, 129, 129, 1 },
            // 8 秘术
            new[] { 123, 123, 121, 129, 129, 129, 129, 1, 1, 1 },
            // 9 磨砺
            new[] { 168, 129, 129, 129, 129, 129, 1, 1, 1, 1 },
            // 10 余烬
            new[] { 176, 178, 178, 177, 180, 179, 129, 129, 1, 1 },
            // 11 咒缚
            new[] { 144, 144, 188, 189, 189, 186, 129, 129, 1, 1 },
            // 12 唤灵
            new[] { 195, 196, 129, 129, 129, 1, 1, 1, 1, 1 }
        };

        public static readonly string[] StarterNames =
        {
            "均衡", "战技", "剑技", "炎咒", "冰咒", "雷咒", "光咒",
            "暗咒", "秘术", "磨砺", "余烬", "咒缚", "唤灵"
        };

        public static int ClampStarter(int index)
        {
            return index < 0 ? 0 : (index >= StarterDecks.Length ? StarterDecks.Length - 1 : index);
        }

        public static string StarterName(int index)
        {
            return StarterNames[ClampStarter(index)];
        }

        public static List<CardInstance> BuildStarter(CardDatabase db, int starterIndex = 0)
        {
            var deck = StarterDecks[ClampStarter(starterIndex)];
            var list = new List<CardInstance>();
            for (int i = 0; i < deck.Length; i++)
            {
                var def = db != null ? db.Get(deck[i]) : null;
                if (def != null)
                {
                    list.Add(CardInstance.Wrap(def));
                }
            }

            if (list.Count == 0 && db != null)
            {
                for (int i = 0; i < db.All.Count && list.Count < StarterDeckSize; i++)
                {
                    if (db.All[i].Kind != CardKind.Curse)
                    {
                        list.Add(CardInstance.Wrap(db.All[i]));
                    }
                }
            }

            return list;
        }

        /// <summary>初始牌组（默认均衡套）。</summary>
        public static readonly int[] StarterDeck = StarterDecks[0];

        /// <summary>
        /// 无限年起手「新春构筑」：开门炮（灼烧核心）+ 饺子护盾（盾奶）领衔，
        /// 斩击/格挡/火球打底保下限，烟花补前期爆发。10 张与普通起手同规模。
        /// </summary>
        public static readonly int[] EndlessStarterDeck = { 145, 146, 1, 1, 1, 129, 129, 129, 148, 33 };

        public static List<CardInstance> BuildEndlessStarter(CardDatabase db)
        {
            var list = new List<CardInstance>();
            for (int i = 0; i < EndlessStarterDeck.Length; i++)
            {
                var def = db != null ? db.Get(EndlessStarterDeck[i]) : null;
                if (def != null)
                {
                    list.Add(CardInstance.Wrap(def));
                }
            }

            // 表异常时退回均衡起手，保证模式永远可玩
            if (list.Count < EndlessStarterDeck.Length && db != null)
            {
                list.Clear();
                list.AddRange(BuildStarter(db, 0));
            }

            return list;
        }

        /// <summary>该卡是否属于可获取池（排除诅咒与禁选系列）。</summary>
        public static bool Usable(CardDef def, int ban)
        {
            if (def == null || def.Kind == CardKind.Curse)
            {
                return false;
            }

            if (ban <= 0)
            {
                return true;
            }

            return (int)def.Series != ban;
        }

        /// <summary>
        /// 奖励池：按「章节 × 战斗类型 × 难度」限制最高品质（0 白 .. 4 金）。
        /// 封顶 = min(4, 章节+1)；精英 +1 档，困难 +1 档，普通/简单不额外降品质。
        /// </summary>
        public static List<CardDef> RewardPool(CardDatabase db, int chapter, bool elite,
            int difficulty = DifficultyNormal, int ban = 0)
        {
            int ch = Math.Max(1, chapter);
            int cap = Math.Min(4, ch + 1);
            int qualityBonus = (elite ? 1 : 0) + (difficulty == DifficultyHard ? 1 : 0);
            int maxRarity = Math.Min(cap, ch + qualityBonus);

            var pool = FilterPool(db, ban, maxRarity);
            if (pool.Count == 0)
            {
                pool = FilterPool(db, ban, 4);
            }

            return pool;
        }

        /// <summary>
        /// 无限年的奖励池。按全局层数每 8 层开一档：0–7 白、8–15 绿、16–23 蓝、
        /// 24–31 紫、32+ 金；精英 +1 档、困难再 +1 档；新春系列每档提前解锁。
        /// </summary>
        public static List<CardDef> EndlessRewardPool(CardDatabase db, int floor, bool elite,
            int difficulty = DifficultyNormal, int ban = 0)
        {
            int band = Math.Max(0, floor) / 8;
            int normalMax = Math.Min(4, band + (difficulty == DifficultyHard ? 1 : 0));
            int maxRarity = Math.Min(4, normalMax + (elite ? 1 : 0));
            int springGate = Math.Min(4, band + 1 + (difficulty == DifficultyHard ? 1 : 0));

            var pool = new List<CardDef>();
            if (db != null)
            {
                for (int i = 0; i < db.All.Count; i++)
                {
                    var def = db.All[i];
                    if (!Usable(def, ban))
                    {
                        continue;
                    }

                    int gate = def.Series == CardSeries.Spring ? springGate : maxRarity;
                    if (def.Rarity <= gate)
                    {
                        pool.Add(def);
                    }
                }
            }

            if (pool.Count == 0)
            {
                pool = FilterPool(db, ban, 4);
            }

            return pool;
        }

        /// <summary>商店进货池：本章上限 = min(4, 章节 + 1)。</summary>
        public static List<CardDef> ShopPool(CardDatabase db, int chapter, int ban = 0)
        {
            int ch = Math.Max(1, chapter);
            int maxRarity = Math.Min(4, ch + 1);
            var pool = FilterPool(db, ban, maxRarity);
            if (pool.Count == 0)
            {
                pool = FilterPool(db, ban, 4);
            }

            return pool;
        }

        /// <summary>
        /// 宝箱 / 事件给牌池：本章蓝以上（2 ≤ rarity ≤ min(4, chapter+1)），
        /// 遵守禁选；池空时回退到全部可用牌。
        /// </summary>
        public static List<CardDef> TreasurePool(CardDatabase db, int chapter, int ban = 0)
        {
            int ch = Math.Max(1, chapter);
            int maxRarity = Math.Min(4, ch + 1);
            var pool = new List<CardDef>();
            if (db != null)
            {
                for (int i = 0; i < db.All.Count; i++)
                {
                    var def = db.All[i];
                    if (Usable(def, ban) && def.Rarity >= 2 && def.Rarity <= maxRarity)
                    {
                        pool.Add(def);
                    }
                }
            }

            if (pool.Count == 0)
            {
                pool = FilterPool(db, ban, 4);
            }

            return pool;
        }

        private static List<CardDef> FilterPool(CardDatabase db, int ban, int maxRarity)
        {
            var pool = new List<CardDef>();
            if (db == null)
            {
                return pool;
            }

            for (int i = 0; i < db.All.Count; i++)
            {
                var def = db.All[i];
                if (Usable(def, ban) && def.Rarity <= maxRarity)
                {
                    pool.Add(def);
                }
            }

            return pool;
        }

        /// <summary>商店售价：白 52 / 绿 88 / 蓝 130 / 紫 190 / 金 280，再加 (章节-1)×18。</summary>
        public static int PriceOf(int rarity, int chapter)
        {
            int basePrice;
            switch (rarity)
            {
                case 4: basePrice = 280; break;
                case 3: basePrice = 190; break;
                case 2: basePrice = 130; break;
                case 1: basePrice = 88; break;
                default: basePrice = 52; break;
            }

            return basePrice + (Math.Max(1, chapter) - 1) * 18;
        }

        /// <summary>商店功能位系列：秘术 / 炎咒 / 光咒 / 暗咒。</summary>
        public static readonly CardSeries[] FunctionalSeries =
        {
            CardSeries.Arcane, CardSeries.Fire, CardSeries.Light, CardSeries.Dark
        };

        /// <summary>
        /// 商店货架：前 3 格从本章商店池随机分散（同系列尽量只出现一张），
        /// 第 4 格固定为功能位，只从 <see cref="FunctionalSeries"/> 抽 1 张。
        /// 四格都遵守禁选、互不重复；功能位候选耗尽时退回普通商店池。
        /// </summary>
        public static List<CardDef> RollShop(CardDatabase db, int chapter, int seed, int ban = 0)
        {
            var offers = new List<CardDef>();
            if (db == null)
            {
                return offers;
            }

            var pool = ShopPool(db, chapter, ban);
            if (pool.Count == 0)
            {
                return offers;
            }

            var rng = new DeterministicRng(seed);
            var bag = new List<CardDef>(pool);
            rng.Shuffle(bag);

            for (int i = 0; i < bag.Count && offers.Count < 3; i++)
            {
                bool sameSeries = false;
                for (int k = 0; k < offers.Count; k++)
                {
                    if (offers[k].Series == bag[i].Series)
                    {
                        sameSeries = true;
                        break;
                    }
                }

                if (!sameSeries)
                {
                    offers.Add(bag[i]);
                }
            }

            for (int i = 0; i < bag.Count && offers.Count < 3; i++)
            {
                if (!ContainsOffer(offers, bag[i]))
                {
                    offers.Add(bag[i]);
                }
            }

            var functional = new List<CardDef>();
            for (int i = 0; i < bag.Count; i++)
            {
                var def = bag[i];
                if (ContainsOffer(offers, def))
                {
                    continue;
                }

                for (int k = 0; k < FunctionalSeries.Length; k++)
                {
                    if (def.Series == FunctionalSeries[k])
                    {
                        functional.Add(def);
                        break;
                    }
                }
            }

            if (functional.Count == 0)
            {
                for (int i = 0; i < bag.Count; i++)
                {
                    if (!ContainsOffer(offers, bag[i]))
                    {
                        functional.Add(bag[i]);
                    }
                }
            }

            if (functional.Count > 0)
            {
                offers.Add(functional[rng.Range(0, functional.Count)]);
            }

            return offers;
        }

        private static bool ContainsOffer(List<CardDef> offers, CardDef def)
        {
            for (int i = 0; i < offers.Count; i++)
            {
                if (offers[i].Id == def.Id)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>成就条目。</summary>
    public sealed class AchievementDef
    {
        public int Order;
        public string Name = string.Empty;
        public string Id = string.Empty;
        public string Text = string.Empty;
        public long Threshold;
        public int TrophyCost;
        /// <summary>counter:score / counter:draw / ... / flag</summary>
        public string Metric = "flag";

        /// <summary>隐藏成就：达成之前不露名字与条件，只在档案里占一行。</summary>
        public bool Hidden;

        public bool IsCounter { get { return Metric.StartsWith("counter:", StringComparison.Ordinal); } }

        public string CounterKey { get { return IsCounter ? Metric.Substring(8) : string.Empty; } }
    }

    public sealed class AchievementDatabase
    {
        private readonly List<AchievementDef> all = new List<AchievementDef>();

        public IReadOnlyList<AchievementDef> All { get { return all; } }

        public static AchievementDatabase FromCsv(string csv)
        {
            var db = new AchievementDatabase();
            var rows = CsvTable.Parse(csv);

            for (int i = 0; i < rows.Count; i++)
            {
                var cells = rows[i];
                if (cells.Length < 6)
                {
                    continue;
                }

                int order;
                if (!int.TryParse(cells[0].Trim(), out order))
                {
                    continue;
                }

                var def = new AchievementDef
                {
                    Order = order,
                    Name = cells[1].Trim(),
                    Id = cells[2].Trim(),
                    Text = cells[3].Trim()
                };

                long threshold;
                long.TryParse(cells[4].Trim(), out threshold);
                def.Threshold = threshold;

                int cost;
                int.TryParse(cells[5].Trim(), out cost);
                def.TrophyCost = cost;

                if (cells.Length > 6 && cells[6].Trim().Length > 0)
                {
                    def.Metric = cells[6].Trim();
                }

                if (cells.Length > 7)
                {
                    def.Hidden = cells[7].Trim() == "1";
                }

                if (def.Id.Length > 0)
                {
                    db.all.Add(def);
                }
            }

            return db;
        }
    }
}
