using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>程序化 UI 工具箱。界面全部在运行时构建，场景只保留根节点。</summary>
    public static class Ui
    {
        private static TMP_FontAsset font;
        private static Sprite white;

        public static TMP_FontAsset Font
        {
            get
            {
                if (font == null)
                {
                    font = Resources.Load<TMP_FontAsset>("Fonts/Alibaba_PuHuiTi_2");
                }

                if (font == null)
                {
                    font = TMP_Settings.defaultFontAsset;
                }

                return font;
            }
        }

        public static Sprite White
        {
            get
            {
                if (white == null)
                {
                    white = SpriteForge.Solid();
                }

                return white;
            }
        }

        #region 基础节点

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>
        /// 清空一个容器的全部子节点。节点屏每次重绘前都要调它。
        /// 这里先 SetParent(null) 再 Destroy：Destroy 要到帧末才真正移除，
        /// 不先脱离父级的话，旧的按钮和文字会和新的一起参与本帧布局与点击判定。
        /// </summary>
        public static void ClearChildren(RectTransform parent)
        {
            if (parent == null)
            {
                return;
            }

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.SetParent(null, false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        public static Image Panel(string name, Transform parent, Sprite sprite, Color color)
        {
            var rt = Node(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Rounded(string name, Transform parent, int radius, Color fill, Color border, int borderWidth, bool raycast = false)
        {
            var img = Panel(name, parent, SpriteForge.Panel(radius, fill, border, borderWidth), Color.white);
            img.type = Image.Type.Sliced;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>切角票券形底板。只给卡牌本体、遭遇卡、宝箱这类有实体美术的载体使用。</summary>
        public static Image Ticket(string name, Transform parent, int cut, Color fill, Color border, int borderWidth, bool raycast = false)
        {
            var img = Panel(name, parent, SpriteForge.CutPanel(cut, fill, border, borderWidth), Color.white);
            img.type = Image.Type.Sliced;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>直角平涂底板。给按钮、弹层、分组条、页签等界面构件使用：无切角、无浮雕渐变。</summary>
        public static Image Flat(string name, Transform parent, Color fill, Color border, int borderWidth, bool raycast = false)
        {
            var img = Panel(name, parent, SpriteForge.RoundedRect(64, 64, 0, fill, border, borderWidth, false), Color.white);
            img.type = Image.Type.Sliced;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>把中文排成竖列：去掉空白后逐字换行，用于侧边竖排标题。</summary>
        public static string Vert(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            var sb = new System.Text.StringBuilder(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    continue;
                }

                if (sb.Length > 0)
                {
                    sb.Append('\n');
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        public static Image Solid(string name, Transform parent, Color color, bool raycast = false)
        {
            var img = Panel(name, parent, White, color);
            img.raycastTarget = raycast;
            return img;
        }

        public static TextMeshProUGUI Label(string name, Transform parent, string text, int size, Color color, TextAlignmentOptions align)
        {
            var rt = Node(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = Font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        /// <summary>
        /// 四向 Shadow 叠加模拟描边。纯顶点偏移复制，不触碰字体图集——
        /// TMP 的 OUTLINE keyword 在运行时动态图集上会渲染成噪声。
        /// 给压在亮色剪影上的小字用，白字/彩字都能从花背景里切出来。
        /// </summary>
        public static void Outline(GameObject go, Color color, float dist)
        {
            var offsets = new Vector2[]
            {
                new Vector2(dist, 0f), new Vector2(-dist, 0f),
                new Vector2(0f, dist), new Vector2(0f, -dist),
            };
            foreach (var off in offsets)
            {
                var shadow = go.AddComponent<Shadow>();
                shadow.effectColor = color;
                shadow.effectDistance = off;
                shadow.useGraphicAlpha = true;
            }
        }

        private static void AttachClickFeedback(Button btn, Image img, Action onClick)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.targetGraphic = img;

            if (onClick != null)
            {
                btn.onClick.AddListener(() =>
                {
                    if (GameApp.I != null)
                    {
                        GameApp.I.Audio.PlaySfx("ui_click");
                    }

                    Tween.Punch(img.rectTransform, 0.10f, 0.22f);
                    onClick();
                });
            }
        }

        public static Button TextButton(string name, Transform parent, string caption, int fontSize, Color fill, Color textColor, Action onClick)
        {
            // 直角色块 + 一圈亮边。层级靠 fill 明度与面积表达，不做浮雕贴图。
            Image img = Flat(name, parent, fill, Theme.WithAlpha(Theme.Lighten(fill, 0.24f), 0.9f), 2, true);
            var btn = img.gameObject.AddComponent<Button>();
            AttachClickFeedback(btn, img, onClick);

            var label = Label("Caption", img.transform, caption, fontSize, textColor, TextAlignmentOptions.Center);
            label.margin = new Vector4(12f, 0f, 12f, 0f);
            label.characterSpacing = 2f;

            return btn;
        }

        /// <summary>
        /// 哑光次级按钮：深色直角细框板。层级靠明度差异立起来，不抢 CTA 的戏。
        /// </summary>
        public static Button GhostButton(string name, Transform parent, string caption, int fontSize, Action onClick)
        {
            var img = Flat(name, parent, Theme.WithAlpha(Theme.Ink, 0.58f), Theme.WithAlpha(Theme.Paper, 0.30f), 1, true);
            var btn = img.gameObject.AddComponent<Button>();
            AttachClickFeedback(btn, img, onClick);

            var label = Label("Caption", img.transform, caption, fontSize, Theme.WithAlpha(Theme.Paper, 0.92f), TextAlignmentOptions.Center);
            label.margin = new Vector4(12f, 0f, 12f, 0f);
            label.characterSpacing = 2f;
            return btn;
        }

        /// <summary>
        /// 纯文字入口：无底、悬停时下方细线亮起。用于页脚这类「不该有按钮壳」的导航项。
        /// </summary>
        public static Button LinkButton(string name, Transform parent, string caption, int fontSize, Action onClick)
        {
            // 命中区：全透明（染色不论 alpha 都会给深底提亮出一块方影，所以直接用 0）
            var img = Solid(name, parent, new Color(0f, 0f, 0f, 0f));
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();

            var label = Label("Caption", img.transform, caption, fontSize, Theme.WithAlpha(Theme.Paper, 0.80f), TextAlignmentOptions.Center);
            label.characterSpacing = 3f;
            Ui.Anchor(label.rectTransform,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(8f, 10f), new Vector2(-8f, -6f));

            // 悬停指示线：Button 的颜色过渡直接乘在线上（normal 亮 35%，hover 100%）
            var line = Solid("Line", img.transform, Theme.Paper);
            var lineRt = line.rectTransform;
            lineRt.anchorMin = new Vector2(0.08f, 0f);
            lineRt.anchorMax = new Vector2(0.92f, 0f);
            lineRt.pivot = new Vector2(0.5f, 0f);
            lineRt.sizeDelta = new Vector2(0f, 2f);

            var colors = btn.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0.28f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(1f, 1f, 1f, 1f);
            colors.fadeDuration = 0.12f;
            btn.colors = colors;
            btn.targetGraphic = line;

            btn.onClick.AddListener(() =>
            {
                if (GameApp.I != null)
                {
                    GameApp.I.Audio.PlaySfx("ui_click");
                }

                Tween.Punch(label.rectTransform, 0.08f, 0.12f);
                onClick();
            });

            return btn;
        }

        /// <summary>
        /// 主 CTA：整屏唯一的纸白直角条。墨字压亮面，层级靠面积与明度，不靠浮雕贴图。
        /// </summary>
        public static Button PrimaryButton(string name, Transform parent, string caption, int fontSize, Action onClick)
        {
            Image img = Flat(name, parent, Theme.Paper, Theme.Paper, 0, true);
            var btn = img.gameObject.AddComponent<Button>();
            AttachClickFeedback(btn, img, onClick);

            var label = Label("Caption", img.transform, caption, fontSize, Theme.Ink, TextAlignmentOptions.Center);
            label.margin = new Vector4(16f, 0f, 16f, 0f);
            label.characterSpacing = 4f;
            label.fontStyle = FontStyles.Bold;

            return btn;
        }

        public static ScrollRect VerticalScroll(string name, Transform parent, out RectTransform content)
        {
            var viewportRt = Node(name, parent);
            var viewportImg = viewportRt.gameObject.AddComponent<Image>();
            viewportImg.sprite = White;
            viewportImg.color = new Color(1f, 1f, 1f, 0.003f);
            viewportImg.raycastTarget = true;
            var mask = viewportRt.gameObject.AddComponent<RectMask2D>();

            content = Node("Content", viewportRt);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 100f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 10f;
            layout.padding = new RectOffset(4, 4, 4, 4);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewportRt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewportRt;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 28f;
            scroll.inertia = true;
            var gate = viewportRt.gameObject.AddComponent<ViewportRaycastFilter>();
            gate.Bind(scroll);
            return scroll;
        }

        #endregion

        #region 布局助手

        public static RectTransform Stretch(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Anchor(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform Fixed(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>
        /// 估算一段中文在给定宽度下要占多高。用来给自适应高度的行/面板留空间，
        /// 不追求像素级准确，但必须偏大 —— 估小了文字会被裁掉或压住下方控件。
        /// 汉字实际占宽约为字号的 1.1 倍（含标点与字间距），按 1.0 估会少排一整行。
        /// </summary>
        public static float MeasureTextHeight(string text, float width, int fontSize)
        {
            if (string.IsNullOrEmpty(text))
            {
                return fontSize;
            }

            float perLine = Mathf.Max(1f, Mathf.Floor(width / (fontSize * 1.1f)));
            int lines = Mathf.CeilToInt(text.Length / perLine);
            return lines * (fontSize + 6f);
        }

        public static VerticalLayoutGroup Column(RectTransform rt, int spacing, RectOffset padding)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            return layout;
        }

        public static HorizontalLayoutGroup Row(RectTransform rt, int spacing, RectOffset padding)
        {
            var layout = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding ?? new RectOffset(0, 0, 0, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.MiddleCenter;
            return layout;
        }

        public static GridLayoutGroup Grid(RectTransform rt, Vector2 cellSize, Vector2 spacing, int columns)
        {
            var layout = rt.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = cellSize;
            layout.spacing = spacing;
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = columns;
            layout.childAlignment = TextAnchor.UpperCenter;
            return layout;
        }

        public static LayoutElement FixedSize(GameObject go, float width, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null)
            {
                le = go.AddComponent<LayoutElement>();
            }

            le.minHeight = height;
            le.preferredHeight = height;
            if (width > 0f)
            {
                le.minWidth = width;
                le.preferredWidth = width;
            }

            return le;
        }

        #endregion

        #region 自适应

        /// <summary>安全区适配：横屏刘海与手势条。</summary>
        public static void ApplySafeArea(RectTransform rt, float designWidth, float designHeight)
        {
            var safe = UnityEngine.Screen.safeArea;
            float sw = UnityEngine.Screen.width;
            float sh = UnityEngine.Screen.height;

            if (sw <= 0f || sh <= 0f)
            {
                return;
            }

            Vector2 min = new Vector2(safe.xMin / sw, safe.yMin / sh);
            Vector2 max = new Vector2(safe.xMax / sw, safe.yMax / sh);

            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        #endregion
    }

    /// <summary>
    /// 滚出 viewport 的行或卡格会被 RectMask2D 裁掉看不见，但按钮命中框仍在原位。
    /// 这里按中心是否落在 viewport 内开关 blocksRaycasts，防止盲点误触不可见项。
    /// 注意：content 下若直接放整张 Grid 容器，不能对容器做判定（容器比视口高时中心必在视口外，
    /// 一关容器射线整张网格全废），必须下钻到 Grid 的每个子格逐个判定。
    /// </summary>
    public sealed class ViewportRaycastFilter : MonoBehaviour
    {
        private ScrollRect scroll;

        public void Bind(ScrollRect sr)
        {
            scroll = sr;
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        private void Refresh()
        {
            if (scroll == null || scroll.content == null || scroll.viewport == null)
            {
                return;
            }

            // InverseTransformPoint 以 pivot 为原点返回坐标，直接与半宽半高比较即可。
            float halfW = scroll.viewport.rect.width * 0.5f;
            float halfH = scroll.viewport.rect.height * 0.5f;
            var content = scroll.content;
            for (int i = 0; i < content.childCount; i++)
            {
                var child = content.GetChild(i) as RectTransform;
                if (child == null || !child.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (child.GetComponent<GridLayoutGroup>() != null)
                {
                    ApplyGate(child, halfW, halfH, true);
                    for (int j = 0; j < child.childCount; j++)
                    {
                        var cell = child.GetChild(j) as RectTransform;
                        if (cell != null && cell.gameObject.activeInHierarchy)
                        {
                            ApplyGate(cell, halfW, halfH, false);
                        }
                    }
                    continue;
                }

                ApplyGate(child, halfW, halfH, false);
            }
        }

        private void ApplyGate(RectTransform item, float halfW, float halfH, bool forceOn)
        {
            Vector3 localCenter = scroll.viewport.InverseTransformPoint(
                item.TransformPoint(item.rect.center));
            bool inside = forceOn || (Mathf.Abs(localCenter.x) <= halfW && Mathf.Abs(localCenter.y) <= halfH);

            var cg = item.GetComponent<CanvasGroup>();
            if (cg == null && !inside)
            {
                cg = item.gameObject.AddComponent<CanvasGroup>();
            }

            if (cg != null)
            {
                cg.blocksRaycasts = inside;
            }
        }
    }
}
