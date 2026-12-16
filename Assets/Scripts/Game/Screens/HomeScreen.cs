using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 主界面 = 标题屏。**零进度信息**——这一局打到哪、对手是谁、剩多少血，
    /// 全部归「存档进程确认」屏；模式归「模式选择」屏。
    ///
    /// 构图是左重右空的戏单：左侧压暗，竖排式标题块贴左缘，纸白 CTA 沉在标题下方；
    /// 右侧整片让给城堡夜景，只留一枚极淡的「09」号码作品牌记号。
    /// </summary>
    public sealed class HomeScreen : Screen
    {
        protected override void Build()
        {
            App.Audio.PlayMusic("title1");

            // 左侧横向压暗：字全部落在暗部，右侧场景保持透亮
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.88f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(1340f, 1080f));

            // 右下角的号码：整屏唯一的「09」记号，低透明度压景不抢字
            var number = Ui.Label("Number", Root, "09", 268, Theme.WithAlpha(Theme.Paper, 0.075f),
                TextAlignmentOptions.BottomRight);
            Ui.Fixed(number.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-84f, 74f), new Vector2(560f, 300f));

            // 眉标：朱红小方块 + 一行字距拉开的题签
            var mark = Ui.Solid("Mark", Root, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -140f), new Vector2(11f, 11f));

            var eyebrow = Ui.Label("Eyebrow", Root, "史 莱 姆 牌 局　·　第 九 张", Theme.Caption,
                Theme.TextDim, TextAlignmentOptions.Left);
            eyebrow.characterSpacing = 4f;
            Ui.Fixed(eyebrow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(166f, -128f), new Vector2(900f, 34f));
            Tween.FadeIn(eyebrow, 0.3f, 0.05f);

            // 标题两行：上行小、下行大，左缘对齐，打破"居中标题 + 下划线"的惯用版式
            var titleTop = Ui.Label("TitleTop", Root, "第 九 张", 60, Theme.Paper, TextAlignmentOptions.Left);
            titleTop.characterSpacing = 8f;
            Ui.Fixed(titleTop.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(134f, -184f), new Vector2(700f, 84f));
            Tween.SlideIn(titleTop.rectTransform, new Vector2(-80f, 0f), 0.5f, 0.10f);
            Tween.FadeIn(titleTop, 0.4f, 0.10f);

            var title = Ui.Label("Title", Root, "史 莱 姆 牌", 122, Theme.Paper, TextAlignmentOptions.Left);
            title.characterSpacing = 2f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(128f, -264f), new Vector2(1000f, 172f));
            Tween.SlideIn(title.rectTransform, new Vector2(-120f, 0f), 0.55f, 0.16f);
            Tween.FadeIn(title, 0.45f, 0.16f);

            // 朱红方印：压在大标题右上角外侧，微微歪着盖上去
            var seal = Ui.Ticket("Seal", Root, 7, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.55f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(742f, -318f), new Vector2(94f, 94f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            var sealText = Ui.Label("SealText", seal.transform, "牌", 50, Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);
            Tween.PopIn(seal.rectTransform, 0.42f, 0.6f, 0.24f);

            // 标题下的细线与一段绿色短杠：品牌色只出现这一小截
            var rule = Ui.Solid("Rule", Root, Theme.WithAlpha(Theme.Paper, 0.20f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -474f), new Vector2(440f, 2f));

            var bar = Ui.Solid("RuleAccent", Root, Theme.Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -472f), new Vector2(88f, 5f));
            Tween.Scale(bar.rectTransform, 0f, 1f, 0.3f, Easing.OutBack, null, 0.42f);

            // CTA：纸白实心块，墨黑字，右端一枚箭头
            var start = Ui.PrimaryButton("Start", Root, "进 入 游 戏", Theme.H3, EnterGame);
            Ui.Fixed(start.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(140f, -528f), new Vector2(430f, 100f));
            var arrow = Ui.Label("Arrow", start.transform, "→", Theme.H3, Theme.Ink, TextAlignmentOptions.Right);
            Ui.Fixed(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-26f, 0f), new Vector2(48f, 40f));
            Tween.SlideIn(start.GetComponent<RectTransform>(), new Vector2(-60f, 0f), 0.45f, 0.48f);
            Tween.FadeIn(start.GetComponent<Image>(), 0.4f, 0.48f);

            BuildFooter();

            // 新春装饰最后挂到 Root，只占屏幕边角空地
            if (Festival.IsActive)
            {
                BuildFestivalDecor();
            }
        }

        /// <summary>页脚：一条细线下的两个文字入口，贴左缘与标题同轴。</summary>
        private void BuildFooter()
        {
            var line = Ui.Solid("FooterRule", Root, Theme.WithAlpha(Theme.Paper, 0.14f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(140f, 164f), new Vector2(440f, 1f));

            FooterLink("Codex", "牌 库", 140f, () => App.Push(new CodexScreen(CodexScreen.Tab.Cards)));
            FooterLink("Settings", "设 置", 300f, () => App.Push(new SettingsScreen()));
        }

        private void FooterLink(string name, string caption, float left, System.Action onClick)
        {
            var btn = Ui.LinkButton(name, Root, caption, Theme.Body, onClick);
            Ui.Fixed(btn.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(left, 96f), new Vector2(130f, 52f));
        }

        // ---------------------------------------------------------------- 行为

        private void EnterGame()
        {
            App.Audio.PlaySfx("ui_click");
            App.Push(new ModeSelectScreen());
        }

        // ---------------------------------------------------------------- 新春装饰

        private void BuildFestivalDecor()
        {
            Color red = Theme.SeriesSpring;
            Color gold = Theme.Gold;

            BuildCouplet(-884f, "辞\n旧\n迎\n新", 0.05f);
            BuildCouplet(884f, "万\n事\n胜\n意", 0.14f);
            BuildLantern(-800f, 0f);
            BuildLantern(800f, 0.12f);

            var fuArt = ArtLib.Decor("fu");
            RectTransform fu;
            if (fuArt != null)
            {
                var fuImg = Ui.Panel("Fu", Root, fuArt, Color.white);
                fuImg.raycastTarget = false;
                fuImg.preserveAspect = true;
                fu = fuImg.rectTransform;
            }
            else
            {
                var plaque = Ui.Ticket("Fu", Root, 8,
                    Theme.WithAlpha(Theme.Darken(red, 0.2f), 0.94f), Theme.WithAlpha(gold, 0.85f), 2);
                var fuText = Ui.Label("FuText", plaque.transform, "福", Theme.H3, gold, TextAlignmentOptions.Center);
                Ui.Fixed(fuText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(130f, 130f));
                fuText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
                fu = plaque.rectTransform;
                fu.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }

            Ui.Fixed(fu, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(560f, 300f), new Vector2(84f, 84f));
            Tween.PopIn(fu, 0.32f, 0.5f, 0.4f);
        }

        private void BuildCouplet(float x, string verticalText, float delay)
        {
            Color red = Theme.SeriesSpring;
            var scrollArt = ArtLib.Decor("couplet");

            RectTransform strip;
            if (scrollArt != null)
            {
                var img = Ui.Panel("Couplet", Root, scrollArt, Color.white);
                img.raycastTarget = false;
                strip = img.rectTransform;
                Ui.Fixed(strip, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, 60f), new Vector2(150f, 560f));
            }
            else
            {
                var plaque = Ui.Ticket("Couplet", Root, 6,
                    Theme.WithAlpha(Theme.Darken(red, 0.15f), 0.94f), Theme.WithAlpha(Theme.Gold, 0.6f), 2);
                strip = plaque.rectTransform;
                Ui.Fixed(strip, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, 60f), new Vector2(64f, 560f));
            }
            Tween.SlideIn(strip, new Vector2(x > 0 ? 120f : -120f, 0f), 0.42f, delay);

            var text = Ui.Label("Text", strip.transform, verticalText, Theme.Body,
                Theme.Gold, TextAlignmentOptions.Center);
            Ui.Stretch(text.rectTransform, 4f, 8f, 4f, 8f);
            Tween.FadeIn(text, 0.4f, delay + 0.16f, 0f, 1f);
        }

        private void BuildLantern(float x, float delay)
        {
            Color red = Theme.SeriesSpring;
            Color gold = Theme.Gold;

            var rope = Ui.Solid("Rope", Root, Theme.WithAlpha(gold, 0.55f));
            rope.raycastTarget = false;
            Ui.Fixed(rope.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(x, -34f), new Vector2(2.5f, 68f));

            var lanternArt = ArtLib.Decor("lantern");
            var lantern = Ui.Panel("Lantern", Root,
                lanternArt != null
                    ? lanternArt
                    : SpriteForge.Lantern(160, red, gold),
                Color.white);
            lantern.raycastTarget = false;
            Ui.Fixed(lantern.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(x, lanternArt != null ? -150f : -122f),
                lanternArt != null ? new Vector2(160f, 160f) : new Vector2(124f, 148f));
            lantern.preserveAspect = true;
            Tween.SlideIn(lantern.rectTransform, new Vector2(0f, 110f), 0.5f, delay);
        }
    }
}
