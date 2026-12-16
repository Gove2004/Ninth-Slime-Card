using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 首次运行的新手教程。复用真实战斗界面，一次只给一两张牌，由 Gove 分步骤
    /// 教玩家读费用、把牌拖到牌桌、结束回合、看敌方意图，直到把他打倒。
    ///
    /// 教学不经过 RunDirector：胜负不写局内进度、成就与统计，打完只留一个完成旗标。
    /// </summary>
    public sealed class TutorialLesson
    {
        public const string DoneFlag = "tutorial_done";

        private const int StrikeCardId = 1;
        private const int GoveHp = 24;
        private const int TutorialSeed = 20261128;

        private BattleSession session;
        private RectTransform bubble;
        private TextMeshProUGUI caption;
        private int step;
        private bool concluded;

        /// <summary>完成旗标写在 Meta.Flags 里，随存档一起持久化。</summary>
        public static bool NeedsTutorial(MetaState meta)
        {
            return meta == null || !meta.Flags.Contains(DoneFlag);
        }

        public static void MarkDone()
        {
            var app = GameApp.I;
            if (app == null)
            {
                return;
            }

            app.Meta.Flags.Add(DoneFlag);
            app.PersistMeta();
        }

        /// <summary>
        /// 造一场固定牌、固定敌人的战斗。牌组全是同一张斩击（1 费 / 6 伤），
        /// Gove 24 血正好够四张：第一回合 1 张、第二回合 2 张、第三回合 1 张。
        /// 每回合只轻轻撞 2 点，玩家不会在学会之前被打死。
        /// </summary>
        public BattleSession CreateSession(CardDatabase cards)
        {
            var gove = new EnemyDef
            {
                Id = "tutorial_gove",
                Name = "Gove",
                Title = "会教牌的史莱姆",
                Family = "史莱姆",
                Blurb = "一边挨打一边讲解，被打倒就算你出师。",
                Sprite = string.Empty,
                Accent = CardSeries.Arcane,
                Chapter = 1,
                Hp = GoveHp,
                PlayerHp = 40,
                Seed = TutorialSeed
            };

            gove.Moves.Add(new EnemyMove
            {
                Label = "轻轻一撞",
                Kind = IntentKind.Attack,
                Damage = 2,
                Hits = 1,
                Weight = 10,
                Cooldown = 0
            });

            CardDef strike = cards != null ? cards.Get(StrikeCardId) : null;
            if (strike == null && cards != null && cards.All.Count > 0)
            {
                strike = cards.All[0];
            }

            var deck = new List<CardInstance>();
            if (strike != null)
            {
                for (int i = 0; i < 8; i++)
                {
                    deck.Add(CardInstance.Wrap(strike));
                }
            }

            var rules = BattleRules.Default();
            rules.StartingHand = 1;
            rules.HandTarget = 1;
            rules.HandRampPerTurn = 0;
            rules.EnergyPerTurn = 1;
            rules.SoftTurnLimit = 99;

            session = new BattleSession(cards, gove, deck, TutorialSeed, rules);
            session.Begin();
            return session;
        }

        /// <summary>Gove 的对话框贴在左上角，盖住战报行，给右上的敌方意图标签让出整块空间。</summary>
        public void Attach(RectTransform root)
        {
            var box = Ui.Ticket("GoveBubble", root, 14,
                Theme.WithAlpha(Theme.Ink, 0.94f), Theme.WithAlpha(Theme.Accent, 0.55f), 1);
            bubble = box.rectTransform;
            Ui.Fixed(bubble, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -104f), new Vector2(1040f, 116f));

            var bar = Ui.Solid("GoveBar", bubble, Theme.Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(5f, 76f));

            var face = Ui.Panel("GoveFace", bubble,
                SpriteForge.Slime(96, Theme.Accent, Theme.BgDeep, TutorialSeed, true, SlimeFace.Happy),
                Color.white);
            face.raycastTarget = false;
            Ui.Fixed(face.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(32f, 0f), new Vector2(76f, 76f));

            caption = Ui.Label("GoveLine", bubble, string.Empty, Theme.H4, Theme.Paper,
                TextAlignmentOptions.Left);
            caption.textWrappingMode = TextWrappingModes.Normal;
            caption.lineSpacing = 4f;
            Ui.Fixed(caption.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(126f, 0f), new Vector2(880f, 96f));

            Say("我是 Gove，一只会教牌的史莱姆。\n今天你只有一张牌：按住它，拖到中间的牌桌再松手。");
        }

        private void Say(string line)
        {
            if (caption != null)
            {
                caption.text = line;
            }
        }

        /// <summary>每打出一张牌就换一句，紧扣玩家刚做的动作。</summary>
        public void OnCardPlayed(BattleSession battle)
        {
            if (battle == null || battle.Finished || concluded)
            {
                return;
            }

            if (step == 0)
            {
                step = 1;
                Say("左上角那个数字是费用，打一张扣一点能量。\n能量空了，就点右下角「结束回合」。");
                return;
            }

            Say(battle.Enemy.Hp <= 6
                ? "我只剩一点血了。\n最后一击，把我打趴下！"
                : "很好。抽牌、看费用、打出去、结束回合，就是全部。");
        }

        public void OnEndTurn()
        {
            if (concluded)
            {
                return;
            }

            if (step < 2)
            {
                step = 2;
            }

            Say("轮到我了。看头顶的意图——我会照着它出招。");
        }

        /// <summary>
        /// 在 StartPlayerTurn 之前调：本回合给几张牌、几点能量。
        /// Gove 剩最后一口气时收回到一张，把收尾打成一记利落的终结技。
        /// </summary>
        public void OnPlayerTurnStart(BattleSession battle)
        {
            if (battle == null || concluded)
            {
                return;
            }

            int cards = battle.Enemy.Hp <= 6 ? 1 : 2;
            battle.Rules.StartingHand = cards;
            battle.Rules.HandTarget = cards;
            // RefreshPlayerEnergy 读的是 EnergyMax，不是 BattleRules.EnergyPerTurn。
            battle.Player.EnergyMax = cards;

            if (step < 2)
            {
                step = 2;
            }

            Say(cards == 1
                ? "我只剩一点血了。\n这回合只给你一张牌——最后一击！"
                : "我下一步要做什么，写在头顶的意图里。\n这回合两张牌、两点能量，把它们打出去。");
        }

        /// <summary>接管战斗收尾：胜利给结语与进入按钮，失败直接重来一局教学。</summary>
        public void OnResult(bool victory)
        {
            if (concluded)
            {
                return;
            }

            concluded = true;

            if (!victory)
            {
                GameApp.I.Replace(new BattleScreen(new TutorialLesson()));
                return;
            }

            Say("打赢了！剩下的牌和怪物，去冒险里慢慢认识吧。\n我会在图鉴里等你。");

            var enter = Ui.PrimaryButton("EnterAdventure", bubble.parent, "开 始 冒 险", Theme.H3, () =>
            {
                GameApp.I.Audio.PlaySfx("ui_click");
                MarkDone();
                GameApp.I.Replace(new HomeScreen());
            });
            Ui.Fixed(enter.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -300f), new Vector2(420f, 92f));
            Tween.PopIn(enter.GetComponent<RectTransform>(), 0f, 0.8f, 0.28f);
        }

        public void Skip()
        {
            if (concluded)
            {
                return;
            }

            concluded = true;
            MarkDone();
            GameApp.I.Replace(new HomeScreen());
        }
    }
}
