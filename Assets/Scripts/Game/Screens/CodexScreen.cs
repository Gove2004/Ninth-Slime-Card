using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>档案屏：卡牌图鉴（按系列分组）+ 机制说明 + 成就档案（用奖杯兑换）。</summary>
    public sealed class CodexScreen : Screen
    {
        public enum Tab
        {
            Cards = 0,
            Mechanics = 1,
            Achievements = 2
        }

        private readonly Tab initialTab;
        private RectTransform body;

        public CodexScreen(Tab tab)
        {
            initialTab = tab;
        }

        protected override void Build()
        {
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.84f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(900f, 1080f));

            var title = Ui.Label("Title", Root, Ui.Vert("档案室"), 48, Theme.Paper, TextAlignmentOptions.Top);
            title.lineSpacing = -10f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(84f, -108f), new Vector2(72f, 240f));

            var bar = Ui.Solid("TitleBar", Root, Theme.Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(152f, -120f), new Vector2(5f, 96f));

            var back = Ui.LinkButton("Back", Root, "返 回", Theme.Body, () => App.Pop());
            Ui.Fixed(back.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-68f, -48f), new Vector2(160f, 56f));

            body = Ui.Node("Body", Root);
            Ui.Stretch(body, 196f, 44f, 56f, 28f);
            Show(initialTab);
        }

        private void Show(Tab tab)
        {
            Ui.ClearChildren(body);

            BuildTabs(tab);

            var content = Ui.Node("Content", body);
            Ui.Stretch(content, 0f, 70f, 0f, 0f);

            if (tab == Tab.Cards)
            {
                BuildCards(content);
            }
            else if (tab == Tab.Mechanics)
            {
                BuildMechanics(content);
            }
            else
            {
                BuildAchievements(content);
            }
        }

        // ---------------------------------------------------------------- 页签

        private void BuildTabs(Tab active)
        {
            int totalAchievements = App.Achievements != null ? App.Achievements.All.Count : 0;

            // 图鉴只统计可获取的 126 张（14 系列 ×9）；衍生诅咒「咒印」不计入收藏
            int totalCards = 0;
            int foundCards = 0;
            for (int i = 0; i < App.Cards.All.Count; i++)
            {
                var def = App.Cards.All[i];
                if (def.Kind == CardKind.Curse)
                {
                    continue;
                }

                totalCards++;
                if (App.Meta.DiscoveredCards.Contains(def.Id))
                {
                    foundCards++;
                }
            }

            TabButton("TabCards", 0f, 330f, active == Tab.Cards,
                "卡 牌 图 鉴  " + foundCards + " / " + totalCards,
                () => Show(Tab.Cards));

            TabButton("TabMech", 342f, 240f, active == Tab.Mechanics,
                "机 制 说 明", () => Show(Tab.Mechanics));

            TabButton("TabAchi", 594f, 330f, active == Tab.Achievements,
                "成 就 档 案  " + App.Meta.Unlocked.Count + " / " + totalAchievements,
                () => Show(Tab.Achievements));
        }

        private void TabButton(string name, float x, float width, bool active, string caption, System.Action onClick)
        {
            var face = Ui.Ticket(name, body, 10,
                active ? Theme.Paper : Theme.WithAlpha(Theme.Ink, 0.5f),
                active ? Theme.Paper : Theme.WithAlpha(Theme.Paper, 0.22f), 1, true);
            Ui.Fixed(face.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -4f), new Vector2(width, 54f));

            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                App.Audio.PlaySfx("ui_click");
                onClick();
            });

            var label = Ui.Label("Caption", face.transform, caption, Theme.Body,
                active ? Theme.Ink : Theme.TextDim, TextAlignmentOptions.Center);
            label.characterSpacing = 2f;
            label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            Ui.Stretch(label.rectTransform, 6f, 0f, 6f, 0f);
        }

        // ---------------------------------------------------------------- 图鉴

        private void BuildCards(RectTransform parent)
        {
            var content = MakeScroll(parent, 8f);

            for (int s = 0; s < Series.All.Length; s++)
            {
                var series = Series.All[s];
                var list = App.Cards.OfSeries(series);
                list.RemoveAll(def => def.Kind == CardKind.Curse);
                if (list.Count == 0)
                {
                    continue;
                }

                BuildSeriesHeader(content, series, list);
                BuildSeriesGrid(content, list);
            }

            Ui.Node("Filler", content);
        }

        private void BuildSeriesHeader(RectTransform parent, CardSeries series, List<CardDef> list)
        {
            Color color = Theme.SeriesColor(series);

            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (App.Meta.DiscoveredCards.Contains(list[i].Id))
                {
                    shown++;
                }
            }

            var header = Ui.Ticket("SeriesHeader", parent, 10,
                Theme.WithAlpha(Theme.Darken(color, 0.78f), 0.95f), Theme.WithAlpha(color, 0.6f), 1);
            Ui.FixedSize(header.gameObject, 1660f, 64f);

            var glyph = Ui.Panel("Glyph", header.transform, SpriteForge.SeriesGlyph(96, Theme.Lighten(color, 0.2f), series), Color.white);
            Ui.Fixed(glyph.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(36f, 36f));

            var name = Ui.Label("Name", header.transform, Series.DisplayName(series), Theme.H3,
                Theme.Lighten(color, 0.4f), TextAlignmentOptions.Left);
            name.characterSpacing = 2f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(220f, 40f));

            var count = Ui.Label("Count", header.transform, "已 发 现 " + shown + " / " + list.Count, Theme.Body,
                shown == list.Count ? Theme.Lighten(color, 0.25f) : Theme.TextDim, TextAlignmentOptions.Right);
            Ui.Fixed(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(280f, 34f));
        }

        // 图鉴格子按战斗里那张牌的实际尺寸放大到整格，保证卡面文字在手机横屏可读。
        private const int Columns = 5;
        private const float CellW = 320f;
        private const float CellH = 462f;
        private const float CellGap = 16f;

        /// <summary>卡面从常量尺寸放大到格宽所需的倍数。</summary>
        private const float CardScale = CellW / CardView.W;

        private void BuildSeriesGrid(RectTransform parent, List<CardDef> list)
        {
            int rows = (list.Count + Columns - 1) / Columns;

            var gridNode = Ui.Node("Grid", parent);
            var grid = Ui.Grid(gridNode, new Vector2(CellW, CellH), new Vector2(CellGap, CellGap), Columns);
            grid.padding = new RectOffset(0, 0, 0, 0);

            // 滚动区的竖向布局会把子节点拉满可用宽度，比 5 列的总宽更宽；
            // 不居中的话整排卡面会贴着左边缘，右边空出一大块。
            grid.childAlignment = TextAnchor.MiddleCenter;

            for (int i = 0; i < list.Count; i++)
            {
                BuildCardTile(gridNode, list[i]);
            }

            // 补齐空位，保证下一段从新的一行开始
            int pad = rows * Columns - list.Count;
            for (int i = 0; i < pad; i++)
            {
                Ui.Node("Pad", gridNode);
            }

            Ui.FixedSize(gridNode.gameObject, Columns * CellW + (Columns - 1) * CellGap,
                rows * CellH + (rows - 1) * CellGap);
        }

        private void BuildCardTile(RectTransform parent, CardDef def)
        {
            // 格子是空壳：GridLayoutGroup 会把直接子节点的尺寸改写成格宽格高，
            // 卡面必须挂在这层壳里，否则 216×312 会被撑成 320×462 再放大 1.48 倍，
            // 叠到隔壁格子上去。
            var cell = Ui.Node("Cell" + def.Id, parent);

            if (!App.Meta.DiscoveredCards.Contains(def.Id))
            {
                BuildUnknownTile(cell, def);
                return;
            }

            var view = CardView.Create(cell, def, v =>
            {
                App.Audio.PlaySfx("ui_click");
                ShowCardDetail(def);
            });

            if (view == null || view.Root == null)
            {
                return;
            }

            // 只放大不动 RectTransform：卡面子元素全按 216×312 的坐标系摆放，
            // 拉伸父节点不会带动字号，卡名会缩成蚂蚁。
            view.Root.localScale = Vector3.one * CardScale;
        }

        /// <summary>未发现的牌只画一张卡背：给系列色和体积，内容一概不给。</summary>
        private void BuildUnknownTile(RectTransform cell, CardDef def)
        {
            Color color = Theme.SeriesColor(def.Series);

            var back = Ui.Ticket("Back", cell, 14,
                Theme.WithAlpha(Theme.PanelSunken, 1f), Theme.WithAlpha(color, 0.24f), 1);
            Ui.Stretch(back.rectTransform, 6f, 6f, 6f, 6f);

            // 中央用系列纹章而不是问号：纹章是程序化图形，不依赖字体里有没有那个字。
            var glyph = Ui.Panel("Glyph", back.transform,
                SpriteForge.SeriesGlyph(256, Theme.WithAlpha(color, 0.34f), def.Series), Color.white);
            Ui.Fixed(glyph.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 18f), new Vector2(176f, 176f));

            var tip = Ui.Label("Tip", back.transform, "未 解 锁", Theme.Body, Theme.TextFaint,
                TextAlignmentOptions.Center);
            tip.characterSpacing = 4f;
            Ui.Fixed(tip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 58f), new Vector2(240f, 34f));
        }

        /// <summary>仅供开发面板调用：直接弹出某张牌的详情，用于核对说明排版。</summary>
        public void ShowDetail(CardDef def)
        {
            ShowCardDetail(def);
        }

        private void ShowCardDetail(CardDef def)
        {
            var overlay = Ui.Solid("CardOverlay", Root, new Color(0.02f, 0.03f, 0.04f, 0.86f), true);
            overlay.rectTransform.SetAsLastSibling();
            overlay.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(overlay.gameObject));

            Color color = Theme.SeriesColor(def.Series);

            var panel = Ui.Ticket("CardPanel", overlay.transform, 18,
                Theme.WithAlpha(Theme.Panel, 0.99f), Theme.WithAlpha(Theme.Paper, 0.2f), 1, true);
            Ui.Fixed(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1080f, 760f));
            Tween.PopIn(panel.rectTransform, 0f, 0.9f);

            // 点面板本身不该关闭，否则看说明时误触就没了
            panel.gameObject.AddComponent<Button>().onClick.AddListener(() => { });

            var stripe = Ui.Solid("Stripe", panel.transform, color);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(12f, 16f), new Vector2(5f, -32f));

            var title = Ui.Label("Title", panel.transform, def.Name, Theme.H2, Theme.Paper, TextAlignmentOptions.Left);
            title.characterSpacing = 2f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -34f), new Vector2(600f, 50f));

            string meta = Series.DisplayName(def.Series) + " · " + KindName(def.Kind) + " · " + def.Cost + " 费";
            var metaLabel = Ui.Label("Meta", panel.transform, meta, Theme.Body,
                Theme.Lighten(color, 0.3f), TextAlignmentOptions.Right);
            Ui.Fixed(metaLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(420f, 34f));

            // 当前效果
            var bodyBox = Ui.Ticket("Body", panel.transform, 10,
                Theme.PanelSunken, Theme.WithAlpha(Theme.Paper, 0.1f), 1);
            Ui.Fixed(bodyBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -104f), new Vector2(1000f, 130f));

            var bodyText = Ui.Label("BodyText", bodyBox.transform, def.Text(0), Theme.Body,
                Theme.Paper, TextAlignmentOptions.TopLeft);
            bodyText.margin = new Vector4(24f, 18f, 24f, 14f);
            Ui.Stretch(bodyText.rectTransform, 0f, 0f, 0f, 0f);

            // 升级预览：高度按实际行数算（长说明会折两行，写死 52 会裁字）
            string upText = def.Text(1);
            string upCaption = upText == def.Text(0)
                ? "升级：费用 " + def.Cost + " → " + Mathf.Max(0, def.Cost - 1)
                : "升级后：" + upText;

            var up = Ui.Label("Upgrade", panel.transform, upCaption, Theme.Body,
                Theme.Gold, TextAlignmentOptions.TopLeft);
            up.margin = new Vector4(4f, 0f, 4f, 0f);
            float upH = Mathf.Max(Ui.MeasureTextHeight(upCaption, 992f, Theme.Body) + 6f, 38f);
            float upTop = -246f;
            Ui.Fixed(up.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, upTop), new Vector2(1000f, upH));

            // 相关机制标题：贴在升级预览之下，不再和滚动区之间留大空洞
            float mechTop = upTop - upH - 18f;
            var entries = Glossary.Match(def.Raw);
            if (entries.Count > 0)
            {
                var mechTitle = Ui.Label("MechTitle", panel.transform, "相 关 机 制", Theme.Caption,
                    Theme.TextFaint, TextAlignmentOptions.Left);
                mechTitle.characterSpacing = 4f;
                Ui.Fixed(mechTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, mechTop), new Vector2(1000f, 30f));
            }

            if (entries.Count > 0)
            {
                // 滚动区高度 = 从标题下沿到「关闭」按钮上方（底距 96）之间的全部空间
                float scrollH = 760f + mechTop - 30f - 18f - 96f;
                RectTransform listContent;
                var scroll = Ui.VerticalScroll("MechList", panel.transform, out listContent);
                Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                    new Vector2(0f, 96f), new Vector2(1000f, scrollH));

                for (int i = 0; i < entries.Count; i++)
                {
                    BuildMechanicRow(listContent, entries[i], false);
                }
            }

            var close = Ui.GhostButton("Close", panel.transform, "关 闭", Theme.Body,
                () => Object.Destroy(overlay.gameObject));
            Ui.Fixed(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(240f, 56f));
        }

        private static string KindName(CardKind kind)
        {
            switch (kind)
            {
                case CardKind.Attack: return "攻击";
                case CardKind.Skill: return "技能";
                case CardKind.Spell: return "咒文";
                case CardKind.Power: return "能力";
                case CardKind.Curse: return "诅咒";
                default: return string.Empty;
            }
        }

        // ---------------------------------------------------------------- 机制说明

        private void BuildMechanics(RectTransform parent)
        {
            var content = MakeScroll(parent, 10f);

            var groups = new[]
            {
                GlossaryGroup.Rule, GlossaryGroup.Buff, GlossaryGroup.Debuff, GlossaryGroup.Payoff
            };

            for (int g = 0; g < groups.Length; g++)
            {
                var entries = Glossary.OfGroup(groups[g]);
                if (entries.Count == 0)
                {
                    continue;
                }

                BuildMechanicHeader(content, groups[g]);
                for (int i = 0; i < entries.Count; i++)
                {
                    BuildMechanicRow(content, entries[i], true);
                }
            }

            Ui.Node("Filler", content);
        }

        private void BuildMechanicHeader(RectTransform parent, GlossaryGroup group)
        {
            Color accent = group == GlossaryGroup.Debuff ? Theme.Danger
                : group == GlossaryGroup.Payoff ? Theme.Gold
                : group == GlossaryGroup.Buff ? Theme.Accent
                : Theme.Mana;

            var header = Ui.Ticket("MechGroup", parent, 10,
                Theme.WithAlpha(Theme.Darken(accent, 0.78f), 0.95f), Theme.WithAlpha(accent, 0.55f), 1);
            Ui.FixedSize(header.gameObject, 1600f, 56f);

            var bar = Ui.Solid("Bar", header.transform, accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(6f, 32f));

            var name = Ui.Label("Name", header.transform, Glossary.GroupName(group), Theme.H4,
                Theme.Lighten(accent, 0.4f), TextAlignmentOptions.Left);
            name.characterSpacing = 3f;
            name.margin = new Vector4(34f, 0f, 0f, 0f);
            Ui.Stretch(name.rectTransform, 0f, 0f, 0f, 0f);
        }

        /// <summary>一条机制词条。图鉴里是可读的整行；卡牌详情里是紧凑行。</summary>
        private void BuildMechanicRow(RectTransform parent, GlossaryEntry entry, bool full)
        {
            Color accent = entry.Group == GlossaryGroup.Debuff ? Theme.Danger
                : entry.Group == GlossaryGroup.Payoff ? Theme.Gold
                : entry.Group == GlossaryGroup.Buff ? Theme.Accent
                : Theme.Mana;

            float width = full ? 1600f : 976f;

            // 说明长短差别很大（一句到三句），行高与文本区都跟着内容走，
            // 否则短词条下方留一片空白、长词条被裁掉尾巴。
            float textWidth = width - 48f;
            float height = Ui.MeasureTextHeight(entry.Text, textWidth, Theme.Caption) + 56f;

            var row = Ui.Ticket("Mech" + entry.Key, parent, 10,
                Theme.WithAlpha(Theme.PanelSunken, 1f), Theme.WithAlpha(accent, 0.32f), 1);
            Ui.FixedSize(row.gameObject, width, height);

            var stripe = Ui.Solid("Stripe", row.transform, Theme.WithAlpha(accent, 0.9f));
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(5f, height - 8f));

            var name = Ui.Label("Name", row.transform, entry.Name, Theme.H4,
                Theme.Lighten(accent, 0.4f), TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -12f), new Vector2(260f, 30f));

            // 玩家卡池里没有这几个状态，混在增益列表里会让人白找一轮。
            // 靠右对齐：词条名长短不一，跟着名字排会忽左忽右。
            if (entry.EnemyOnly)
            {
                var badge = Ui.Ticket("EnemyOnly", row.transform, 4,
                    Theme.WithAlpha(Theme.Danger, 0.16f), Theme.WithAlpha(Theme.Danger, 0.6f), 1);
                Ui.Fixed(badge.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-24f, -14f), new Vector2(112f, 28f));

                var badgeText = Ui.Label("T", badge.transform, "敌 方 专 用", Theme.Caption,
                    Theme.Danger, TextAlignmentOptions.Center);
                Ui.Stretch(badgeText.rectTransform, 2f, 1f, 2f, 1f);
            }

            // 宽度必须显式算出来：行是固定宽度的，用负 sizeDelta 配错 pivot 会让
            // 文本区宽度变成负数，TMP 会把每个字单独折成一行。
            var text = Ui.Label("Text", row.transform, entry.Text, Theme.Caption,
                Theme.TextDim, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -44f), new Vector2(textWidth, height - 50f));

            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        // ---------------------------------------------------------------- 成就

        private void BuildAchievements(RectTransform parent)
        {
            var content = MakeScroll(parent, 10f);

            var head = Ui.Label("TrophyLine", content,
                "当 前 奖 杯  " + App.Meta.Trophy + "　·　数 字 类 成 就 需 要 先 达 成 进 度 ，再 花 奖 杯 兑 换",
                Theme.Caption, Theme.Gold, TextAlignmentOptions.Left);
            head.characterSpacing = 2f;
            Ui.FixedSize(head.gameObject, 1600f, 40f);

            var list = App.Achievements != null ? App.Achievements.All : null;
            if (list == null || list.Count == 0)
            {
                var empty = Ui.Label("Empty", content, "成就表未加载", Theme.Body, Theme.TextFaint, TextAlignmentOptions.Left);
                Ui.FixedSize(empty.gameObject, 1600f, 60f);
                return;
            }

            for (int i = 0; i < list.Count; i++)
            {
                BuildAchievementRow(content, list[i]);
            }

            Ui.Node("Filler", content);
        }

        private void BuildAchievementRow(RectTransform parent, AchievementDef def)
        {
            bool unlocked = App.Meta.IsUnlocked(def.Id);
            bool ready = App.Director.MeetsRequirement(def);
            long progress = App.Director.Progress(def);
            bool canBuy = !unlocked && ready && App.Meta.Trophy >= def.TrophyCost;

            // 隐藏成就达成之前只占一行：名字和条件都不给，
            // 否则「隐藏」这一点在界面上完全体现不出来。
            bool secret = def.Hidden && !ready && !unlocked;

            Color accent = unlocked ? Theme.Accent : (ready ? Theme.Gold : Theme.Border);

            var row = Ui.Ticket("Row", parent, 10,
                unlocked ? Theme.WithAlpha(Theme.PanelRaised, 1f) : Theme.WithAlpha(Theme.PanelSunken, 1f),
                Theme.WithAlpha(accent, unlocked ? 0.6f : 0.35f), 1);
            Ui.FixedSize(row.gameObject, 1600f, 92f);

            var stripe = Ui.Solid("Stripe", row.transform, accent);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f));

            var badge = Ui.Panel("Badge", row.transform,
                SpriteForge.Circle(72, unlocked ? Theme.AccentDeep : Theme.PanelRaised,
                    unlocked ? Theme.Accent : Theme.Border, 2), Color.white);
            Ui.Fixed(badge.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(52f, 52f));

            // 用 √ 而不是 ✓：Alibaba PuHuiTi 本身没有 U+2713 字形（✓ 会渲染成方框），√ 是它自带的对勾符号。
            var mark = Ui.Label("Mark", badge.transform, unlocked ? "√" : (secret ? "？" : def.Order.ToString()), Theme.H4,
                unlocked ? Theme.Paper : Theme.TextFaint, TextAlignmentOptions.Center);
            Ui.Stretch(mark.rectTransform, 0f, 0f, 0f, 0f);

            var name = Ui.Label("Name", row.transform, secret ? "？？？" : def.Name, Theme.H4,
                unlocked ? Theme.Paper : (ready ? Theme.Gold : Theme.TextDim), TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, 20f), new Vector2(560f, 32f));

            // 一行只讲一件事：左边讲条件，右边给状态。
            // 条件句里的门槛数字来自成就表，后面只补当前读数，不重复写一遍门槛。
            string detail = secret
                ? "隐藏成就 · 达成后揭晓"
                : def.IsCounter
                    ? def.Text + "  ·  已达 " + Format(progress)
                    : def.Text;

            var text = Ui.Label("Text", row.transform, detail, Theme.Caption,
                unlocked ? Theme.TextDim : Theme.TextFaint, TextAlignmentOptions.Left);
            Ui.Fixed(text.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(96f, -20f), new Vector2(980f, 28f));

            if (unlocked)
            {
                var tag = Ui.Ticket("Tag", row.transform, 6,
                    Theme.WithAlpha(Theme.AccentDeep, 0.35f), Theme.WithAlpha(Theme.Accent, 0.7f), 1);
                Ui.Fixed(tag.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(180f, 46f));

                var tagText = Ui.Label("TagText", tag.transform, "已 达 成", Theme.Caption, Theme.Accent, TextAlignmentOptions.Center);
                Ui.Stretch(tagText.rectTransform, 0f, 0f, 0f, 0f);
                return;
            }

            if (!ready)
            {
                // 未达成不给标签。三十多行都挂一块「未达成」只是噪音：
                // 名字与读数都已经是暗色，右边空着本身就说明还没到。
                return;
            }

            var btn = Ui.TextButton("Buy", row.transform, "兑 换 · " + def.TrophyCost + " 奖 杯", Theme.Caption,
                canBuy ? Theme.Paper : Theme.Panel, canBuy ? Theme.Ink : Theme.TextFaint,
                () => Purchase(def));
            btn.interactable = canBuy;
            Ui.Fixed(btn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(250f, 54f));
        }

        /// <summary>千分位整数：成就表里的门槛、行内的读数用同一套写法。</summary>
        private static string Format(long value)
        {
            return value.ToString("N0");
        }

        private void Purchase(AchievementDef def)
        {
            string message;
            if (!App.Director.TryPurchase(def, out message))
            {
                App.Toast(message);
                App.Audio.PlaySfx("ui_click");
                return;
            }

            App.Audio.PlaySfx("reward");
            App.ReportAchievement(def);
            Show(Tab.Achievements);
        }

        // ---------------------------------------------------------------- 通用

        private static RectTransform MakeScroll(RectTransform parent, float spacing)
        {
            var viewport = Ui.Node("Viewport", parent);
            var img = viewport.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.004f);
            img.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Ui.Node("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = new RectOffset(0, 0, 0, 0);
            // 必须让布局组接管宽高，否则 LayoutElement 的尺寸不会被套用，
            // 所有区块的高度都会是 0 而叠在同一位置。
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;

            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 46f;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            return content;
        }
    }
}
