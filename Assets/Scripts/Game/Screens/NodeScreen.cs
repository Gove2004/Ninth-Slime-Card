using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 非战斗节点屏的共用骨架：左侧一条竖排标题轴压在暗场里，内容整片落在右侧，
    /// 操作沉在内容区底边。篝火 / 宝箱 / 商店 / 事件四屏共用这套轴线与留白。
    /// </summary>
    public abstract class NodeScreen : Screen
    {
        /// <summary>节点标题。</summary>
        protected abstract string Title { get; }

        /// <summary>强调色。</summary>
        protected abstract Color Accent { get; }

        /// <summary>构建内容。body 是右侧内容区，坐标以自身中心为原点。</summary>
        protected abstract void BuildContent(RectTransform body);

        protected override void Build()
        {
            App.Audio.PlayMusic("title2");

            // 左侧横向压暗：竖排标题与页脚层号落在暗部，右侧内容区透出场景
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.86f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(980f, 1080f));

            // 竖排标题：字距由换行自然拉开，不描边不发光
            var title = Ui.Label("Title", Root, Ui.Vert(Title), 60, Theme.Paper, TextAlignmentOptions.Top);
            title.lineSpacing = -14f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(96f, -112f), new Vector2(84f, 480f));

            // 标题右侧一段强调竖条：这一屏唯一的彩色记号
            var bar = Ui.Solid("TitleBar", Root, Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(174f, -128f), new Vector2(5f, 104f));

            var director = App.Director;
            if (director != null)
            {
                var foot = Ui.Label("Foot", Root, "第 " + (director.Floor + 1) + " 层", Theme.Caption,
                    Theme.TextFaint, TextAlignmentOptions.Left);
                foot.characterSpacing = 4f;
                Ui.Fixed(foot.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(96f, 88f), new Vector2(240f, 32f));
            }

            var body = Ui.Node("Body", Root);
            Ui.Stretch(body, 212f, 68f, 72f, 112f);
            BuildContent(body);
        }

        /// <summary>统一的「离开这张遭遇卡、回章节」出口。</summary>
        protected void Leave()
        {
            App.Director.Advance();
            App.PersistMeta();
            App.Fade(0f, 1f, Theme.Fast, () =>
            {
                App.Replace(new ChapterScreen());
                App.Fade(1f, 0f, Theme.Normal, null);
            });
        }

        /// <summary>沉底行动键：主行动为纸白实心块，次要动作为墨底细边块，坐标落在 body 下沿。</summary>
        protected Button BottomButton(RectTransform parent, string caption, float centerX, Vector2 size, bool primary)
        {
            Button btn;
            if (primary)
            {
                btn = Ui.PrimaryButton("Action", parent, caption, Theme.H3, null);
            }
            else
            {
                btn = Ui.GhostButton("Action", parent, caption, Theme.H3, null);
            }

            Ui.Fixed(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(centerX, -8f), size);
            return btn;
        }
    }
}
