using System.Collections.Generic;
using System.Text;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 存档进程确认 / 新局配置。继续局只读展示当前进度与难度、起手、禁选；
    /// 新开局状态在左侧纸票底部三行选择难度、起手与禁选系列，
    /// 起手与禁选点开全屏 5×3 十五格选择器。整屏零说明小字。
    /// </summary>
    public sealed class RunConfirmScreen : Screen
    {
        private readonly bool wantEndless;
        private readonly bool forceConfig;

        private bool hasRun;
        private bool configMode;
        private bool editable;

        private int difficulty;
        private int starter;
        private int ban;

        private RectTransform loadoutRoot;
        private RectTransform pickerRoot;
        private int pendingBan;

        /// <param name="wantEndless">目标模式。</param>
        /// <param name="configure">继续局里点「重开一局」确认后进入新局配置态。</param>
        public RunConfirmScreen(bool wantEndless, bool configure = false)
        {
            this.wantEndless = wantEndless;
            forceConfig = configure;
        }

        protected override void Build()
        {
            var veil = Ui.Solid("Veil", Root, new Color(0f, 0f, 0f, 0.30f));
            veil.raycastTarget = false;

            // 右栏落在亮城堡上，单独压一层由左至右加深的幕，小字与次级按钮才读得清
            var sideShade = Ui.Panel("SideShade", Root,
                SpriteForge.ScrimH(64, 64, Color.black, 0f, 0.66f), Color.white);
            Ui.Stretch(sideShade.rectTransform, 0f, 0f, 0f, 0f);
            sideShade.raycastTarget = false;

            var director = App.Director;
            bool sameMode = director.Endless == wantEndless;
            hasRun = director.DeckCount > 0 || App.Meta.RunDeck.Count > 0;
            configMode = forceConfig || !sameMode || !hasRun;
            editable = configMode;

            if (configMode)
            {
                difficulty = DeckRules.ClampDifficulty(App.Meta.DifficultyPref);
                starter = DeckRules.ClampStarter(director.StarterIndex);
                ban = DeckRules.ClampBan(director.Ban);
            }
            else
            {
                difficulty = director.Difficulty;
                starter = director.StarterIndex;
                ban = director.Ban;
            }

            if (configMode)
            {
                if (hasRun)
                {
                    BuildTicket(director);
                }
                else
                {
                    BuildNewTicket();
                }

                BuildConfigActions();
            }
            else
            {
                BuildTicket(director);
                BuildContinueActions();
            }
        }

        // ---------------------------------------------------------------- 左侧纸票

        /// <summary>已有存档时：纸票存根记录当前进度，底部三行放新局配置。</summary>
        private void BuildTicket(RunDirector director)
        {
            const float w = 680f;
            const float h = 940f;
            Vector2 pos = new Vector2(-330f, 12f);

            var ticket = MakeTicketBase(w, h, pos, director, false);

            Color ink = Theme.Ink;
            Color inkSoft = Theme.WithAlpha(Theme.Ink, 0.62f);
            Color inkFaint = Theme.WithAlpha(Theme.Ink, 0.40f);

            // 章节
            string chapterNo = "第 " + "一二三四五六七八九十"[Mathf.Clamp(director.Chapter - 1, 0, 9)] + " 章";
            var chNo = Ui.Label("ChapterNo", ticket, chapterNo, Theme.Caption, inkSoft,
                TextAlignmentOptions.Left);
            chNo.characterSpacing = 4f;
            Ui.Fixed(chNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -244f), new Vector2(400f, 30f));

            var chName = Ui.Label("ChapterName", ticket, director.ChapterName, 44, ink,
                TextAlignmentOptions.Left);
            chName.characterSpacing = 3f;
            Ui.Fixed(chName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(54f, -272f), new Vector2(560f, 58f));

            // 层号：巨大数字 + 右侧小注
            var floorNo = Ui.Label("FloorNo", ticket, (director.Floor + 1).ToString("00"),
                108, ink, TextAlignmentOptions.BottomLeft);
            floorNo.fontStyle = FontStyles.Bold;
            Ui.Fixed(floorNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -334f), new Vector2(300f, 126f));

            var floorUnit = Ui.Label("FloorUnit", ticket, "层", 36, inkSoft, TextAlignmentOptions.Left);
            Ui.Fixed(floorUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(196f, -404f), new Vector2(80f, 44f));

            string total = director.Endless
                ? "无 尽"
                : "共 " + EnemyRoster.FloorsPerChapter + " 层";
            var floorTotal = Ui.Label("FloorTotal", ticket, total, Theme.Caption, inkFaint,
                TextAlignmentOptions.Left);
            floorTotal.characterSpacing = 2f;
            Ui.Fixed(floorTotal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(196f, -448f), new Vector2(240f, 30f));

            // 生命
            var hpLabel = Ui.Label("HpLabel", ticket, "生 命", Theme.Caption, inkSoft,
                TextAlignmentOptions.Left);
            hpLabel.characterSpacing = 4f;
            Ui.Fixed(hpLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -506f), new Vector2(300f, 30f));

            var hpValue = Ui.Label("HpValue", ticket,
                director.Hp + " / " + director.HpMax, 42, ink, TextAlignmentOptions.Left);
            hpValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(hpValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(54f, -534f), new Vector2(400f, 56f));

            var track = Ui.Solid("HpTrack", ticket, Theme.WithAlpha(ink, 0.14f));
            track.raycastTarget = false;
            Ui.Fixed(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -602f), new Vector2(568f, 10f));

            float pct = director.HpMax > 0 ? Mathf.Clamp01((float)director.Hp / director.HpMax) : 0f;
            if (pct > 0f)
            {
                var fill = Ui.Solid("HpFill", track.transform, Theme.Seal);
                fill.raycastTarget = false;
                fill.rectTransform.anchorMin = new Vector2(0f, 0f);
                fill.rectTransform.anchorMax = new Vector2(0f, 1f);
                fill.rectTransform.pivot = new Vector2(0f, 0.5f);
                fill.rectTransform.offsetMin = Vector2.zero;
                fill.rectTransform.offsetMax = Vector2.zero;
                fill.rectTransform.sizeDelta = new Vector2(568f * pct, 0f);
            }

            CreateLoadoutRoot(ticket, -634f);
        }

        /// <summary>没有存档时：纸票只放目标模式与三行新局配置。</summary>
        private void BuildNewTicket()
        {
            const float w = 680f;
            const float h = 560f;
            Vector2 pos = new Vector2(-330f, 24f);

            Color ink = Theme.Ink;

            var shadow = Ui.Ticket("TicketShadow", Root, 22, new Color(0f, 0f, 0f, 0.42f), Color.clear, 0);
            Ui.Fixed(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos + new Vector2(12f, -16f), new Vector2(w, h));
            shadow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            var ticket = Ui.Ticket("Ticket", Root, 22, Theme.Paper, Theme.WithAlpha(ink, 0.12f), 1);
            Ui.Fixed(ticket.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            ticket.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            var head = Ui.Label("Head", ticket.transform, "新 的 一 局", Theme.Caption,
                Theme.WithAlpha(ink, 0.72f), TextAlignmentOptions.Left);
            head.characterSpacing = 5f;
            Ui.Fixed(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -40f), new Vector2(320f, 30f));

            var perf = Ui.Solid("Perf", ticket.transform, Theme.WithAlpha(ink, 0.22f));
            perf.raycastTarget = false;
            Ui.Fixed(perf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -92f), new Vector2(w - 112f, 1.5f));

            var mode = Ui.Label("Mode", ticket.transform, wantEndless ? "无 限 年" : "冒 险",
                80, ink, TextAlignmentOptions.Left);
            mode.characterSpacing = 4f;
            mode.fontStyle = FontStyles.Bold;
            Ui.Fixed(mode.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -116f), new Vector2(540f, 108f));

            var seal = Ui.Ticket("Seal", ticket.transform, 8, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.5f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-64f, -136f), new Vector2(88f, 88f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
            var sealText = Ui.Label("SealText", seal.transform, "新", 44,
                Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);

            CreateLoadoutRoot(ticket.transform, -244f);
        }

        /// <summary>纸票底 + 顶栏（标题 / 编号 / 骑缝线）+ 模式大字 + 朱印，返回纸票节点。</summary>
        private Transform MakeTicketBase(float w, float h, Vector2 pos, RunDirector director, bool sameMode)
        {
            var shadow = Ui.Ticket("TicketShadow", Root, 22, new Color(0f, 0f, 0f, 0.42f), Color.clear, 0);
            Ui.Fixed(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos + new Vector2(12f, -16f), new Vector2(w, h));
            shadow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            var ticket = Ui.Ticket("Ticket", Root, 22, Theme.Paper, Theme.WithAlpha(Theme.Ink, 0.12f), 1);
            Ui.Fixed(ticket.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            ticket.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            Color ink = Theme.Ink;
            Color inkFaint = Theme.WithAlpha(Theme.Ink, 0.40f);

            var head = Ui.Label("Head", ticket.transform, "存 档 进 程", Theme.Caption,
                Theme.WithAlpha(ink, 0.72f), TextAlignmentOptions.Left);
            head.characterSpacing = 5f;
            Ui.Fixed(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -40f), new Vector2(320f, 30f));

            var no = Ui.Label("No", ticket.transform, "NO. " + (director.Chapter * 100 + director.Floor + 1),
                Theme.Caption, inkFaint, TextAlignmentOptions.Right);
            no.characterSpacing = 3f;
            Ui.Fixed(no.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-56f, -40f), new Vector2(260f, 30f));

            // 骑缝线 + 两侧圆口
            var perf = Ui.Solid("Perf", ticket.transform, Theme.WithAlpha(ink, 0.22f));
            perf.raycastTarget = false;
            Ui.Fixed(perf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -92f), new Vector2(w - 112f, 1.5f));

            Notch(ticket.transform, 0f, -92f);
            Notch(ticket.transform, w, -92f);

            // 模式大字
            var mode = Ui.Label("Mode", ticket.transform, director.Endless ? "无 限 年" : "冒 险",
                80, ink, TextAlignmentOptions.Left);
            mode.characterSpacing = 4f;
            mode.fontStyle = FontStyles.Bold;
            Ui.Fixed(mode.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -116f), new Vector2(540f, 106f));

            // 朱印：同模式盖「续」，跨模式盖「新」
            var seal = Ui.Ticket("Seal", ticket.transform, 8, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.5f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-64f, -136f), new Vector2(88f, 88f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
            var sealText = Ui.Label("SealText", seal.transform, sameMode ? "续" : "新", 44,
                Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);

            return ticket.transform;
        }

        private static void Notch(Transform parent, float x, float y)
        {
            var notch = Ui.Panel("Notch", parent, SpriteForge.Circle(34, Theme.BgDeep, Color.clear, 0), Color.white);
            notch.raycastTarget = false;
            Ui.Fixed(notch.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(x, y), new Vector2(34f, 34f));
        }

        // ---------------------------------------------------------------- 新局配置行（难度 / 起手 / 禁选）

        private void CreateLoadoutRoot(Transform parent, float topOffset)
        {
            loadoutRoot = Ui.Node("Loadout", parent);
            Ui.Fixed(loadoutRoot, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, topOffset), new Vector2(680f, 230f));
            BuildLoadoutRows();
        }

        private static string DifficultyReadout(int value)
        {
            switch (DeckRules.ClampDifficulty(value))
            {
                case DeckRules.DifficultyEasy:
                    return "金币×0.80 · 奖励2选1 · 精英15%";
                case DeckRules.DifficultyHard:
                    return "金币×1.30 · 奖励4选1 · 精英45%";
                default:
                    return "金币×1.00 · 奖励3选1 · 精英30%";
            }
        }

        private void BuildLoadoutRows()
        {
            if (loadoutRoot == null)
            {
                return;
            }

            Ui.ClearChildren(loadoutRoot);

            Color ink = Theme.Ink;
            Color inkSoft = Theme.WithAlpha(Theme.Ink, 0.62f);
            bool canEdit = editable;

            // ---- 难度：三档分段 + 下方一行读数 ----
            RowLabel(loadoutRoot, "难 度", -6f, inkSoft);

            string[] segNames = { "简 单", "普 通", "困 难" };
            const float segW = 150f;
            const float segH = 46f;
            const float segGap = 6f;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                bool selected = difficulty == i;
                float fillAlpha = selected ? (canEdit ? 1f : 0.72f) : (canEdit ? 0.06f : 0.04f);
                Color fill = Theme.WithAlpha(ink, fillAlpha);
                Color border = selected ? Theme.WithAlpha(ink, fillAlpha) : Theme.WithAlpha(ink, canEdit ? 0.32f : 0.18f);
                Color textColor = selected ? Theme.Paper : Theme.WithAlpha(ink, canEdit ? 0.78f : 0.42f);

                var seg = Ui.Ticket("Diff" + i, loadoutRoot, 8, fill, border, 1, canEdit);
                Ui.Fixed(seg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(150f + i * (segW + segGap), 0f), new Vector2(segW, segH));

                if (canEdit)
                {
                    var btn = seg.gameObject.AddComponent<Button>();
                    btn.targetGraphic = seg;
                    var colors = btn.colors;
                    colors.normalColor = Color.white;
                    colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
                    colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
                    colors.fadeDuration = 0.08f;
                    btn.colors = colors;
                    btn.onClick.AddListener(() =>
                    {
                        App.Audio.PlaySfx("ui_click");
                        difficulty = index;
                        BuildLoadoutRows();
                    });
                }

                var segLabel = Ui.Label("T", seg.transform, segNames[i], Theme.H4, textColor,
                    TextAlignmentOptions.Center);
                segLabel.characterSpacing = 2f;
                Ui.Stretch(segLabel.rectTransform, 4f, 2f, 4f, 2f);
            }

            string readout = DifficultyReadout(difficulty);
            var ro = Ui.Label("Readout", loadoutRoot, readout, Theme.Caption, Theme.WithAlpha(ink, 0.70f),
                TextAlignmentOptions.Left);
            ro.textWrappingMode = TextWrappingModes.Normal;
            float roH = Ui.MeasureTextHeight(readout, 472f, Theme.Caption);
            Ui.Fixed(ro.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(150f, -54f), new Vector2(472f, roH));

            // ---- 起手 ----
            RowLabel(loadoutRoot, "起 手", -110f, inkSoft);
            string starterText = wantEndless ? "新 春" : DeckRules.StarterName(starter);
            BuildValueRow("StarterRow", -104f, starterText, Theme.TextFaint,
                canEdit && !wantEndless, OpenStarterPicker);

            // ---- 禁选 ----
            RowLabel(loadoutRoot, "禁 选", -164f, inkSoft);
            string banText = ban <= 0 ? "不 禁" : Series.DisplayName((CardSeries)ban);
            Color banColor = ban <= 0 ? Theme.TextFaint : Theme.SeriesColor((CardSeries)ban);
            BuildValueRow("BanRow", -158f, banText, banColor, canEdit, OpenBanPicker);
        }

        private static void RowLabel(Transform parent, string text, float y, Color color)
        {
            var label = Ui.Label("Label", parent, text, Theme.Caption, color, TextAlignmentOptions.Left);
            label.characterSpacing = 3f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, y), new Vector2(94f, 34f));
        }

        private void BuildValueRow(string name, float y, string text, Color swatch, bool canEdit,
            System.Action onClick)
        {
            Color ink = Theme.Ink;
            var row = Ui.Ticket(name, loadoutRoot, 8,
                Theme.WithAlpha(ink, canEdit ? 0.06f : 0.04f),
                Theme.WithAlpha(ink, canEdit ? 0.34f : 0.16f), 1, canEdit);
            Ui.Fixed(row.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(150f, y), new Vector2(472f, 46f));

            if (canEdit)
            {
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
                colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
                btn.onClick.AddListener(() =>
                {
                    App.Audio.PlaySfx("ui_click");
                    onClick?.Invoke();
                });
            }

            var bar = Ui.Solid("Swatch", row.transform, swatch);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(5f, 26f));

            var label = Ui.Label("Value", row.transform, text, Theme.H4,
                Theme.WithAlpha(ink, canEdit ? 0.90f : 0.50f), TextAlignmentOptions.Left);
            label.characterSpacing = 2f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(30f, 0f), new Vector2(420f, 36f));
        }

        // ---------------------------------------------------------------- 右侧行动

        private void BuildContinueActions()
        {
            const float left = 442f;

            var eyebrow = Ui.Label("Eyebrow", Root, "这 一 局 还 在 等 你", Theme.Caption, Theme.TextDim,
                TextAlignmentOptions.Left);
            eyebrow.characterSpacing = 4f;
            Ui.Fixed(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 150f), new Vector2(420f, 34f));

            var cont = Ui.PrimaryButton("Continue", Root, "继 续 冒 险", Theme.H3, Continue);
            Ui.Fixed(cont.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 36f), new Vector2(430f, 100f));

            var restart = Ui.GhostButton("Restart", Root, "重 开 一 局", Theme.H3, ConfirmRestart);
            Ui.Fixed(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, -104f), new Vector2(430f, 78f));

            var home = Ui.LinkButton("Home", Root, "返 回", Theme.Body, Back);
            Ui.Fixed(home.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 120f, -214f), new Vector2(180f, 52f));
        }

        private void BuildConfigActions()
        {
            const float left = 442f;

            if (hasRun)
            {
                var warnMark = Ui.Solid("WarnMark", Root, Theme.Seal);
                warnMark.raycastTarget = false;
                Ui.Fixed(warnMark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 122f), new Vector2(5f, 44f));

                var warn = Ui.Label("Warn", Root, "开 始 新 局 将 放 弃 当 前 进 度",
                    Theme.H4, Theme.Danger, TextAlignmentOptions.Left);
                Ui.Fixed(warn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left + 24f, 122f), new Vector2(560f, 44f));

                var start = Ui.PrimaryButton("Start", Root, "开 始 新 冒 险", Theme.H3, StartFresh);
                Ui.Fixed(start.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 8f), new Vector2(460f, 100f));

                var home = Ui.LinkButton("Home", Root, "返 回", Theme.Body, Back);
                Ui.Fixed(home.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left + 140f, -122f), new Vector2(180f, 52f));
                return;
            }

            var eyebrow = Ui.Label("Eyebrow", Root,
                wantEndless ? "无 限 年 · 新 的 一 局" : "冒 险 · 新 的 一 局", Theme.Caption,
                Theme.TextDim, TextAlignmentOptions.Left);
            eyebrow.characterSpacing = 4f;
            Ui.Fixed(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 118f), new Vector2(460f, 34f));

            var startNew = Ui.PrimaryButton("Start", Root, wantEndless ? "开 始 无 限 年" : "开 始 冒 险",
                Theme.H3, StartFresh);
            Ui.Fixed(startNew.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left, 30f), new Vector2(460f, 100f));

            var homeNew = Ui.LinkButton("Home", Root, "返 回", Theme.Body, Back);
            Ui.Fixed(homeNew.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(left + 140f, -92f), new Vector2(180f, 52f));
        }

        private void Continue()
        {
            App.Audio.PlaySfx("ui_click");
            App.Replace(new ChapterScreen());
        }

        private void ConfirmRestart()
        {
            // 重开会清掉当前局，属于不可撤回操作，必须二次确认
            App.ShowConfirm("重开一局会放弃当前进度\n（奖杯与图鉴记录保留）", "确认重开", "取消",
                () => App.ReplaceTop(new RunConfirmScreen(wantEndless, true)));
        }

        /// <summary>返回上一层；若本屏已是栈底（开发面板直接替换进来）则退回模式选择，不能让栈空掉。</summary>
        private void Back()
        {
            App.Audio.PlaySfx("ui_back");
            if (App.Depth > 1)
            {
                App.Pop();
            }
            else
            {
                App.Replace(new ModeSelectScreen());
            }
        }

        private void StartFresh()
        {
            App.Audio.PlaySfx("reward");
            App.Director.SetLoadout(difficulty, wantEndless ? 0 : starter, ban);
            App.Director.StartNewRun(wantEndless);
            App.PersistMeta();
            App.Toast(wantEndless ? "无限年开始了" : "新的冒险开始了");
            App.Replace(new ChapterScreen());
        }

        // ---------------------------------------------------------------- 选择器

        private enum PickerKind
        {
            None,
            Starter,
            Ban
        }

        private struct PickerRow
        {
            public int slot;
            public Image mark;
            public TextMeshProUGUI index;
            public TextMeshProUGUI name;
            public TextMeshProUGUI meta;
            public TextMeshProUGUI check;
            public Color nameColor;
        }

        // 全屏选择器只是单列文字行：通栏细线 + 大号淡色序号 + 选中行左缘朱红标记，不画卡片底板。
        private const float PickerLeft = 80f;
        private const float PickerRowW = 1660f;
        private const float PickerRowH = 52f;
        private const float PickerListTop = 152f;

        private PickerKind pickerKind = PickerKind.None;
        private int pendingStarter;
        private readonly List<PickerRow> pickerRows = new List<PickerRow>();

        private RectTransform OpenPickerShell(string title, string caption)
        {
            ClosePicker();

            pickerRoot = Ui.Node("Picker", Root);
            Ui.Stretch(pickerRoot, 0f, 0f, 0f, 0f);

            // 全屏选择器用不透明底色：半透明会透出下面纸票上的字。
            var dim = Ui.Solid("Dim", pickerRoot, Theme.BgDeep, true);
            Ui.Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);

            var mark = Ui.Solid("Mark", pickerRoot, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(PickerLeft, -58f), new Vector2(6f, 46f));

            var label = Ui.Label("Title", pickerRoot, title, Theme.H2, Theme.Paper,
                TextAlignmentOptions.Left);
            label.characterSpacing = 5f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(PickerLeft + 24f, -52f), new Vector2(600f, 56f));

            var sub = Ui.Label("Caption", pickerRoot, caption, Theme.Caption,
                Theme.WithAlpha(Theme.Paper, 0.42f), TextAlignmentOptions.Right);
            sub.characterSpacing = 3f;
            Ui.Fixed(sub.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-(1920f - PickerLeft - PickerRowW), -64f), new Vector2(520f, 34f));

            var rule = Ui.Solid("Rule", pickerRoot, Theme.WithAlpha(Theme.Paper, 0.16f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(PickerLeft, -124f), new Vector2(PickerRowW, 1.5f));

            pickerRoot.SetAsLastSibling();
            return pickerRoot;
        }

        private void ClosePicker()
        {
            pickerKind = PickerKind.None;
            pickerRows.Clear();
            if (pickerRoot != null)
            {
                Object.Destroy(pickerRoot.gameObject);
                pickerRoot = null;
            }
        }

        private void OpenStarterPicker()
        {
            if (wantEndless)
            {
                return;
            }

            OpenPickerShell("起 手", DeckRules.StarterDecks.Length + " 套 流 派 起 手");
            pendingStarter = starter;
            pickerKind = PickerKind.Starter;

            for (int i = 0; i < DeckRules.StarterDecks.Length; i++)
            {
                AddPickerRow(i, (i + 1).ToString("00"), DeckRules.StarterName(i),
                    StarterDeckSummary(i), Theme.Paper, PickerListTop + i * PickerRowH);
            }

            AddPickerActions();
            RefreshPickerSelection();
        }

        private void OpenBanPicker()
        {
            int count = Series.All.Length + 1;
            OpenPickerShell("禁 选", Series.All.Length + " 系 可 禁 选 · 默 认 不 禁");
            pendingBan = ban;
            pickerKind = PickerKind.Ban;

            for (int i = 0; i < count; i++)
            {
                Color accent;
                string text;
                if (i == 0)
                {
                    accent = Theme.Paper;
                    text = "不 禁";
                }
                else
                {
                    var series = Series.All[i - 1];
                    accent = Theme.SeriesColor(series);
                    text = Series.DisplayName(series);
                }

                AddPickerRow(i, (i + 1).ToString("00"), text, null, Theme.Lighten(accent, 0.22f),
                    PickerListTop + i * PickerRowH);
            }

            AddPickerActions();
            RefreshPickerSelection();
        }

        private void AddPickerRow(int slot, string indexText, string nameText, string metaText,
            Color nameColor, float top)
        {
            var row = Ui.Node("Row" + slot, pickerRoot);
            Ui.Fixed(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(PickerLeft, -top), new Vector2(PickerRowW, PickerRowH));

            var hit = Ui.Solid("Hit", row, new Color(1f, 1f, 1f, 0.001f), true);
            Ui.Stretch(hit.rectTransform, 0f, 0f, 0f, 0f);
            var btn = hit.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() =>
            {
                App.Audio.PlaySfx("ui_click");
                SelectPickerRow(slot);
            });

            var mark = Ui.Solid("Mark", row, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(5f, PickerRowH - 18f));

            var idx = Ui.Label("Index", row, indexText, 40, Theme.Paper, TextAlignmentOptions.Left);
            idx.fontStyle = FontStyles.Bold;
            idx.characterSpacing = 1f;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 2f), new Vector2(76f, 46f));

            var name = Ui.Label("Name", row, nameText, Theme.H3, nameColor, TextAlignmentOptions.Left);
            name.characterSpacing = 3f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(118f, 0f), new Vector2(220f, 40f));

            TextMeshProUGUI meta = null;
            if (!string.IsNullOrEmpty(metaText))
            {
                meta = Ui.Label("Meta", row, metaText, Theme.Caption, Theme.Paper,
                    TextAlignmentOptions.Left);
                Ui.Fixed(meta.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(330f, 0f), new Vector2(PickerRowW - 420f, 32f));
            }

            var check = Ui.Label("Check", row, "√", Theme.H3, Theme.Seal, TextAlignmentOptions.Right);
            Ui.Fixed(check.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-10f, 0f), new Vector2(56f, 40f));

            var line = Ui.Solid("Rule", row, Theme.WithAlpha(Theme.Paper, 0.08f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(PickerRowW, 1f));

            pickerRows.Add(new PickerRow
            {
                slot = slot,
                mark = mark,
                index = idx,
                name = name,
                meta = meta,
                check = check,
                nameColor = nameColor,
            });
        }

        private void AddPickerActions()
        {
            var confirm = Ui.PrimaryButton("Confirm", pickerRoot, "确 定", Theme.H4, ConfirmPicker);
            Ui.Fixed(confirm.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(PickerLeft, 34f), new Vector2(240f, 62f));

            var cancel = Ui.GhostButton("Cancel", pickerRoot, "取 消", Theme.Body, ClosePicker);
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(PickerLeft + 252f, 34f), new Vector2(200f, 62f));
        }

        private void SelectPickerRow(int slot)
        {
            if (pickerKind == PickerKind.Starter)
            {
                pendingStarter = slot;
            }
            else if (pickerKind == PickerKind.Ban)
            {
                pendingBan = slot;
            }
            else
            {
                return;
            }

            RefreshPickerSelection();
        }

        private void RefreshPickerSelection()
        {
            int selected = pickerKind == PickerKind.Starter ? pendingStarter : pendingBan;
            for (int i = 0; i < pickerRows.Count; i++)
            {
                var row = pickerRows[i];
                bool on = row.slot == selected;
                if (row.mark != null)
                {
                    row.mark.color = Theme.WithAlpha(Theme.Seal, on ? 1f : 0f);
                }

                if (row.index != null)
                {
                    row.index.color = Theme.WithAlpha(Theme.Paper, on ? 0.62f : 0.24f);
                }

                if (row.name != null)
                {
                    row.name.color = on ? row.nameColor : Theme.WithAlpha(row.nameColor, 0.60f);
                }

                if (row.meta != null)
                {
                    row.meta.color = Theme.WithAlpha(Theme.Paper, on ? 0.78f : 0.46f);
                }

                if (row.check != null)
                {
                    row.check.color = Theme.WithAlpha(Theme.Seal, on ? 1f : 0f);
                }
            }
        }

        private void ConfirmPicker()
        {
            if (pickerKind == PickerKind.None)
            {
                return;
            }

            App.Audio.PlaySfx("ui_click");
            if (pickerKind == PickerKind.Starter)
            {
                starter = pendingStarter;
            }
            else
            {
                ban = pendingBan;
            }

            ClosePicker();
            BuildLoadoutRows();
        }

        /// <summary>起手牌组按首次出现顺序聚合成「斩击 ×5 · 格挡 ×4 · 火球」一行字。</summary>
        private string StarterDeckSummary(int index)
        {
            int[] deck = DeckRules.StarterDecks[index];
            var order = new List<int>();
            var counts = new Dictionary<int, int>();
            for (int i = 0; i < deck.Length; i++)
            {
                int id = deck[i];
                int n;
                if (counts.TryGetValue(id, out n))
                {
                    counts[id] = n + 1;
                }
                else
                {
                    counts[id] = 1;
                    order.Add(id);
                }
            }

            var sb = new StringBuilder();
            for (int i = 0; i < order.Count; i++)
            {
                int id = order[i];
                var def = App.Cards != null ? App.Cards.Get(id) : null;
                if (i > 0)
                {
                    sb.Append("  ·  ");
                }

                sb.Append(def != null ? def.Name : "#" + id);
                if (counts[id] > 1)
                {
                    sb.Append(" ×").Append(counts[id]);
                }
            }

            return sb.ToString();
        }

        public override void Tick(float deltaTime)
        {
            if (pickerRoot == null)
            {
                return;
            }

            if (HollowInput.BackPressed)
            {
                App.Audio.PlaySfx("ui_back");
                ClosePicker();
                return;
            }

            int count = pickerRows.Count;
            if (count == 0)
            {
                return;
            }

            if (HollowInput.ConfirmPressed)
            {
                ConfirmPicker();
                return;
            }

            int current = pickerKind == PickerKind.Starter ? pendingStarter : pendingBan;
            int next = current;
            if (HollowInput.UpPressed)
            {
                next = (current - 1 + count) % count;
            }
            else if (HollowInput.DownPressed)
            {
                next = (current + 1) % count;
            }

            if (next != current)
            {
                SelectPickerRow(next);
            }
        }

        // ---------------------------------------------------------------- 调试入口

        public void DebugOpenStarterPicker()
        {
            if (configMode && !wantEndless)
            {
                OpenStarterPicker();
            }
        }

        public void DebugOpenBanPicker()
        {
            if (configMode)
            {
                OpenBanPicker();
            }
        }
    }
}
