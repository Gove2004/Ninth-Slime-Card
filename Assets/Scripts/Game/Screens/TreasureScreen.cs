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
        private const float CardScale = 1.16f;
        private const float CardX = -108f;
        private const float CardBottom = 293f;
        private const float ColumnLeft = 84f;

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

            // 右栏文字落在 NodeScreen 左压暗渐变之外，补一层向右渐强的柔压暗保证小字对比度
            var veil = Ui.Panel("RightVeil", body,
                SpriteForge.ScrimH(64, 64, new Color(0.02f, 0.02f, 0.03f, 1f), 0.12f, 0.62f), Color.white);
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);

            if (!opened)
            {
                buildChest();
                return;
            }

            buildContent();
        }

        // ---------------------------------------------------------------- 未开启：左大幅插画右文

        private void buildChest()
        {
            var frame = BuildTreasureArt("treasure_closed", new Vector2(-420f, 22f), new Vector2(536f, 474f), true);

            // 插画本体也可点击开启，手机端少点一次小目标
            var artBtn = frame.gameObject.AddComponent<Button>();
            artBtn.targetGraphic = frame;
            artBtn.transition = Selectable.Transition.None;
            artBtn.onClick.AddListener(onOpen);
            Tween.PopIn(frame.rectTransform, 0f, 0.92f, 0.32f);

            // 右栏：一句大字 + 收益说明 + 唯一主行动「打开」
            const float left = -72f;
            const float rightAnchorW = 640f;
            var kicker = Ui.Label("Kicker", body, "宝 箱 遗 珍", Theme.Caption, Theme.Gold, TextAlignmentOptions.Left);
            kicker.characterSpacing = 5f;
            Ui.Fixed(kicker.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, 176f), new Vector2(rightAnchorW, 40f));

            var headline = Ui.Label("Headline", body, "未 启 的 宝 藏", Theme.H1, Theme.Paper,
                TextAlignmentOptions.Left);
            headline.characterSpacing = 3f;
            Ui.Fixed(headline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 100f), new Vector2(rightAnchorW, 88f));

            var meta = Ui.Label("Meta", body, "金 币 与 一 张 精 选 好 牌", Theme.Body, Theme.TextDim,
                TextAlignmentOptions.Left);
            meta.characterSpacing = 2f;
            Ui.Fixed(meta.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, 34f), new Vector2(rightAnchorW, 42f));

            var rule = Ui.Solid("Rule", body, Theme.WithAlpha(Theme.Paper, 0.14f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -14f), new Vector2(620f, 2f));

            var flavor = Ui.Label("Flavor", body, "锁 着 ， 但 没 有 钥 匙 孔", Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            flavor.characterSpacing = 2f;
            Ui.Fixed(flavor.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, -60f), new Vector2(rightAnchorW, 38f));

            var open = Ui.PrimaryButton("Open", body, "打 开 宝 箱", Theme.H3, onOpen);
            Ui.Fixed(open.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -158f), new Vector2(480f, 104f));

            var hint = Ui.Label("Hint", body, "点 击 左 侧 宝 箱 插 画 也 可 开 启", Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            Ui.Fixed(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, -244f), new Vector2(rightAnchorW, 38f));
        }

        /// <summary>宝箱插画装裱：墨色直角衬框 + 细金边 + 内缩画芯；缺图时退回另一张宝箱插画或文字。</summary>
        private Image BuildTreasureArt(string key, Vector2 center, Vector2 frameSize, bool clickable)
        {
            var glow = Ui.Panel("Glow", body, SpriteForge.Glow(256, Theme.Gold),
                Theme.WithAlpha(Color.white, 0.15f));
            glow.rectTransform.anchorMin = glow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            glow.rectTransform.anchoredPosition = center;
            glow.rectTransform.sizeDelta = new Vector2(860f, 860f);

            var frame = Ui.Flat("TreasureFrame", body, Theme.WithAlpha(Theme.Ink, 0.88f),
                Theme.WithAlpha(Theme.Gold, 0.62f), 2, clickable);
            Ui.Fixed(frame.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), center, frameSize);

            Sprite sprite = ArtLib.Node(key) ?? ArtLib.Node("treasure");
            var art = Ui.Panel("Art", frame.transform, sprite, Color.white);
            art.preserveAspect = true;
            Ui.Stretch(art.rectTransform, 12f, 12f, 12f, 12f);

            if (sprite == null)
            {
                var fallback = Ui.Label("Fallback", frame.transform, "宝 箱", Theme.H1, Theme.Gold,
                    TextAlignmentOptions.Center);
                Ui.Stretch(fallback.rectTransform, 0f, 0f, 0f, 0f);
            }

            return frame;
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

            // 左插画 + 中卡面 + 右收益与决定，三栏等高一齐居中
            BuildTreasureArt("treasure", new Vector2(-486f, 24f), new Vector2(436f, 387f), false);

            var view = CardView.Create(body, card, v => onTake());
            view.SetPosition(new Vector2(CardX, CardBottom), 0f, CardScale);
            view.Root.localScale = Vector3.one * (CardScale * 0.86f);
            Tween.Scale(view.Root, CardScale * 0.86f, CardScale, 0.32f, Easing.OutBack);

            const float left = ColumnLeft;

            var goldCap = Ui.Label("GoldCap", body, "宝 箱 里 的 金 币", Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            goldCap.characterSpacing = 4f;
            Ui.Fixed(goldCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, 232f), new Vector2(560f, 38f));

            var goldValue = Ui.Label("GoldValue", body, "+" + goldGained, Theme.Display, Theme.Gold,
                TextAlignmentOptions.Left);
            goldValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(goldValue.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left - 4f, 120f), new Vector2(560f, 140f));

            var rule = Ui.Solid("GoldRule", body, Theme.WithAlpha(Theme.Paper, 0.14f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 46f), new Vector2(560f, 2f));

            var cardCap = Ui.Label("CardCap", body, "卡 牌", Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            cardCap.characterSpacing = 4f;
            Ui.Fixed(cardCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 2f, 10f), new Vector2(560f, 38f));

            var cardName = Ui.Label("CardName", body, card.Name, Theme.H2, Theme.Paper,
                TextAlignmentOptions.Left);
            cardName.characterSpacing = 3f;
            Ui.Fixed(cardName.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left - 2f, -44f), new Vector2(620f, 64f));

            if (taken)
            {
                view.SetDimmed(true);
                var done = Ui.PrimaryButton("Done", body, "继 续 前 行", Theme.H3, Leave);
                Ui.Fixed(done.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, -166f), new Vector2(440f, 96f));
                return;
            }

            var take = Ui.PrimaryButton("Take", body, "收 入 牌 组", Theme.H3, onTake);
            Ui.Fixed(take.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -166f), new Vector2(440f, 96f));

            var skip = Ui.GhostButton("Skip", body, "不 要", Theme.H4, () =>
            {
                App.Audio.PlaySfx("ui_back");
                App.Toast("放弃了这张牌");
                Leave();
            });
            Ui.Fixed(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -274f), new Vector2(440f, 80f));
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
