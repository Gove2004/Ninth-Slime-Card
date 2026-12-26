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

        /// <summary>新春窗口或手动常开时换成春节夜景；缺图时 GameApp 自动回退默认主城背景。</summary>
        public override string BgKey { get { return Festival.IsActive ? "bg_main_spring" : null; } }

        // 春节夜景的灯笼串与烟花都在画面上半部，冷色叠加和顶部压暗会把它们吃掉，
        // 所以节日期间改成暖色、只做轻度压暗：让背景自己撑起年味，同时把亮度压到
        // 白字标题与菜单仍能一眼读清的程度。
        public override Color BgTint
        {
            get { return Festival.IsActive ? new Color(0.80f, 0.77f, 0.78f, 1f) : base.BgTint; }
        }

        public override float BgShadeScale { get { return Festival.IsActive ? 0.32f : 1f; } }

        public override Color BgGlow
        {
            get { return Festival.IsActive ? Theme.WithAlpha(Theme.Seal, 0.07f) : base.BgGlow; }
        }

        public override void SetVisible(bool visible)
        {
            base.SetVisible(visible);
            if (visible)
            {
                // 子屏（设置/牌库/模式选择）Pop 回来时这里必须解锁：
                // 离开主界面时经过的 Transition 会把 transitioning 置真，不重置的话
                // Tick 不跑、所有菜单项的 Transition 也都会提前返回，整个主界面点不动。
                transitioning = false;
            }
        }

        protected override void Build()
        {
            App.Audio.PlayMusic("title1");

            var bindings = new List<ScreenLayoutBinder.Binding>();

            var title = Ui.Label("Title", Root, "第九张史莱姆牌", 80, Theme.Paper, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            var titleGroup = HollowUi.Group(title.rectTransform, 0f);
            Ui.Fixed(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -332f), new Vector2(860f, 104f));
            HollowUi.FadeGroup(titleGroup, 0f, 1f, 0.30f);
            bindings.Add(HollowUi.Top(title.rectTransform, 332f, 104f, 0f, true, 0f, false, title, 80));

            menu = new HollowMenu(Root, "MenuList", 102f, 72f, 40);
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
            Ui.Fixed(menu.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -590f), new Vector2(768f, 380f));
            bindings.Add(HollowUi.Top(menu.Root, 590f, 380f));

            var copyright = Ui.Label("CornerLeft", Root, "© 2026 Ninth Slime Card", Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.52f), TextAlignmentOptions.Left);
            Ui.Fixed(copyright.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(64f, 20f), new Vector2(420f, 34f));
            bindings.Add(HollowUi.Bottom(copyright.rectTransform, 20f, 34f, 420f, true, 64f, copyright, Theme.Micro));

            var version = Ui.Label("CornerRight", Root, "v7.0.0", Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.52f), TextAlignmentOptions.Right);
            Ui.Fixed(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-64f, 20f), new Vector2(260f, 34f));
            bindings.Add(HollowUi.Bottom(version.rectTransform, 20f, 34f, 260f, false, 64f, version, Theme.Micro));

            if (Festival.IsActive)
            {
                BuildFestival(bindings);
            }

            HollowUi.Bind(Root, bindings);
        }

        // ---------------------------------------------------------------- 新春装饰

        /// <summary>
        /// 新春装饰只占屏幕边缘与标题右上的空地，不进中轴信息区、不加底板。
        /// 素材走 Art/Decor，缺图时整件跳过，不退回程序化绘制。
        /// </summary>
        private void BuildFestival(List<ScreenLayoutBinder.Binding> bindings)
        {
            var lanternArt = ArtLib.Decor("lantern");
            if (lanternArt != null)
            {
                AddDecor("LanternL", lanternArt, 0f, 150f, 150f, false, 84f, false, 0.10f, 0f, true, bindings);
                AddDecor("LanternR", lanternArt, 0f, 150f, 150f, false, 84f, true, 0.16f, 0f, true, bindings);
            }

            var coupletArt = ArtLib.Decor("couplet");
            if (coupletArt != null)
            {
                AddCouplet("CoupletL", coupletArt, "辞\n旧\n迎\n新", false, 0.05f, bindings);
                AddCouplet("CoupletR", coupletArt, "万\n事\n胜\n意", true, 0.12f, bindings);
            }

            var fuArt = ArtLib.Decor("fu");
            if (fuArt != null)
            {
                AddDecor("Fu", fuArt, 318f, 96f, 96f, true, 0f, false, 0.24f, 356f, true, bindings);
            }
        }

        private void AddDecor(string name, Sprite art, float topPx, float heightPx, float widthRef,
            bool centerX, float marginPx, bool rightSide, float delay, float offsetX, bool keepAspect,
            List<ScreenLayoutBinder.Binding> bindings)
        {
            var img = Ui.Panel(name, Root, art, Color.white);
            img.raycastTarget = false;
            img.preserveAspect = keepAspect;
            var cg = HollowUi.Group(img.rectTransform, 0f);
            HollowUi.FadeGroup(cg, 0f, 1f, 0.35f, delay);
            bindings.Add(HollowUi.Top(img.rectTransform, topPx, heightPx, widthRef,
                centerX, marginPx, rightSide, null, 0, offsetX));
        }

        private void AddCouplet(string name, Sprite art, string text, bool rightSide, float delay,
            List<ScreenLayoutBinder.Binding> bindings)
        {
            var img = Ui.Panel(name, Root, art, Color.white);
            img.raycastTarget = false;
            var label = Ui.Label("Text", img.transform, text, 26, Theme.Gold, TextAlignmentOptions.Center);
            var lrt = label.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(22f, 30f);
            lrt.offsetMax = new Vector2(-22f, -34f);
            label.lineSpacing = 4f;
            var cg = HollowUi.Group(img.rectTransform, 0f);
            HollowUi.FadeGroup(cg, 0f, 1f, 0.35f, delay);
            bindings.Add(HollowUi.Top(img.rectTransform, 280f, 460f, 124f, false, 84f, rightSide));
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
