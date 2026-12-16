using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 商人。四张明码标价的牌，外加一次付费删牌。
    /// 删牌服务的定价刻意偏高：牌组变薄是长局里最强的成长，如果便宜，
    /// 商店就会退化成「每次进来只删牌」的固定动作。
    /// </summary>
    public sealed class ShopScreen : NodeScreen
    {
        private const float CardScale = 1.45f;
        private const float CardGap = 24f;
        private const float PriceH = 48f;
        private const float PriceGap = 14f;
        private const float ActionH = 76f;
        private const float ActionBottom = 22f;
        /// <summary>NodeScreen 给内容区的高度：1080 - 上 68 - 下 112。</summary>
        private const float BodyH = 900f;

        private sealed class Offer
        {
            public CardDef Def;
            public int Price;
            public bool Sold;
        }

        private readonly List<Offer> offers = new List<Offer>();
        private readonly List<CardView> views = new List<CardView>();

        private RectTransform body;
        private TextMeshProUGUI goldLabel;
        private Button removeButton;
        private TextMeshProUGUI removeCaption;
        private bool removeUsed;
        private int removePrice;

        protected override string Title { get { return "商 人"; } }

        public override string BgKey { get { return "bg_shop"; } }

        protected override Color Accent { get { return Theme.SeriesThunder; } }

        protected override void BuildContent(RectTransform panel)
        {
            body = panel;
            rollOffers();

            // 金币读数挂在屏幕右上（attach 到 Root，render 清 body 时才不会把它一起清掉）
            var plate = body.parent as RectTransform;
            var goldCap = Ui.Label("GoldCap", plate, "金 币", Theme.Caption, Theme.TextFaint,
                TextAlignmentOptions.Right);
            goldCap.characterSpacing = 4f;
            Ui.Fixed(goldCap.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72f, -40f), new Vector2(300f, 32f));

            goldLabel = Ui.Label("Gold", plate, "0", 56, Theme.Gold, TextAlignmentOptions.Right);
            goldLabel.fontStyle = FontStyles.Bold;
            Ui.Fixed(goldLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-68f, -72f), new Vector2(420f, 70f));

            render();
        }

        /// <summary>库存只在进入时决定一次，之后重绘不再改动价格。</summary>
        private void rollOffers()
        {
            var director = App.Director;
            var pool = DeckRules.RewardPool(App.Cards, director.Chapter, director.Chapter >= 2);

            // 商店用自己的随机源，避免和发牌/战斗的序列互相干扰
            var rng = new DeterministicRng(director.ActiveSeed + director.Chapter * 7331 + director.DeckCount * 13);

            var bag = new List<CardDef>(pool);
            rng.Shuffle(bag);

            for (int i = 0; i < bag.Count && offers.Count < 4; i++)
            {
                var def = bag[i];

                // 同一系列最多出现一张，避免整摊都是同色
                bool dup = false;
                for (int k = 0; k < offers.Count; k++)
                {
                    if (offers[k].Def.Series == def.Series)
                    {
                        dup = true;
                        break;
                    }
                }

                if (dup)
                {
                    continue;
                }

                offers.Add(new Offer { Def = def, Price = PriceOf(def) });
            }

            // 系列分散后凑不满就补，宁可同色也不要空位
            for (int i = 0; i < bag.Count && offers.Count < 4; i++)
            {
                if (contains(bag[i]))
                {
                    continue;
                }

                offers.Add(new Offer { Def = bag[i], Price = PriceOf(bag[i]) });
            }

            removePrice = 70 + director.Chapter * 15;
        }

        private bool contains(CardDef def)
        {
            for (int i = 0; i < offers.Count; i++)
            {
                if (offers[i].Def.Id == def.Id)
                {
                    return true;
                }
            }

            return false;
        }

        private static int PriceOf(CardDef def)
        {
            int chapter = GameApp.I.Director.Chapter;
            int basePrice;
            switch (def.Rarity)
            {
                case 2: basePrice = 130; break;
                case 1: basePrice = 88; break;
                default: basePrice = 52; break;
            }

            return basePrice + (chapter - 1) * 18;
        }

        // ---------------------------------------------------------------- 渲染

        private void render()
        {
            Ui.ClearChildren(body);

            views.Clear();

            buildOffers();
            buildActions();
            refreshAffordability();
        }

        private void buildActions()
        {
            removeButton = Ui.GhostButton("Remove", body,
                "移 除 一 张 牌 · " + removePrice, Theme.H3, onRemoveClicked);
            removeCaption = removeButton.GetComponentInChildren<TextMeshProUGUI>();
            Ui.Fixed(removeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-262f, ActionBottom), new Vector2(500f, ActionH));

            var leave = Ui.PrimaryButton("Leave", body, "离 开 商 店", Theme.H3, Leave);
            Ui.Fixed(leave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(262f, ActionBottom), new Vector2(500f, ActionH));
        }

        /// <summary>卡面底边距内容区底边的高度：整块（卡 + 价签）在按钮上方垂直居中。</summary>
        private static float CardBottomY()
        {
            float cardH = CardView.H * CardScale;
            float blockH = cardH + PriceGap + PriceH;
            float top = ActionBottom + ActionH;
            return top + (BodyH - top - blockH) * 0.5f + PriceGap + PriceH;
        }

        private void buildOffers()
        {
            if (offers.Count == 0)
            {
                var none = Ui.Label("None", body, "今天没什么好货。", Theme.H3,
                    Theme.TextDim, TextAlignmentOptions.Left);
                Ui.Fixed(none.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 80f), new Vector2(800f, 40f));
                return;
            }

            float cardW = CardView.W * CardScale;
            float step = cardW + CardGap;
            float left = -(offers.Count - 1) * 0.5f * step;
            float cardBottom = CardBottomY();

            for (int i = 0; i < offers.Count; i++)
            {
                int index = i;
                var offer = offers[i];

                var view = CardView.Create(body, offer.Def, v => onBuy(index));
                view.SetPosition(new Vector2(left + step * i, cardBottom), 0f, CardScale);
                views.Add(view);

                var rt = view.Root;
                rt.localScale = Vector3.one * (CardScale * 0.84f);
                Tween.Scale(rt, CardScale * 0.84f, CardScale, 0.3f, Easing.OutBack, null, 0.05f * i);

                // 价签贴在卡底正下方，与卡面同宽、同左缘（卡锚在底边中心，卡左缘 = 卡中心 - 半宽）
                float tagX = left + step * i - cardW * 0.5f + 4f;
                float tagY = cardBottom - PriceGap;
                var tag = Ui.Ticket("Price", body, 8,
                    Theme.WithAlpha(Theme.PanelSunken, 0.96f),
                    Theme.WithAlpha(offer.Sold ? Theme.Border : Theme.Gold, 0.7f), 1);
                Ui.Fixed(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 1f),
                    new Vector2(tagX, tagY), new Vector2(cardW - 8f, PriceH));

                var priceText = Ui.Label("T", tag.transform,
                    offer.Sold ? "已 售 出" : offer.Price.ToString() + " 金 币",
                    Theme.H4, offer.Sold ? Theme.TextFaint : Theme.Gold, TextAlignmentOptions.Center);
                priceText.characterSpacing = 2f;
                Ui.Stretch(priceText.rectTransform, 4f, 2f, 4f, 2f);

                // 售出的牌要在重建时就压暗并关掉交互。
                // 只靠 refreshAffordability 不够——它在这之后才跑，
                // 而 SetAffordable 会把一张已售出的牌重新点亮成可点。
                if (offer.Sold)
                {
                    view.SetDimmed(true);
                    view.SetInteractive(false);
                }
            }
        }

        private void refreshAffordability()
        {
            var director = App.Director;
            goldLabel.text = director.Gold.ToString();

            for (int i = 0; i < views.Count && i < offers.Count; i++)
            {
                var offer = offers[i];
                if (offer.Sold)
                {
                    continue;
                }

                bool affordable = director.Gold >= offer.Price;
                // 买不起的牌压暗但不隐藏：让玩家看得见买不起什么，才有「攒钱」的动机
                views[i].SetAffordable(affordable);
            }

            if (removeButton != null)
            {
                bool canRemove = !removeUsed && director.Gold >= removePrice && director.DeckCount > 1;
                removeButton.interactable = canRemove;
                removeCaption.color = removeUsed ? Theme.TextFaint
                    : (canRemove ? Theme.Paper : Theme.TextFaint);
            }
        }

        // ---------------------------------------------------------------- 交互

        private void onBuy(int index)
        {
            if (index < 0 || index >= offers.Count)
            {
                return;
            }

            var offer = offers[index];
            if (offer.Sold)
            {
                return;
            }

            var director = App.Director;
            if (director.Gold < offer.Price)
            {
                App.Audio.PlaySfx("ui_click");
                App.Toast("金币不足（需要 " + offer.Price + "）");
                return;
            }

            if (director.AtDeckCap)
            {
                App.Audio.PlaySfx("ui_click");
                App.Toast("牌组已满 " + director.DeckCount + " / " + DeckRules.DeckCap);
                return;
            }

            director.Gold -= offer.Price;
            director.TakeReward(offer.Def);
            offer.Sold = true;

            App.Audio.PlaySfx("coin");
            App.Toast("买下了《" + offer.Def.Name + "》");
            render();
        }

        private void onRemoveClicked()
        {
            var director = App.Director;

            if (removeUsed)
            {
                return;
            }

            if (director.Gold < removePrice)
            {
                App.Audio.PlaySfx("ui_click");
                App.Toast("金币不足（需要 " + removePrice + "）");
                return;
            }

            App.Audio.PlaySfx("ui_click");
            showRemovePicker();
        }

        /// <summary>列出整个牌组供挑选，删掉的那张真的从本局消失。</summary>
        private void showRemovePicker()
        {
            var overlay = Ui.Solid("RemoveOverlay", Root, new Color(0.02f, 0.03f, 0.04f, 0.93f), true);
            overlay.rectTransform.SetAsLastSibling();

            var panel = Ui.Ticket("RemovePanel", overlay.transform, 18,
                Theme.WithAlpha(Theme.PanelRaised, 0.99f), Theme.WithAlpha(Theme.Paper, 0.2f), 1, true);
            Ui.Fixed(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1180f, 820f));
            Tween.PopIn(panel.rectTransform, 0f, 0.9f);

            // 左上朱红短杠 + 标题；价格在右上一行
            var mark = Ui.Solid("Mark", panel.transform, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -42f), new Vector2(64f, 5f));

            var title = Ui.Label("Title", panel.transform, "移 除 一 张 牌", Theme.H2, Theme.Paper,
                TextAlignmentOptions.Left);
            title.characterSpacing = 3f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(50f, -62f), new Vector2(620f, 56f));

            var price = Ui.Label("Price", panel.transform, "花 费 " + removePrice + " 金 币", Theme.H4,
                Theme.Gold, TextAlignmentOptions.Right);
            Ui.Fixed(price.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-52f, -66f), new Vector2(420f, 40f));

            RectTransform listContent;
            var scroll = Ui.VerticalScroll("List", panel.transform, out listContent);
            Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(1060f, 580f));

            var composition = App.Director.DeckComposition();
            var ids = new List<int>(composition.Keys);
            ids.Sort((a, b) =>
            {
                var da = App.Cards.Get(a);
                var db = App.Cards.Get(b);
                if (da == null || db == null)
                {
                    return 0;
                }

                return da.Cost != db.Cost ? da.Cost - db.Cost : da.Id - db.Id;
            });

            for (int i = 0; i < ids.Count; i++)
            {
                var def = App.Cards.Get(ids[i]);
                if (def == null)
                {
                    continue;
                }

                int cardId = ids[i];
                int owned = composition[cardId];
                var row = buildRemoveRow(listContent, def, owned, () =>
                {
                    if (!App.Director.RemoveFromDeck(cardId))
                    {
                        return;
                    }

                    App.Director.Gold -= removePrice;
                    removeUsed = true;

                    App.Audio.PlaySfx("play_card");
                    App.Toast("移除了《" + def.Name + "》");
                    Object.Destroy(overlay.gameObject);
                    render();
                });
                if (row != null)
                {
                    // 行宽跟随列表视口
                }
            }

            var cancel = Ui.GhostButton("Cancel", panel.transform, "算 了", Theme.H3, () =>
            {
                Object.Destroy(overlay.gameObject);
            });
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(320f, 62f));
        }

        private GameObject buildRemoveRow(RectTransform parent, CardDef def, int owned, System.Action onPick)
        {
            Color series = Theme.SeriesColor(def.Series);

            var img = Ui.Ticket("Row", parent, 8,
                Theme.WithAlpha(Theme.Darken(series, 0.78f), 0.94f), Theme.WithAlpha(series, 0.5f), 1, true);
            Ui.FixedSize(img.gameObject, 1020f, 70f);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                App.Audio.PlaySfx("ui_click");
                Tween.Punch(img.rectTransform, 0.03f, 0.2f);
                onPick();
            });

            var bar = Ui.Solid("SeriesBar", img.transform, series);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(5f, 44f));

            var cost = Ui.Label("Cost", img.transform, def.Cost.ToString(), Theme.H3,
                Theme.Lighten(series, 0.45f), TextAlignmentOptions.Center);
            Ui.Fixed(cost.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(46f, 0f), new Vector2(48f, 42f));

            var name = Ui.Label("Name", img.transform, def.Name, Theme.H4, Theme.Paper, TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(84f, 12f), new Vector2(380f, 32f));

            var desc = Ui.Label("Desc", img.transform, def.Text(0), Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Fixed(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(84f, -18f), new Vector2(840f, 24f));

            if (owned > 1)
            {
                var count = Ui.Label("Count", img.transform, "×" + owned, Theme.Caption,
                    Theme.TextFaint, TextAlignmentOptions.Right);
                Ui.Fixed(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-32f, 0f), new Vector2(70f, 26f));
            }

            return img.gameObject;
        }
    }
}
