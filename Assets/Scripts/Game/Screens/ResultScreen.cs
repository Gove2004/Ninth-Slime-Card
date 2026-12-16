using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 结算屏，只在两种时刻出现：通关，或冒险终止。
    /// 单场胜利与章节推进都由章节流程接管，不会走到这里。
    ///
    /// 左重右空：左侧竖排结果大字 + 朱印 + 账本式读数与行动键，右侧留给立绘。
    /// </summary>
    public sealed class ResultScreen : Screen
    {
        private readonly bool victory;
        private readonly BattleSession session;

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
            // 胜负 jingle 只在进入结算瞬间放一次，音乐随后正常续播
            App.Audio.PlaySfx(victory ? "victory" : "defeat");

            Color accent = victory ? Theme.Gold : Theme.Danger;

            var scrim = Ui.Panel("ScrimLeft", Root, SpriteForge.ScrimH(64, 64, new Color(0f, 0f, 0f, 1f), 0.88f, 0f), Color.white);
            scrim.raycastTarget = false;
            Ui.Fixed(scrim.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, new Vector2(1220f, 1080f));

            BuildFigure(accent);
            BuildText(accent);
            BuildStats();
            BuildActions();
        }

        // ---------------------------------------------------------------- 右侧立绘

        private void BuildFigure(Color accent)
        {
            var glow = Ui.Panel("Glow", Root, SpriteForge.Glow(256, accent),
                Theme.WithAlpha(Color.white, victory ? 0.26f : 0.16f));
            Ui.Fixed(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(520f, 30f), new Vector2(980f, 980f));

            var lastFoe = App.Director.LastEnemy;
            Sprite art = victory ? ArtLib.Hero : ArtLib.Monster(lastFoe != null ? lastFoe.Sprite : null);
            var slime = Ui.Panel("Slime", Root, art, Color.white);
            slime.preserveAspect = true;
            if (art == null)
            {
                slime.sprite = SpriteForge.Slime(256, victory ? Theme.Accent : Theme.SeriesDark, Theme.BgDeep,
                    victory ? 9001 : 313, victory, victory ? SlimeFace.Happy : SlimeFace.Worried);
            }

            Ui.Fixed(slime.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(520f, 30f), new Vector2(430f, 430f));
            Tween.PopIn(slime.rectTransform, 0.08f, 0.72f, 0.38f);
        }

        // ---------------------------------------------------------------- 左侧：结果大字 + 朱印

        private void BuildText(Color accent)
        {
            string titleText = victory ? "通 关" : "牌 局 终 止";
            // 四个字的竖排比两个字长一倍，收一档字号才不会压到下方账本
            int titleSize = victory ? 78 : 56;
            var title = Ui.Label("Title", Root, Ui.Vert(titleText), titleSize, Theme.Paper, TextAlignmentOptions.Top);
            title.lineSpacing = -20f;
            Ui.Fixed(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, -104f), new Vector2(100f, 420f));
            Tween.SlideIn(title.rectTransform, new Vector2(-70f, 0f), 0.45f, 0.05f);
            Tween.FadeIn(title, 0.36f, 0.05f);

            // 朱印：胜 / 败
            var seal = Ui.Ticket("Seal", Root, 7, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.55f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(236f, -126f), new Vector2(86f, 86f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5f);
            var sealText = Ui.Label("SealText", seal.transform, victory ? "胜" : "败", 46,
                Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);
            Tween.PopIn(seal.rectTransform, 0.3f, 0.6f, 0.22f);

            var sub = Ui.Label("Sub", Root,
                victory
                    ? "四章全部打通——你走到了深渊的尽头。"
                    : "这趟冒险到此为止。已解锁的卡牌与成就都留着。",
                Theme.Body, Theme.TextDim, TextAlignmentOptions.Left);
            sub.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(244f, -224f), new Vector2(680f, 72f));
            Tween.FadeIn(sub, 0.3f, 0.18f, 0f, 1f);

            var rule = Ui.Solid("SubRule", Root, Theme.WithAlpha(accent, 0.9f));
            rule.raycastTarget = false;
            Ui.Fixed(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(246f, -300f), new Vector2(64f, 4f));
        }

        // ---------------------------------------------------------------- 左下：账本读数

        private void BuildStats()
        {
            // 竖排「牌局终止」四个字比「通关」长一倍，账本整体下移让开大字
            var stats = Ui.Node("Stats", Root);
            Ui.Fixed(stats, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(124f, victory ? -348f : -400f), new Vector2(640f, 420f));

            int dealt = session != null ? session.DamageDealtByPlayer : 0;
            int best = session != null ? session.BestTurnDamage : 0;
            int turns = session != null ? session.TurnNumber : 0;

            var director = App.Director;
            int row = 0;

            if (director.LastRunWasEndless)
            {
                Stat(stats, row++, "到达层数", director.LastRunFloor.ToString(), Theme.Gold);
            }
            else
            {
                Stat(stats, row++, "抵达章节", director.Chapter + " / " + EnemyRoster.TotalChapters, Theme.Gold);
            }

            Stat(stats, row++, "总伤害", dealt.ToString(), Theme.Danger);
            Stat(stats, row++, "单回合最高", best.ToString(), Theme.SeriesFire);
            Stat(stats, row++, "回合数", turns.ToString(), Theme.Mana);
            Stat(stats, row, "累计奖杯", App.Meta.Trophy.ToString(), Theme.Accent);
        }

        private void Stat(RectTransform parent, int index, string caption, string value, Color color)
        {
            const float h = 76f;
            float top = -index * h;

            var line = Ui.Solid("Line", parent, Theme.WithAlpha(Theme.Paper, 0.12f));
            line.raycastTarget = false;
            Ui.Fixed(line.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, top - h + 1f), new Vector2(640f, 1f));

            var cap = Ui.Label("Cap", parent, caption, Theme.Body, Theme.TextDim, TextAlignmentOptions.Left);
            cap.characterSpacing = 3f;
            Ui.Fixed(cap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(4f, top - 20f), new Vector2(340f, 38f));

            var val = Ui.Label("Val", parent, value, Theme.H2, color, TextAlignmentOptions.Right);
            val.fontStyle = FontStyles.Bold;
            Ui.Fixed(val.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-8f, top - 10f), new Vector2(400f, 56f));

            float delay = 0.22f + index * 0.06f;
            Tween.FadeIn(cap, 0.24f, delay, 0f, 1f);
            Tween.FadeIn(val, 0.24f, delay, 0f, 1f);
        }

        // ---------------------------------------------------------------- 底部行动

        private void BuildActions()
        {
            var again = Ui.PrimaryButton("Again", Root, "再 来 一 局", Theme.H3, Restart);
            Ui.Fixed(again.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(124f, 112f), new Vector2(380f, 94f));
            Tween.FadeIn(again.GetComponent<Image>(), 0.3f, 0.42f, 0f, 1f);

            var home = Ui.GhostButton("Home", Root, "返 回 主 页", Theme.H3, GoHome);
            Ui.Fixed(home.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(534f, 112f), new Vector2(300f, 94f));
            Tween.FadeIn(home.GetComponent<Image>(), 0.3f, 0.48f, 0f, 1f);
        }

        private void Restart()
        {
            // 「再来一局」保持刚才的模式：无限年打完接着无限年，别偷偷换回普通周目
            App.Director.StartNewRun(App.Director.LastRunWasEndless);
            App.PersistMeta();
            App.Fade(0f, 1f, Theme.Fast, () =>
            {
                App.Replace(new ChapterScreen());
                App.Fade(1f, 0f, Theme.Normal, null);
            });
        }

        private void GoHome()
        {
            App.Fade(0f, 1f, Theme.Fast, () =>
            {
                App.Replace(new HomeScreen());
                App.Fade(1f, 0f, Theme.Normal, null);
            });
        }
    }
}
