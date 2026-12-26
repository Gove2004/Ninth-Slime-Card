using TMPro;
using UnityEngine;

namespace Slime.Game
{
    /// <summary>
    /// 模式选择。左侧竖排栏目标题，右侧两条纯文字剧目行：大序号、大字剧名、一句体量信息，最右一枚箭头。
    /// 行不画底板与边框，只靠通栏细线分隔、左缘色条定身份；整屏压暗让文字直接压在场景上。
    /// </summary>
    public sealed class ModeSelectScreen : Screen
    {
        protected override void Build()
        {
            // 全屏压暗：城堡背景只留作底纹，右侧文字不靠底框也能读清
            var veil = Ui.Solid("Veil", Root, Theme.WithAlpha(Theme.BgDeep, 0.62f));
            veil.raycastTarget = false;
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);

            // 左缘再压一层渐变，给竖排栏目标题让出暗部
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.80f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(1040f, 1080f));

            // 左侧竖排栏目标题 + 一道短竖线
            var rail = Ui.Label("Rail", Root, Ui.Vert("选择模式"), 46, Theme.Paper, TextAlignmentOptions.Top);
            rail.lineSpacing = -8f;
            rail.characterSpacing = 0f;
            rail.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Fixed(rail.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -96f), new Vector2(70f, 300f));

            var railRule = Ui.Solid("RailRule", Root, Theme.Accent);
            railRule.raycastTarget = false;
            Ui.Fixed(railRule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(136f, -110f), new Vector2(4f, 116f));

            var back = Ui.LinkButton("Back", Root, "返 回", Theme.Body, () =>
            {
                if (App.Depth > 1)
                {
                    App.Pop();
                }
                else
                {
                    App.Replace(new HomeScreen());
                }
            });
            Ui.Fixed(back.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72f, -48f), new Vector2(160f, 48f));

            // 两幕：整行可点，无底板；序号 01 / 02 与箭头用各自的身份色
            Act("Adventure", "01", "冒 险", "四 章 · 四 十 八 层", Theme.Accent, 168f, 0.02f, () => Choose(false));
            Act("Endless", "02", "无 限 年", "没 有 终 点 · 每 十 层 一 位 首 领", Theme.Gold, 512f, 0.10f, () => Choose(true));
        }

        private void Act(string name, string index, string title, string meta, Color accent, float top, float delay,
            System.Action onClick)
        {
            const float left = 360f;
            const float width = 1460f;
            const float height = 316f;

            var row = Ui.Node(name, Root);
            Ui.Fixed(row, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(left, -top), new Vector2(width, height));

            // 左缘一道实色竖条：这一行的身份色
            var stripe = Ui.Solid("Stripe", row, accent);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(6f, height - 96f));

            var idx = Ui.Label("Index", row, index, 112, Theme.WithAlpha(accent, 0.95f), TextAlignmentOptions.Left);
            idx.fontStyle = FontStyles.Bold;
            idx.characterSpacing = 2f;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(44f, 0f), new Vector2(200f, 150f));

            var label = Ui.Label("Title", row, title, 100, Theme.Paper, TextAlignmentOptions.Left);
            label.characterSpacing = 6f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(250f, 26f), new Vector2(760f, 128f));

            var sub = Ui.Label("Meta", row, meta, Theme.Body, Theme.WithAlpha(Theme.Paper, 0.58f),
                TextAlignmentOptions.Left);
            sub.characterSpacing = 3f;
            Ui.Fixed(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(254f, -74f), new Vector2(1000f, 36f));

            var arrow = Ui.Label("Arrow", row, "→", 70, Theme.WithAlpha(accent, 0.9f),
                TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-40f, 0f), new Vector2(90f, 80f));

            // 通栏细线：两幕之间与底部各一条，替代原来的票券边框
            var rule = Ui.Solid("Rule", row, Theme.WithAlpha(Theme.Paper, 0.12f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                Vector2.zero, new Vector2(width, 1.5f));

            HollowUi.RowHit(row, () =>
            {
                Tween.Punch(row, 0.03f, 0.2f);
                onClick();
            }, onHover: on =>
            {
                arrow.rectTransform.anchoredPosition = new Vector2(on ? -22f : -40f, 0f);
                arrow.color = Theme.WithAlpha(accent, on ? 1f : 0.9f);
                sub.color = Theme.WithAlpha(Theme.Paper, on ? 0.82f : 0.58f);
            });

            var group = HollowUi.Group(row, 0f);
            HollowUi.FadeGroup(group, 0f, 1f, 0.30f, delay);
            row.localScale = Vector3.one * 0.97f;
            Tween.Scale(row, 0.97f, 1f, 0.34f, Easing.OutBack, null, delay);
        }

        private void Choose(bool endless)
        {
            // 无论有没有存档都先进确认屏：新局要在这里选难度、起手与禁选
            App.Push(new RunConfirmScreen(endless));
        }
    }
}
