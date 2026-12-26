using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 战斗内暂停层：盖在战斗画面上，不隐藏战斗节点，只压暗背景并停掉战斗 Tick。
    /// 布局与主菜单同构：标题 31.9%、菜单 55.2% 起、无面板、无横向元素。
    /// </summary>
    public sealed class PauseMenuOverlay
    {
        private readonly RectTransform root;
        private readonly CanvasGroup rootGroup;
        private readonly Image veil;
        private readonly CanvasGroup titleGroup;
        private readonly CanvasGroup menuGroup;
        private readonly HollowMenu menu;

        private bool open;
        private bool closing;

        public bool IsOpen { get { return open; } }

        public PauseMenuOverlay(RectTransform parent, Action onSettings, Action onHome, Action onSurrender)
        {
            root = Ui.Node("PauseMenu", parent);
            rootGroup = HollowUi.Group(root, 0f);

            veil = Ui.Solid("Veil", root, Theme.WithAlpha(Theme.BgDeep, 0f), true);
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);

            var bindings = new List<ScreenLayoutBinder.Binding>();

            var title = Ui.Label("Title", root, "暂停", 72, Theme.Paper, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            titleGroup = HollowUi.Group(title.rectTransform, 0f);
            Ui.Fixed(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -344f), new Vector2(768f, 90f));
            bindings.Add(HollowUi.Top(title.rectTransform, 344f, 90f, 0f, true, 0f, false, title, 72));

            menu = new HollowMenu(root, "MenuList", 96f, 68f, 38);
            Ui.Fixed(menu.Root, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -590f), new Vector2(768f, 360f));
            menuGroup = HollowUi.Group(menu.Root, 0f);
            menu.Add("继续游戏", Close);
            menu.Add("设置", onSettings);
            menu.Add("返回主菜单", onHome);
            menu.Add("认输", onSurrender);
            menu.Select(0, false);
            bindings.Add(HollowUi.Top(menu.Root, 590f, 360f));

            var version = Ui.Label("CornerRight", root, "v7.0.0", Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.52f), TextAlignmentOptions.Right);
            Ui.Fixed(version.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-64f, 20f), new Vector2(260f, 34f));
            bindings.Add(HollowUi.Bottom(version.rectTransform, 20f, 34f, 260f, false, 64f, version, Theme.Micro));

            HollowUi.Bind(root, bindings);
            root.gameObject.SetActive(false);
        }

        public void Open()
        {
            if (open || closing)
            {
                return;
            }

            open = true;
            root.gameObject.SetActive(true);
            rootGroup.alpha = 1f;
            rootGroup.blocksRaycasts = true;
            rootGroup.interactable = true;
            menu.SetInteractive(true);
            menu.Select(0, false);

            veil.color = Theme.WithAlpha(Theme.BgDeep, 0f);
            Tween.FadeIn(veil, 0.20f, 0f, 0f, 0.96f);
            titleGroup.alpha = 0f;
            HollowUi.FadeGroup(titleGroup, 0f, 1f, 0.25f);
            menuGroup.alpha = 0f;
            HollowUi.FadeGroup(menuGroup, 0f, 1f, 0.25f, 0.05f);
        }

        public void Close()
        {
            if (!open || closing)
            {
                return;
            }

            open = false;
            closing = true;
            menu.SetInteractive(false);
            float from = rootGroup.alpha;
            Tween.To(0.15f, k =>
            {
                if (rootGroup != null)
                {
                    rootGroup.alpha = Mathf.Lerp(from, 0f, k);
                }
            }, Easing.OutQuad, () =>
            {
                closing = false;
                if (root != null)
                {
                    root.gameObject.SetActive(false);
                }
            });
        }

        public void Tick()
        {
            if (!open || closing)
            {
                return;
            }

            if (HollowInput.BackPressed)
            {
                Close();
                return;
            }

            menu.Tick();
        }
    }
}
