using Slime.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Slime.Game
{
    /// <summary>登录屏：联网登录（TapTap）唯一入口，无游客降级。只有登录与成就会触网。</summary>
    public sealed class LoginScreen : Screen
    {
        private TextMeshProUGUI status;
        private Button loginButton;
        private bool busy;

        private readonly bool skipAutoLogin;

        /// <param name="skipAutoLogin">
        /// 开发者面板预览用：跳过"复用登录态直接进主页"。已登录的机器上这一屏会一闪而过，
        /// 平时根本看不到排版。正式流程始终是默认值 false。
        /// </param>
        public LoginScreen(bool skipAutoLogin = false)
        {
            this.skipAutoLogin = skipAutoLogin;
        }

        protected override void Build()
        {
            // 背景城堡右半很亮：左侧只压薄幕保住立绘，越往右越暗，右栏文字与细线才读得清
            var veil = Ui.Panel("Veil", Root,
                SpriteForge.ScrimH(64, 64, Color.black, 0.18f, 0.62f), Color.white);
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);
            veil.raycastTarget = false;

            // 画面左右分栏：左半是史莱姆立绘，右半是一列左对齐的排版，中间一条细竖线收口
            var divider = Ui.Solid("Divider", Root, Theme.WithAlpha(Theme.Paper, 0.14f));
            divider.raycastTarget = false;
            Ui.Fixed(divider.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-70f, 0f), new Vector2(1f, 520f));

            var glow = Ui.Panel("Glow", Root, SpriteForge.Glow(256, Theme.Accent), Theme.WithAlpha(Color.white, 0.22f));
            Ui.Fixed(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-500f, 40f), new Vector2(640f, 640f));

            var slime = Ui.Panel("Slime", Root, SpriteForge.Slime(256, Theme.Accent, Theme.BgDeep, 20091, true, SlimeFace.Happy), Color.white);
            Ui.Fixed(slime.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-500f, 50f), new Vector2(320f, 320f));

            var name = Ui.Label("Name", Root, "第 九 张 史 莱 姆 牌", Theme.Body, Theme.WithAlpha(Theme.Paper, 0.72f),
                TextAlignmentOptions.Center);
            name.characterSpacing = 3f;
            Ui.Fixed(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-500f, -168f), new Vector2(560f, 40f));

            // 右栏：整列以 x=130 为左缘
            var eyebrow = Ui.Label("Eyebrow", Root, "存 档 未 连 接", Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            eyebrow.characterSpacing = 5f;
            Ui.Fixed(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(130f, 236f), new Vector2(600f, 34f));

            var heading = Ui.Label("Heading", Root, "开 始 牌 局", 68, Theme.Paper, TextAlignmentOptions.Left);
            heading.characterSpacing = 4f;
            Ui.Fixed(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(124f, 128f), new Vector2(700f, 96f));

            var rule = Ui.Solid("Rule", Root, Theme.WithAlpha(Theme.Paper, 0.20f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(130f, 56f), new Vector2(540f, 2f));

            var bar = Ui.Solid("RuleAccent", Root, Theme.Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(130f, 56f), new Vector2(72f, 5f));

            loginButton = Ui.PrimaryButton("Login", Root, "TapTap 登 录", Theme.H3, OnLogin);
            Ui.Fixed(loginButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(130f, -128f), new Vector2(430f, 96f));

            status = Ui.Label("Status", Root, string.Empty, Theme.Body, Theme.TextDim, TextAlignmentOptions.TopLeft);
            status.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(status.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(130f, -224f), new Vector2(600f, 96f));

            if (skipAutoLogin)
            {
                return;
            }

            App.Tap.TryRestoreSession(ok =>
            {
                if (ok && status != null)
                {
                    status.text = "已恢复登录态 · " + App.Tap.Nickname + "，正在进入…";
                    status.color = Theme.Accent;
                    Enter();
                }
            });
        }

        private void OnLogin()
        {
            if (busy)
            {
                return;
            }

            busy = true;
            loginButton.interactable = false;
            status.text = "正在唤起 TapTap…";
            status.color = Theme.TextDim;

            App.Tap.Login((ok, error) =>
            {
                busy = false;
                if (loginButton != null)
                {
                    loginButton.interactable = true;
                }

                if (ok)
                {
                    status.text = "登录成功 · " + App.Tap.Nickname;
                    status.color = Theme.Accent;
                    App.Tap.RememberProfile();
                    App.PersistMeta();
                    Enter();
                }
                else
                {
                    status.text = "登录未完成：" + error + "\n请重试，或检查设备网络与 TapTap 客户端。";
                    status.color = Theme.Danger;
                }
            });
        }

        private void Enter()
        {
            App.Fade(0f, 1f, Theme.Fast, () =>
            {
                App.EnterMain();
                App.Fade(1f, 0f, Theme.Normal, null);
            });
        }
    }
}
