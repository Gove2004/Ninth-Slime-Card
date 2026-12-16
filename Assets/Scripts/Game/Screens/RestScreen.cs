using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 篝火。二选一：回血 or 升级一张牌。
    /// 这个选择的张力在于——血量和牌组强度在长局里互相挤占，玩家得自己判断哪边更缺。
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

            BuildOption("Rest", !full, "歇 脚", "回 复 " + actual + " 点 生 命",
                full ? "生命已满，休息不会有收益" : "火光能撑到天亮",
                Theme.Accent, 0f, -206f, 1180f, OnRest);
            BuildOption("Forge", true, "锻 造", "升 级 一 张 牌",
                "数值提高，费用不变", Theme.Gold, 44f, -430f, 1080f, OnForge);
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

        // ---------------------------------------------------------------- 选项卡：左色块大字 + 右文

        private void BuildOption(string name, bool enabled, string title, string highlight, string note,
            Color accent, float x, float top, float width, System.Action onClick)
        {
            const float h = 204f;

            var face = Ui.Ticket(name, body, 18,
                Theme.WithAlpha(enabled ? Theme.Panel : Theme.PanelSunken, 0.95f),
                Theme.WithAlpha(enabled ? accent : Theme.Border, enabled ? 0.55f : 0.8f), 1, enabled);
            Ui.Fixed(face.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, top), new Vector2(width, h));

            // 左侧色块：一个字压满，作为这一项的图章
            var block = Ui.Ticket("Block", face.transform, 12,
                Theme.WithAlpha(enabled ? accent : Theme.Darken(accent, 0.65f), enabled ? 0.94f : 0.5f),
                Color.clear, 0);
            Ui.Fixed(block.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(164f, 164f));

            var glyph = Ui.Label("Glyph", block.transform, title.Substring(0, 1), 84,
                enabled ? Theme.WithAlpha(Theme.Ink, 0.88f) : Theme.WithAlpha(Theme.Ink, 0.45f),
                TextAlignmentOptions.Center);
            glyph.fontStyle = FontStyles.Bold;
            Ui.Stretch(glyph.rectTransform, 0f, 0f, 0f, 0f);

            var t = Ui.Label("Title", face.transform, title, Theme.H2 - 4,
                enabled ? Theme.Paper : Theme.TextFaint, TextAlignmentOptions.Left);
            t.characterSpacing = 3f;
            Ui.Fixed(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(228f, 40f), new Vector2(width - 280f, 58f));

            var hl = Ui.Label("Highlight", face.transform, highlight, Theme.H4,
                enabled ? accent : Theme.TextFaint, TextAlignmentOptions.Left);
            hl.characterSpacing = 2f;
            Ui.Fixed(hl.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(228f, -18f), new Vector2(width - 280f, 38f));

            var n = Ui.Label("Note", face.transform, note, Theme.Body,
                enabled ? Theme.TextDim : Theme.TextFaint, TextAlignmentOptions.Left);
            Ui.Fixed(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(228f, -64f), new Vector2(width - 280f, 34f));

            if (enabled)
            {
                var btn = face.gameObject.AddComponent<Button>();
                btn.targetGraphic = face;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
                btn.onClick.AddListener(() =>
                {
                    App.Audio.PlaySfx("ui_click");
                    Tween.Punch(face.rectTransform, 0.06f, 0.2f);
                    onClick();
                });
            }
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

        /// <summary>列出可升级的牌，点一张就升它。</summary>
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
            Ui.Fixed(scroll.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 2f), new Vector2(1440f, 660f));

            for (int i = 0; i < director.Deck.Count; i++)
            {
                var card = director.Deck[i];
                bool maxed = card.Level > 0;
                var row = BuildRow(content, card, maxed);
                if (row != null)
                {
                    int index = i;
                    var btn = row.gameObject.AddComponent<Button>();
                    btn.targetGraphic = row.GetComponent<Image>();
                    if (!maxed)
                    {
                        btn.onClick.AddListener(() =>
                        {
                            App.Audio.PlaySfx("reward");
                            App.Director.UpgradeCard(index);
                            App.Toast("已升级《" + card.Name + "》");
                            resolved = true;
                            Render();
                        });
                    }
                }
            }

            var skip = Ui.GhostButton("Skip", body, "不 升 级 ，直 接 前 进", Theme.H3, Leave);
            Ui.Fixed(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -8f), new Vector2(460f, 74f));
        }

        private RectTransform BuildRow(RectTransform parent, CardInstance card, bool maxed)
        {
            Color series = Theme.SeriesColor(card.Def.Series);

            var img = Ui.Ticket("Row", parent, 10,
                Theme.WithAlpha(Theme.Darken(series, 0.78f), maxed ? 0.45f : 0.92f),
                Theme.WithAlpha(series, maxed ? 0.25f : 0.55f), 1, !maxed);
            Ui.FixedSize(img.gameObject, 1420f, 68f);

            // 左缘系列色竖条
            var bar = Ui.Solid("SeriesBar", img.transform, maxed ? Theme.WithAlpha(series, 0.35f) : series);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(5f, 42f));

            var cost = Ui.Label("Cost", img.transform, card.Cost.ToString(), Theme.H3,
                maxed ? Theme.TextFaint : Theme.Lighten(series, 0.45f), TextAlignmentOptions.Center);
            Ui.Fixed(cost.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(46f, 0f), new Vector2(48f, 42f));

            var name = Ui.Label("Name", img.transform, card.Name + (maxed ? "　已 升 级" : ""),
                Theme.H4, maxed ? Theme.TextFaint : Theme.Paper, TextAlignmentOptions.Left);
            Ui.Fixed(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(86f, 12f), new Vector2(520f, 32f));

            var desc = Ui.Label("Desc", img.transform, card.DisplayText, Theme.Caption,
                maxed ? Theme.TextFaint : Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Fixed(desc.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(86f, -18f), new Vector2(1280f, 24f));

            return img.rectTransform;
        }
    }
}
