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

            // 顶栏：左上朱红短杠 + 标题，右上模式与编号，下面一道通栏细线。
            string modeName = director.Endless ? "无 限 年" : "冒 险";
            string title = hasRun ? "存 档 进 程" : "新 的 一 局";
            string caption = hasRun
                ? modeName + " · NO. " + (director.Chapter * 100 + director.Floor + 1)
                : (wantEndless ? "无 限 年" : "冒 险");
            HollowUi.PickerHeader(Root, title, caption, Theme.WithAlpha(Theme.Paper, 0.45f));

            float configTop;
            if (hasRun)
            {
                BuildSummary(director);
                configTop = -496f;
            }
            else
            {
                configTop = -188f;
            }

            loadoutRoot = Ui.Node("Loadout", Root);
            Ui.Fixed(loadoutRoot, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(HollowUi.PickerLeft, configTop), new Vector2(1240f, 210f));
            BuildLoadoutRows();

            if (configMode)
            {
                BuildConfigActions();
            }
            else
            {
                BuildContinueActions();
            }
        }

        // ---------------------------------------------------------------- 存档进度（只读）

        /// <summary>章节、楼层与生命三块大字读数，底部一道通栏细线与新局配置分隔。</summary>
        private void BuildSummary(RunDirector director)
        {
            const float left = HollowUi.PickerLeft;
            Color paper = Theme.Paper;

            string chapterNo = "第 " + "一二三四五六七八九十"[Mathf.Clamp(director.Chapter - 1, 0, 9)] + " 章";
            var chNo = Ui.Label("ChapterNo", Root, chapterNo, Theme.Caption, Theme.WithAlpha(paper, 0.50f),
                TextAlignmentOptions.Left);
            chNo.characterSpacing = 4f;
            Ui.Fixed(chNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -152f), new Vector2(400f, 30f));

            var chName = Ui.Label("ChapterName", Root, director.ChapterName, Theme.H1, paper,
                TextAlignmentOptions.Left);
            chName.characterSpacing = 3f;
            Ui.Fixed(chName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left - 2f, -186f), new Vector2(900f, 70f));

            // 进度：大号楼层数 + 层 + 总数说明
            var floorLabel = Ui.Label("FloorLabel", Root, "进 度", Theme.Caption, Theme.WithAlpha(paper, 0.45f),
                TextAlignmentOptions.Left);
            floorLabel.characterSpacing = 4f;
            Ui.Fixed(floorLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -282f), new Vector2(300f, 30f));

            var floorNo = Ui.Label("FloorNo", Root, (director.Floor + 1).ToString("00"), Theme.Display, paper,
                TextAlignmentOptions.BottomLeft);
            floorNo.fontStyle = FontStyles.Bold;
            Ui.Fixed(floorNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left - 4f, -310f), new Vector2(280f, 118f));

            var floorUnit = Ui.Label("FloorUnit", Root, "层", Theme.H4, Theme.WithAlpha(paper, 0.55f),
                TextAlignmentOptions.Left);
            Ui.Fixed(floorUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 128f, -396f), new Vector2(80f, 40f));

            string total = director.Endless ? "无 尽" : "共 " + EnemyRoster.FloorsPerChapter + " 层";
            var floorTotal = Ui.Label("FloorTotal", Root, total, Theme.Caption, Theme.WithAlpha(paper, 0.42f),
                TextAlignmentOptions.Left);
            floorTotal.characterSpacing = 2f;
            Ui.Fixed(floorTotal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 196f, -400f), new Vector2(240f, 30f));

            var divider = Ui.Solid("Divider", Root, Theme.WithAlpha(paper, 0.12f));
            divider.raycastTarget = false;
            Ui.Fixed(divider.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left + 428f, -292f), new Vector2(1.5f, 112f));

            // 生命：读数 + 朱红血条
            const float hpX = left + 484f;
            var hpLabel = Ui.Label("HpLabel", Root, "生 命", Theme.Caption, Theme.WithAlpha(paper, 0.45f),
                TextAlignmentOptions.Left);
            hpLabel.characterSpacing = 4f;
            Ui.Fixed(hpLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(hpX, -282f), new Vector2(300f, 30f));

            var hpValue = Ui.Label("HpValue", Root, director.Hp + " / " + director.HpMax, 64, paper,
                TextAlignmentOptions.Left);
            hpValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(hpValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(hpX - 2f, -316f), new Vector2(600f, 78f));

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

            var sectionRule = Ui.Solid("SectionRule", Root, Theme.WithAlpha(paper, 0.12f));
            sectionRule.raycastTarget = false;
            Ui.Fixed(sectionRule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -470f), new Vector2(1240f, 1.5f));
        }

        // ---------------------------------------------------------------- 新局配置行（难度 / 起手 / 禁选）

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

            Color paper = Theme.Paper;
            Color soft = Theme.WithAlpha(paper, 0.50f);
            bool canEdit = editable;

            // ---- 难度：三档文字选项（选中项加粗 + 朱红短杠），读数同一行靠右 ----
            RowLabel(loadoutRoot, "难 度", 6f, soft);

            string[] segNames = { "简 单", "普 通", "困 难" };
            const float segX = 120f;
            const float segW = 132f;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                bool selected = difficulty == i;
                var seg = Ui.Node("Diff" + i, loadoutRoot);
                Ui.Fixed(seg, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(segX + i * segW, -2f), new Vector2(segW, 48f));

                var segLabel = Ui.Label("T", seg, segNames[i], Theme.H4,
                    Theme.WithAlpha(paper, selected ? (canEdit ? 0.96f : 0.66f) : (canEdit ? 0.42f : 0.28f)),
                    TextAlignmentOptions.Left);
                segLabel.characterSpacing = 2f;
                if (selected)
                {
                    segLabel.fontStyle = FontStyles.Bold;
                }

                Ui.Fixed(segLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(segW, 40f));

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
                Theme.WithAlpha(paper, 0.46f), TextAlignmentOptions.Left);
            Ui.Fixed(ro.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(segX + 3f * segW + 36f, -14f), new Vector2(680f, 34f));

            // ---- 起手 ----
            RowLabel(loadoutRoot, "起 手", 84f, soft);
            string starterText = wantEndless ? "新 春" : DeckRules.StarterName(starter);
            BuildValueRow("StarterRow", 72f, starterText, canEdit && !wantEndless, OpenStarterPicker,
                Theme.WithAlpha(paper, 0.50f));

            // ---- 禁选 ----
            RowLabel(loadoutRoot, "禁 选", 152f, soft);
            string banText = ban <= 0 ? "不 禁" : Series.DisplayName((CardSeries)ban);
            Color banColor = ban <= 0 ? Theme.WithAlpha(paper, 0.36f) : Theme.SeriesColor((CardSeries)ban);
            BuildValueRow("BanRow", 140f, banText, canEdit, OpenBanPicker, banColor);
        }

        private static void RowLabel(Transform parent, string text, float y, Color color)
        {
            var label = Ui.Label("Label", parent, text, Theme.Caption, color, TextAlignmentOptions.Left);
            label.characterSpacing = 3f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -y), new Vector2(104f, 34f));
        }

        private void BuildValueRow(string name, float y, string text, bool canEdit,
            System.Action onClick, Color swatchColor)
        {
            Color paper = Theme.Paper;
            var row = Ui.Node(name, loadoutRoot);
            Ui.Fixed(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(120f, -y), new Vector2(1120f, 60f));

            var bar = Ui.Solid("Swatch", row, canEdit ? swatchColor : Theme.WithAlpha(swatchColor, 0.45f));
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(2f, 0f), new Vector2(5f, 28f));

            var label = Ui.Label("Value", row, text, Theme.H4,
                Theme.WithAlpha(paper, canEdit ? 0.92f : 0.48f), TextAlignmentOptions.Left);
            label.characterSpacing = 2f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(960f, 40f));

            var line = Ui.Solid("Rule", row, Theme.WithAlpha(paper, canEdit ? 0.16f : 0.08f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(1120f, 1f));

            if (!canEdit)
            {
                return;
            }

            var arrow = Ui.Label("Arrow", row, "→", Theme.H4,
                Theme.WithAlpha(paper, 0.38f), TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-4f, 0f), new Vector2(40f, 36f));

            HollowUi.RowHit(row, () => onClick?.Invoke(), onHover: on =>
            {
                label.color = Theme.WithAlpha(paper, on ? 1f : 0.92f);
                arrow.color = Theme.WithAlpha(paper, on ? 0.85f : 0.38f);
                line.color = Theme.WithAlpha(paper, on ? 0.36f : 0.16f);
            });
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
        private const float PickerLeft = HollowUi.PickerLeft;
        private const float PickerRowW = HollowUi.PickerWidth;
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

            HollowUi.PickerHeader(pickerRoot, title, caption, Theme.WithAlpha(Theme.Paper, 0.42f));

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
