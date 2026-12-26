using System.Collections.Generic;
using System.IO;
using System.Text;
using Slime.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.DevTools
{
    /// <summary>
    /// 移动端布局模拟与自动审计（只存在于 Editor 程序集）。
    /// Sim(w, h) 把编辑器 GameView 切到指定物理分辨率，CanvasScaler / safeArea / Root 尺寸全部走真实值；
    /// Report(tag) 扫描当前屏与弹层，输出字号的物理像素与估算 dp、真实字块重叠、按钮重叠、被 autoSize 压小的文本到 .workbuddy/tmp/。
    /// </summary>
    public static class LayoutAudit
    {
        public static string Sim(float w, float h)
        {
            return SetGameViewSize((int)w, (int)h);
        }

        public static string Reset()
        {
            return SetGameViewSize(1920, 1080);
        }

        public static string ScreenNow()
        {
            var app = GameApp.I;
            var canvas = app != null && app.ScreenLayer != null ? app.ScreenLayer.GetComponentInParent<Canvas>() : null;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            Rect cr = canvas != null ? ((RectTransform)canvas.transform).rect : new Rect();
            return UnityEngine.Screen.width + "x" + UnityEngine.Screen.height +
                " canvasRect=" + cr.size.ToString() + " scaleFactor=" + scale.ToString("F3") +
                " screenLayer=" + (app != null ? app.ScreenLayer.rect.size.ToString() : "n/a") +
                " safe=" + UnityEngine.Screen.safeArea;
        }

        public static string SetGameViewSize(int w, int h)
        {
            var asm = typeof(UnityEditor.EditorWindow).Assembly;
            var gvType = asm.GetType("UnityEditor.GameView");
            var sizeType = asm.GetType("UnityEditor.GameViewSize");
            var typeEnum = asm.GetType("UnityEditor.GameViewSizeType");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singletonDef = typeof(UnityEditor.ScriptableSingleton<>);
            if (gvType == null || sizeType == null || typeEnum == null || sizesType == null)
            {
                return "missing types";
            }

            var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                        System.Reflection.BindingFlags.NonPublic;
            var sf = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public |
                     System.Reflection.BindingFlags.NonPublic;
            var singletonType = singletonDef.MakeGenericType(sizesType);
            object sizesInst = singletonType.GetProperty("instance", sf).GetValue(null, null);
            object group = sizesType.GetProperty("currentGroup", flags).GetValue(sizesInst, null);
            var groupType = group.GetType();
            var getCount = groupType.GetMethod("GetGameViewSizeCount", flags) ?? groupType.GetMethod("GetTotalCount", flags);
            var getSize = groupType.GetMethod("GetGameViewSize", flags);
            var addCustom = groupType.GetMethod("AddCustomSize", flags);
            if (getCount == null || getSize == null || addCustom == null)
            {
                var ms = new StringBuilder();
                foreach (var m in groupType.GetMethods(flags))
                {
                    if (m.Name.Contains("Size") || m.Name.Contains("Count") || m.Name.Contains("Add"))
                    {
                        ms.Append(m.Name).Append("(").Append(m.GetParameters().Length).Append("),");
                    }
                }

                return "group methods missing on " + groupType.Name + ": " + ms;
            }

            int count = (int)getCount.Invoke(group, null);
            int found = FindSize(group, getSize, count, w, h);
            if (found < 0)
            {
                object enumVal = System.Enum.Parse(typeEnum, "FixedResolution");
                var ctor = sizeType.GetConstructor(flags, null,
                    new[] { typeEnum, typeof(int), typeof(int), typeof(string) }, null);
                object custom = ctor.Invoke(new object[] { enumVal, w, h, "sim_" + w + "x" + h });
                addCustom.Invoke(group, new[] { custom });
                count = (int)getCount.Invoke(group, null);
                found = FindSize(group, getSize, count, w, h);
            }

            if (found < 0)
            {
                return "size not found after add";
            }

            var gv = UnityEditor.EditorWindow.GetWindow(gvType, false, null, false);
            var cb = gvType.GetMethod("SizeSelectionCallback", flags);
            object targetSize = getSize.Invoke(group, new object[] { found });
            cb.Invoke(gv, new object[] { found, targetSize });
            gv.Repaint();
            return "requested " + w + "x" + h + " index=" + found + " (group " + groupType.Name + ")";
        }

        private static int FindSize(object group, System.Reflection.MethodInfo getSize, int count, int w, int h)
        {
            for (int i = 0; i < count; i++)
            {
                object sz = getSize.Invoke(group, new object[] { i });
                var pw = (int)sz.GetType().GetProperty("width").GetValue(sz, null);
                var ph = (int)sz.GetType().GetProperty("height").GetValue(sz, null);
                if (pw == w && ph == h)
                {
                    return i;
                }
            }

            return -1;
        }

        public static string Report(string tag)
        {
            var app = GameApp.I;
            if (app == null)
            {
                return "no GameApp in scene";
            }

            Canvas.ForceUpdateCanvases();
            var canvas = app.ScreenLayer != null ? app.ScreenLayer.GetComponentInParent<Canvas>() : null;
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            var content = new List<GameObject>();
            if (app.Current != null && app.Current.Root != null)
            {
                CollectActive(app.Current.Root.gameObject, content);
            }

            CollectActive(app.OverlayLayer.gameObject, content, app.FadeLayer.gameObject);

            var texts = new List<TMP_Text>();
            var buttons = new List<RectTransform>();
            var opaquePanels = new List<RectTransform>();
            foreach (var go in content)
            {
                var im = go.GetComponent<Image>();
                if (im != null && im.color.a >= 0.99f)
                {
                    var r = RectOf(im.rectTransform, scale);
                    var rootR = RectOf(app.ScreenLayer, scale);
                    if (r.width >= rootR.width * 0.96f && r.height >= rootR.height * 0.96f)
                    {
                        opaquePanels.Add(im.rectTransform);
                    }
                }
            }

            foreach (var go in content)
            {
                var t = go.GetComponent<TMP_Text>();
                if (t != null && t.enabled && !string.IsNullOrEmpty(t.text) && t.color.a > 0.05f &&
                    !IsMaskedOut(t.transform, scale) && !IsOccluded(t.transform, opaquePanels))
                {
                    texts.Add(t);
                }

                var b = go.GetComponent<Button>();
                if (b != null && b.enabled && !IsMaskedOut(b.transform, scale) &&
                    !IsOccluded(b.transform, opaquePanels))
                {
                    buttons.Add((RectTransform)b.transform);
                }
            }

            var sb = new StringBuilder();
            sb.AppendLine("tag=" + tag + " screen=" + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height +
                " scaleFactor=" + scale.ToString("F3") + " screenLayer=" + app.ScreenLayer.rect.size +
                " texts=" + texts.Count + " buttons=" + buttons.Count);
            sb.AppendLine("note: dp = 物理像素 / dpi × 160；6.7 寸 2400×1080 手机高边 dpi≈382");

            var byFont = new List<TMP_Text>(texts);
            byFont.Sort((a, b) => a.fontSize.CompareTo(b.fontSize));
            sb.AppendLine("== 最小字号 Top 20（fontSize / 屏幕物理px / 估算dp / 文本 / 位置） ==");
            for (int i = 0; i < byFont.Count && i < 20; i++)
            {
                var t = byFont[i];
                float px = t.fontSize * t.transform.lossyScale.x;
                float dp = px / 382f * 160f;
                float effPt = px / scale;
                sb.AppendLine("  " + t.fontSize.ToString("F1") + "pt(eff " + effPt.ToString("F1") + ") -> " + px.ToString("F1") + "px (~" + dp.ToString("F1") +
                    "dp) | " + Short(t.text, 12) + " | " + NodePath(t.transform, 3) + " | " + SizeOf(t.rectTransform, scale));
            }

            var boxes = new List<Rect>();
            var kept = new List<TMP_Text>();
            foreach (var t in texts)
            {
                boxes.Add(TextBounds(t, scale));
                kept.Add(t);
            }

            sb.AppendLine("== 文字互相重叠（按实际字块，前 30 对） ==");
            int overlaps = 0;
            for (int i = 0; i < kept.Count; i++)
            {
                for (int j = i + 1; j < kept.Count; j++)
                {
                    if (IsRelated(kept[i].transform, kept[j].transform))
                    {
                        continue;
                    }

                    float area = OverlapArea(boxes[i], boxes[j]);
                    if (area > 4f)
                    {
                        overlaps++;
                        if (overlaps <= 30)
                        {
                            sb.AppendLine("  [" + area.ToString("F0") + "] \"" + Short(kept[i].text, 10) + "\"(" +
                                kept[i].fontSize.ToString("F0") + ") @" + Fmt(boxes[i]) + " <-> \"" +
                                Short(kept[j].text, 10) + "\"(" + kept[j].fontSize.ToString("F0") + ") @" +
                                Fmt(boxes[j]) + " | " + NodePath(kept[i].transform, 2) + " vs " +
                                NodePath(kept[j].transform, 2));
                        }
                    }
                }
            }

            sb.AppendLine(overlaps == 0 ? "  无" : "  合计 " + overlaps + " 对");

            sb.AppendLine("== 按钮互相重叠（前 30 对） ==");
            int btnOver = 0;
            for (int i = 0; i < buttons.Count; i++)
            {
                for (int j = i + 1; j < buttons.Count; j++)
                {
                    if (IsRelated(buttons[i], buttons[j]) ||
                        (buttons[i].parent == buttons[j].parent && buttons[i].parent.name == "Hand"))
                    {
                        continue;
                    }

                    Rect ra = RectOf(buttons[i], scale);
                    Rect rb = RectOf(buttons[j], scale);
                    float area = OverlapArea(ra, rb);
                    if (area > 4f)
                    {
                        btnOver++;
                        if (btnOver <= 30)
                        {
                            sb.AppendLine("  [" + area.ToString("F0") + "] " + NodePath(buttons[i], 2) + " @" + Fmt(ra) +
                                " <-> " + NodePath(buttons[j], 2) + " @" + Fmt(rb));
                        }
                    }
                }
            }

            sb.AppendLine(btnOver == 0 ? "  无" : "  合计 " + btnOver + " 对");

            sb.AppendLine("== 被 autoSize 压到 26 以下的文本 ==");
            var shrunk = new List<TMP_Text>();
            foreach (var t in texts)
            {
                if (t.fontSize < 26f)
                {
                    shrunk.Add(t);
                }
            }

            if (shrunk.Count == 0)
            {
                sb.AppendLine("  无");
            }

            for (int i = 0; i < shrunk.Count && i < 20; i++)
            {
                sb.AppendLine("  " + shrunk[i].fontSize.ToString("F1") + "pt | " + Short(shrunk[i].text, 14) +
                    " | " + NodePath(shrunk[i].transform, 3));
            }

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../.workbuddy/tmp"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "audit_" + tag + ".txt");
            File.WriteAllText(file, sb.ToString());
            return tag + ": minFont=" + (byFont.Count > 0 ? byFont[0].fontSize.ToString("F1") : "0") +
                " overlaps=" + overlaps + " btnOver=" + btnOver + " shrunk=" + shrunk.Count;
        }

        private static bool IsMaskedOut(Transform t, float scale)
        {
            var own = RectOf(t as RectTransform, scale);
            Vector2 center = own.center;
            var p = t.parent;
            while (p != null)
            {
                if (p.GetComponent<UnityEngine.UI.RectMask2D>() != null)
                {
                    var pr = RectOf(p as RectTransform, scale);
                    if (!pr.Contains(center))
                    {
                        return true;
                    }
                }
                p = p.parent;
            }
            return false;
        }

        private static bool IsOccluded(Transform t, List<RectTransform> panels)
        {
            foreach (var panel in panels)
            {
                if (panel == null || t.IsChildOf(panel))
                {
                    continue;
                }

                var common = LowestCommonAncestor(t, panel);
                if (common == null || common == t)
                {
                    continue;
                }

                var branchT = DirectChildUnder(common, t);
                var branchP = DirectChildUnder(common, panel);
                if (branchT != null && branchP != null && branchT != branchP &&
                    branchP.GetSiblingIndex() > branchT.GetSiblingIndex())
                {
                    return true;
                }
            }
            return false;
        }

        private static Transform LowestCommonAncestor(Transform a, Transform b)
        {
            var seen = new HashSet<Transform>();
            for (var x = a; x != null; x = x.parent) seen.Add(x);
            for (var y = b; y != null; y = y.parent)
            {
                if (seen.Contains(y)) return y;
            }
            return null;
        }

        private static Transform DirectChildUnder(Transform ancestor, Transform node)
        {
            var cur = node;
            while (cur != null && cur.parent != ancestor) cur = cur.parent;
            return cur;
        }

        private static void CollectActive(GameObject root, List<GameObject> into, GameObject skip = null)
        {
            if (root == null || root == skip || !root.activeInHierarchy)
            {
                return;
            }

            into.Add(root);
            for (int i = 0; i < root.transform.childCount; i++)
            {
                CollectActive(root.transform.GetChild(i).gameObject, into, skip);
            }
        }

        private static bool IsRelated(Transform a, Transform b)
        {
            return a == b || a.IsChildOf(b) || b.IsChildOf(a);
        }

        private static Rect RectOf(RectTransform rt, float scale)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            float minX = Mathf.Min(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[1].x, c[3].x)) / scale;
            float maxX = Mathf.Max(Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[1].x, c[3].x)) / scale;
            float minY = Mathf.Min(Mathf.Min(c[0].y, c[2].y), Mathf.Min(c[1].y, c[3].y)) / scale;
            float maxY = Mathf.Max(Mathf.Max(c[0].y, c[2].y), Mathf.Max(c[1].y, c[3].y)) / scale;
            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        private static Rect TextBounds(TMP_Text t, float scale)
        {
            t.ForceMeshUpdate();
            var info = t.textInfo;
            int n = info.characterCount;
            if (n <= 0)
            {
                return RectOf(t.rectTransform, scale);
            }

            Vector3 bl = new Vector3(float.MaxValue, float.MaxValue, 0f);
            Vector3 tr = new Vector3(float.MinValue, float.MinValue, 0f);
            for (int i = 0; i < n; i++)
            {
                var ci = info.characterInfo[i];
                if (!ci.isVisible)
                {
                    continue;
                }

                Vector3 p0 = t.transform.TransformPoint(ci.bottomLeft);
                Vector3 p1 = t.transform.TransformPoint(ci.topRight);
                bl = Vector3.Min(bl, Vector3.Min(p0, p1));
                tr = Vector3.Max(tr, Vector3.Max(p0, p1));
            }

            if (tr.x <= bl.x)
            {
                return RectOf(t.rectTransform, scale);
            }

            float x = Mathf.Min(bl.x, tr.x) / scale;
            float y = Mathf.Min(bl.y, tr.y) / scale;
            return new Rect(x, y, Mathf.Abs(tr.x - bl.x) / scale, Mathf.Abs(tr.y - bl.y) / scale);
        }

        private static float OverlapArea(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            float h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0f && h > 0f ? w * h : 0f;
        }

        private static string SizeOf(RectTransform rt, float scale)
        {
            return Fmt(RectOf(rt, scale));
        }

        private static string Fmt(Rect r)
        {
            return "(" + r.x.ToString("F0") + "," + r.y.ToString("F0") + " " + r.width.ToString("F0") + "x" +
                r.height.ToString("F0") + ")";
        }

        private static string Short(string s, int n)
        {
            s = (s ?? string.Empty).Replace("\n", " ").Replace("\r", "");
            return s.Length <= n ? s : s.Substring(0, n) + "…";
        }

        private static string NodePath(Transform t, int depth)
        {
            string s = t.name;
            int i = 0;
            var p = t.parent;
            while (p != null && i < depth)
            {
                if (p.name == "Screens" || p.name == "UICanvas" || p.name == "Overlays")
                {
                    break;
                }

                s = p.name + "/" + s;
                p = p.parent;
                i++;
            }

            return s;
        }
    }
}
