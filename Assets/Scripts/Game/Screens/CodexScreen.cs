using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>档案屏：卡牌图鉴（按系列分组，可折叠）+ 敌人图鉴 + 机制说明 + 成就档案（用奖杯兑换）。</summary>
    public sealed class CodexScreen : Screen
    {
        public enum Tab
        {
            Cards = 0,
            Enemies = 1,
            Mechanics = 2,
            Achievements = 3
        }

        private readonly Tab initialTab;
        private RectTransform body;

        // 折叠状态跨页签切换保留；每次重建卡片页时只重新填下面这两张映射。
        private readonly HashSet<CardSeries> collapsed = new HashSet<CardSeries>();
        private readonly Dictionary<CardSeries, RectTransform> seriesGrids = new Dictionary<CardSeries, RectTransform>();
        private readonly Dictionary<CardSeries, TextMeshProUGUI> seriesToggles = new Dictionary<CardSeries, TextMeshProUGUI>();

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
            title.textWrappingMode = TextWrappingModes.NoWrap;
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
            Ui.Stretch(content, 0f, 82f, 0f, 8f);

            if (tab == Tab.Cards)
            {
                BuildCards(content);
            }
            else if (tab == Tab.Enemies)
            {
                BuildEnemies(content);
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

            int totalEnemies = 0;
            int foundEnemies = 0;
            var enemies = EnemyRoster.All;
            for (int i = 0; i < enemies.Count; i++)
            {
                totalEnemies++;
                if (App.Meta.DiscoveredEnemies.Contains(enemies[i].Id))
                {
                    foundEnemies++;
                }
            }

            TabButton("TabCards", 0f, 360f, active == Tab.Cards,
                "卡牌图鉴 " + foundCards + " / " + totalCards,
                () => Show(Tab.Cards));

            TabButton("TabEnemies", 376f, 360f, active == Tab.Enemies,
                "敌人图鉴 " + foundEnemies + " / " + totalEnemies,
                () => Show(Tab.Enemies));

            TabButton("TabMech", 752f, 220f, active == Tab.Mechanics,
                "机 制 说 明", () => Show(Tab.Mechanics));

            TabButton("TabAchi", 988f, 360f, active == Tab.Achievements,
                "成就档案 " + App.Meta.Unlocked.Count + " / " + totalAchievements,
                () => Show(Tab.Achievements));

            var rule = Ui.Solid("TabRule", body, Theme.WithAlpha(Theme.Paper, 0.14f));
            rule.raycastTarget = false;
            var rr = rule.rectTransform;
            rr.anchorMin = new Vector2(0f, 1f);
            rr.anchorMax = new Vector2(1f, 1f);
            rr.pivot = new Vector2(0f, 1f);
            rr.offsetMin = new Vector2(0f, -64f);
            rr.offsetMax = new Vector2(0f, -62.5f);
        }

        /// <summary>页签就是一行文字：选中页左缘朱红短杠 + 纸白粗体，未选中压暗；不做票券底板。</summary>
        private void TabButton(string name, float x, float width, bool active, string caption, System.Action onClick)
        {
            const float tabH = 56f;
            var tab = Ui.Node(name, body);
            Ui.Fixed(tab, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(width, tabH));

            if (active)
            {
                var mark = Ui.Solid("Mark", tab, Theme.Seal);
                mark.raycastTarget = false;
                Ui.Fixed(mark.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(5f, 28f));
            }

            var label = Ui.Label("Caption", tab, caption, Theme.Body,
                active ? Theme.Paper : Theme.WithAlpha(Theme.Paper, 0.52f), TextAlignmentOptions.Left);
            label.characterSpacing = 1f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(18f, 0f), new Vector2(width - 18f, 44f));

            HollowUi.RowHit(tab, onClick, onHover: on =>
            {
                label.color = active ? Theme.Paper : Theme.WithAlpha(Theme.Paper, on ? 0.88f : 0.52f);
            });
        }

        // ---------------------------------------------------------------- 图鉴

        private void BuildCards(RectTransform parent)
        {
            seriesGrids.Clear();
            seriesToggles.Clear();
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
                RectTransform grid = BuildSeriesGrid(content, list);
                seriesGrids[series] = grid;
                grid.gameObject.SetActive(!collapsed.Contains(series));
            }

            Ui.Node("Filler", content);
        }

        private void BuildSeriesHeader(RectTransform parent, CardSeries series, List<CardDef> list)
        {
            Color color = Theme.SeriesColor(series);
            bool isCollapsed = collapsed.Contains(series);

            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (App.Meta.DiscoveredCards.Contains(list[i].Id))
                {
                    shown++;
                }
            }

            var header = Ui.Flat("SeriesHeader", parent,
                Theme.WithAlpha(Theme.Darken(color, 0.78f), 0.95f), Theme.WithAlpha(color, 0.6f), 1, true);
            Ui.FixedSize(header.gameObject, 1664f, 64f);

            // 整条标题就是折叠开关：系列多、牌多时先收起来再找想看的那个系列。
            var btn = header.gameObject.AddComponent<Button>();
            btn.targetGraphic = header;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() => ToggleSeries(series));

            var glyph = Ui.Panel("Glyph", header.transform, SpriteForge.SeriesGlyph(96, Theme.Lighten(color, 0.2f), series), Color.white);
            Ui.Fixed(glyph.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(36f, 36f));

            var name = Ui.Label("Name", header.transform, Series.DisplayName(series), Theme.H3,
                Theme.Lighten(color, 0.4f), TextAlignmentOptions.Left);
            name.characterSpacing = 2f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(76f, 0f), new Vector2(220f, 40f));

            var count = Ui.Label("Count", header.transform, "已 发 现 " + shown + " / " + list.Count, Theme.Body,
                shown == list.Count ? Theme.Lighten(color, 0.25f) : Theme.TextDim, TextAlignmentOptions.Right);
            Ui.Fixed(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-152f, 0f), new Vector2(300f, 34f));

            var toggle = Ui.Flat("Toggle", header.transform,
                Theme.WithAlpha(color, isCollapsed ? 0.30f : 0.14f),
                Theme.WithAlpha(color, isCollapsed ? 0.9f : 0.6f), 1);
            Ui.Fixed(toggle.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(112f, 40f));

            var toggleText = Ui.Label("ToggleText", toggle.transform, isCollapsed ? "展 开" : "收 起", Theme.Caption,
                Theme.Lighten(color, 0.35f), TextAlignmentOptions.Center);
            toggleText.characterSpacing = 2f;
            Ui.Stretch(toggleText.rectTransform, 4f, 0f, 4f, 0f);
            seriesToggles[series] = toggleText;
        }

        private void ToggleSeries(CardSeries series)
        {
            App.Audio.PlaySfx("ui_click");

            bool isCollapsed;
            if (collapsed.Contains(series))
            {
                collapsed.Remove(series);
                isCollapsed = false;
            }
            else
            {
                collapsed.Add(series);
                isCollapsed = true;
            }

            RectTransform grid;
            if (seriesGrids.TryGetValue(series, out grid) && grid != null)
            {
                // 直接开关整块网格：滚动区是竖向布局，隐藏后自动收掉占位，其他系列不会留空洞。
                grid.gameObject.SetActive(!isCollapsed);
            }

            TextMeshProUGUI label;
            if (seriesToggles.TryGetValue(series, out label) && label != null)
            {
                label.text = isCollapsed ? "展 开" : "收 起";
            }
        }

        // 图鉴格子按战斗里那张牌的实际尺寸放大到整格，保证卡面文字在手机横屏可读。
        private const int Columns = 5;
        private const float CellW = 320f;
        private const float CellH = 462f;
        private const float CellGap = 16f;

        /// <summary>卡面从常量尺寸放大到格宽所需的倍数。</summary>
        private const float CardScale = CellW / CardView.W;

        private RectTransform BuildSeriesGrid(RectTransform parent, List<CardDef> list)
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
            return gridNode;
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

            var panel = Ui.Flat("CardPanel", overlay.transform,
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
            var bodyBox = Ui.Flat("Body", panel.transform,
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

        // ---------------------------------------------------------------- 敌人图鉴

        /// <summary>数据上归第四章，但只在节日内容与无限年轮换中出现的敌人，单独成节。</summary>
        private static readonly string[] FestivalEnemyIds =
        {
            "c4_firecracker", "c4_lantern", "elite_nian_painting", "elite_snow_beast", "boss_nian", "boss_slime_nine"
        };

        private void BuildEnemies(RectTransform parent)
        {
            var content = MakeScroll(parent, 10f);
            var all = EnemyRoster.All;

            BuildEnemySection(content, EnemyRoster.ChapterNames[0], Theme.Accent, CollectEnemies(all, 1));
            BuildEnemySection(content, EnemyRoster.ChapterNames[1], Theme.SeriesArcane, CollectEnemies(all, 2));
            BuildEnemySection(content, EnemyRoster.ChapterNames[2], Theme.SeriesBlade, CollectEnemies(all, 3));
            BuildEnemySection(content, EnemyRoster.ChapterNames[3], Theme.SeriesDark, CollectEnemies(all, 4));
            BuildEnemySection(content, "新春 · 一周年特别篇", Theme.SeriesSpring, CollectSpecialEnemies(all));
            BuildEnemySection(content, "异闻首领", Theme.Gold, CollectHiddenEnemies(all));

            Ui.Node("Filler", content);
        }

        private static bool IsFestivalEnemy(string id)
        {
            for (int i = 0; i < FestivalEnemyIds.Length; i++)
            {
                if (string.Equals(FestivalEnemyIds[i], id, System.StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static List<EnemyDef> CollectEnemies(IReadOnlyList<EnemyDef> all, int chapter)
        {
            var list = new List<EnemyDef>();
            for (int i = 0; i < all.Count; i++)
            {
                var e = all[i];
                if (e.Chapter != chapter || EnemyRoster.IsHiddenBoss(e.Id) || IsFestivalEnemy(e.Id))
                {
                    continue;
                }

                list.Add(e);
            }

            return list;
        }

        private static List<EnemyDef> CollectSpecialEnemies(IReadOnlyList<EnemyDef> all)
        {
            var list = new List<EnemyDef>();
            for (int i = 0; i < FestivalEnemyIds.Length; i++)
            {
                for (int j = 0; j < all.Count; j++)
                {
                    if (all[j].Id == FestivalEnemyIds[i])
                    {
                        list.Add(all[j]);
                        break;
                    }
                }
            }

            return list;
        }

        private static List<EnemyDef> CollectHiddenEnemies(IReadOnlyList<EnemyDef> all)
        {
            var list = new List<EnemyDef>();
            for (int i = 0; i < all.Count; i++)
            {
                if (EnemyRoster.IsHiddenBoss(all[i].Id))
                {
                    list.Add(all[i]);
                }
            }

            return list;
        }

        private static string RoleName(EnemyDef def)
        {
            if (EnemyRoster.IsHiddenBoss(def.Id)) return "异闻";
            if (def.IsBoss) return "首领";
            if (def.IsElite) return "精英";
            return "普通";
        }

        private static Color RoleColor(EnemyDef def)
        {
            if (EnemyRoster.IsHiddenBoss(def.Id)) return Theme.Gold;
            if (def.IsBoss) return Theme.Danger;
            if (def.IsElite) return Theme.Gold;
            return Theme.TextFaint;
        }

        private void BuildEnemySection(RectTransform parent, string caption, Color accent, List<EnemyDef> list)
        {
            if (list.Count == 0)
            {
                return;
            }

            int shown = 0;
            for (int i = 0; i < list.Count; i++)
            {
                if (App.Meta.DiscoveredEnemies.Contains(list[i].Id))
                {
                    shown++;
                }
            }

            var header = Ui.Flat("EnemySection", parent,
                Theme.WithAlpha(Theme.Darken(accent, 0.78f), 0.95f), Theme.WithAlpha(accent, 0.55f), 1);
            Ui.FixedSize(header.gameObject, 1664f, 64f);

            var bar = Ui.Solid("Bar", header.transform, accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(5f, 34f));

            var name = Ui.Label("Name", header.transform, caption, Theme.H3, Theme.Lighten(accent, 0.4f), TextAlignmentOptions.Left);
            name.characterSpacing = 2f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(900f, 40f));

            var count = Ui.Label("Count", header.transform, "已 遭 遇 " + shown + " / " + list.Count, Theme.Body,
                shown == list.Count ? Theme.Lighten(accent, 0.25f) : Theme.TextDim, TextAlignmentOptions.Right);
            Ui.Fixed(count.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-26f, 0f), new Vector2(300f, 34f));

            for (int i = 0; i < list.Count; i++)
            {
                BuildEnemyRow(parent, list[i]);
            }
        }

        private void BuildEnemyRow(RectTransform parent, EnemyDef def)
        {
            bool known = App.Meta.DiscoveredEnemies.Contains(def.Id);
            Color accent = Theme.SeriesColor(def.Accent);

            var row = Ui.Flat("Enemy" + def.Id, parent,
                Theme.WithAlpha(Theme.PanelSunken, 1f),
                Theme.WithAlpha(known ? accent : Theme.Border, known ? 0.34f : 0.46f), 1, known);
            Ui.FixedSize(row.gameObject, 1600f, 112f);

            if (known)
            {
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
                btn.onClick.AddListener(() =>
                {
                    App.Audio.PlaySfx("ui_click");
                    ShowEnemyDetail(def);
                });
            }

            var stripe = Ui.Solid("Stripe", row.transform, known ? Theme.WithAlpha(accent, 0.9f) : Theme.WithAlpha(Theme.Border, 0.9f));
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(5f, 104f));

            var frame = Ui.Flat("Portrait", row.transform,
                Theme.WithAlpha(Theme.Panel, 1f), Theme.WithAlpha(known ? accent : Theme.Border, 0.35f), 1);
            Ui.Fixed(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(96f, 96f));

            if (known)
            {
                Sprite art = ArtLib.Monster(def.Sprite);
                if (art == null)
                {
                    art = SpriteForge.Slime(88, accent, Theme.BgDeep, def.Seed, def.IsBoss || def.IsElite, SlimeFace.Fierce);
                }

                var portrait = Ui.Panel("Art", frame.transform, art, Color.white);
                portrait.preserveAspect = true;
                Ui.Stretch(portrait.rectTransform, 4f, 4f, 4f, 4f);
            }
            else
            {
                var mark = Ui.Label("Mark", frame.transform, "？", Theme.H3, Theme.TextFaint, TextAlignmentOptions.Center);
                Ui.Stretch(mark.rectTransform, 0f, 0f, 0f, 0f);
            }

            string title = known ? def.Name : "？？？";
            var name = Ui.Label("Name", row.transform, title, Theme.H4, known ? Theme.Paper : Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(142f, -18f), new Vector2(760f, 34f));

            string line = known ? def.Family + " · " + def.Blurb : "尚 未 遭 遇 · 在 战 斗 中 遇 见 后 记 录";
            var sub = Ui.Label("Sub", row.transform, line, Theme.Caption, known ? Theme.TextDim : Theme.TextFaint, TextAlignmentOptions.Left);
            Ui.Fixed(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(142f, -58f), new Vector2(1140f, 30f));

            var role = Ui.Label("Role", row.transform, known ? RoleName(def) : "未 解 锁", Theme.Caption,
                known ? RoleColor(def) : Theme.TextFaint, TextAlignmentOptions.Right);
            role.characterSpacing = 4f;
            Ui.Fixed(role.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -20f), new Vector2(260f, 30f));

            if (known)
            {
                var hp = Ui.Label("Hp", row.transform, "生 命 " + def.Hp, Theme.Caption, Theme.TextDim, TextAlignmentOptions.Right);
                Ui.Fixed(hp.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-26f, -58f), new Vector2(260f, 30f));
            }
        }

        private void ShowEnemyDetail(EnemyDef def)
        {
            var overlay = Ui.Solid("EnemyOverlay", Root, new Color(0.02f, 0.03f, 0.04f, 0.86f), true);
            overlay.rectTransform.SetAsLastSibling();
            overlay.gameObject.AddComponent<Button>().onClick.AddListener(() => Object.Destroy(overlay.gameObject));

            Color accent = Theme.SeriesColor(def.Accent);
            var panel = Ui.Flat("EnemyPanel", overlay.transform,
                Theme.WithAlpha(Theme.Panel, 0.99f), Theme.WithAlpha(Theme.Paper, 0.2f), 1, true);
            Ui.Fixed(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 760f));
            Tween.PopIn(panel.rectTransform, 0f, 0.9f);

            // 点面板本身不该关闭，否则看招式时误触就没了
            panel.gameObject.AddComponent<Button>().onClick.AddListener(() => { });

            var stripe = Ui.Solid("Stripe", panel.transform, accent);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(12f, 16f), new Vector2(5f, -32f));

            var title = Ui.Label("Title", panel.transform, def.Name, Theme.H2, Theme.Paper, TextAlignmentOptions.Left);
            title.characterSpacing = 2f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -34f), new Vector2(480f, 50f));

            string meta = EnemyRoster.ChapterNames[EnemyRoster.ClampChapter(def.Chapter) - 1] + " · " + def.Family + " · " + RoleName(def);
            var metaLabel = Ui.Label("Meta", panel.transform, meta, Theme.Body, Theme.Lighten(accent, 0.3f), TextAlignmentOptions.Right);
            Ui.Fixed(metaLabel.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -40f), new Vector2(520f, 34f));

            var frame = Ui.Flat("Portrait", panel.transform, Theme.PanelSunken, Theme.WithAlpha(accent, 0.45f), 1);
            Ui.Fixed(frame.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -112f), new Vector2(272f, 272f));

            Sprite art = ArtLib.Monster(def.Sprite);
            if (art == null)
            {
                art = SpriteForge.Slime(248, accent, Theme.BgDeep, def.Seed, def.IsBoss || def.IsElite, SlimeFace.Fierce);
            }

            var portrait = Ui.Panel("Art", frame.transform, art, Color.white);
            portrait.preserveAspect = true;
            Ui.Stretch(portrait.rectTransform, 6f, 6f, 6f, 6f);

            var hpLabel = Ui.Label("Hp", panel.transform, "生 命  " + def.Hp, Theme.Body, Theme.Paper, TextAlignmentOptions.Left);
            hpLabel.characterSpacing = 2f;
            Ui.Fixed(hpLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -406f), new Vector2(280f, 34f));

            string actionText = def.ActionsPerTurn > 1 ? "每 回 合 行 动 2 次" : "每 回 合 行 动 1 次";
            var actionLabel = Ui.Label("Action", panel.transform, actionText, Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Fixed(actionLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -446f), new Vector2(280f, 30f));

            float leftY = -500f;
            if (def.StartStatuses.Count > 0)
            {
                var startTitle = Ui.Label("StartTitle", panel.transform, "开 场 状 态", Theme.Caption, Theme.TextFaint, TextAlignmentOptions.Left);
                startTitle.characterSpacing = 4f;
                Ui.Fixed(startTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, leftY), new Vector2(280f, 30f));
                leftY -= 38f;

                foreach (var pair in def.StartStatuses)
                {
                    string desc = Statuses.Describe(pair.Key, pair.Value);
                    Color sc = Statuses.IsBuff(pair.Key) ? Theme.Accent : Theme.Danger;
                    float sh = Mathf.Max(30f, Ui.MeasureTextHeight(desc, 272f, Theme.Caption));
                    var st = Ui.Label("Start", panel.transform, desc, Theme.Caption, sc, TextAlignmentOptions.TopLeft);
                    st.textWrappingMode = TextWrappingModes.Normal;
                    Ui.Fixed(st.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, leftY), new Vector2(272f, sh));
                    leftY -= sh + 8f;
                }
            }

            // 右侧：简介 + 招式清单（行高由文案行数决定，长说明不会被裁）
            const float rightX = 356f;
            const float rightW = 672f;
            float blurbH = Mathf.Max(34f, Ui.MeasureTextHeight(def.Blurb, rightW, Theme.Body));
            var blurb = Ui.Label("Blurb", panel.transform, def.Blurb, Theme.Body, Theme.Paper, TextAlignmentOptions.TopLeft);
            blurb.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(blurb.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX, -116f), new Vector2(rightW, blurbH));

            float movesTitleY = -116f - blurbH - 22f;
            var movesTitle = Ui.Label("MovesTitle", panel.transform, "招 式", Theme.Caption, Theme.TextFaint, TextAlignmentOptions.Left);
            movesTitle.characterSpacing = 4f;
            Ui.Fixed(movesTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(rightX, movesTitleY), new Vector2(rightW, 30f));

            float listTop = movesTitleY - 40f;
            float listH = 760f + listTop - 96f;
            RectTransform listContent;
            var scroll = Ui.VerticalScroll("MoveList", panel.transform, out listContent);
            Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(rightX, 96f), new Vector2(rightW, listH));

            for (int i = 0; i < def.Moves.Count; i++)
            {
                BuildEnemyMoveRow(listContent, def.Moves[i], rightW - 8f);
            }

            var close = Ui.GhostButton("Close", panel.transform, "关 闭", Theme.Body,
                () => Object.Destroy(overlay.gameObject));
            Ui.Fixed(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(240f, 56f));
        }

        private void BuildEnemyMoveRow(RectTransform parent, EnemyMove move, float width)
        {
            Color kindColor = MoveKindColor(move.Kind);
            string summary = DescribeEnemyMove(move);
            float descH = Mathf.Max(30f, Ui.MeasureTextHeight(summary, width - 40f, Theme.Caption));
            float height = 54f + descH + 16f;

            var row = Ui.Flat("Move", parent, Theme.WithAlpha(Theme.Panel, 0.85f), Theme.WithAlpha(kindColor, 0.28f), 1);
            Ui.FixedSize(row.gameObject, width, height);

            var stripe = Ui.Solid("Stripe", row.transform, Theme.WithAlpha(kindColor, 0.85f));
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 4f), new Vector2(5f, height - 8f));

            var name = Ui.Label("Name", row.transform, move.Label, Theme.H4, Theme.Paper, TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(width - 240f, 34f));

            var kind = Ui.Label("Kind", row.transform, MoveKindName(move.Kind), Theme.Caption, kindColor, TextAlignmentOptions.Right);
            kind.characterSpacing = 2f;
            Ui.Fixed(kind.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -14f), new Vector2(200f, 30f));

            var desc = Ui.Label("Desc", row.transform, summary, Theme.Caption, Theme.TextDim, TextAlignmentOptions.TopLeft);
            desc.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(desc.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -48f), new Vector2(width - 40f, descH));
        }

        private static string MoveKindName(IntentKind kind)
        {
            switch (kind)
            {
                case IntentKind.Attack: return "攻 击";
                case IntentKind.Defend: return "防 御";
                case IntentKind.Buff: return "增 益";
                case IntentKind.Debuff: return "减 益";
                case IntentKind.AttackDebuff: return "攻 击 · 减 益";
                case IntentKind.Heal: return "回 复";
                default: return string.Empty;
            }
        }

        private static Color MoveKindColor(IntentKind kind)
        {
            switch (kind)
            {
                case IntentKind.Attack:
                case IntentKind.AttackDebuff:
                    return Theme.Danger;
                case IntentKind.Defend:
                    return Theme.Shield;
                case IntentKind.Buff:
                case IntentKind.Heal:
                    return Theme.Accent;
                default:
                    return Theme.Gold;
            }
        }

        /// <summary>把一条敌人招式翻成图鉴可读的一行：数值与状态措辞都复用战斗里的状态描述。</summary>
        private static string DescribeEnemyMove(EnemyMove move)
        {
            var parts = new List<string>();
            if (move.Damage > 0)
            {
                parts.Add(move.Hits > 1 ? "伤害 " + move.Damage + " × " + move.Hits + " 段" : "伤害 " + move.Damage);
            }

            if (move.Shield > 0)
            {
                parts.Add("护盾 " + move.Shield);
            }

            if (move.Heal > 0)
            {
                parts.Add("回复 " + move.Heal + " 生命");
            }

            if (move.Status != StatusKind.None && move.StatusStacks > 0)
            {
                parts.Add(Statuses.Describe(move.Status, move.StatusStacks));
            }

            string text = string.Join(" · ", parts.ToArray());
            if (move.Cooldown > 1)
            {
                text = text.Length == 0 ? "冷却 " + move.Cooldown + " 回合" : text + " · 冷却 " + move.Cooldown + " 回合";
            }

            if (move.OnlyBelowHpPct > 0)
            {
                string cond = "生命低于 " + move.OnlyBelowHpPct + "% 后可用";
                text = text.Length == 0 ? cond : text + " · " + cond;
            }

            return text.Length > 0 ? text : "无特殊效果";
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

            var header = Ui.Flat("MechGroup", parent,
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

            var row = Ui.Flat("Mech" + entry.Key, parent,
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
                var badge = Ui.Flat("EnemyOnly", row.transform,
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

            var row = Ui.Flat("Row", parent,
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
                var tag = Ui.Flat("Tag", row.transform,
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
            var gate = viewport.gameObject.AddComponent<ViewportRaycastFilter>();
            gate.Bind(scroll);
            scroll.scrollSensitivity = 46f;
            scroll.movementType = ScrollRect.MovementType.Elastic;

            return content;
        }
    }
}
