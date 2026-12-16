using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 模式选择。外观是一张两幕戏单：左侧竖排栏目标题，右侧两条通栏剧目——
    /// 大序号、大字剧名、一句体量信息，最右一枚箭头。不画两块居中的"选项卡"。
    /// </summary>
    public sealed class ModeSelectScreen : Screen
    {
        protected override void Build()
        {
            // 左缘压暗，给竖排栏目标题让出暗部；右侧两条通栏直接压在场景上
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.80f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(1040f, 1080f));

            // 左侧竖排栏目标题 + 一道短竖线
            var rail = Ui.Label("Rail", Root, Ui.Vert("选择模式"), 46, Theme.Paper, TextAlignmentOptions.Top);
            rail.lineSpacing = -8f;
            rail.characterSpacing = 0f;
            Ui.Fixed(rail.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -96f), new Vector2(70f, 300f));

            var railRule = Ui.Solid("RailRule", Root, Theme.Accent);
            railRule.raycastTarget = false;
            Ui.Fixed(railRule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(136f, -110f), new Vector2(4f, 116f));

            var back = Ui.LinkButton("Back", Root, "返 回", Theme.Body, () => App.Pop());
            Ui.Fixed(back.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72f, -48f), new Vector2(160f, 48f));

            // 两幕：通栏、左对齐、右侧箭头
            Act("Adventure", "01", "冒 险", "四 章 · 四 十 八 层", Theme.Accent, 176f, () => Choose(false));
            Act("Endless", "02", "无 限 年", "没 有 终 点 · 每 十 层 一 位 首 领", Theme.Gold, 524f, () => Choose(true));
        }

        private void Act(string name, string index, string title, string meta, Color accent, float top, System.Action onClick)
        {
            var band = Ui.Ticket(name, Root, 16,
                Theme.WithAlpha(Theme.Darken(accent, 0.92f), 0.96f), Theme.WithAlpha(accent, 0.42f), 1, true);
            Ui.Fixed(band.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(360f, -top), new Vector2(1460f, 316f));

            var btn = band.gameObject.AddComponent<Button>();
            btn.targetGraphic = band;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(() =>
            {
                if (GameApp.I != null)
                {
                    GameApp.I.Audio.PlaySfx("ui_click");
                }

                Tween.Punch(band.rectTransform, 0.03f, 0.2f);
                onClick();
            });

            // 左缘一道实色竖条：这一行的身份色，不再靠边框和底纹
            var stripe = Ui.Solid("Stripe", band.transform, accent);
            stripe.raycastTarget = false;
            Ui.Fixed(stripe.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(7f, 316f));

            var idx = Ui.Label("Index", band.transform, index, 108, Theme.WithAlpha(accent, 0.95f),
                TextAlignmentOptions.Left);
            idx.characterSpacing = 2f;
            Ui.Fixed(idx.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(54f, 0f), new Vector2(180f, 150f));

            var label = Ui.Label("Title", band.transform, title, 98, Theme.Paper, TextAlignmentOptions.Left);
            label.characterSpacing = 6f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(250f, 26f), new Vector2(760f, 128f));

            var sub = Ui.Label("Meta", band.transform, meta, Theme.Body, Theme.WithAlpha(Theme.Paper, 0.62f),
                TextAlignmentOptions.Left);
            sub.characterSpacing = 3f;
            Ui.Fixed(sub.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(254f, -78f), new Vector2(1000f, 36f));

            var arrow = Ui.Label("Arrow", band.transform, "→", 70, Theme.WithAlpha(accent, 0.9f),
                TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-56f, 0f), new Vector2(90f, 80f));

            band.rectTransform.localScale = Vector3.one * 0.97f;
            Tween.Scale(band.rectTransform, 0.97f, 1f, 0.34f, Easing.OutBack, null, top > 300f ? 0.1f : 0.02f);
            Tween.FadeIn(band, 0.3f, top > 300f ? 0.1f : 0.02f);
        }

        private void Choose(bool endless)
        {
            // 手上有局才需要确认屏；空档期直接开新局进章节
            if (App.Director.DeckCount > 0)
            {
                App.Push(new RunConfirmScreen(endless));
                return;
            }

            StartAndEnter(endless);
        }

        private void StartAndEnter(bool endless)
        {
            App.Director.StartNewRun(endless);
            App.PersistMeta();
            App.Replace(new ChapterScreen());
        }
    }
}
