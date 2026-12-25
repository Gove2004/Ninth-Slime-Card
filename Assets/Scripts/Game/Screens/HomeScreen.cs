using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Slime.Game
{
    /// <summary>
    /// 主菜单：单中轴、无容器。标题固定在上部 31.9%，菜单从 55.2% 起纵向排布，
    /// 标题与菜单之间保留 42–55% 的纯空断点；角落只留版权与版本号。
    /// </summary>
    public sealed class HomeScreen : Screen
    {
        private HollowMenu menu;
        private bool transitioning;

        protected override void Build()
        {
            App.Audio.PlayMusic("title1");

            var bindings = new List<ScreenLayoutBinder.Binding>();

            var title = Ui.Label("Title", Root, "第九张史莱姆牌", 72, Theme.Paper, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            var titleGroup = HollowUi.Group(title.rectTransform, 0f);
            Ui.Fixed(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -344f), new Vector2(768f, 90f));
            HollowUi.FadeGroup(titleGroup, 0f, 1f, 0.30f);
            bindings.Add(HollowUi.Top(title.rectTransform, 344f, 90f, 0f, true, 0f, false, title, 72));

            menu = new HollowMenu(Root, "MenuList", 70f, 34f, 26);
            Ui.Fixed(menu.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -596f), new Vector2(768f, 244f));
            var menuGroup = HollowUi.Group(menu.Root, 0f);
            menu.Add("开始旅程", () => Transition(() => App.Push(new ModeSelectScreen())));
            menu.Add("牌库", () => Transition(() => App.Push(new CodexScreen(CodexScreen.Tab.Cards))));
            menu.Add("设置", () => Transition(() => App.Push(new SettingsScreen())));
            menu.Add("离开", () => Transition(() =>
            {
                Application.Quit();
            }));
            menu.Select(0, false);
            HollowUi.FadeGroup(menuGroup, 0f, 1f, 0.25f, 0.06f);
            bindings.Add(HollowUi.Top(menu.Root, 596f, 244f));

            var copyright = Ui.Label("CornerLeft", Root, "© 2026 Ninth Slime Card", 16,
                Theme.WithAlpha(Theme.Paper, 0.40f), TextAlignmentOptions.Left);
            Ui.Fixed(copyright.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(64f, 18f), new Vector2(300f, 20f));
            bindings.Add(HollowUi.Bottom(copyright.rectTransform, 18f, 20f, 300f, true, 64f, copyright, 16));

            var version = Ui.Label("CornerRight", Root, "v7.0.0", 16,
                Theme.WithAlpha(Theme.Paper, 0.40f), TextAlignmentOptions.Right);
            Ui.Fixed(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-64f, 18f), new Vector2(240f, 20f));
            bindings.Add(HollowUi.Bottom(version.rectTransform, 18f, 20f, 240f, false, 64f, version, 16));

            HollowUi.Bind(Root, bindings);
        }

        public override void Tick(float deltaTime)
        {
            if (transitioning || menu == null)
            {
                return;
            }

            menu.Tick();
        }

        private void Transition(System.Action action)
        {
            if (transitioning)
            {
                return;
            }

            transitioning = true;
            App.Fade(0f, 1f, 0.30f, () =>
            {
                action();
                App.Fade(1f, 0f, 0.35f, null);
            });
        }
    }
}
