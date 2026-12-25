using System;
using System.Collections.Generic;
using System.Text;

namespace Slime.Core
{
    /// <summary>
    /// 跨局存档。奖杯、图鉴收集、成就解锁与统计数据。
    /// 用 key=value 文本序列化，纯 C# 可测。
    /// </summary>
    public sealed class MetaState
    {
        public int Trophy;
        public int RunsPlayed;
        public int RunsCleared;
        public int Wins;
        public int Losses;
        /// <summary>历史到达的最深章节。</summary>
        public int BestChapter = 1;

        /// <summary>无限年模式的历史最深层数（1 起）。</summary>
        public int BestFloor;

        /// <summary>
        /// 新春装饰偏好：0 = 跟随日期窗口（1/20～2/28 自动出现），1 = 常开，2 = 关闭。
        /// 纯表现层设置，不参与任何结算。
        /// </summary>
        public int FestivalPref;

        /// <summary>当前局模式：0 = 普通周目，1 = 无限年。</summary>
        public int RunMode;

        /// <summary>上次选择的难度（0 简单 / 1 普通 / 2 困难），跨局保留。</summary>
        public int DifficultyPref = 1;

        /// <summary>当前局难度（0 简单 / 1 普通 / 2 困难）。</summary>
        public int RunDifficulty = 1;

        /// <summary>当前局禁选系列：0 = 不禁，其余为 CardSeries 枚举值（1–14）。</summary>
        public int RunBan;

        /// <summary>当前局冒险起手套索引（0–12；无限年忽略，固定新春构筑）。</summary>
        public int RunStarter;

        // ---- 当前局的续档 ----
        public int RunChapter;
        public int RunHp;
        public int RunHpMax;
        public int RunGold;
        /// <summary>当前层号（0 起）。进度只由层数表达，没有节点 id 与连线。</summary>
        public int RunFloor;
        /// <summary>整局发牌种子。读档靠它和章节、层号复现同一组遭遇卡。</summary>
        public int RunCardSeed;
        public readonly List<int> RunDeck = new List<int>();

        /// <summary>
        /// 与 RunDeck 一一对应的升级等级。必须和牌组一起存：篝火升级过的牌
        /// 如果读档后回到 0 级，玩家会以为自己白花了一次篝火。
        /// 旧存档没有这一行，读出来是空列表，按全 0 级处理。
        /// </summary>
        public readonly List<int> RunDeckLevels = new List<int>();

        /// <summary>与 RunDeck 一一对应的成长值（缺行按 0 处理）。</summary>
        public readonly List<int> RunDeckGrowth = new List<int>();

        public readonly HashSet<int> DiscoveredCards = new HashSet<int>();
        /// <summary>已遭遇过的敌人模板 id，用于敌人图鉴。只增不减，清档时一并清空。</summary>
        public readonly HashSet<string> DiscoveredEnemies = new HashSet<string>();
        public readonly HashSet<string> Unlocked = new HashSet<string>();
        public readonly Dictionary<string, long> Counters = new Dictionary<string, long>();
        public readonly HashSet<string> Flags = new HashSet<string>();

        public long Counter(string key)
        {
            long value;
            return Counters.TryGetValue(key, out value) ? value : 0L;
        }

        public void AddCounter(string key, long delta)
        {
            if (string.IsNullOrEmpty(key) || delta == 0)
            {
                return;
            }

            Counters[key] = Counter(key) + delta;
        }

        public bool IsUnlocked(string achievementId)
        {
            return !string.IsNullOrEmpty(achievementId) && Unlocked.Contains(achievementId);
        }

        public void Discover(int cardId)
        {
            DiscoveredCards.Add(cardId);
        }

        public void DiscoverEnemy(string enemyId)
        {
            if (!string.IsNullOrEmpty(enemyId))
            {
                DiscoveredEnemies.Add(enemyId);
            }
        }

        /// <summary>
        /// 清空局内续档。放弃本局、阵亡、清档三处都要调，逐字段手写容易漏掉新加的字段
        /// （漏了 RunCardSeed 会让读档重发一组完全不同的牌，漏了 RunDeckLevels 会让升级白升）。
        /// 跨局进度（奖杯、图鉴、成就、统计）不在这里，调用方自行保留。
        /// </summary>
        public void ClearRun()
        {
            RunDeck.Clear();
            RunDeckLevels.Clear();
            RunDeckGrowth.Clear();
            RunChapter = 1;
            RunHp = 0;
            RunHpMax = 0;
            RunGold = 0;
            RunFloor = 0;
            RunCardSeed = 0;
            RunMode = 0;
            RunDifficulty = 1;
            RunBan = 0;
            RunStarter = 0;
        }

        // ---------------------------------------------------------- 序列化

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("v=7\n");
            sb.Append("trophy=").Append(Trophy).Append('\n');
            sb.Append("runs=").Append(RunsPlayed).Append('\n');
            sb.Append("cleared=").Append(RunsCleared).Append('\n');
            sb.Append("wins=").Append(Wins).Append('\n');
            sb.Append("losses=").Append(Losses).Append('\n');
            sb.Append("bestchapter=").Append(BestChapter).Append('\n');
            sb.Append("bestfloor=").Append(BestFloor).Append('\n');

            sb.Append("runmode=").Append(RunMode).Append('\n');
            sb.Append("difficultypref=").Append(DifficultyPref).Append('\n');
            sb.Append("rundifficulty=").Append(RunDifficulty).Append('\n');
            sb.Append("runban=").Append(RunBan).Append('\n');
            sb.Append("runstarter=").Append(RunStarter).Append('\n');
            sb.Append("runchapter=").Append(RunChapter).Append('\n');
            sb.Append("runhp=").Append(RunHp).Append('\n');
            sb.Append("runhpmax=").Append(RunHpMax).Append('\n');
            sb.Append("rungold=").Append(RunGold).Append('\n');
            sb.Append("runfloor=").Append(RunFloor).Append('\n');
            sb.Append("runcardseed=").Append(RunCardSeed).Append('\n');
            sb.Append("festivalpref=").Append(FestivalPref).Append('\n');
            sb.Append("rundeck=").Append(string.Join(",", RunDeck.ConvertAll(i => i.ToString()).ToArray())).Append('\n');
            sb.Append("rundecklv=").Append(string.Join(",", RunDeckLevels.ConvertAll(i => i.ToString()).ToArray())).Append('\n');
            sb.Append("rundeckgrowth=").Append(string.Join(",", RunDeckGrowth.ConvertAll(i => i.ToString()).ToArray())).Append('\n');

            sb.Append("cards=");
            bool first = true;
            foreach (int id in DiscoveredCards)
            {
                if (!first) sb.Append(',');
                sb.Append(id);
                first = false;
            }

            sb.Append('\n');

            sb.Append("enemies=").Append(string.Join(",", ToArray(DiscoveredEnemies))).Append('\n');

            sb.Append("unlocked=").Append(string.Join(",", ToArray(Unlocked))).Append('\n');
            sb.Append("flags=").Append(string.Join(",", ToArray(Flags))).Append('\n');

            sb.Append("counters=");
            first = true;
            foreach (var pair in Counters)
            {
                if (!first) sb.Append(',');
                sb.Append(pair.Key).Append('=').Append(pair.Value);
                first = false;
            }

            sb.Append('\n');
            return sb.ToString();
        }

        private static string[] ToArray(HashSet<string> set)
        {
            var list = new List<string>(set);
            return list.ToArray();
        }

        public static MetaState Deserialize(string text)
        {
            var meta = new MetaState();
            if (string.IsNullOrEmpty(text))
            {
                return meta;
            }

            var lines = text.Replace("\r", string.Empty).Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();

                switch (key)
                {
                    case "trophy": meta.Trophy = ParseInt(value, 0); break;
                    case "runs": meta.RunsPlayed = ParseInt(value, 0); break;
                    case "cleared": meta.RunsCleared = ParseInt(value, 0); break;
                    case "wins": meta.Wins = ParseInt(value, 0); break;
                    case "losses": meta.Losses = ParseInt(value, 0); break;
                    case "bestchapter": meta.BestChapter = Math.Max(1, ParseInt(value, 1)); break;
                    case "bestfloor": meta.BestFloor = Math.Max(0, ParseInt(value, 0)); break;

                    case "runmode": meta.RunMode = ParseInt(value, 0) == 1 ? 1 : 0; break;
                    case "difficultypref": meta.DifficultyPref = DeckRules.ClampDifficulty(ParseInt(value, 1)); break;
                    case "rundifficulty": meta.RunDifficulty = DeckRules.ClampDifficulty(ParseInt(value, 1)); break;
                    case "runban": meta.RunBan = DeckRules.ClampBan(ParseInt(value, 0)); break;
                    case "runstarter": meta.RunStarter = DeckRules.ClampStarter(ParseInt(value, 0)); break;
                    case "runchapter": meta.RunChapter = ParseInt(value, 0); break;
                    case "runhp": meta.RunHp = ParseInt(value, 0); break;
                    case "runhpmax": meta.RunHpMax = ParseInt(value, 0); break;
                    case "rungold": meta.RunGold = ParseInt(value, 0); break;
                    case "runfloor": meta.RunFloor = Math.Max(0, ParseInt(value, 0)); break;
                    case "runcardseed": meta.RunCardSeed = ParseInt(value, 0); break;
                    case "festivalpref": meta.FestivalPref = Math.Max(0, Math.Min(2, ParseInt(value, 0))); break;
                    case "rundeck":
                        meta.RunDeck.Clear();
                        foreach (var piece in Split(value))
                        {
                            int id;
                            if (int.TryParse(piece, out id))
                            {
                                meta.RunDeck.Add(id);
                            }
                        }

                        break;

                    case "rundecklv":
                        meta.RunDeckLevels.Clear();
                        foreach (var piece in Split(value))
                        {
                            int level;
                            if (int.TryParse(piece, out level))
                            {
                                meta.RunDeckLevels.Add(level);
                            }
                        }

                        break;

                    case "rundeckgrowth":
                        meta.RunDeckGrowth.Clear();
                        foreach (var piece in Split(value))
                        {
                            int growth;
                            if (int.TryParse(piece, out growth))
                            {
                                meta.RunDeckGrowth.Add(Math.Max(0, Math.Min(CardInstance.GrowthCap, growth)));
                            }
                        }

                        break;

                    case "cards":
                        foreach (var piece in Split(value))
                        {
                            int id;
                            if (int.TryParse(piece, out id))
                            {
                                meta.DiscoveredCards.Add(id);
                            }
                        }

                        break;

                    case "enemies":
                        foreach (var piece in Split(value))
                        {
                            meta.DiscoveredEnemies.Add(piece);
                        }

                        break;

                    case "unlocked":
                        foreach (var piece in Split(value))
                        {
                            meta.Unlocked.Add(piece);
                        }

                        break;

                    case "flags":
                        foreach (var piece in Split(value))
                        {
                            meta.Flags.Add(piece);
                        }

                        break;

                    case "counters":
                        foreach (var piece in Split(value))
                        {
                            int at = piece.IndexOf('=');
                            if (at <= 0)
                            {
                                continue;
                            }

                            long number;
                            if (long.TryParse(piece.Substring(at + 1), out number))
                            {
                                meta.Counters[piece.Substring(0, at)] = number;
                            }
                        }

                        // 能量累计在存档里可能同时有 energy 与 mana 两个键，它们各自覆盖
                        // 一段时间，合并到 mana 才是完整总量。成就表读的是 mana，
                        // 只认其中一个键的话，另一段积累在界面上就是凭空消失。
                        long energy;
                        if (meta.Counters.TryGetValue("energy", out energy))
                        {
                            meta.Counters.Remove("energy");
                            meta.AddCounter("mana", energy);
                        }

                        break;
                }
            }

            return meta;
        }

        private static string[] Split(string value)
        {
            return string.IsNullOrEmpty(value)
                ? new string[0]
                : value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
        }

        private static int ParseInt(string raw, int fallback)
        {
            int value;
            return int.TryParse(raw, out value) ? value : fallback;
        }
    }

    /// <summary>一场战斗结束后的战报，用于成就结算。</summary>
    public struct BattleFacts
    {
        public bool Victory;
        public int Chapter;
        public int TurnCount;
        public int DamageDealt;
        public int BestTurnDamage;
        public int CardsPlayed;
        public int CardsDrawn;
        public int EnergyGained;
        public int Healed;
        public int SelfDamageTaken;
        public int EnemyDebuffKinds;

        public static BattleFacts Capture(BattleSession session, int currentHp)
        {
            var facts = new BattleFacts();
            if (session == null)
            {
                return facts;
            }

            facts.Victory = session.Victory;
            facts.Chapter = session.Chapter;
            facts.TurnCount = session.TurnNumber;
            facts.DamageDealt = session.DamageDealtByPlayer;
            facts.BestTurnDamage = session.BestTurnDamage;
            facts.CardsPlayed = session.CardsPlayedByPlayer;
            facts.CardsDrawn = session.CardsDrawnTotal;
            facts.EnergyGained = session.ManaGainedTotal;
            facts.Healed = session.HealedTotal;
            facts.EnemyDebuffKinds = session.EnemyDebuffKinds;
            facts.SelfDamageTaken = Math.Max(0, session.Player.HpMax - currentHp);
            return facts;
        }
    }
}
