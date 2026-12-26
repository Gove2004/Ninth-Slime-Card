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
    /// 新开局在左侧文字行底部三行选择难度、起手与禁选系列，
    /// 起手与禁选点开全屏单列文字选择器。整屏零说明小字。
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

            // 底图只作底纹：整屏压暗，左侧再叠一层由左至右渐淡的幕，文字直接落在暗底上。
            var veil = Ui.Solid("Veil", Root, Theme.WithAlpha(Theme.BgDeep, 0.62f));
            veil.raycastTarget = false;
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);

            var scrim = Ui.Panel("ScrimLeft", Root,
                SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.84f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(1440f, 1080f));

            // 顶栏：左上朱红短杠 + 模式名，右上状态读数。继续局标存档编号，配置态标新局与覆盖提示。
            string title = wantEndless ? "无 限 年" : "冒 险";
            string caption;
            Color captionColor = Theme.WithAlpha(Theme.Paper, 0.45f);
            if (configMode)
            {
                caption = hasRun ? "新 的 一 局 · 将 覆 盖 存 档" : "新 的 一 局";
                if (hasRun)
                {
                    captionColor = Theme.WithAlpha(Theme.Danger, 0.92f);
                }
            }
            else
            {
                caption = "存 档 进 程 · NO. " + (director.Chapter * 100 + director.Floor + 1);
            }

            HollowUi.PickerHeader(Root, title, caption, captionColor);

            Vector2 backAnchor;
            Vector2 backPivot;
            Vector2 backPos;
            if (configMode)
            {
                float ctaTop = BuildConfigure(director);
                backAnchor = new Vector2(0f, 1f);
                backPivot = new Vector2(0f, 0.5f);
                backPos = new Vector2(HollowUi.PickerLeft + 560f + 48f, ctaTop - 54f);
            }
            else
            {
                BuildContinue(director);
                backAnchor = new Vector2(0f, 0f);
                backPivot = new Vector2(0f, 0f);
                backPos = new Vector2(HollowUi.PickerLeft, 34f);
            }

            var back = Ui.LinkButton("Back", Root, "返 回", Theme.Body, Back);
            Ui.Fixed(back.GetComponent<RectTransform>(), backAnchor, backPivot, backPos, new Vector2(180f, 56f));
        }

        // ---------------------------------------------------------------- 继续局：存档概览 + 两个文字行动行

        private static string ChapterLabel(RunDirector director)
        {
            return "第 " + "一二三四五六七八九十"[Mathf.Clamp(director.Chapter - 1, 0, 9)] + " 章";
        }

        private static string DifficultyName(int value)
        {
            switch (DeckRules.ClampDifficulty(value))
            {
                case DeckRules.DifficultyEasy:
                    return "简 单";
                case DeckRules.DifficultyHard:
                    return "困 难";
                default:
                    return "普 通";
            }
        }

        private void BuildContinue(RunDirector director)
        {
            const float left = HollowUi.PickerLeft;
            Color paper = Theme.Paper;

            // 章节
            var chNo = Ui.Label("ChapterNo", Root, ChapterLabel(director), Theme.Caption,
                Theme.WithAlpha(paper, 0.50f), TextAlignmentOptions.Left);
            chNo.characterSpacing = 4f;
            Ui.Fixed(chNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -152f), new Vector2(400f, 30f));

            var chName = Ui.Label("ChapterName", Root, director.ChapterName, Theme.H1, paper,
                TextAlignmentOptions.Left);
            chName.characterSpacing = 3f;
            Ui.Fixed(chName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left - 2f, -186f), new Vector2(900f, 70f));

            // 进度：大号楼层数 + 单位 + 总层数
            var floorLabel = Ui.Label("FloorLabel", Root, "进 度", Theme.Caption, Theme.WithAlpha(paper, 0.45f),
                TextAlignmentOptions.Left);
            floorLabel.characterSpacing = 4f;
            Ui.Fixed(floorLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -284f), new Vector2(300f, 30f));

            var floorNo = Ui.Label("FloorNo", Root, (director.Floor + 1).ToString("00"), Theme.Display, paper,
                TextAlignmentOptions.BottomLeft);
            floorNo.fontStyle = FontStyles.Bold;
            Ui.Fixed(floorNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left - 4f, -314f), new Vector2(280f, 132f));

            var floorUnit = Ui.Label("FloorUnit", Root, "层", Theme.H4, Theme.WithAlpha(paper, 0.55f),
                TextAlignmentOptions.Left);
            Ui.Fixed(floorUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 114f, -398f), new Vector2(80f, 40f));

            string total = director.Endless ? "无 尽" : "共 " + EnemyRoster.FloorsPerChapter + " 层";
            var floorTotal = Ui.Label("FloorTotal", Root, total, Theme.Caption, Theme.WithAlpha(paper, 0.42f),
                TextAlignmentOptions.Left);
            floorTotal.characterSpacing = 2f;
            Ui.Fixed(floorTotal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 180f, -402f), new Vector2(240f, 30f));

            var divider = Ui.Solid("Divider", Root, Theme.WithAlpha(paper, 0.12f));
            divider.raycastTarget = false;
            Ui.Fixed(divider.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 388f, -294f), new Vector2(1.5f, 110f));

            // 生命：读数 + 朱红血条
            const float hpX = left + 444f;
            var hpLabel = Ui.Label("HpLabel", Root, "生 命", Theme.Caption, Theme.WithAlpha(paper, 0.45f),
                TextAlignmentOptions.Left);
            hpLabel.characterSpacing = 4f;
            Ui.Fixed(hpLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(hpX, -284f), new Vector2(300f, 30f));

            var hpValue = Ui.Label("HpValue", Root, director.Hp + " / " + director.HpMax, 72, paper,
                TextAlignmentOptions.Left);
            hpValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(hpValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(hpX - 2f, -322f), new Vector2(600f, 90f));

            const float hpBarW = 560f;
            var track = Ui.Solid("HpTrack", Root, Theme.WithAlpha(paper, 0.14f));
            track.raycastTarget = false;
            Ui.Fixed(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(hpX, -412f), new Vector2(hpBarW, 8f));

            float pct = director.HpMax > 0 ? Mathf.Clamp01((float)director.Hp / director.HpMax) : 0f;
            if (pct > 0f)
            {
                var fill = Ui.Solid("HpFill", track.transform, Theme.Seal);
                fill.raycastTarget = false;
                var rt = fill.rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.sizeDelta = new Vector2(hpBarW * pct, 0f);
            }

            // 上一局的选择：三格小读数，只给结论不给读数表
            Color banColor = director.Ban <= 0
                ? Theme.WithAlpha(paper, 0.50f)
                : Theme.SeriesColor((CardSeries)director.Ban);
            BuildMiniStat("DiffStat", left, -462f, "难 度", DifficultyName(director.Difficulty),
                Theme.WithAlpha(paper, 0.86f));
            BuildMiniStat("StarterStat", left + 340f, -462f, "起 手",
                director.Endless ? "新 春" : DeckRules.StarterName(director.StarterIndex),
                Theme.WithAlpha(paper, 0.86f));
            BuildMiniStat("BanStat", left + 680f, -462f, "禁 选",
                director.Ban <= 0 ? "不 禁" : Series.DisplayName((CardSeries)director.Ban), banColor);

            var sectionRule = Ui.Solid("SectionRule", Root, Theme.WithAlpha(paper, 0.12f));
            sectionRule.raycastTarget = false;
            var srRt = sectionRule.rectTransform;
            srRt.anchorMin = new Vector2(0f, 1f);
            srRt.anchorMax = new Vector2(1f, 1f);
            srRt.pivot = new Vector2(0f, 1f);
            srRt.offsetMin = new Vector2(left, -566f);
            srRt.offsetMax = new Vector2(-left, -564.5f);

            // 两个行动行：左缘色条 + 大序号 + 标题/说明 + 箭头
            ActionRow("Continue", -590f, 124f, 56, "01", "继 续 冒 险",
                "从 " + ChapterLabel(director) + " · 第 " + (director.Floor + 1) + " 层 出 发",
                Theme.Accent, true, Continue);
            ActionRow("Restart", -738f, 100f, 40, "02", "重 开 一 局",
                "放 弃 当 前 进 度 ， 重 新 选 择 难 度 与 起 手",
                Theme.WithAlpha(paper, 0.34f), false, ConfirmRestart);
        }

        private void BuildMiniStat(string name, float x, float top, string label, string value, Color valueColor)
        {
            Color paper = Theme.Paper;
            var cap = Ui.Label(name + "Label", Root, label, Theme.Caption, Theme.WithAlpha(paper, 0.42f),
                TextAlignmentOptions.Left);
            cap.characterSpacing = 4f;
            Ui.Fixed(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, top), new Vector2(200f, 30f));

            var val = Ui.Label(name + "Value", Root, value, Theme.H4, valueColor, TextAlignmentOptions.Left);
            val.characterSpacing = 2f;
            Ui.Fixed(val.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, top - 32f), new Vector2(400f, 40f));
        }

        private void ActionRow(string name, float top, float height, int indexSize, string index,
            string title, string detail, Color accent, bool primary, System.Action onClick)
        {
            const float left = HollowUi.PickerLeft;
            Color paper = Theme.Paper;

            var row = Ui.Node(name, Root);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.offsetMin = new Vector2(left, top - height);
            row.offsetMax = new Vector2(-left, top);

            var stripe = Ui.Solid("Stripe", row, accent);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(primary ? 6f : 5f, height - (primary ? 44f : 40f)));

            var idx = Ui.Label("Index", row, index, indexSize,
                primary ? accent : Theme.WithAlpha(paper, 0.42f), TextAlignmentOptions.Left);
            idx.fontStyle = FontStyles.Bold;
            idx.characterSpacing = 2f;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(36f, 0f), new Vector2(indexSize + 44f, indexSize + 16f));

            float textX = primary ? 154f : 146f;
            var titleLabel = Ui.Label("Title", row, title, primary ? 44 : Theme.H3,
                primary ? paper : Theme.WithAlpha(paper, 0.84f), TextAlignmentOptions.Left);
            titleLabel.characterSpacing = 4f;
            Ui.Fixed(titleLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(textX, 20f), new Vector2(1200f, 62f));

            var detailLabel = Ui.Label("Detail", row, detail, primary ? Theme.Body : Theme.Caption,
                Theme.WithAlpha(paper, 0.56f), TextAlignmentOptions.Left);
            detailLabel.characterSpacing = primary ? 2f : 1f;
            Ui.Fixed(detailLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(textX + 2f, -30f), new Vector2(1200f, 42f));

            var arrow = Ui.Label("Arrow", row, "→", primary ? 60 : 42, Theme.WithAlpha(accent, 0.9f),
                TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(primary ? -36f : -30f, 0f), new Vector2(84f, 72f));

            var rule = Ui.Solid("Rule", row, Theme.WithAlpha(paper, primary ? 0.16f : 0.10f));
            rule.raycastTarget = false;
            var ruleRt = rule.rectTransform;
            ruleRt.anchorMin = new Vector2(0f, 0f);
            ruleRt.anchorMax = new Vector2(1f, 0f);
            ruleRt.pivot = new Vector2(0f, 0f);
            ruleRt.offsetMin = Vector2.zero;
            ruleRt.offsetMax = new Vector2(0f, 1.5f);

            HollowUi.RowHit(row, () =>
            {
                Tween.Punch(row, 0.02f, 0.2f);
                onClick();
            }, onHover: on =>
            {
                titleLabel.color = primary ? paper : Theme.WithAlpha(paper, on ? 1f : 0.84f);
                detailLabel.color = Theme.WithAlpha(paper, on ? 0.82f : 0.56f);
                float arrowX = (primary ? -36f : -30f) - (on ? 14f : 0f);
                arrow.rectTransform.anchoredPosition = new Vector2(arrowX, 0f);
                arrow.color = Theme.WithAlpha(accent, on ? 1f : 0.9f);
                rule.color = Theme.WithAlpha(paper, on ? 0.32f : (primary ? 0.16f : 0.10f));
            });
        }

        // ---------------------------------------------------------------- 新局配置：难度 + 起手 + 禁选 + 开始

        /// <summary>三行配置与开始按钮；返回开始按钮的顶边坐标（供返回链接对齐）。</summary>
        private float BuildConfigure(RunDirector director)
        {
            const float left = HollowUi.PickerLeft;
            Color paper = Theme.Paper;

            loadoutRoot = Ui.Node("Loadout", Root);
            loadoutRoot.anchorMin = new Vector2(0f, 1f);
            loadoutRoot.anchorMax = new Vector2(1f, 1f);
            loadoutRoot.pivot = new Vector2(0f, 1f);
            loadoutRoot.offsetMin = new Vector2(left, -520f);
            loadoutRoot.offsetMax = new Vector2(left, -176f);
            BuildLoadoutRows();

            float ctaTop = -560f;
            if (hasRun)
            {
                ctaTop = -636f;

                var warnMark = Ui.Solid("WarnMark", Root, Theme.Danger);
                warnMark.raycastTarget = false;
                Ui.Fixed(warnMark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(left, ctaTop + 62f), new Vector2(6f, 36f));

                var warn = Ui.Label("Warn", Root,
                    ChapterLabel(director) + " · 第 " + (director.Floor + 1) + " 层 存 档 将 被 放 弃",
                    Theme.H4, Theme.Danger, TextAlignmentOptions.Left);
                warn.characterSpacing = 2f;
                Ui.Fixed(warn.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(left + 22f, ctaTop + 56f), new Vector2(1100f, 48f));
            }

            var start = Ui.PrimaryButton("Start", Root, wantEndless ? "开 始 无 限 年" : "开 始 冒 险",
                Theme.H3, StartFresh);
            Ui.Fixed(start.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, ctaTop), new Vector2(560f, 108f));

            return ctaTop;
        }

        private void BuildLoadoutRows()
        {
            if (loadoutRoot == null)
            {
                return;
            }

            Ui.ClearChildren(loadoutRoot);

            Color paper = Theme.Paper;
            Color soft = Theme.WithAlpha(paper, 0.50f);
            bool canEdit = editable;
            const float valueX = 160f;

            // ---- 难度：三档文字选项（选中项加粗 + 朱红短杠），读数同一行靠右 ----
            RowLabel(loadoutRoot, "难 度", 30f, soft);

            string[] segNames = { "简 单", "普 通", "困 难" };
            const float segW = 180f;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                bool selected = difficulty == i;
                var seg = Ui.Node("Diff" + i, loadoutRoot);
                Ui.Fixed(seg, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(valueX + i * segW, -8f), new Vector2(segW, 56f));

                var segLabel = Ui.Label("T", seg, segNames[i], Theme.H4,
                    Theme.WithAlpha(paper, selected ? (canEdit ? 0.96f : 0.66f) : (canEdit ? 0.42f : 0.28f)),
                    TextAlignmentOptions.Left);
                segLabel.characterSpacing = 2f;
                if (selected)
                {
                    segLabel.fontStyle = FontStyles.Bold;
                }

                Ui.Fixed(segLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 2f), new Vector2(segW, 48f));

                if (selected)
                {
                    var underline = Ui.Solid("Mark", seg, Theme.WithAlpha(Theme.Seal, canEdit ? 0.95f : 0.60f));
                    underline.raycastTarget = false;
                    Ui.Fixed(underline.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(2f, 0f), new Vector2(58f, 3f));
                }

                if (canEdit)
                {
                    HollowUi.RowHit(seg, () =>
                    {
                        difficulty = index;
                        BuildLoadoutRows();
                    });
                }
            }

            var ro = Ui.Label("Readout", loadoutRoot, DifficultyReadout(difficulty), Theme.Caption,
                Theme.WithAlpha(paper, 0.62f), TextAlignmentOptions.Right);
            ro.rectTransform.anchorMin = new Vector2(1f, 1f);
            ro.rectTransform.anchorMax = new Vector2(1f, 1f);
            ro.rectTransform.pivot = new Vector2(1f, 1f);
            ro.rectTransform.anchoredPosition = new Vector2(-124f, -26f);
            ro.rectTransform.sizeDelta = new Vector2(820f, 42f);

            var diffRule = Ui.Solid("DiffRule", loadoutRoot, Theme.WithAlpha(paper, 0.10f));
            diffRule.raycastTarget = false;
            var drRt = diffRule.rectTransform;
            drRt.anchorMin = new Vector2(0f, 1f);
            drRt.anchorMax = new Vector2(1f, 1f);
            drRt.pivot = new Vector2(0f, 1f);
            drRt.offsetMin = new Vector2(0f, -110f);
            drRt.offsetMax = new Vector2(0f, -109f);

            // ---- 起手 ----
            RowLabel(loadoutRoot, "起 手", 152f, soft);
            string starterText = wantEndless ? "新 春" : DeckRules.StarterName(starter);
            BuildValueRow("StarterRow", 122f, starterText, canEdit && !wantEndless, OpenStarterPicker,
                Theme.Seal);

            // ---- 禁选 ----
            RowLabel(loadoutRoot, "禁 选", 264f, soft);
            string banText = ban <= 0 ? "不 禁" : Series.DisplayName((CardSeries)ban);
            Color banColor = ban <= 0 ? Theme.WithAlpha(paper, 0.36f) : Theme.SeriesColor((CardSeries)ban);
            BuildValueRow("BanRow", 234f, banText, canEdit, OpenBanPicker, banColor);
        }

        private static void RowLabel(Transform parent, string text, float y, Color color)
        {
            var label = Ui.Label("Label", parent, text, Theme.Caption, color, TextAlignmentOptions.Left);
            label.characterSpacing = 3f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -y), new Vector2(136f, 40f));
        }

        private void BuildValueRow(string name, float top, string text, bool canEdit,
            System.Action onClick, Color swatchColor)
        {
            Color paper = Theme.Paper;
            var row = Ui.Node(name, loadoutRoot);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0f, 1f);
            row.offsetMin = new Vector2(0f, -(top + 100f));
            row.offsetMax = new Vector2(0f, -top);

            const float labelX = 190f;
            var bar = Ui.Solid("Swatch", row, canEdit ? swatchColor : Theme.WithAlpha(swatchColor, 0.45f));
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(162f, 0f), new Vector2(5f, 34f));

            var label = Ui.Label("Value", row, text, Theme.H4,
                Theme.WithAlpha(paper, canEdit ? 0.94f : 0.50f), TextAlignmentOptions.Left);
            label.characterSpacing = 2f;
            var lblRt = label.rectTransform;
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(1f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.offsetMin = new Vector2(labelX, -26f);
            lblRt.offsetMax = new Vector2(-120f, 26f);

            var line = Ui.Solid("Rule", row, Theme.WithAlpha(paper, canEdit ? 0.14f : 0.08f));
            line.raycastTarget = false;
            var lineRt = line.rectTransform;
            lineRt.anchorMin = new Vector2(0f, 0f);
            lineRt.anchorMax = new Vector2(1f, 0f);
            lineRt.pivot = new Vector2(0f, 0f);
            lineRt.offsetMin = Vector2.zero;
            lineRt.offsetMax = new Vector2(0f, 1f);

            var arrow = Ui.Label("Arrow", row, "→", Theme.H3, Theme.WithAlpha(paper, 0.38f),
                TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-48f, 0f), new Vector2(80f, 52f));

            if (!canEdit)
            {
                arrow.text = string.Empty;
                return;
            }

            HollowUi.RowHit(row, () => onClick?.Invoke(), onHover: on =>
            {
                label.color = Theme.WithAlpha(paper, on ? 1f : 0.94f);
                arrow.color = Theme.WithAlpha(paper, on ? 0.9f : 0.38f);
                arrow.rectTransform.anchoredPosition = new Vector2(on ? -56f : -48f, 0f);
                line.color = Theme.WithAlpha(paper, on ? 0.30f : 0.14f);
            });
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

        private void Continue()
        {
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
        private const float PickerLeft = HollowUi.PickerLeft;
        private const float PickerRowH = 66f;

        private ScrollRect pickerScroll;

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

            HollowUi.PickerHeader(pickerRoot, title, caption, Theme.WithAlpha(Theme.Paper, 0.46f));

            // 列表放进滚动容器，顶在 PickerHeader 细线下方，底停在底部按钮之上：
            // 不按绝对坐标裸排 15 行，任何屏幕逻辑高度都不会与「确定/取消」重叠。
            RectTransform content;
            pickerScroll = Ui.VerticalScroll("List", pickerRoot, out content);
            var listRt = pickerScroll.GetComponent<RectTransform>();
            listRt.anchorMin = new Vector2(0f, 0f);
            listRt.anchorMax = new Vector2(1f, 1f);
            listRt.pivot = new Vector2(0f, 1f);
            listRt.offsetMin = new Vector2(PickerLeft, 132f);
            listRt.offsetMax = new Vector2(-PickerLeft, -152f);
            var vlg = content.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.spacing = 0f;
                vlg.padding = new RectOffset(0, 0, 0, 0);
            }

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

            pickerScroll = null;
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
                    StarterDeckSummary(i), Theme.Paper);
            }

            AddPickerActions();
            LayoutRebuilder.ForceRebuildLayoutImmediate(pickerScroll.content);
            int initial = pickerKind == PickerKind.Starter ? pendingStarter : pendingBan;
            SnapPickerTo(initial);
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

                AddPickerRow(i, (i + 1).ToString("00"), text, null, Theme.Lighten(accent, 0.22f));
            }

            AddPickerActions();
            LayoutRebuilder.ForceRebuildLayoutImmediate(pickerScroll.content);
            int initial = pickerKind == PickerKind.Starter ? pendingStarter : pendingBan;
            SnapPickerTo(initial);
            RefreshPickerSelection();
        }

        private void AddPickerRow(int slot, string indexText, string nameText, string metaText, Color nameColor)
        {
            var row = Ui.Node("Row" + slot, pickerScroll.content);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = PickerRowH;
            le.preferredHeight = PickerRowH;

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
                Vector2.zero, new Vector2(6f, PickerRowH - 20f));

            var idx = Ui.Label("Index", row, indexText, Theme.H3, Theme.Paper, TextAlignmentOptions.Left);
            idx.fontStyle = FontStyles.Bold;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(26f, 0f), new Vector2(78f, 50f));

            var name = Ui.Label("Name", row, nameText, Theme.H4, nameColor, TextAlignmentOptions.Left);
            name.characterSpacing = 3f;
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(118f, 0f), new Vector2(220f, 50f));

            TextMeshProUGUI meta = null;
            if (!string.IsNullOrEmpty(metaText))
            {
                meta = Ui.Label("Meta", row, metaText, Theme.Caption, Theme.Paper, TextAlignmentOptions.Left);
                meta.textWrappingMode = TextWrappingModes.NoWrap;
                meta.overflowMode = TextOverflowModes.Ellipsis;
                var mr = meta.rectTransform;
                mr.anchorMin = new Vector2(0f, 0.5f);
                mr.anchorMax = new Vector2(1f, 0.5f);
                mr.pivot = new Vector2(0f, 0.5f);
                mr.offsetMin = new Vector2(372f, -24f);
                mr.offsetMax = new Vector2(-88f, 24f);
            }

            var check = Ui.Label("Check", row, "√", Theme.H3, Theme.Seal, TextAlignmentOptions.Right);
            Ui.Fixed(check.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(64f, 50f));

            var line = Ui.Solid("Rule", row, Theme.WithAlpha(Theme.Paper, 0.10f));
            line.raycastTarget = false;
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0f, 0f);
            lr.anchorMax = new Vector2(1f, 0f);
            lr.pivot = new Vector2(0f, 0f);
            lr.offsetMin = Vector2.zero;
            lr.offsetMax = new Vector2(0f, 1f);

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
                new Vector2(PickerLeft, 30f), new Vector2(280f, 72f));

            var cancel = Ui.GhostButton("Cancel", pickerRoot, "取 消", Theme.Body, ClosePicker);
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(PickerLeft + 296f, 30f), new Vector2(240f, 72f));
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

            EnsurePickerRowVisible();
        }

        private void SnapPickerTo(int index)
        {
            if (pickerScroll == null || pickerScroll.content == null)
            {
                return;
            }

            float viewH = pickerScroll.viewport != null ? pickerScroll.viewport.rect.height : 600f;
            float target = index * PickerRowH - viewH * 0.4f + PickerRowH * 0.5f;
            SetPickerOffset(target);
        }

        private void EnsurePickerRowVisible()
        {
            if (pickerScroll == null || pickerScroll.content == null)
            {
                return;
            }

            int index = pickerKind == PickerKind.Starter ? pendingStarter : pendingBan;
            float viewH = pickerScroll.viewport != null ? pickerScroll.viewport.rect.height : 600f;
            float cur = pickerScroll.content.anchoredPosition.y;
            float top = index * PickerRowH;
            float bottom = top + PickerRowH;
            if (top < cur - 1f)
            {
                SetPickerOffset(top);
            }
            else if (bottom > cur + viewH)
            {
                SetPickerOffset(bottom - viewH);
            }
        }

        private void SetPickerOffset(float offset)
        {
            float viewH = pickerScroll.viewport != null ? pickerScroll.viewport.rect.height : 600f;
            float contentH = Mathf.Max(pickerScroll.content.rect.height, pickerRows.Count * PickerRowH);
            float clamped = Mathf.Clamp(offset, 0f, Mathf.Max(0f, contentH - viewH));
            pickerScroll.StopMovement();
            pickerScroll.verticalNormalizedPosition = contentH > viewH
                ? 1f - clamped / (contentH - viewH)
                : 1f;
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
