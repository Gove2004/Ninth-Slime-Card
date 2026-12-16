using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 存档进程确认。整屏只在这里出现局内进度。
    ///
    /// 左侧是一张略微歪斜的纸票存根（墨字压纸白，带朱印与骑缝圆口），
    /// 右侧是沉在暗场里的行动列：继续 / 重开 / 返回，或跨模式时的警示与新开局。
    /// </summary>
    public sealed class RunConfirmScreen : Screen
    {
        private readonly bool wantEndless;

        public RunConfirmScreen(bool wantEndless)
        {
            this.wantEndless = wantEndless;
        }

        protected override void Build()
        {
            var veil = Ui.Solid("Veil", Root, new Color(0f, 0f, 0f, 0.30f));
            veil.raycastTarget = false;

            // 右栏落在亮城堡上，单独压一层由左至右加深的幕，小字与次级按钮才读得清
            var sideShade = Ui.Panel("SideShade", Root,
                SpriteForge.ScrimH(64, 64, Color.black, 0f, 0.66f), Color.white);
            Ui.Stretch(sideShade.rectTransform, 0f, 0f, 0f, 0f);
            sideShade.raycastTarget = false;

            var director = App.Director;
            bool sameMode = director.Endless == wantEndless;

            BuildTicket(director, sameMode);
            BuildActions(sameMode);
        }

        // ---------------------------------------------------------------- 左侧纸票

        private void BuildTicket(Core.RunDirector director, bool sameMode)
        {
            const float w = 680f;
            const float h = 800f;
            Vector2 pos = new Vector2(-330f, 4f);

            var shadow = Ui.Ticket("TicketShadow", Root, 22, new Color(0f, 0f, 0f, 0.42f), Color.clear, 0);
            Ui.Fixed(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos + new Vector2(12f, -16f), new Vector2(w, h));
            shadow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            var ticket = Ui.Ticket("Ticket", Root, 22, Theme.Paper, Theme.WithAlpha(Theme.Ink, 0.12f), 1);
            Ui.Fixed(ticket.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            ticket.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            Color ink = Theme.Ink;
            Color inkSoft = Theme.WithAlpha(Theme.Ink, 0.62f);
            Color inkFaint = Theme.WithAlpha(Theme.Ink, 0.40f);

            var head = Ui.Label("Head", ticket.transform, "存 档 进 程", Theme.Caption,
                Theme.WithAlpha(ink, 0.72f), TextAlignmentOptions.Left);
            head.characterSpacing = 5f;
            Ui.Fixed(head.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -48f), new Vector2(320f, 32f));

            var no = Ui.Label("No", ticket.transform, "NO. " + (director.Chapter * 100 + director.Floor + 1),
                Theme.Caption, inkFaint, TextAlignmentOptions.Right);
            no.characterSpacing = 3f;
            Ui.Fixed(no.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-56f, -48f), new Vector2(260f, 32f));

            // 骑缝线 + 两侧圆口
            var perf = Ui.Solid("Perf", ticket.transform, Theme.WithAlpha(ink, 0.22f));
            perf.raycastTarget = false;
            Ui.Fixed(perf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -106f), new Vector2(w - 112f, 1.5f));

            Notch(ticket.transform, 0f, -106f);
            Notch(ticket.transform, w, -106f);

            // 模式大字
            var mode = Ui.Label("Mode", ticket.transform, director.Endless ? "无 限 年" : "冒 险",
                82, ink, TextAlignmentOptions.Left);
            mode.characterSpacing = 4f;
            mode.fontStyle = FontStyles.Bold;
            Ui.Fixed(mode.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(52f, -138f), new Vector2(540f, 112f));

            // 朱印：同模式盖「续」，跨模式盖「新」
            var seal = Ui.Ticket("Seal", ticket.transform, 8, Theme.Seal, Theme.WithAlpha(Theme.Paper, 0.5f), 2);
            Ui.Fixed(seal.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-64f, -166f), new Vector2(94f, 94f));
            seal.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
            var sealText = Ui.Label("SealText", seal.transform, sameMode ? "续" : "新", 46,
                Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(sealText.rectTransform, 0f, 0f, 0f, 0f);

            // 章节
            string chapterNo = "第 " + "一二三四五六七八九十"[Mathf.Clamp(director.Chapter - 1, 0, 9)] + " 章";
            var chNo = Ui.Label("ChapterNo", ticket.transform, chapterNo, Theme.Caption, inkSoft,
                TextAlignmentOptions.Left);
            chNo.characterSpacing = 4f;
            Ui.Fixed(chNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -292f), new Vector2(400f, 32f));

            var chName = Ui.Label("ChapterName", ticket.transform, director.ChapterName, 46, ink,
                TextAlignmentOptions.Left);
            chName.characterSpacing = 3f;
            Ui.Fixed(chName.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(54f, -326f), new Vector2(560f, 64f));

            // 层号：巨大数字 + 右侧小注
            var floorNo = Ui.Label("FloorNo", ticket.transform, (director.Floor + 1).ToString("00"),
                150, ink, TextAlignmentOptions.BottomLeft);
            floorNo.fontStyle = FontStyles.Bold;
            Ui.Fixed(floorNo.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(50f, -392f), new Vector2(420f, 170f));

            var floorUnit = Ui.Label("FloorUnit", ticket.transform, "层", 38, inkSoft, TextAlignmentOptions.Left);
            Ui.Fixed(floorUnit.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(360f, -508f), new Vector2(80f, 46f));

            string total = director.Endless
                ? "无 尽"
                : "共 " + Core.EnemyRoster.FloorsPerChapter + " 层";
            var floorTotal = Ui.Label("FloorTotal", ticket.transform, total, Theme.Caption, inkFaint,
                TextAlignmentOptions.Left);
            floorTotal.characterSpacing = 2f;
            Ui.Fixed(floorTotal.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(360f, -556f), new Vector2(240f, 32f));

            // 生命
            var hpLabel = Ui.Label("HpLabel", ticket.transform, "生 命", Theme.Caption, inkSoft,
                TextAlignmentOptions.Left);
            hpLabel.characterSpacing = 4f;
            Ui.Fixed(hpLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -620f), new Vector2(300f, 32f));

            var hpValue = Ui.Label("HpValue", ticket.transform,
                director.Hp + " / " + director.HpMax, 46, ink, TextAlignmentOptions.Left);
            hpValue.fontStyle = FontStyles.Bold;
            Ui.Fixed(hpValue.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(54f, -654f), new Vector2(400f, 60f));

            var track = Ui.Solid("HpTrack", ticket.transform, Theme.WithAlpha(ink, 0.14f));
            track.raycastTarget = false;
            Ui.Fixed(track.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -734f), new Vector2(568f, 10f));

            float pct = director.HpMax > 0 ? Mathf.Clamp01((float)director.Hp / director.HpMax) : 0f;
            if (pct > 0f)
            {
                var fill = Ui.Solid("HpFill", track.transform, Theme.Seal);
                fill.raycastTarget = false;
                fill.rectTransform.anchorMin = new Vector2(0f, 0f);
                fill.rectTransform.anchorMax = new Vector2(0f, 1f);
                fill.rectTransform.pivot = new Vector2(0f, 0.5f);
                fill.rectTransform.offsetMin = Vector2.zero;
                fill.rectTransform.offsetMax = Vector2.zero;
                fill.rectTransform.sizeDelta = new Vector2(568f * pct, 0f);
            }
        }

        private static void Notch(Transform parent, float x, float y)
        {
            var notch = Ui.Panel("Notch", parent, SpriteForge.Circle(34, Theme.BgDeep, Color.clear, 0), Color.white);
            notch.raycastTarget = false;
            Ui.Fixed(notch.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(x, y), new Vector2(34f, 34f));
        }

        // ---------------------------------------------------------------- 右侧行动

        private void BuildActions(bool sameMode)
        {
            const float left = 442f;

            if (sameMode)
            {
                var eyebrow = Ui.Label("Eyebrow", Root, "这 一 局 还 在 等 你", Theme.Caption, Theme.TextDim,
                    TextAlignmentOptions.Left);
                eyebrow.characterSpacing = 4f;
                Ui.Fixed(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 150f), new Vector2(420f, 34f));

                var cont = Ui.PrimaryButton("Continue", Root, "继 续 冒 险", Theme.H3, Continue);
                Ui.Fixed(cont.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 36f), new Vector2(430f, 100f));

                var restart = Ui.GhostButton("Restart", Root, "重 开 一 局", Theme.H3, ConfirmRestart);
                Ui.Fixed(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, -104f), new Vector2(430f, 78f));

                var home = Ui.LinkButton("Home", Root, "返 回", Theme.Body, () => App.Pop());
                Ui.Fixed(home.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left + 120f, -214f), new Vector2(180f, 52f));
            }
            else
            {
                var warnMark = Ui.Solid("WarnMark", Root, Theme.Seal);
                warnMark.raycastTarget = false;
                Ui.Fixed(warnMark.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 122f), new Vector2(5f, 44f));

                var warn = Ui.Label("Warn", Root, "开 始 新 局 将 放 弃 当 前 进 度",
                    Theme.H4, Theme.Danger, TextAlignmentOptions.Left);
                Ui.Fixed(warn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left + 24f, 122f), new Vector2(560f, 44f));

                var start = Ui.PrimaryButton("Start", Root, "开 始 新 冒 险", Theme.H3, StartFresh);
                Ui.Fixed(start.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left, 8f), new Vector2(460f, 100f));

                var home = Ui.LinkButton("Home", Root, "返 回", Theme.Body, () => App.Pop());
                Ui.Fixed(home.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(left + 140f, -122f), new Vector2(180f, 52f));
            }
        }

        private void Continue()
        {
            App.Audio.PlaySfx("ui_click");
            App.Replace(new ChapterScreen());
        }

        private void ConfirmRestart()
        {
            // 重开会清掉当前局，属于不可撤回操作，必须二次确认
            App.ShowConfirm("重开一局会放弃当前进度\n（奖杯与图鉴记录保留）", "确认重开", "取消", StartFresh);
        }

        private void StartFresh()
        {
            App.Audio.PlaySfx("reward");
            App.Director.StartNewRun(wantEndless);
            App.PersistMeta();
            App.Toast("新的冒险开始了");
            App.Replace(new ChapterScreen());
        }
    }
}
