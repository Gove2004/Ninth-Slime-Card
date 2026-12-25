using Slime.Core;
using TMPro;
using UnityEngine;

namespace Slime.Game
{
    /// <summary>
    /// 篝火。二选一：回血 or 升级一张牌。
    /// 这个选择的张力在于——血量和牌组强度在长局里互相挤占，玩家得自己判断哪边更缺。
    /// 选项是两条纯文字行：左缘色条、大序号、标题与收益读数，不画选项卡片。
    /// </summary>
    public sealed class RestScreen : NodeScreen
    {
        private RectTransform body;
        private bool resolved;

        protected override string Title { get { return "篝 火"; } }

        public override string BgKey { get { return "bg_rest"; } }

        protected override Color Accent { get { return Theme.Accent; } }

        protected override void BuildContent(RectTransform panel)
        {
            body = panel;
            Render();
        }

        private void Render()
        {
            Ui.ClearChildren(body);

            var director = App.Director;
            // 必须问 Director 要实际数值：这里写死公式的话，调平衡时界面上的
            // 「回复 N」会和真正回的血对不上，玩家看到的就是假信息。
            int heal = director.RestHealPreview;
            // 满血时回血毫无收益，显示「+57」只会误导玩家以为还有得赚。
            int actual = Mathf.Min(heal, director.HpMax - director.Hp);
            bool full = actual <= 0;

            BuildVitals(director, actual, full);

            if (resolved)
            {
                var leave = BottomButton(body, "继 续 前 行", 0f, new Vector2(460f, 92f), true);
                leave.onClick.AddListener(Leave);
                return;
            }

            BuildOption("Rest", !full, "01", "歇 脚", "回 复 " + actual + " 点 生 命",
                full ? "生命已满，休息不会有收益" : "火光能撑到天亮",
                Theme.Accent, -196f, OnRest);
            BuildOption("Forge", true, "02", "锻 造", "升 级 一 张 牌",
                "数值提高，费用不变", Theme.Gold, -332f, OnForge);
        }

        // ---------------------------------------------------------------- 左上：生命读数

        private void BuildVitals(RunDirector director, int actual, bool full)
        {
            var cap = Ui.Label("HpCap", body, "生 命", Theme.Caption, Theme.TextFaint, TextAlignmentOptions.Left);
            cap.characterSpacing = 5f;
            Ui.Fixed(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -16f), new Vector2(220f, 32f));

            var hp = Ui.Label("HpValue", body, director.Hp + " / " + director.HpMax, 76,
                full ? Theme.Accent : Theme.Paper, TextAlignmentOptions.Left);
            hp.fontStyle = FontStyles.Bold;
            Ui.Fixed(hp.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -52f), new Vector2(520f, 96f));

            string hint = full ? "已 满" : "可 回 复 " + actual;
            var note = Ui.Label("HpNote", body, hint, Theme.H4, full ? Theme.Accent : Theme.TextDim,
                TextAlignmentOptions.Left);
            note.characterSpacing = 3f;
            Ui.Fixed(note.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(490f, -106f), new Vector2(420f, 40f));

            var rule = Ui.Solid("HpRule", body, Theme.WithAlpha(Theme.Paper, 0.13f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -176f), new Vector2(1240f, 1f));
        }

        // ---------------------------------------------------------------- 选项行：无底板，靠左缘色条与细线成行

        private void BuildOption(string name, bool enabled, string index, string title, string highlight, string note,
            Color accent, float top, System.Action onClick)
        {
            const float width = 1300f;
            const float h = 116f;
            Color accentOn = enabled ? accent : Theme.WithAlpha(Theme.Darken(accent, 0.55f), 0.75f);

            var row = Ui.Node(name, body);
            Ui.Fixed(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, top), new Vector2(width, h));

            var bar = Ui.Solid("Accent", row, accentOn);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(5f, h - 36f));

            var idx = Ui.Label("Index", row, index, 44, Theme.WithAlpha(accentOn, 0.88f), TextAlignmentOptions.Left);
            idx.fontStyle = FontStyles.Bold;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(30f, 2f), new Vector2(80f, 50f));

            var t = Ui.Label("Title", row, title, Theme.H2 - 4,
                enabled ? Theme.Paper : Theme.TextFaint, TextAlignmentOptions.Left);
            t.characterSpacing = 3f;
            Ui.Fixed(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(126f, 18f), new Vector2(300f, 52f));

            var hl = Ui.Label("Highlight", row, highlight, Theme.H4,
                enabled ? accent : Theme.TextFaint, TextAlignmentOptions.Left);
            hl.characterSpacing = 2f;
            Ui.Fixed(hl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(408f, 18f), new Vector2(520f, 40f));

            var noteLabel = Ui.Label("Note", row, note, Theme.Body,
                enabled ? Theme.TextDim : Theme.TextFaint, TextAlignmentOptions.Left);
            Ui.Fixed(noteLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(128f, -26f), new Vector2(width - 220f, 34f));

            var rule = Ui.Solid("Rule", row, Theme.WithAlpha(Theme.Paper, 0.10f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(width, 1f));

            if (!enabled)
            {
                return;
            }

            var arrow = Ui.Label("Arrow", row, "→", Theme.H2,
                Theme.WithAlpha(Theme.Paper, 0.42f), TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-12f, 0f), new Vector2(56f, 48f));

            HollowUi.RowHit(row, () =>
            {
                Tween.Punch(row, 0.04f, 0.2f);
                onClick();
            }, onHover: on =>
            {
                arrow.color = Theme.WithAlpha(Theme.Paper, on ? 0.92f : 0.42f);
                arrow.rectTransform.anchoredPosition = new Vector2(on ? -26f : -12f, 0f);
                noteLabel.color = on ? Theme.Paper : Theme.TextDim;
            });
        }

        private void OnRest()
        {
            App.Audio.PlaySfx("heal");
            int healed = App.Director.RestHeal();
            App.Toast("回复 " + healed + " 点生命");
            resolved = true;
            Render();
        }

        private void OnForge()
        {
            resolved = true;
            ShowUpgradePicker();
        }

        /// <summary>列出可升级的牌，点一张就升它。摊开真实卡面：卡图、费用、卡名与当前数值一并可见。</summary>
        private void ShowUpgradePicker()
        {
            Ui.ClearChildren(body);

            var director = App.Director;

            var title = Ui.Label("Pick", body, "选 择 一 张 牌 升 级", Theme.H3, Theme.Paper, TextAlignmentOptions.Left);
            title.characterSpacing = 4f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -12f), new Vector2(900f, 46f));

            var mark = Ui.Solid("PickMark", body, Theme.Gold);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -62f), new Vector2(72f, 4f));

            RectTransform content;
            var scroll = Ui.VerticalScroll("List", body, out content);
            Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, -96f), new Vector2(1600f, 700f));

            var grid = HollowUi.CardGrid(content, director.Deck.Count);
            for (int i = 0; i < director.Deck.Count; i++)
            {
                var card = director.Deck[i];
                int index = i;
                bool maxed = card.Level > 0;
                var view = HollowUi.CardCell(grid, card, v =>
                {
                    App.Audio.PlaySfx("reward");
                    App.Director.UpgradeCard(index);
                    App.Toast("已升级《" + card.Name + "》");
                    resolved = true;
                    Render();
                });

                if (view == null)
                {
                    continue;
                }

                if (maxed)
                {
                    view.SetDimmed(true);
                    view.SetInteractive(false);
                    HollowUi.CardCellTag(view.Root, "已 升 级", Theme.Gold);
                }
            }

            HollowUi.PadCardGrid(grid, director.Deck.Count);

            var skip = Ui.GhostButton("Skip", body, "不 升 级 ， 直 接 前 进", Theme.H3, Leave);
            Ui.Fixed(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -8f), new Vector2(460f, 74f));
        }
    }
}
