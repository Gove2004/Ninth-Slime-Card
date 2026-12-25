using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>锚点方位。界面统一按 1920×1080 的百分比分区，由 ScreenLayoutBinder 在 Awake 时落位。</summary>
    public enum HollowAnchor
    {
        TopCenter,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
    }

    /// <summary>
    /// 按屏幕高度百分比摆放元素的唯一布局脚本。
    /// 挂在界面根节点下的空子节点上，Awake 时读取父级 RectTransform 的实际尺寸并重算：
    /// 纵向位置与高度全部按 H 的百分比，内容列宽度 = min(W×40%, 768×H/1080)。
    /// 不使用任何 LayoutGroup / ContentSizeFitter，避免自动布局压缩固定留白。
    /// </summary>
    public sealed class ScreenLayoutBinder : MonoBehaviour
    {
        [Serializable]
        public struct Binding
        {
            public RectTransform node;
            public HollowAnchor anchor;
            public float topPct;
            public float bottomRef;
            public float heightPct;
            public float widthRef;     // 0 = 使用内容列宽（768 × H/1080）
            public float marginRef;    // 左右锚点的水平边距（1080 基准像素）
            public bool centerX;
            public bool rightSide;
            public float offsetX;      // centerX 时相对中轴的横向偏移（1080 基准像素）
            public TMP_Text text;
            public int baseFontSize;
        }

        public Binding[] bindings;
        private Vector2 lastSize;

        private void Awake()
        {
            Apply();
        }

        private void Start()
        {
            Apply();
        }

        private void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null)
            {
                return;
            }

            Vector2 size = parent.rect.size;
            if (size != lastSize)
            {
                Apply();
            }
        }

        public void Apply()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null || bindings == null)
            {
                return;
            }

            float H = parent.rect.height;
            float W = parent.rect.width;
            if (H <= 0f || W <= 0f)
            {
                return;
            }

            lastSize = new Vector2(W, H);
            float s = H / 1080f;
            float contentW = Mathf.Min(W * 0.40f, 768f * s);

            for (int i = 0; i < bindings.Length; i++)
            {
                var b = bindings[i];
                if (b.node == null)
                {
                    continue;
                }

                Vector2 anchor = AnchorOf(b.anchor);
                b.node.anchorMin = anchor;
                b.node.anchorMax = anchor;
                b.node.pivot = anchor;

                float width = b.widthRef <= 0f ? contentW : b.widthRef * s;
                float height = b.heightPct * H;
                bool top = b.anchor == HollowAnchor.TopCenter || b.anchor == HollowAnchor.TopLeft ||
                           b.anchor == HollowAnchor.TopRight;
                float y = top ? -(b.topPct * H) : b.bottomRef * s;
                float x = b.centerX ? b.offsetX * s : (b.rightSide ? -b.marginRef * s : b.marginRef * s);

                b.node.sizeDelta = new Vector2(width, height);
                b.node.anchoredPosition = new Vector2(x, y);

                if (b.text != null && b.baseFontSize > 0)
                {
                    b.text.fontSize = b.baseFontSize * s;
                }
            }
        }

        private static Vector2 AnchorOf(HollowAnchor anchor)
        {
            switch (anchor)
            {
                case HollowAnchor.TopLeft: return new Vector2(0f, 1f);
                case HollowAnchor.TopRight: return new Vector2(1f, 1f);
                case HollowAnchor.BottomLeft: return new Vector2(0f, 0f);
                case HollowAnchor.BottomRight: return new Vector2(1f, 0f);
                default: return new Vector2(0.5f, 1f);
            }
        }
    }

    /// <summary>指针进入时回调；只用于把鼠标悬停接入纵向选中态，不承载任何视觉。</summary>
    public sealed class HollowPointer : MonoBehaviour, IPointerEnterHandler
    {
        public Action onEnter;

        public void OnPointerEnter(PointerEventData eventData)
        {
            onEnter?.Invoke();
        }
    }

    /// <summary>纯文字纵向菜单：透明命中区 + 居中文本，无底板、无边框。</summary>
    public sealed class HollowMenu
    {
        private struct Item
        {
            public RectTransform rt;
            public TextMeshProUGUI label;
            public Button button;
            public Action onClick;
        }

        public readonly RectTransform Root;
        public readonly float Spacing;
        public readonly float RowHeight;
        public readonly int FontSize;
        public float SelectedSpacing = 4f;
        public float NormalAlpha = 0.70f;
        public float SelectedAlpha = 1f;
        public bool Wrap = true;
        public Action<int> OnAdjust;

        private readonly List<Item> items = new List<Item>();
        private bool interactive = true;

        public int Index { get; private set; }
        public int Count { get { return items.Count; } }

        public HollowMenu(RectTransform parent, string name, float spacing, float rowHeight, int fontSize)
        {
            Root = Ui.Node(name, parent);
            Spacing = spacing;
            RowHeight = rowHeight;
            FontSize = fontSize;
        }

        public void Clear()
        {
            Ui.ClearChildren(Root);
            items.Clear();
            Index = 0;
        }

        public Button Add(string caption, Action onClick)
        {
            int i = items.Count;
            var rt = Ui.Node("Item" + i, Root);
            Ui.Fixed(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -i * Spacing), new Vector2(768f, RowHeight));

            var hit = Ui.Solid("Hit", rt, new Color(1f, 1f, 1f, 0.001f), true);
            Ui.Stretch(hit.rectTransform, 0f, 0f, 0f, 0f);
            var btn = hit.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            var label = Ui.Label("Label", rt, caption, FontSize, Theme.WithAlpha(Theme.Paper, NormalAlpha),
                TextAlignmentOptions.Center);
            Ui.Stretch(label.rectTransform, 0f, 0f, 0f, 0f);
            label.characterSpacing = 0f;

            var item = new Item { rt = rt, label = label, button = btn, onClick = onClick };
            items.Add(item);

            btn.onClick.AddListener(() =>
            {
                Select(i);
                Activate(i);
            });

            var hover = rt.gameObject.AddComponent<HollowPointer>();
            hover.onEnter = () => Select(i);
            return btn;
        }

        public void SetLabel(int index, string text)
        {
            if (index < 0 || index >= items.Count)
            {
                return;
            }

            items[index].label.text = text;
        }

        public void SetInteractive(bool on)
        {
            interactive = on;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].button != null)
                {
                    items[i].button.interactable = on;
                }
            }
        }

        public void Select(int index, bool animate = true)
        {
            if (items.Count == 0)
            {
                return;
            }

            if (Wrap)
            {
                index = (index % items.Count + items.Count) % items.Count;
            }
            else
            {
                index = Mathf.Clamp(index, 0, items.Count - 1);
            }

            if (index == Index && animate)
            {
                return;
            }

            int old = Index;
            Index = index;
            for (int i = 0; i < items.Count; i++)
            {
                bool selected = i == Index;
                float alpha = selected ? SelectedAlpha : NormalAlpha;
                float spacing = selected ? SelectedSpacing : 0f;
                var label = items[i].label;
                if (label == null)
                {
                    continue;
                }

                if (!animate || (i != Index && i != old))
                {
                    var c = label.color;
                    c.a = alpha;
                    label.color = c;
                    label.characterSpacing = spacing;
                    continue;
                }

                Tween.Kill(label.rectTransform);
                float fromA = label.color.a;
                float fromSp = label.characterSpacing;
                var t = Tween.To(0.10f, k =>
                {
                    if (label == null)
                    {
                        return;
                    }

                    var cc = label.color;
                    cc.a = Mathf.Lerp(fromA, alpha, k);
                    label.color = cc;
                    label.characterSpacing = Mathf.Lerp(fromSp, spacing, k);
                }, Easing.OutQuad);
                if (t != null)
                {
                    t.Owner = label.rectTransform;
                }
            }
        }

        public void Tick()
        {
            if (!interactive || items.Count == 0)
            {
                return;
            }

            if (HollowInput.UpPressed)
            {
                Select(Index - 1);
            }
            else if (HollowInput.DownPressed)
            {
                Select(Index + 1);
            }
            else if (HollowInput.ConfirmPressed)
            {
                Activate(Index);
            }
            else if (OnAdjust != null && HollowInput.LeftPressed)
            {
                OnAdjust(-1);
            }
            else if (OnAdjust != null && HollowInput.RightPressed)
            {
                OnAdjust(1);
            }
        }

        public void Activate(int index)
        {
            if (!interactive || index < 0 || index >= items.Count)
            {
                return;
            }

            if (GameApp.I != null)
            {
                GameApp.I.Audio.PlaySfx("ui_click");
            }

            items[index].onClick?.Invoke();
        }
    }

    /// <summary>键鼠 + 手柄的统一纵向输入。所有界面只沿中轴上下移动。</summary>
    public static class HollowInput
    {
        public static bool UpPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)) ||
                       (g != null && (g.dpad.up.wasPressedThisFrame || g.leftStick.up.wasPressedThisFrame));
            }
        }

        public static bool DownPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)) ||
                       (g != null && (g.dpad.down.wasPressedThisFrame || g.leftStick.down.wasPressedThisFrame));
            }
        }

        public static bool LeftPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame)) ||
                       (g != null && (g.dpad.left.wasPressedThisFrame || g.leftStick.left.wasPressedThisFrame));
            }
        }

        public static bool RightPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)) ||
                       (g != null && (g.dpad.right.wasPressedThisFrame || g.leftStick.right.wasPressedThisFrame));
            }
        }

        public static bool ConfirmPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                                      k.spaceKey.wasPressedThisFrame)) ||
                       (g != null && g.buttonSouth.wasPressedThisFrame);
            }
        }

        public static bool BackPressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.escapeKey.wasPressedThisFrame) ||
                       (g != null && g.buttonEast.wasPressedThisFrame);
            }
        }

        public static bool PausePressed
        {
            get
            {
                var k = Keyboard.current;
                var g = Gamepad.current;
                return (k != null && k.escapeKey.wasPressedThisFrame) ||
                       (g != null && g.startButton.wasPressedThisFrame);
            }
        }
    }

    /// <summary>Hollow Knight 式布局的公共构造器：内容列 768、固定分区、纯淡入淡出。</summary>
    public static class HollowUi
    {
        public const float RefH = 1080f;

        public static ScreenLayoutBinder.Binding Top(RectTransform node, float topPx, float heightPx,
            float widthRef = 0f, bool centerX = true, float marginPx = 0f, bool rightSide = false,
            TMP_Text text = null, int baseFont = 0, float offsetX = 0f)
        {
            return new ScreenLayoutBinder.Binding
            {
                node = node,
                anchor = centerX ? HollowAnchor.TopCenter : (rightSide ? HollowAnchor.TopRight : HollowAnchor.TopLeft),
                topPct = topPx / RefH,
                heightPct = heightPx / RefH,
                widthRef = widthRef,
                marginRef = marginPx,
                centerX = centerX,
                rightSide = rightSide,
                offsetX = offsetX,
                text = text,
                baseFontSize = baseFont,
            };
        }

        public static ScreenLayoutBinder.Binding Bottom(RectTransform node, float bottomPx, float heightPx,
            float widthRef, bool leftSide, float marginPx, TMP_Text text = null, int baseFont = 0)
        {
            return new ScreenLayoutBinder.Binding
            {
                node = node,
                anchor = leftSide ? HollowAnchor.BottomLeft : HollowAnchor.BottomRight,
                bottomRef = bottomPx,
                heightPct = heightPx / RefH,
                widthRef = widthRef,
                marginRef = marginPx,
                centerX = false,
                rightSide = !leftSide,
                text = text,
                baseFontSize = baseFont,
            };
        }

        public static void Bind(RectTransform screenRoot, List<ScreenLayoutBinder.Binding> bindings)
        {
            if (screenRoot == null || bindings == null || bindings.Count == 0)
            {
                return;
            }

            var go = new GameObject("ScreenLayoutBinder", typeof(RectTransform));
            go.SetActive(false);
            var rt = (RectTransform)go.transform;
            rt.SetParent(screenRoot, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var binder = go.AddComponent<ScreenLayoutBinder>();
            binder.bindings = bindings.ToArray();
            go.SetActive(true);
        }

        public static CanvasGroup Group(RectTransform rt, float alpha = 1f)
        {
            var cg = rt.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = rt.gameObject.AddComponent<CanvasGroup>();
            }

            cg.alpha = alpha;
            return cg;
        }

        public static void FadeGroup(CanvasGroup cg, float from, float to, float dur, float delay = 0f, Action done = null)
        {
            if (cg == null)
            {
                return;
            }

            cg.alpha = from;
            Tween.To(dur, k =>
            {
                if (cg != null)
                {
                    cg.alpha = Mathf.LerpUnclamped(from, to, k);
                }
            }, Easing.OutQuad, done, delay);
        }

        /// <summary>纯文字点击项：透明命中区 + 文字 + 可选 1px 线，不画底板。</summary>
        public static Button TextAction(string name, Transform parent, string caption, int fontSize,
            TextAlignmentOptions align, Action onClick, out TextMeshProUGUI label, out Image line)
        {
            var rt = Ui.Node(name, parent);
            var hit = Ui.Solid("Hit", rt, new Color(1f, 1f, 1f, 0.001f), true);
            Ui.Stretch(hit.rectTransform, 0f, 0f, 0f, 0f);
            var btn = hit.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            label = Ui.Label("Label", rt, caption, fontSize, Theme.WithAlpha(Theme.Paper, 0.70f), align);
            Ui.Fixed(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(0f, 0f));
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(0f, 6f);
            label.rectTransform.offsetMax = new Vector2(0f, -2f);

            var ln = Ui.Solid("Line", rt, Theme.WithAlpha(Theme.Paper, 0.35f));
            ln.raycastTarget = false;
            Ui.Fixed(ln.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 0f), new Vector2(0f, 1f));
            ln.rectTransform.anchorMin = new Vector2(0f, 0f);
            ln.rectTransform.anchorMax = new Vector2(1f, 0f);
            ln.rectTransform.offsetMin = new Vector2(0f, 0f);
            ln.rectTransform.offsetMax = new Vector2(0f, 1f);
            line = ln;

            btn.onClick.AddListener(() =>
            {
                if (GameApp.I != null)
                {
                    GameApp.I.Audio.PlaySfx("ui_click");
                }

                onClick?.Invoke();
            });
            return btn;
        }
    }
}
