using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Slime.Game
{
    /// <summary>
    /// 设置屏：音量、外观、账号信息、存档管理。
    /// 左侧竖排标题压暗，右侧两栏：左栏是两条带大号读数的音量轨，右栏是账号 / 外观 / 存档。
    /// </summary>
    public sealed class SettingsScreen : Screen
    {
        protected override void Build()
        {
            // 两栏都要压在暗部：右栏若落在没压暗的城堡亮面上，正文与按钮都会发灰
            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.86f, 0.94f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(0f, 0f), new Vector2(1920f, 1080f));

            var title = Ui.Label("Title", Root, Ui.Vert("设置"), 60, Theme.Paper, TextAlignmentOptions.Top);
            title.lineSpacing = -14f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(96f, -112f), new Vector2(84f, 200f));

            var bar = Ui.Solid("TitleBar", Root, Theme.Accent);
            bar.raycastTarget = false;
            Ui.Fixed(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(174f, -128f), new Vector2(5f, 104f));

            var back = Ui.LinkButton("Back", Root, "返 回", Theme.Body, () => App.Pop());
            Ui.Fixed(back.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-72f, -58f), new Vector2(160f, 56f));

            var body = Ui.Node("Body", Root);
            Ui.Stretch(body, 212f, 72f, 72f, 76f);

            BuildAudio(body);
            BuildSide(body);
        }

        // ---------------------------------------------------------------- 左栏：音频

        private void BuildAudio(RectTransform body)
        {
            SectionHead(body, "音 频", 4f, -6f, 900f);

            BuildSlider(body, "音 乐 音 量", 0f, -74f, App.Audio.MusicVolume, v =>
            {
                App.Audio.SetMusicVolume(v);
                App.Audio.PlaySfx("ui_click");
                App.PersistMeta();
            });

            BuildSlider(body, "音 效 音 量", 0f, -222f, App.Audio.SfxVolume, v =>
            {
                App.Audio.SetSfxVolume(v);
                App.Audio.PlaySfx("ui_click");
                App.PersistMeta();
            });
        }

        /// <summary>节标题：字距拉开的暗色小字 + 右侧一条通栏细线。</summary>
        private static void SectionHead(RectTransform parent, string title, float x, float y, float width)
        {
            var label = Ui.Label("Head", parent, title, Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            label.characterSpacing = 5f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y), new Vector2(300f, 32f));

            var line = Ui.Solid("HeadLine", parent, Theme.WithAlpha(Theme.Paper, 0.12f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y - 42f), new Vector2(width, 1f));
        }

        /// <summary>一行音量：上方标签与 64 号读数，下方细轨 + 纸白方钮。</summary>
        private void BuildSlider(RectTransform parent, string caption, float x, float top, float value, Action<float> onChanged)
        {
            var row = Ui.Node("Row", parent);
            Ui.Fixed(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, top), new Vector2(960f, 132f));

            var label = Ui.Label("Caption", row, caption, Theme.H4, Theme.Paper, TextAlignmentOptions.Left);
            label.characterSpacing = 3f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, -4f), new Vector2(520f, 38f));

            var valueLabel = Ui.Label("Value", row, Mathf.RoundToInt(value * 100f) + "%", 64, Theme.Accent,
                TextAlignmentOptions.Right);
            valueLabel.fontStyle = FontStyles.Bold;
            Ui.Fixed(valueLabel.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(0f, -18f), new Vector2(240f, 82f));

            // 轨道：高 10 的暗槽，右端让开读数
            var track = Ui.Rounded("Track", row, 5, Theme.PanelSunken, Theme.BorderSoft, 1, true);
            var trackRt = track.rectTransform;
            trackRt.anchorMin = new Vector2(0f, 0f);
            trackRt.anchorMax = new Vector2(0f, 0f);
            trackRt.pivot = new Vector2(0f, 0.5f);
            trackRt.anchoredPosition = new Vector2(4f, 28f);
            trackRt.sizeDelta = new Vector2(680f, 10f);

            var fillArea = Ui.Node("FillArea", track.transform);
            Ui.Stretch(fillArea, 0f, 0f, 0f, 0f);

            var fill = Ui.Solid("Fill", fillArea, Theme.Accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            var handleArea = Ui.Node("HandleArea", track.transform);
            Ui.Stretch(handleArea, 0f, -14f, 0f, -14f);

            var handle = Ui.Ticket("Handle", handleArea, 4, Theme.Paper, Theme.WithAlpha(Theme.Ink, 0.25f), 1);
            var handleRt = handle.rectTransform;
            handleRt.anchorMin = new Vector2(0f, 0.5f);
            handleRt.anchorMax = new Vector2(0f, 0.5f);
            handleRt.pivot = new Vector2(0.5f, 0.5f);
            handleRt.sizeDelta = new Vector2(24f, 24f);

            var slider = track.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handleRt;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;

            slider.onValueChanged.AddListener(v =>
            {
                valueLabel.text = Mathf.RoundToInt(v * 100f) + "%";
                onChanged(v);
            });

            slider.value = value;
            valueLabel.text = Mathf.RoundToInt(value * 100f) + "%";
        }

        // ---------------------------------------------------------------- 右栏：账号 / 外观 / 存档

        private void BuildSide(RectTransform body)
        {
            const float x = 1090f;
            const float w = 540f;

            SectionHeadAt(body, "账 号", x, -6f, w);
            BuildAccount(body, x);

            SectionHeadAt(body, "外 观", x, -190f, w);
            BuildFestival(body, x, -240f, w);

            SectionHeadAt(body, "存 档", x, -326f, w);
            var reset = Ui.TextButton("Reset", body, "清 除 本 地 存 档", Theme.Body,
                Theme.WithAlpha(Theme.Darken(Theme.Danger, 0.55f), 0.92f), Theme.Paper, ConfirmReset);
            Ui.Fixed(reset.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -382f), new Vector2(300f, 62f));
        }

        private static void SectionHeadAt(RectTransform parent, string title, float x, float y, float width)
        {
            var label = Ui.Label("Head", parent, title, Theme.Caption, Theme.TextDim, TextAlignmentOptions.Left);
            label.characterSpacing = 5f;
            Ui.Fixed(label.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y), new Vector2(300f, 32f));

            var line = Ui.Solid("HeadLine", parent, Theme.WithAlpha(Theme.Paper, 0.12f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, y - 42f), new Vector2(width, 1f));
        }

        private void BuildAccount(RectTransform body, float x)
        {
            bool logged = App.Tap.IsLoggedIn;

            var nick = Ui.Label("Nick", body,
                string.IsNullOrEmpty(App.Tap.Nickname) ? "未 登 录" : App.Tap.Nickname,
                Theme.H2 - 4, logged ? Theme.Paper : Theme.TextDim, TextAlignmentOptions.Left);
            nick.characterSpacing = 2f;
            Ui.Fixed(nick.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x, -58f), new Vector2(520f, 56f));

            var state = Ui.Label("State", body,
                logged ? "√ TapTap 已连接" : "本地调试 · 未连接 TapTap",
                Theme.Body, logged ? Theme.Accent : Theme.TextFaint, TextAlignmentOptions.Left);
            Ui.Fixed(state.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x + 2f, -120f), new Vector2(520f, 36f));
        }

        /// <summary>新春装饰偏好：跟随日期 / 常开 / 关闭，点按钮循环切换。</summary>
        private void BuildFestival(RectTransform body, float x, float y, float w)
        {
            var caption = Ui.Label("Cap", body, "节 日 装 饰", Theme.Body, Theme.TextDim, TextAlignmentOptions.Left);
            Ui.Fixed(caption.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x + 2f, y - 8f), new Vector2(200f, 40f));

            var meta = App.Meta;
            Button btn = null;
            btn = Ui.GhostButton("FestBtn", body, Festival.PrefName(meta.FestivalPref), Theme.Body, () =>
            {
                meta.FestivalPref = (meta.FestivalPref + 1) % 3;
                App.Audio.PlaySfx("ui_click");
                App.PersistMeta();
                // 只改文字不重建节点：Destroy 当帧不生效，同帧重建会新旧按钮叠在一起
                var label = btn.GetComponentInChildren<TMPro.TMP_Text>();
                if (label != null)
                {
                    label.text = Festival.PrefName(meta.FestivalPref);
                }
            });
            Ui.Fixed(btn.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(x + w - 344f, y), new Vector2(344f, 56f));
        }

        private void ConfirmReset()
        {
            App.Audio.PlaySfx("ui_click");

            var overlay = Ui.Solid("ResetOverlay", Root, new Color(0.02f, 0.03f, 0.04f, 0.86f), true);
            overlay.rectTransform.SetAsLastSibling();

            var dialog = Ui.Ticket("Dialog", overlay.transform, 18,
                Theme.WithAlpha(Theme.PanelRaised, 0.99f), Theme.WithAlpha(Theme.Paper, 0.2f), 1, true);
            Ui.Fixed(dialog.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(680f, 360f));
            Tween.PopIn(dialog.rectTransform, 0f, 0.9f);

            var mark = Ui.Solid("Mark", dialog.transform, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -42f), new Vector2(64f, 5f));

            var title = Ui.Label("Title", dialog.transform, "清 除 全 部 本 地 存 档 ？", Theme.H2, Theme.Paper,
                TextAlignmentOptions.Left);
            title.characterSpacing = 2f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(46f, -64f), new Vector2(580f, 56f));

            var text = Ui.Label("Text", dialog.transform, "奖杯、图鉴与成就记录都会丢失，且无法恢复。",
                Theme.Body, Theme.TextDim, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(48f, -138f), new Vector2(584f, 70f));

            var yes = Ui.TextButton("Yes", dialog.transform, "确 认 清 除", Theme.Body, Theme.Seal, Theme.Paper, () =>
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
                meta.Unlocked.Clear();
                meta.Counters.Clear();
                meta.Flags.Clear();
                meta.ClearRun();
                App.Director.StartNewRun();
                App.PersistMeta();
                UnityEngine.Object.Destroy(overlay.gameObject);
                App.Toast("存档已清除");
                App.Replace(new SettingsScreen());
            });
            Ui.Fixed(yes.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-48f, 40f), new Vector2(240f, 68f));

            var no = Ui.GhostButton("No", dialog.transform, "取 消", Theme.Body, () =>
            {
                App.Audio.PlaySfx("ui_back");
                UnityEngine.Object.Destroy(overlay.gameObject);
            });
            Ui.Fixed(no.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-308f, 40f), new Vector2(180f, 68f));
        }
    }
}
