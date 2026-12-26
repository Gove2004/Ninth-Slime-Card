using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 章节遭遇卡屏。每层发三张牌摊在牌桌上选一张，结算完推进下一层。
    ///
    /// 构图左实右悬：左侧竖排的章节信息 + 层号巨字 + 底部账本式三项读数；
    /// 右侧三张海报式卡牌微微扇形摊开（战斗类用绑定敌人的立绘、非战斗用专属插画 + 底部墨黑说明区）。
    /// 没有连线、没有地图，也没有标题下划线和右上角读数条。
    /// </summary>
    public sealed class ChapterScreen : Screen
    {
        private const float CardW = 430f;
        private const float CardH = 596f;
        private const float CardStep = 462f;
        private const float GroupX = 190f;

        private readonly BattleSession rewardFrom;

        /// <param name="rewardSession">战斗胜利后带奖进来，奖励弹层直接盖在本屏上。</param>
        public ChapterScreen(BattleSession rewardSession = null)
        {
            rewardFrom = rewardSession;
        }

        public override string BgKey
        {
            get { return App.Director != null && App.Director.Endless ? "bg_endless" : "bg_map"; }
        }

        protected override void Build()
        {
            App.Audio.PlayMusic("title1");

            var director = App.Director;
            director.EnsureRun();

            if (director.Phase == RunPhase.Victory || director.Phase == RunPhase.Defeat)
            {
                App.Replace(new ResultScreen(director.Phase == RunPhase.Victory, null));
                return;
            }

            // 左侧压暗，让章节块与读数从场景里退到暗部
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.84f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(940f, 1080f));

            BuildRail(director);
            BuildLedger(director);
            BuildCards(director);

            if (rewardFrom != null && director.Phase == RunPhase.Reward)
            {
                new RewardOverlay(rewardFrom, OnRewardComplete).Build(Root);
            }
        }

        // ---------------------------------------------------------------- 左侧：章节与层号

        private void BuildRail(RunDirector director)
        {
            bool endless = director.Endless;

            var chapterTag = Ui.Label("ChapterTag", Root, endless ? "无 限 年" : "第 " + Numeral(director.Chapter) + " 章",
                Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            chapterTag.characterSpacing = 5f;
            Ui.Fixed(chapterTag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(110f, -92f), new Vector2(320f, 32f));

            // Director.ChapterName 带「第 N 章 · 」前缀，上方小签已经报了章号，这里只留章名
            string chapterNameText = director.ChapterName;
            int dot = chapterNameText.IndexOf('·');
            if (dot >= 0)
            {
                chapterNameText = chapterNameText.Substring(dot + 1).Trim();
            }

            var chapterName = Ui.Label("ChapterName", Root, chapterNameText, 60, Theme.Paper,
                TextAlignmentOptions.Left);
            chapterName.characterSpacing = 3f;
            Ui.Fixed(chapterName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -136f), new Vector2(460f, 84f));

            // 层号巨字：淡到只剩版式重量，真正读数在它下面一行
            var giant = Ui.Label("FloorGiant", Root, (director.Floor + 1).ToString("00"),
                176, Theme.WithAlpha(Theme.Paper, 0.15f), TextAlignmentOptions.BottomLeft);
            giant.fontStyle = FontStyles.Bold;
            Ui.Fixed(giant.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(100f, -246f), new Vector2(400f, 190f));

            string floorText = endless
                ? "第 " + (director.Floor + 1) + " 层"
                : "第 " + (director.Floor + 1) + " / " + EnemyRoster.FloorsPerChapter + " 层";
            var floor = Ui.Label("Floor", Root, floorText, Theme.H3, Theme.Accent, TextAlignmentOptions.Left);
            floor.characterSpacing = 3f;
            Ui.Fixed(floor.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(108f, -436f), new Vector2(420f, 48f));

            var rule = Ui.Solid("RailRule", Root, Theme.WithAlpha(Theme.Paper, 0.16f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(108f, -496f), new Vector2(300f, 1f));
        }

        private static string Numeral(int n)
        {
            const string chars = "一二三四五六七八九十";
            int i = Mathf.Clamp(n - 1, 0, chars.Length - 1);
            return chars[i].ToString();
        }

        // ---------------------------------------------------------------- 左下：三项读数

        private void BuildLedger(RunDirector director)
        {
            Stat(0, "生命", director.Hp + " / " + director.HpMax, Theme.Hp);
            Stat(1, "金币", director.Gold.ToString(), Theme.Gold);
            Stat(2, "牌组", director.DeckCount.ToString(), Theme.Accent);

            var abandon = Ui.LinkButton("Abandon", Root, "放 弃 本 局", Theme.Body, ConfirmAbandon);
            Ui.Fixed(abandon.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(98f, 44f), new Vector2(190f, 48f));
        }

        private void Stat(int fromBottom, string label, string value, Color color)
        {
            float y = 120f + fromBottom * 78f;

            var line = Ui.Solid("LedgerLine" + fromBottom, Root, Theme.WithAlpha(Theme.Paper, 0.13f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(108f, y + 70f), new Vector2(300f, 1f));

            var cap = Ui.Label("LedgerCap" + fromBottom, Root, label, Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            cap.characterSpacing = 3f;
            Ui.Fixed(cap.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(108f, y), new Vector2(90f, 40f));

            var val = Ui.Label("LedgerVal" + fromBottom, Root, value, Theme.H3, color,
                TextAlignmentOptions.Left);
            Ui.Fixed(val.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(190f, y - 1f), new Vector2(300f, 44f));
        }

        private void ConfirmAbandon()
        {
            App.Audio.PlaySfx("ui_click");
            App.ShowConfirm("放弃本局？本局的牌组与进度都会清空。", "放 弃", "继 续 冒 险", () =>
            {
                App.Director.AbandonRun();
                App.PersistMeta();
                App.Fade(0f, 1f, Theme.Fast, () =>
                {
                    App.Replace(new HomeScreen());
                    App.Fade(1f, 0f, Theme.Normal, null);
                });
            });
        }

        // ---------------------------------------------------------------- 右侧：三张海报牌

        private void BuildCards(RunDirector director)
        {
            var hand = director.Hand;
            if (hand.Count == 0)
            {
                return;
            }

            // 首领层只有一张：居中放大，独占整屏的注意力。
            bool single = hand.Count == 1;
            float w = single ? 540f : CardW;
            float h = single ? 720f : CardH;

            for (int i = 0; i < hand.Count; i++)
            {
                float x;
                float rot;
                float y;
                if (single)
                {
                    x = GroupX + 80f;
                    rot = 0f;
                    y = -24f;
                }
                else
                {
                    x = GroupX + (i - (hand.Count - 1) * 0.5f) * CardStep;
                    rot = (i - 1) * 3.4f;
                    y = i == 1 ? -34f : -2f;
                }

                Card(hand[i], x, y, rot, w, h, i, single);
            }
        }

        private void Card(EncounterCard card, float x, float y, float rotation, float width, float height, int index, bool single)
        {
            Color accent = KindColor(card.Kind);
            Color ink = Theme.Ink;

            var face = Ui.Ticket("Card" + card.Slot, Root, 18,
                Theme.WithAlpha(Theme.Panel, 0.97f), Theme.WithAlpha(accent, 0.55f), 1, true);
            Ui.Fixed(face.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x, y), new Vector2(width, height));

            // 上半块：海报区。战斗类用该卡绑定的敌人立绘，非战斗类用专属插画铺满；
            // 色块只作衬底，图缺失时回退到墨色大字，绝不出现空白卡。
            float blockH = height * 0.61f;
            var block = Ui.Ticket("Block", face.transform, 12, Theme.WithAlpha(accent, 0.94f),
                Theme.WithAlpha(Theme.Lighten(accent, 0.3f), 0.55f), 1);
            float blockW = width - 16f;
            Ui.Fixed(block.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(blockW, blockH));

            bool hasArt = BuildPosterArt(card, block.transform, blockW, blockH, accent, ink);

            if (!hasArt)
            {
                int glyphSize = single ? 210 : 172;
                var glyph = Ui.Label("Glyph", block.transform, NodeKinds.Glyph(card.Kind), glyphSize,
                    Theme.WithAlpha(ink, 0.9f), TextAlignmentOptions.Center);
                glyph.fontStyle = FontStyles.Bold;
                Ui.Fixed(glyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -4f), new Vector2(blockW - 12f, blockH - 20f));
            }

            // 序号做成左上角深色小角签，压在立绘或插画上始终可读
            var chip = Ui.Solid("IndexChip", block.transform, Theme.WithAlpha(Theme.Ink, 0.78f));
            chip.raycastTarget = false;
            Ui.Fixed(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -14f), new Vector2(84f, 42f));
            var indexLabel = Ui.Label("Index", chip.transform, "0" + (index + 1), Theme.Caption,
                Theme.Paper, TextAlignmentOptions.Center);
            indexLabel.raycastTarget = false;
            indexLabel.characterSpacing = 2f;
            Ui.Fixed(indexLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(4f, 4f), new Vector2(76f, 34f));

            // 下半块：墨黑底 + 类别小签 + 大字标题（战斗写对手名，其余写遭遇名）
            float infoTop = blockH + 26f;
            string kindTag = KindTag(card.Kind);
            var tag = Ui.Label("Tag", face.transform, Spaced(kindTag), Theme.Caption,
                Theme.WithAlpha(accent, 0.92f), TextAlignmentOptions.Left);
            tag.characterSpacing = 5f;
            Ui.Fixed(tag.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(30f, -infoTop), new Vector2(width - 60f, 38f));

            int nameSize = single ? 58 : 50;
            int titleLen = string.IsNullOrEmpty(card.Title) ? 0 : card.Title.Length;
            if (!single)
            {
                // 长卡名收一档字号，保证卡面标题始终一行，不压到底部短杠
                if (titleLen >= 9)
                {
                    nameSize = 34;
                }
                else if (titleLen >= 6)
                {
                    nameSize = 40;
                }
            }

            var name = Ui.Label("Title", face.transform, card.Title, nameSize,
                Theme.Paper, TextAlignmentOptions.TopLeft);
            name.characterSpacing = 2f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(28f, -(infoTop + 44f)), new Vector2(width - 64f, 80f));

            var rule = Ui.Solid("Rule", face.transform, Theme.WithAlpha(accent, 0.9f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0.5f),
                new Vector2(30f, 38f), new Vector2(64f, 4f));

            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;

            int slot = card.Slot;
            btn.onClick.AddListener(() => OnCardClicked(slot));

            face.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);
            face.rectTransform.localScale = Vector3.one * 0.86f;
            Tween.Scale(face.rectTransform, 0.86f, 1f, 0.34f, Easing.OutBack, null, 0.08f * index);
        }

        /// <summary>
        /// 往海报区填图。返回 false 表示没有可用美术，由调用方画回退大字。
        /// 非战斗插画四边内缩留出 10px 色纸边，既避开外层 Ticket 切角，也让插画像装裱海报。
        /// </summary>
        private static bool BuildPosterArt(EncounterCard card, Transform parent,
            float blockW, float blockH, Color accent, Color ink)
        {
            if (card.Kind == NodeKind.Battle || card.Kind == NodeKind.Elite || card.Kind == NodeKind.Boss)
            {
                var def = EnemyRoster.Get(card.EnemyId);
                var portrait = Ui.Panel("EnemyArt", parent, null, Color.white);
                portrait.raycastTarget = false;
                portrait.sprite = ArtLib.Monster(def.Sprite);
                if (portrait.sprite == null)
                {
                    portrait.sprite = SpriteForge.Slime(320, Theme.SeriesColor(def.Accent),
                        Theme.BgDeep, def.Seed, def.IsBoss, SlimeFace.Fierce);
                }
                portrait.preserveAspect = true;
                // 立绘给足海报区高度，四周留少量色纸边，主色衬底衬出粗黑描边
                Ui.Fixed(portrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(blockW - 28f, blockH - 20f));
                return true;
            }

            string key = NodeArtKey(card.Kind);
            Sprite art = ArtLib.Node(key);
            if (art == null)
            {
                return false;
            }

            var poster = Ui.Panel("Poster", parent, art, Color.white);
            poster.raycastTarget = false;
            poster.preserveAspect = true;
            Ui.Fixed(poster.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(blockW - 24f, blockH - 20f));
            return true;
        }

        private static string NodeArtKey(NodeKind kind)
        {
            switch (kind)
            {
                case NodeKind.Event: return "event";
                case NodeKind.Shop: return "shop";
                case NodeKind.Rest: return "rest";
                case NodeKind.Treasure: return "treasure";
                default: return null;
            }
        }

        private static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var sb = new System.Text.StringBuilder(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }

                sb.Append(text[i]);
            }

            return sb.ToString();
        }

        private static string KindTag(NodeKind kind)
        {
            switch (kind)
            {
                case NodeKind.Battle: return "战斗";
                case NodeKind.Elite: return "精英";
                case NodeKind.Boss: return "首领";
                case NodeKind.Event: return "事件";
                default: return "补给";
            }
        }

        private void OnCardClicked(int slot)
        {
            if (!App.Director.ChooseCard(slot))
            {
                return;
            }

            App.Audio.PlaySfx("ui_click");
            App.PersistMeta();
            Route();
        }

        /// <summary>选卡后按阶段决定去哪一屏，和非战斗屏共用同一套过场。</summary>
        private void Route()
        {
            var phase = App.Director.Phase;
            App.Fade(0f, 1f, Theme.Fast, () =>
            {
                switch (phase)
                {
                    case RunPhase.Battle:
                        App.Replace(new BattleScreen());
                        break;
                    case RunPhase.Treasure:
                        App.Replace(new TreasureScreen());
                        break;
                    case RunPhase.Rest:
                        App.Replace(new RestScreen());
                        break;
                    case RunPhase.Shop:
                        App.Replace(new ShopScreen());
                        break;
                    case RunPhase.Event:
                        App.Replace(new EventScreen());
                        break;
                    default:
                        App.Replace(new ChapterScreen());
                        break;
                }

                App.Fade(1f, 0f, Theme.Normal, null);
            });
        }

        private void OnRewardComplete()
        {
            App.Director.Advance();
            App.PersistMeta();
            App.Replace(new ChapterScreen());
        }

        /// <summary>牌面主色：红=战斗/危险、金=收益、绿=恢复、蓝=买卖、紫=奇遇。</summary>
        private static Color KindColor(NodeKind kind)
        {
            switch (kind)
            {
                case NodeKind.Battle: return Theme.Hex("#D65A45");
                case NodeKind.Elite: return Theme.Hex("#B84A3E");
                case NodeKind.Boss: return Theme.Hex("#AE3A32");
                case NodeKind.Treasure: return Theme.Hex("#E2B04A");
                case NodeKind.Rest: return Theme.Hex("#58D688");
                case NodeKind.Shop: return Theme.Hex("#4E9BD6");
                case NodeKind.Event: return Theme.Hex("#8E78D8");
                default: return Theme.TextFaint;
            }
        }
    }
}
