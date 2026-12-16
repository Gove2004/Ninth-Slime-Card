using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 宝箱。翻开就有收益，但只给一张牌——不做三选一。
    /// 三选一属于战斗奖励，宝箱的价值在于「金币 + 一张确定更好的牌」，走的是白给路线。
    /// </summary>
    public sealed class TreasureScreen : NodeScreen
    {
        private const float CardScale = 1.12f;
        private const float CardX = -340f;
        private const float CardY = 20f;

        private RectTransform body;
        private CardDef card;
        private bool opened;
        private bool taken;
        private int goldGained;

        protected override string Title { get { return "宝 箱"; } }

        public override string BgKey { get { return "bg_treasure"; } }

        protected override Color Accent { get { return Theme.Gold; } }

        protected override void BuildContent(RectTransform panel)
        {
            body = panel;
            render();
        }

        private void render()
        {
            Ui.ClearChildren(body);

            if (!opened)
            {
                buildChest();
                return;
            }

            buildContent();
        }

        // ---------------------------------------------------------------- 未开启：左箱右文

        private void buildChest()
        {
            var chest = Ui.Node("Chest", body);
            Ui.Fixed(chest, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-290f, 18f), new Vector2(480f, 400f));

            var glow = Ui.Panel("Glow", chest, SpriteForge.Glow(256, Theme.Gold),
                Theme.WithAlpha(Color.white, 0.14f));
            Ui.Fixed(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(860f, 860f));

            var baseBox = Ui.Ticket("Base", chest, 16,
                Theme.WithAlpha(Theme.Darken(Theme.Gold, 0.74f), 0.97f), Theme.WithAlpha(Theme.Gold, 0.85f), 2);
            Ui.Fixed(baseBox.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 22f), new Vector2(452f, 252f));

            var lid = Ui.Ticket("Lid", chest, 22,
                Theme.WithAlpha(Theme.Darken(Theme.Gold, 0.64f), 0.98f), Theme.WithAlpha(Theme.Gold, 0.92f), 2);
            Ui.Fixed(lid.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 252f), new Vector2(452f, 162f));

            // 盖顶一道亮面：只有描边的话，箱盖会和箱体糊成一整块金色
            var shine = Ui.Solid("Shine", lid.transform, Theme.WithAlpha(Theme.Lighten(Theme.Gold, 0.4f), 0.34f));
            shine.raycastTarget = false;
            Ui.Fixed(shine.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -18f), new Vector2(316f, 10f));

            for (int i = 0; i < 2; i++)
            {
                var strap = Ui.Solid("Strap", chest, Theme.WithAlpha(Theme.Gold, 0.5f));
                strap.raycastTarget = false;
                Ui.Fixed(strap.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(i == 0 ? -140f : 140f, 22f), new Vector2(18f, 392f));
            }

            var clasp = Ui.Ticket("Clasp", chest, 8, Theme.Gold, Theme.Lighten(Theme.Gold, 0.45f), 2);
            Ui.Fixed(clasp.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 204f), new Vector2(76f, 96f));

            var hole = Ui.Ticket("Hole", clasp.transform, 4, Theme.BgDeep, Color.clear, 0);
            Ui.Fixed(hole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f), new Vector2(14f, 28f));

            Tween.PopIn(chest, 0f, 0.9f, 0.34f);

            // 右栏：一句大字 + 本来就只有「打开」这一件事
            const float left = 40f;
            var headline = Ui.Label("Headline", body, "锁 着 ， 但 没 有 钥 匙 孔", Theme.H2 - 4, Theme.Paper,
                TextAlignmentOptions.Left);
            headline.characterSpacing = 2f;
            Ui.Fixed(headline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 92f), new Vector2(620f, 64f));

            var meta = Ui.Label("Meta", body, "金 币 与 一 张 牌", Theme.Body, Theme.TextDim,
                TextAlignmentOptions.Left);
            meta.characterSpacing = 3f;
            Ui.Fixed(meta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, 30f), new Vector2(620f, 36f));

            var open = Ui.PrimaryButton("Open", body, "打 开 宝 箱", Theme.H3,
                onOpen);
            Ui.Fixed(open.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -80f), new Vector2(420f, 96f));
        }

        private void onOpen()
        {
            App.Audio.PlaySfx("treasure");
            card = App.Director.RollTreasureCard();
            opened = true;

            // 宝箱里顺手放一笔金币：金币只有商店和事件能花掉，
            // 如果宝箱不给，商店就会变成「只有精英战之后才能用」的地方。
            goldGained = GoldFor(App.Director.Chapter, App.Director.Floor);
            App.Director.Gold += goldGained;
            App.Director.GoldEarned += goldGained;
            App.Toast("获得 " + goldGained + " 金币");

            render();
        }

        // ---------------------------------------------------------------- 已开启

        private void buildContent()
        {
            if (card == null)
            {
                // 卡池为空这种事不该发生，但真发生了也别把玩家卡在这个屏里
                var empty = Ui.Label("Empty", body, "宝箱是空的。", Theme.H3, Theme.TextDim, TextAlignmentOptions.Left);
                Ui.Fixed(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 40f), new Vector2(800f, 44f));
                var leave = BottomButton(body, "继 续 前 行", 0f, new Vector2(460f, 92f), true);
                leave.onClick.AddListener(Leave);
                return;
            }

            var view = CardView.Create(body, card, v => onTake());
            view.SetPosition(new Vector2(CardX, CardY), 0f, CardScale);
            view.Root.localScale = Vector3.one * (CardScale * 0.82f);
            Tween.Scale(view.Root, CardScale * 0.82f, CardScale, 0.34f, Easing.OutBack);

            // 右栏：金币收益作为一枚大号读数，下面才是对这张牌的两个决定
            const float left = 40f;

            var goldCap = Ui.Label("GoldCap", body, "宝 箱 里 的 金 币", Theme.Caption, Theme.TextFaint,
                TextAlignmentOptions.Left);
            goldCap.characterSpacing = 4f;
            Ui.Fixed(goldCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 232f), new Vector2(520f, 32f));

            var goldValue = Ui.Label("GoldValue", body, "+" + goldGained, 112, Theme.Gold,
                TextAlignmentOptions.Left);
            goldValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(goldValue.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left - 4f, 128f), new Vector2(520f, 140f));

            var rule = Ui.Solid("GoldRule", body, Theme.WithAlpha(Theme.Paper, 0.14f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 52f), new Vector2(520f, 1f));

            var cardCap = Ui.Label("CardCap", body, "卡 牌", Theme.Caption, Theme.TextFaint,
                TextAlignmentOptions.Left);
            cardCap.characterSpacing = 4f;
            Ui.Fixed(cardCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 12f), new Vector2(520f, 32f));

            var cardName = Ui.Label("CardName", body, card.Name, Theme.H2, Theme.Paper,
                TextAlignmentOptions.Left);
            cardName.characterSpacing = 3f;
            Ui.Fixed(cardName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left - 2f, -36f), new Vector2(620f, 60f));

            if (taken)
            {
                view.SetDimmed(true);
                var done = Ui.PrimaryButton("Done", body, "继 续 前 行", Theme.H3, Leave);
                Ui.Fixed(done.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, -190f), new Vector2(420f, 92f));
                return;
            }

            var take = Ui.PrimaryButton("Take", body, "收 入 牌 组", Theme.H3, onTake);
            Ui.Fixed(take.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -168f), new Vector2(420f, 92f));

            var skip = Ui.GhostButton("Skip", body, "不 要", Theme.H3, () =>
            {
                App.Audio.PlaySfx("ui_back");
                App.Toast("放弃了这张牌");
                Leave();
            });
            Ui.Fixed(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -276f), new Vector2(420f, 74f));
        }

        /// <summary>宝箱金币：随章节与层数走高，后期才够买得起商店里的稀有牌。</summary>
        private static int GoldFor(int chapter, int floor)
        {
            return 25 + chapter * 10 + floor * 2;
        }

        private void onTake()
        {
            if (taken || card == null)
            {
                return;
            }

            App.Audio.PlaySfx("reward");

            // 牌组满员时不再弹替换面板：宝箱是顺手捡的东西，
            // 为一个可能不需要的牌打断流程去挑弃牌，代价比收益高。
            if (App.Director.AtDeckCap)
            {
                App.Toast("牌组已满，无法收入");
                Leave();
                return;
            }

            App.Director.TakeReward(card);
            App.Toast("收入牌组 · " + card.Name);
            taken = true;
            render();
        }
    }
}
