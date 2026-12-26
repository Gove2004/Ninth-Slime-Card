using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;

namespace Slime.Game
{
    /// <summary>
    /// 结算：唯一焦点是结果大字；返回主菜单是唯一内容区操作，再启旅程退到左下角小字，
    /// 统计与版本号压到右下角 16px / 40% 透明度。无立绘、无账本、无面板。
    /// </summary>
    public sealed class ResultScreen : Screen
    {
        private readonly bool victory;
        private readonly BattleSession session;

        private TextMeshProUGUI backLabel;
        private TextMeshProUGUI retryLabel;
        private int focus;
        private bool transitioning;

        public ResultScreen(bool victory, BattleSession battle)
        {
            this.victory = victory;
            session = battle;
        }

        /// <summary>带战局的结算延续战斗背景；无战局（通关/终局入口）回默认主城。</summary>
        public override string BgKey
        {
            get { return session != null ? (session.IsBoss ? "bg_boss" : "bg_battle") : null; }
        }

        protected override void Build()
        {
            App.Audio.PlayMusic(victory ? "title2" : "title1");
            App.Audio.PlaySfx(victory ? "victory" : "defeat");

            var bindings = new List<ScreenLayoutBinder.Binding>();

            var veil = Ui.Solid("Veil", Root, Theme.WithAlpha(Theme.BgDeep, 0f), true);
            Ui.Stretch(veil.rectTransform, 0f, 0f, 0f, 0f);
            Tween.FadeIn(veil, 0.25f, 0f, 0f, 0.80f);

            var title = Ui.Label("ResultTitle", Root, victory ? "归途" : "陨落", 72,
                Theme.Paper, TextAlignmentOptions.Center);
            title.characterSpacing = 6f;
            var titleGroup = HollowUi.Group(title.rectTransform, 0f);
            Ui.Fixed(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -344f), new Vector2(768f, 90f));
            HollowUi.FadeGroup(titleGroup, 0f, 1f, 0.40f);
            bindings.Add(HollowUi.Top(title.rectTransform, 344f, 90f, 0f, true, 0f, false, title, 72));

            var backRt = Ui.Node("BackToMenu", Root);
            Ui.Fixed(backRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -692f), new Vector2(768f, 52f));
            var backHit = Ui.Solid("Hit", backRt, new Color(1f, 1f, 1f, 0.001f), true);
            Ui.Stretch(backHit.rectTransform, 0f, 0f, 0f, 0f);
            var backBtn = backHit.gameObject.AddComponent<UnityEngine.UI.Button>();
            backBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            backBtn.onClick.AddListener(() =>
            {
                App.Audio.PlaySfx("ui_click");
                GoHome();
            });
            backRt.gameObject.AddComponent<HollowPointer>().onEnter = () => SetFocus(0);
            backLabel = Ui.Label("Label", backRt, "返回主菜单", Theme.Body, Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(backLabel.rectTransform, 0f, 0f, 0f, 0f);
            var backGroup = HollowUi.Group(backRt, 0f);
            HollowUi.FadeGroup(backGroup, 0f, 1f, 0.30f, 0.15f);
            bindings.Add(HollowUi.Top(backRt, 692f, 52f, 0f, true, 0f, false, backLabel, Theme.Body));

            var retryRt = Ui.Node("RetryEntry", Root);
            Ui.Fixed(retryRt, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(64f, 18f), new Vector2(280f, 44f));
            var retryHit = Ui.Solid("Hit", retryRt, new Color(1f, 1f, 1f, 0.001f), true);
            Ui.Stretch(retryHit.rectTransform, 0f, 0f, 0f, 0f);
            var retryBtn = retryHit.gameObject.AddComponent<UnityEngine.UI.Button>();
            retryBtn.transition = UnityEngine.UI.Selectable.Transition.None;
            retryBtn.onClick.AddListener(() =>
            {
                App.Audio.PlaySfx("ui_click");
                Restart();
            });
            retryRt.gameObject.AddComponent<HollowPointer>().onEnter = () => SetFocus(1);
            retryLabel = Ui.Label("Label", retryRt, "再启旅程", Theme.Body, Theme.WithAlpha(Theme.Paper, 0.78f),
                TextAlignmentOptions.Left);
            Ui.Stretch(retryLabel.rectTransform, 0f, 0f, 0f, 0f);
            var retryGroup = HollowUi.Group(retryRt, 0f);
            HollowUi.FadeGroup(retryGroup, 0f, 1f, 0.30f, 0.25f);
            bindings.Add(HollowUi.Bottom(retryRt, 18f, 44f, 280f, true, 64f, retryLabel, Theme.Body));

            string metaText = BuildMetaText();
            var meta = Ui.Label("CornerMeta", Root, metaText, Theme.Micro,
                Theme.WithAlpha(Theme.Paper, 0.40f), TextAlignmentOptions.Right);
            meta.textWrappingMode = TextWrappingModes.NoWrap;
            meta.lineSpacing = 2f;
            Ui.Fixed(meta.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-64f, 8f), new Vector2(640f, 46f));
            var metaGroup = HollowUi.Group(meta.rectTransform, 0f);
            HollowUi.FadeGroup(metaGroup, 0f, 1f, 0.30f, 0.25f);
            bindings.Add(HollowUi.Bottom(meta.rectTransform, 10f, 52f, 680f, false, 64f, meta, Theme.Micro));

            SetFocus(0, false);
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

        private string BuildMetaText()
        {
            var director = App.Director;
            int dealt = session != null ? session.DamageDealtByPlayer : 0;
            int best = session != null ? session.BestTurnDamage : 0;
            int turns = session != null ? session.TurnNumber : 0;
            string progress = director.LastRunWasEndless
                ? "层数 " + director.LastRunFloor
                : "章节 " + director.Chapter + "/" + EnemyRoster.TotalChapters;
            return progress + " · 伤害 " + dealt + " · 最高 " + best + " · 回合 " + turns +
                   " · 奖杯 " + App.Meta.Trophy + "\nv7.0.0";
        }

        private void SetFocus(int next, bool animate = true)
        {
            next = next == 1 ? 1 : 0;
            if (next == focus && animate)
            {
                return;
            }

            int old = focus;
            focus = next;
            ApplyFocus(backLabel, focus == 0, 1f, 4f, animate && old != focus);
            ApplyFocus(retryLabel, focus == 1, 1f, 2f, animate && old != focus);
        }

        private static void ApplyFocus(TextMeshProUGUI label, bool selected, float selectedAlpha,
            float selectedSpacing, bool animate)
        {
            if (label == null)
            {
                return;
            }

            float alpha = selected ? selectedAlpha : 0.40f;
            float spacing = selected ? selectedSpacing : 0f;

            if (!animate)
            {
                var c = label.color;
                c.a = alpha;
                label.color = c;
                label.characterSpacing = spacing;
                return;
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

        public override void Tick(float deltaTime)
        {
            if (transitioning)
            {
                return;
            }

            if (HollowInput.UpPressed || HollowInput.DownPressed)
            {
                SetFocus(focus == 0 ? 1 : 0);
            }
            else if (HollowInput.ConfirmPressed)
            {
                App.Audio.PlaySfx("ui_click");
                if (focus == 0)
                {
                    GoHome();
                }
                else
                {
                    Restart();
                }
            }
        }

        private void Restart()
        {
            if (transitioning)
            {
                return;
            }

            transitioning = true;
            App.Director.StartNewRun(App.Director.LastRunWasEndless);
            App.PersistMeta();
            App.Fade(0f, 1f, 0.30f, () =>
            {
                App.Replace(new ChapterScreen());
                App.Fade(1f, 0f, 0.35f, null);
            });
        }

        private void GoHome()
        {
            if (transitioning)
            {
                return;
            }

            transitioning = true;
            App.Fade(0f, 1f, 0.30f, () =>
            {
                App.Replace(new HomeScreen());
                App.Fade(1f, 0f, 0.35f, null);
            });
        }
    }
}
