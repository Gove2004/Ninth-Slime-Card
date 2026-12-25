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

        /// <summary>库存只在进入时决定一次，之后重绘不再改动价格。前 3 格分散 + 第 4 格功能位。</summary>
        private void rollOffers()
        {
            var director = App.Director;
            // 商店用派生种子，避免和发牌/战斗的序列互相干扰；同一种子读档复现同一摊
            int seed = director.ActiveSeed + director.Chapter * 7331 + director.DeckCount * 13;
            var shelf = DeckRules.RollShop(App.Cards, director.Chapter, seed, director.Ban);
            for (int i = 0; i < shelf.Count && offers.Count < 4; i++)
            {
                offers.Add(new Offer
                {
                    Def = shelf[i],
                    Price = DeckRules.PriceOf(shelf[i].Rarity, director.Chapter)
                });
            }

            removePrice = 70 + director.Chapter * 15;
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

                // 价签只用一行文字贴在卡底正下方、与卡面同宽居中，不再画票券小框
                var price = Ui.Label("Price", body,
                    offer.Sold ? "已 售 出" : offer.Price + " 金 币",
                    Theme.H4, offer.Sold ? Theme.TextFaint : Theme.Gold, TextAlignmentOptions.Center);
                price.characterSpacing = 2f;
                Ui.Fixed(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                    new Vector2(left + step * i, cardBottom - PriceGap), new Vector2(cardW, PriceH));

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

        /// <summary>列出整个牌组供挑选，删掉的那张真的从本局消失。摊开真实卡面，全屏不透明底。</summary>
        private void showRemovePicker()
        {
            var overlay = Ui.Solid("RemoveOverlay", Root, Theme.BgDeep, true);
            overlay.rectTransform.SetAsLastSibling();

            HollowUi.PickerHeader(overlay.transform, "移 除 一 张 牌",
                "花 费 " + removePrice + " 金 币", Theme.Gold);

            RectTransform listContent;
            var scroll = Ui.VerticalScroll("List", overlay.transform, out listContent);
            Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(HollowUi.PickerLeft, -152f), new Vector2(HollowUi.PickerWidth, 780f));

            // 同名牌合成一格：展示牌组里已升级最高的那张，角标写持有张数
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

            var samples = new List<CardInstance>();
            var ownedList = new List<int>();
            for (int i = 0; i < ids.Count; i++)
            {
                CardInstance sample = null;
                for (int d = 0; d < App.Director.Deck.Count; d++)
                {
                    var inst = App.Director.Deck[d];
                    if (inst.Def.Id == ids[i] && (sample == null || inst.Level > sample.Level))
                    {
                        sample = inst;
                    }
                }

                if (sample == null)
                {
                    continue;
                }

                samples.Add(sample);
                ownedList.Add(composition[ids[i]]);
            }

            var grid = HollowUi.CardGrid(listContent, samples.Count);
            for (int i = 0; i < samples.Count; i++)
            {
                var sample = samples[i];
                int owned = ownedList[i];
                var view = HollowUi.CardCell(grid, sample, v =>
                {
                    if (!App.Director.RemoveFromDeck(sample.Def.Id))
                    {
                        return;
                    }

                    App.Director.Gold -= removePrice;
                    removeUsed = true;

                    App.Audio.PlaySfx("play_card");
                    App.Toast("移除了《" + sample.Name + "》");
                    Object.Destroy(overlay.gameObject);
                    render();
                });

                if (view != null && owned > 1)
                {
                    HollowUi.CardCellTag(view.Root, "×" + owned, Theme.Paper);
                }
            }

            HollowUi.PadCardGrid(grid, samples.Count);

            var cancel = Ui.GhostButton("Cancel", overlay.transform, "取 消", Theme.H3, () =>
            {
                App.Audio.PlaySfx("ui_back");
                Object.Destroy(overlay.gameObject);
            });
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(HollowUi.PickerLeft, 34f), new Vector2(200f, 62f));
        }
    }
}
