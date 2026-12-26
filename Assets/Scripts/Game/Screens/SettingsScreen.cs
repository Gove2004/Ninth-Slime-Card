using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;

namespace Slime.Game
{
    /// <summary>
    /// 设置：单列纵向列表，无两栏、无滑块、无面板。主列表 5 行（55.1% 起），
    /// 子页复用同一行模板；数值直接写在行文本里，左右键或点击循环调整。
    /// </summary>
    public sealed class SettingsScreen : Screen
    {
        private enum Page
        {
            Main,
            Volume,
            Appearance,
            Account,
            Save,
            ConfirmReset,
        }

        private Page page = Page.Main;
        private int mainIndex;
        private HollowMenu menu;
        private CanvasGroup rowsGroup;
        private bool transitioning;

        protected override void Build()
        {
            var veil = Ui.Solid("Veil", Root, Theme.WithAlpha(Theme.BgDeep, 0f), true);
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);
            Tween.FadeIn(veil, 0.20f, 0f, 0f, 0.86f);

            var bindings = new List<ScreenLayoutBinder.Binding>();

            var title = Ui.Label("Title", Root, "设置", 72, Theme.Paper, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            var titleGroup = HollowUi.Group(title.rectTransform, 0f);
            Ui.Fixed(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -344f), new Vector2(768f, 90f));
            HollowUi.FadeGroup(titleGroup, 0f, 1f, 0.30f);
            bindings.Add(HollowUi.Top(title.rectTransform, 344f, 90f, 0f, true, 0f, false, title, 72));

            menu = new HollowMenu(Root, "Rows", 84f, 62f, 32);
            menu.SelectedSpacing = 2f;
            menu.NormalAlpha = 0.65f;
            menu.SelectedAlpha = 1f;
            menu.Wrap = false;
            Ui.Fixed(menu.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -540f), new Vector2(768f, 420f));
            rowsGroup = HollowUi.Group(menu.Root, 1f);
            bindings.Add(HollowUi.Top(menu.Root, 540f, 420f));

            var version = Ui.Label("CornerRight", Root, "v7.0.0", Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.52f), TextAlignmentOptions.Right);
            Ui.Fixed(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-64f, 20f), new Vector2(260f, 34f));
            bindings.Add(HollowUi.Bottom(version.rectTransform, 20f, 34f, 260f, false, 64f, version, Theme.Micro));

            BuildRows();
            HollowUi.Bind(Root, bindings);
        }

        public override void SetVisible(bool visible)
        {
            base.SetVisible(visible);
            if (visible)
            {
                transitioning = false;
            }
        }

        private void BuildRows()
        {
            menu.Clear();
            menu.OnAdjust = null;

            switch (page)
            {
                case Page.Main:
                    menu.Add("音量", () => Enter(Page.Volume));
                    menu.Add("外观", () => Enter(Page.Appearance));
                    menu.Add("账号", () => Enter(Page.Account));
                    menu.Add("存档", () => Enter(Page.Save));
                    menu.Add("返回", Close);
                    break;

                case Page.Volume:
                    menu.Add(VolumeLine("音乐音量", App.Audio.MusicVolume), () => Adjust(1));
                    menu.Add(VolumeLine("音效音量", App.Audio.SfxVolume), () => Adjust(1));
                    menu.Add("返回", Back);
                    menu.OnAdjust = Adjust;
                    break;

                case Page.Appearance:
                    menu.Add("节日装饰  " + Festival.PrefName(App.Meta.FestivalPref), () => Adjust(1));
                    menu.Add("返回", Back);
                    menu.OnAdjust = Adjust;
                    break;

                case Page.Account:
                    menu.Add(string.IsNullOrEmpty(App.Tap.Nickname) ? "未登录" : App.Tap.Nickname, null);
                    menu.Add(App.Tap.IsLoggedIn ? "√ TapTap 已连接" : "本地调试 · 未连接 TapTap", null);
                    menu.Add("返回", Back);
                    break;

                case Page.Save:
                    menu.Add("清除本地存档", () => Enter(Page.ConfirmReset));
                    menu.Add("返回", Back);
                    break;

                case Page.ConfirmReset:
                    menu.Add("确认清除全部本地存档？", null);
                    menu.Add("确认清除", DoReset);
                    menu.Add("取消", Back);
                    break;
            }

            rowsGroup.alpha = 0f;
            HollowUi.FadeGroup(rowsGroup, 0f, 1f, 0.15f);
            int select = page == Page.Main ? mainIndex : (page == Page.ConfirmReset ? 2 : 0);
            menu.Select(select, false);
        }

        private static string VolumeLine(string caption, float value)
        {
            return caption + "  " + Mathf.RoundToInt(value * 100f) + "%";
        }

        private void Enter(Page next)
        {
            if (page == Page.Main)
            {
                mainIndex = menu.Index;
            }

            page = next;
            BuildRows();
        }

        private void Back()
        {
            if (page == Page.Main)
            {
                Close();
                return;
            }

            page = page == Page.ConfirmReset ? Page.Save : Page.Main;
            BuildRows();
        }

        private void Adjust(int dir)
        {
            if (page == Page.Volume)
            {
                if (menu.Index == 0)
                {
                    App.Audio.SetMusicVolume(StepVolume(App.Audio.MusicVolume, dir));
                    App.PersistMeta();
                    menu.SetLabel(0, VolumeLine("音乐音量", App.Audio.MusicVolume));
                }
                else if (menu.Index == 1)
                {
                    App.Audio.SetSfxVolume(StepVolume(App.Audio.SfxVolume, dir));
                    App.Audio.PlaySfx("ui_click");
                    App.PersistMeta();
                    menu.SetLabel(1, VolumeLine("音效音量", App.Audio.SfxVolume));
                }
            }
            else if (page == Page.Appearance && menu.Index == 0)
            {
                var meta = App.Meta;
                meta.FestivalPref = (meta.FestivalPref + dir + 3) % 3;
                App.PersistMeta();
                menu.SetLabel(0, "节日装饰  " + Festival.PrefName(meta.FestivalPref));
            }
        }

        private static float StepVolume(float current, int dir)
        {
            int step = Mathf.RoundToInt(current * 10f);
            step = (step + dir + 11) % 11;
            return step / 10f;
        }

        private void DoReset()
        {
            SaveService.DeleteFile();
            var meta = App.Director.Meta;
            meta.Trophy = 0;
            meta.BestChapter = 1;
            meta.RunsPlayed = 0;
            meta.RunsCleared = 0;
            meta.Wins = 0;
            meta.Losses = 0;
            meta.DiscoveredCards.Clear();
            meta.DiscoveredEnemies.Clear();
            meta.Unlocked.Clear();
            meta.Counters.Clear();
            meta.Flags.Clear();
            meta.ClearRun();
            App.Director.StartNewRun();
            App.PersistMeta();
            App.Toast("存档已清除");
            page = Page.Main;
            mainIndex = 0;
            BuildRows();
        }

        private void Close()
        {
            if (transitioning)
            {
                return;
            }

            transitioning = true;
            App.Fade(0f, 1f, 0.15f, () =>
            {
                if (App.Depth > 1)
                {
                    App.Pop();
                }
                else
                {
                    App.Replace(new HomeScreen());
                }

                App.Fade(1f, 0f, 0.20f, null);
            });
        }

        public override void Tick(float deltaTime)
        {
            if (transitioning || menu == null)
            {
                return;
            }

            if (HollowInput.BackPressed)
            {
                App.Audio.PlaySfx("ui_back");
                Back();
                return;
            }

            menu.Tick();
        }
    }
}
