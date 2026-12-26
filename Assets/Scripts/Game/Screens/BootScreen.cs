using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Slime.Game
{
    /// <summary>
    /// 开屏演出：bg_title 主视觉插画上做一张左缘竖排海报。
    /// 左侧压暗，书名逐字竖排从左上向下落，旁边盖一枚朱红方印；
    /// 屏幕底边一条通栏细线从左向右充能，作为唯一的进度语言。
    /// 时间轴（演出 2.3s，之后交棒给登录恢复）：
    ///   0.05 竖排标题逐字浮现 → 0.35 方印 → 0.55 底部细线充能 → 2.3 转场
    /// </summary>
    public sealed class BootScreen : Screen
    {
        public override string BgKey { get { return "bg_title"; } }

        private const float BarWidth = 1920f;

        private float elapsed;
        private Image barFill;
        private bool advanced;
        private bool loginResolved;
        private bool loginOk;

        protected override void Build()
        {
            // 左侧竖向压暗，让竖排白字从插画里立出来；右侧主视觉保持原样
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.82f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(820f, 1080f));

            // 竖排书名：逐字换行、左缘对齐，像印在书脊上
            var title = Ui.Label("Title", Root, Ui.Vert("第九张史莱姆牌"), 72, Theme.Paper, TextAlignmentOptions.Top);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.lineSpacing = -14f;
            Ui.Outline(title.gameObject, new Color(0.02f, 0.03f, 0.04f, 0.8f), 2.5f);
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(104f, -104f), new Vector2(110f, 760f));
            Tween.SlideIn(title.rectTransform, new Vector2(-40f, 0f), 0.6f, 0.05f);
            Tween.FadeIn(title, 0.5f, 0.05f);

            // 朱红方印：压在竖排书名右上侧
            var seal = Ui.Flat("Seal", Root, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.55f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(238f, -148f), new Vector2(92f, 92f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -3f);
            var sealText = Ui.Label("SealText", seal.transform, "九", 48, Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);
            Tween.PopIn(seal.rectTransform, 0.35f, 0.6f, 0.26f);

            // 书脊下端的小字标：纯编号与拉丁名，补足印刷品的版记感
            var imprint = Ui.Label("Imprint", Root, "NO.09  /  NINTH SLIME CARD", Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.58f), TextAlignmentOptions.Left);
            imprint.characterSpacing = 5f;
            Ui.Fixed(imprint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(116f, 94f), new Vector2(760f, 34f));
            Tween.FadeIn(imprint, 0.4f, 0.6f);

            // 底边通栏细线：0.55s 起从左向右充能，smoothstep 前快后稳
            var barTrack = Ui.Solid("BarTrack", Root, Theme.WithAlpha(Theme.Paper, 0.16f));
            barTrack.raycastTarget = false;
            Ui.Fixed(barTrack.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(BarWidth, 3f));
            Tween.FadeIn(barTrack, 0.3f, 0.5f, 0f, 1f);

            barFill = Ui.Solid("BarFill", barTrack.transform, Theme.Accent);
            var fillRt = barFill.rectTransform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(0f, 1f);
            fillRt.pivot = new Vector2(0f, 0.5f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillRt.sizeDelta = new Vector2(0f, 3f);
            barFill.color = new Color(1f, 1f, 1f, 0f);
            Tween.FadeIn(barFill, 0.3f, 0.5f, 0f, 1f);

            // 登录恢复与演出并行：请求现在发出，结果等演出放完再落地（见 Tick）
            App.Tap.TryRestoreSession(ok =>
            {
                loginOk = ok;
                loginResolved = true;
            });
        }

        public override void Tick(float deltaTime)
        {
            elapsed += deltaTime;

            if (advanced)
            {
                return;
            }

            float t = Mathf.Clamp01((elapsed - 0.55f) / 1.45f);
            float progress = t * t * (3f - 2f * t);
            barFill.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BarWidth * progress);

            if (elapsed >= 2.3f)
            {
                advanced = true;
                App.Audio.PlayMusic("title1");

                // 恢复成功（老玩家的常态）免掉整块登录屏直接进游戏；失败才落进登录屏
                if (loginResolved)
                {
                    if (loginOk)
                    {
                        App.Toast("欢迎回来 · " + App.Tap.Nickname);
                        App.EnterMain();
                    }
                    else
                    {
                        App.Replace(new LoginScreen());
                    }
                }
            }
        }
    }
}
