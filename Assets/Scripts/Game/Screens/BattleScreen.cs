using System.Collections;
using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>
    /// 1v1 卡牌对决主画面。舞台式布局：
    /// 玩家居左、敌人居右，同一条水平线同构信息列；手牌沉底居中。
    /// 出牌方式是「拖到屏幕中段的出牌区再松手」，松手位置决定成败，不是点击。
    /// </summary>
    public sealed class BattleScreen : Screen, ICardDragHost
    {
        // 画布按 1920x1080 设计，实际安全范围 x∈[-920,920]、y∈[-500,500]。
        // 手牌锚在屏幕下沿（CardView.SetPosition 用 bottom-center 锚点），
        // 因此这里的 y 是"底边探出屏幕多少"——正数留白、负数代表整体露在画面内。
        // 卡高 312×0.82≈256。底边探出 6px 时，卡面底部的描述行会一起被切掉——
        // 描述恰恰是玩家决定打哪张牌的唯一依据，必须完整落在画面内，所以底边留 34。
        private const float HandBottom = 34f;
        private const float HandMaxWidth = 980f;
        // 卡面 216×312，0.82 缩放后 177×256。5 张满排需要 5×183=915 < 980，
        // 所以常见手牌数下牌与牌之间完全不重叠，描述文字才读得清。
        // 之前 0.9 缩放 + 172 间距，每张被压掉 22px，正好吃掉右半边的描述。
        private const float HandScale = 0.82f;
        private const float HandCenterX = 0f;
        private const float HandHoverLift = 16f;   // 指针悬停时抬高多少

        // ---- 顶部基线：舞台牌居中、赛程牌贴左上、认输贴右上，同一水平线 ----
        private const float TopInset = 40f;

        // ---- 对峙舞台：玩家居左、敌人居右，同一水平线，信息列收在各自立绘正下方 ----
        private const float StageX = 450f;         // 双方中轴（玩家 -StageX / 敌人 +StageX）
        private const float PortraitY = 150f;
        private const float PortraitSize = 280f;
        private const float NameY = -24f;          // 立绘名字基线（双方同构）
        private const float HpY = -68f;
        private const float StatusY = -108f;       // 状态 chips / 增益流式区顶缘
        private const float HpBarW = 380f;

        // ---- 出牌释放区：屏幕中段一整条「牌桌」，拖到这里松手才算打出 ----
        private const float ZoneY = -160f;
        private const float ZoneW = 1180f;
        private const float ZoneH = 124f;
        private const float ZoneSlack = 26f;       // 判定放宽，别让手抖毁掉一次出牌

        // ---- 底部角位：魔力宝石 / 抽牌堆靠左，弃牌堆、结束回合靠右（同一基线） ----
        private const float ManaX = -640f;
        private const float ManaY = -394f;
        private const float DrawPileX = -840f;
        private const float PileY = -394f;
        private const float DiscardPileX = 840f;
        private const float EndTurnX = 800f;
        private const float EndTurnY = -200f;

        private BattleSession session;
        /// <summary>非空表示这一场是新手教程：会话、对话条与收尾都交给它接管。</summary>
        private readonly TutorialLesson lesson;
        private readonly List<CardView> handViews = new List<CardView>();
        private readonly List<Floating> floats = new List<Floating>();
        private readonly List<PortraitPunch> hitPunches = new List<PortraitPunch>();

        /// <summary>下一条飘字最早可出现的时刻。连续事件靠它排队，避免数字叠成一坨。</summary>
        private float nextFloatAt;

        /// <summary>三条飘字行各自被占用到什么时候，用来避免同一位置同时冒出两条。</summary>
        private readonly float[] laneFreeAt = new float[3];

        // 立绘的基础缩放要单独存：玩家立绘是 (-1,1,1) 的水平镜像，
        // 受击挤压时按基础值等比缩放才不会把镜像弄丢。
        private Vector3 enemyBaseScale = Vector3.one;
        private Vector3 playerBaseScale = Vector3.one;
        // 基准站位同理：呼吸浮动与突进/施法动作全部在基准位上叠加，
        // 每帧由 TickBreathing / TickActs 统一写回，避免多路动画互相覆盖。
        private Vector2 enemyBasePos;
        private Vector2 playerBasePos;
        private readonly List<PortraitAct> portraitActs = new List<PortraitAct>();
        private bool playerDeathAnimating;
        private bool enemyDeathAnimating;
        private bool deathAnimPlayed;

        // 收尾加速：结算只允许走一次；透明全屏按钮负责把演出快进掉
        private GameObject endSkipCatcher;
        private bool resultShown;

        private Screen backTo;

        // 敌方
        private Image enemyPortrait;
        private Image enemyHpFill;
        private Image enemyHpBack;
        private TextMeshProUGUI enemyHpText;
        private TextMeshProUGUI enemyNameLabel;
        private TextMeshProUGUI intentLabel;
        private RectTransform enemyStatusRow;
        private CanvasGroup enemyStatusFade;
        private CanvasGroup playerBuffsFade;
        private Image enemyHitFlash;

        // 玩家
        private Image playerPortrait;
        private Image playerHpFill;
        private TextMeshProUGUI playerHpText;
        private RectTransform playerBuffs;

        // 召唤槽（玩家侧 HUD）：字形徽章 + 生命条 + 攻击数字，离场/替换 0.12 秒淡出
        private RectTransform summonRoot;
        private CanvasGroup summonFade;
        private Image summonBadge;
        private Image summonArt;
        private TextMeshProUGUI summonGlyph;
        private TextMeshProUGUI summonAtkLabel;
        private Image summonHpFill;
        private SummonUnit shownSummon;
        private SummonUnit pendingSummon;
        private bool summonFadingOut;
        private float summonAlpha;

        // 中间
        private RectTransform manaRow;
        private TextMeshProUGUI turnLabel;
        private TextMeshProUGUI drawPileCount;
        private TextMeshProUGUI discardPileCount;
        private TextMeshProUGUI banner;
        private float bannerUntil;

        // 顶部赛程牌
        private RectTransform stageChip;
        private Image stageChipFill;
        private TextMeshProUGUI stageLabel;
        private readonly List<Image> stagePips = new List<Image>();

        private RectTransform handRoot;
        private Button endTurnButton;
        private Image endTurnImage;
        private TextMeshProUGUI endTurnLabel;
        private TextMeshProUGUI emptyHint;

        // 拖动
        private RectTransform dragLayer;
        private RectTransform dropZone;
        private Image dropZoneFill;
        private Image dropZoneBorderImage;
        private TextMeshProUGUI dropZoneLabel;
        private RectTransform targetRing;
        private Image targetRingImage;
        private CardView dragView;
        private int dragIndex = -1;
        private Vector2 dragGrab;          // 手指与卡片锚点的偏移，保证"抓哪儿从哪儿跟手"
        private bool dropHot;
        private bool dropBlocked;
        private float zoneShownAt;

        private int hoverIndex = -1;
        private bool busy;
        private float startDelay = 0.35f;
        private float settleTimer;
        private bool settlePending;

        /// <summary>
        /// 一条飘字。位置 / 缩放 / 透明度全部在 TickFloats 里手算，不走 Tween。
        /// Tween 的每条通道都是一次性补间，而飘字要同时叠加「弹入 + 上升 + 横向摆动 +
        /// 旋转回正 + 尾段淡出」，用几个补间拼起来会互相覆盖同一个属性。
        /// </summary>
        private struct Floating
        {
            public RectTransform rt;
            public TextMeshProUGUI main;
            public TextMeshProUGUI shadow;
            public Color tint;
            public Vector2 origin;
            public float spawnAt;    // 排队时刻
            public float bornAt;     // 真正出现时刻
            public bool live;        // 已到出场时刻
            public float rise;
            public float sway;
            public float tilt;
            public float life;
        }

        /// <summary>立绘受击挤压：命中瞬间压扁一点再弹回，比纯震屏更能指向「是谁挨打了」。</summary>
        private struct PortraitPunch
        {
            public RectTransform rt;
            public Vector3 baseScale;
            public float bornAt;
            public float amp;
        }

        /// <summary>
        /// 立绘的一次性动作（突进 / 施法上浮）。位置动效走这个轻量列表而不是 Tween：
        /// 呼吸浮动每帧都在写 anchoredPosition，交给 Tween 的话两边会互相打架。
        /// </summary>
        private struct PortraitAct
        {
            public RectTransform rt;
            public Vector2 basePos;
            public float bornAt;
            public float dur;
            public float amp;
            public bool vertical;
            public int dir;
        }

        public BattleScreen(TutorialLesson tutorial = null)
        {
            lesson = tutorial;
            var app = GameApp.I;
            session = lesson != null
                ? lesson.CreateSession(app.Cards)
                : app.Director.CreateBattle(app.Director.DeckCount * 131 + app.Director.Chapter * 7919);
        }

        public override string BgKey
        {
            get { return session != null && session.IsBoss ? "bg_boss" : "bg_battle"; }
        }

        protected override void Build()
        {
            BuildArena();
            BuildTable();
            BuildEnemy();
            BuildTopBar();
            BuildPlayer();
            BuildFooter();

            // 拖拽层必须最后建：它得盖在所有界面元素之上，被拖起来的牌才不会被压住
            BuildDragLayer();

            RefreshAll();

            if (lesson != null)
            {
                lesson.Attach(Root);
                // 教程不显示章节赛程与滚动战报：它们和 Gove 的台词抢同一块注意力。
                stageChip.gameObject.SetActive(false);
                banner.gameObject.SetActive(false);
                // 出牌区常驻：Gove 第一句就指着这块牌桌，平时藏起来玩家找不到落点。
                dropZone.gameObject.SetActive(true);
            }

            // 开场玩法提示不再弹：出牌区常驻「拖 到 此 处 打 出」，教学已经够用，
            // 每场都弹一次 toast 反而打断节奏。

            // Boss 登场先吼一声，宣告「这一场不一样」
            if (session.IsBoss)
            {
                GameApp.I.Audio.PlaySfx("boss_roar");
            }
        }

        /// <summary>五系法术的出牌音：炎咒/冰咒/雷咒/光咒/暗咒各走专属音效，其余返回 null 用通用音。</summary>
        private static string SeriesSfx(CardSeries s)
        {
            switch (s)
            {
                case CardSeries.Fire: return "fire";
                case CardSeries.Ice: return "ice";
                case CardSeries.Thunder: return "thunder";
                case CardSeries.Light: return "holy";
                case CardSeries.Dark: return "shadow";
                default: return null;
            }
        }

        #region 背景与战场

        private void BuildArena()
        {
            // 双方各一团身后光晕：敌方系列红、玩家翠绿，一左一右界定舞台
            var enemyGlow = Ui.Panel("EnemyGlow", Root, SpriteForge.Glow(512, Theme.WithAlpha(Theme.SeriesBlade, 0.5f)), Color.white);
            Ui.Fixed(enemyGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY), new Vector2(900f, 640f));

            var playerGlow = Ui.Panel("PlayerGlow", Root, SpriteForge.Glow(512, Theme.WithAlpha(Theme.Accent, 0.32f)), Color.white);
            Ui.Fixed(playerGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, PortraitY), new Vector2(760f, 560f));
        }

        #endregion

        #region 敌方（右）

        private void BuildEnemy()
        {
            var info = session.EnemyInfo;
            Color accent = Theme.SeriesColor(info.Accent);

            enemyHitFlash = Ui.Panel("EnemyFlash", Root, SpriteForge.Glow(384, Theme.WithAlpha(Theme.Danger, 0.7f)), Theme.WithAlpha(Color.white, 0f));
            Ui.Fixed(enemyHitFlash.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY), new Vector2(400f, 400f));

            var halo = Ui.Panel("EnemyHalo", Root, SpriteForge.Glow(384, Theme.WithAlpha(accent, 0.5f)), Color.white);
            Ui.Fixed(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY - 4f), new Vector2(330f, 330f));

            enemyPortrait = Ui.Panel("EnemyPortrait", Root, null, Color.white);
            // 先按 EnemyDef.Sprite 找这只怪自己的立绘；没有就回退到按种子生成的史莱姆，
            // 至少确保 30 只怪在视觉上彼此不同。绝不共用一张通用敌人图。
            Sprite art = ArtLib.Monster(info.Sprite);
            enemyPortrait.sprite = art != null
                ? art
                : SpriteForge.Slime(320, accent, Theme.BgDeep, info.Seed, true, SlimeFace.Fierce);
            enemyPortrait.preserveAspect = true;
            // 真美术保持原色；程序化立绘本身已经按谱系上色，不再二次染色
            enemyPortrait.color = Color.white;
            Ui.Fixed(enemyPortrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY), new Vector2(PortraitSize, PortraitSize));
            enemyBaseScale = enemyPortrait.rectTransform.localScale;
            enemyBasePos = enemyPortrait.rectTransform.anchoredPosition;

            enemyNameLabel = Ui.Label("EnemyName", Root, info.Name, Theme.H2, Theme.Text, TextAlignmentOptions.Center);
            Ui.Fixed(enemyNameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, NameY), new Vector2(460f, 40f));

            // 敌方意图：显示在头顶，召唤物在场时攻击数值后追加目标字形
            intentLabel = Ui.Label("EnemyIntent", Root, string.Empty, Theme.H4, Theme.Danger,
                TextAlignmentOptions.Center);
            Ui.Fixed(intentLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY + PortraitSize * 0.5f + 42f), new Vector2(560f, 44f));

            enemyHpBack = Ui.Ticket("EnemyHpBar", Root, 8, Theme.PanelSunken, Theme.WithAlpha(Theme.Danger, 0.45f), 1);
            Ui.Fixed(enemyHpBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, HpY), new Vector2(HpBarW, 30f));

            enemyHpFill = Ui.Panel("EnemyHpFill", enemyHpBack.transform, SpriteForge.Bar(64, 28, 10, Theme.Hp), Color.white);
            enemyHpFill.type = Image.Type.Sliced;
            Ui.Fixed(enemyHpFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(HpBarW - 8f, 22f));

            enemyHpText = Ui.Label("EnemyHpText", enemyHpBack.transform, string.Empty, Theme.Body, Theme.Text, TextAlignmentOptions.Center);
            Ui.Stretch(enemyHpText.rectTransform, 0f, 0f, 0f, 1f);

            enemyStatusRow = Ui.Node("EnemyStatus", Root);
            enemyStatusFade = enemyStatusRow.gameObject.AddComponent<CanvasGroup>();
            Ui.Fixed(enemyStatusRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, StatusY), new Vector2(HpBarW + 80f, 34f));
        }

        private void RefreshEnemy()
        {
            var e = session.Enemy;
            float pct = e.HealthPercent;

            var fillRt = enemyHpFill.rectTransform;
            Ui.Fixed(fillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f),
                new Vector2(Mathf.Max(0f, (HpBarW - 8f) * pct), 22f));

            // 血量越低越红，越高越接近正常的血条色
            Color hpColor = Color.Lerp(Theme.Danger, Theme.Hp, pct);
            enemyHpFill.sprite = SpriteForge.Bar(64, 28, 10, hpColor);
            enemyHpFill.type = Image.Type.Sliced;
            enemyHpFill.color = Color.white;

            enemyHpText.text = e.Hp + " / " + e.HpMax;

            RebuildStatus(enemyStatusRow, e, true);
            RefreshIntent();
        }

        /// <summary>敌方当前意图；召唤物在场时，攻击意图后面补上「→字形」表示会被挡刀。</summary>
        private void RefreshIntent()
        {
            if (intentLabel == null)
            {
                return;
            }

            var intent = session.CurrentIntent;
            if (intent == null)
            {
                if (intentLabel.text.Length > 0)
                {
                    intentLabel.text = string.Empty;
                }

                return;
            }

            string text = intent.Describe(session.Enemy);
            if (session.Summon != null && session.Summon.Def != null && intent.Kind == IntentKind.Attack)
            {
                text += "→" + session.Summon.Glyph;
            }

            if (intentLabel.text != text)
            {
                intentLabel.text = text;
            }

            bool attack = intent.Kind == IntentKind.Attack || intent.Kind == IntentKind.AttackDebuff;
            intentLabel.color = attack ? Theme.Danger : Theme.Gold;
        }

        #endregion

        #region 顶部：赛程牌 + 回合胶囊 + 牌堆

        private void BuildTopBar()
        {
            // 左上：赛程牌——这一场是三幕九关廿七战里的哪一战，一眼要能看见
            stageChipFill = Ui.Ticket("StageChip", Root, 8,
                Theme.WithAlpha(Theme.Ink, 0.86f), Theme.WithAlpha(Theme.Paper, 0.22f), 1);
            stageChip = stageChipFill.rectTransform;
            // 宽 520 是量出来的：章节名「第四章 · 混沌深渊」按 24 号排开要 240 往右，
            // 原来只有 430 宽、进度点又压在右半边，两者直接叠成一团。
            Ui.Fixed(stageChip, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(TopInset, -TopInset), new Vector2(520f, 54f));

            stageLabel = Ui.Label("StageName", stageChip, string.Empty, Theme.H4, Theme.Text, TextAlignmentOptions.Left);
            Ui.Fixed(stageLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(20f, 0f), new Vector2(320f, 30f));

            // 本章进度点：按层数铺开，走过的点亮
            int pipCount = Mathf.Clamp(EnemyRoster.FloorsPerChapter / 2, 3, 7);
            for (int i = 0; i < pipCount; i++)
            {
                var pip = Ui.Panel("StagePip" + i, stageChip,
                    SpriteForge.Circle(26, Theme.PanelSunken, Theme.WithAlpha(Theme.Border, 0.8f), 1), Color.white);
                // 进度点居中偏右，和单行标题同一行
                Ui.Fixed(pip.rectTransform, new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-24f - (pipCount - 1 - i) * 28f, 0f), new Vector2(16f, 16f));
                stagePips.Add(pip);
            }

            // 中：回合胶囊
            var capsule = Ui.Ticket("TurnCapsule", Root, 8,
                Theme.WithAlpha(Theme.Ink, 0.72f), Theme.WithAlpha(Theme.Paper, 0.18f), 1);
            Ui.Fixed(capsule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -TopInset), new Vector2(420f, 54f));

            turnLabel = Ui.Label("Turn", capsule.transform, string.Empty, Theme.H4, Theme.Text, TextAlignmentOptions.Center);
            Ui.Stretch(turnLabel.rectTransform, 12f, 0f, 12f, 0f);

            // 战报：平时隐形，有事才在胶囊下方淡出，不留常驻文字块
            banner = Ui.Label("Banner", Root, string.Empty, Theme.Body,
                Theme.WithAlpha(Theme.TextDim, 0f), TextAlignmentOptions.Center);
            Ui.Fixed(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -106f), new Vector2(760f, 32f));

            // 右上：认输（教程里换成跳过）。哑光 GhostButton——它是最不该被点到的按钮，不能和结束回合抢金
            var quit = Ui.GhostButton("Quit", Root, lesson != null ? "跳过教程" : "认输", Theme.Caption, OnQuitClicked);
            Ui.Fixed(quit.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-TopInset, -TopInset), new Vector2(150f, 54f));

            drawPileCount = BuildPile(DrawPileX, PileY, "抽牌");
            discardPileCount = BuildPile(DiscardPileX, PileY, "弃牌");
        }

        private void RefreshStageChip()
        {
            Color accent = Theme.SeriesColor(session.EnemyInfo.Accent);

            stageLabel.text = "第 " + (session.Floor + 1) + " 层" +
                              (session.IsBoss ? " · 首领" : session.IsElite ? " · 精英" : string.Empty);

            Color border = session.IsBoss ? Theme.Danger : Theme.WithAlpha(accent, 0.5f);
            stageChipFill.sprite = SpriteForge.CutPanel(8, Theme.WithAlpha(Theme.Ink, 0.86f), border, 1);
            stageChipFill.type = Image.Type.Sliced;
            stageChipFill.color = Color.white;

            stageLabel.color = session.IsBoss ? Theme.Danger : Theme.Paper;

            // 小点表示本章进度：走到哪一层、还剩多少
            for (int i = 0; i < stagePips.Count; i++)
            {
                float f = stagePips.Count <= 1 ? 0f : (float)i / (stagePips.Count - 1);
                int pipFloor = Mathf.RoundToInt(f * (EnemyRoster.FloorsPerChapter - 1));
                bool done = pipFloor < session.Floor;
                bool current = pipFloor == session.Floor;
                Color c = done ? Theme.Gold : (current ? accent : Theme.TextFaint);
                stagePips[i].sprite = SpriteForge.Circle(26,
                    Theme.WithAlpha(c, current ? 0.95f : 0.55f),
                    Theme.WithAlpha(Theme.Lighten(c, 0.3f), 0.85f), 1);
                stagePips[i].color = Color.white;
                stagePips[i].rectTransform.sizeDelta = new Vector2(current ? 20f : 14f, current ? 20f : 14f);
            }
        }

        /// <summary>底部牌桌台面：把魔力、手牌、牌堆、结束回合统一到一整块区域里。</summary>
        private void BuildTable()
        {
            var table = Ui.Panel("Table", Root, SpriteForge.Scrim(32, 256, Theme.BgDeep, 0f, 0.85f), Color.white);
            Ui.Fixed(table.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, -70f), new Vector2(1920f, 420f));

            // 台面上沿的一条细高光，明确"这里是桌面"
            var edge = Ui.Panel("TableEdge", Root, SpriteForge.Panel(2, Theme.WithAlpha(Theme.Border, 0.85f), Color.clear, 0), Color.white);
            Ui.Fixed(edge.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 262f), new Vector2(1760f, 2f));
        }

        private TextMeshProUGUI BuildPile(float x, float y, string caption)
        {
            // 牌堆 = 一小摞牌背 + 数量 + 名称，分踞左下 / 右下角
            var pile = Ui.Ticket("Pile" + caption, Root, 8,
                Theme.WithAlpha(Theme.PanelSunken, 0.92f), Theme.WithAlpha(Theme.Paper, 0.18f), 1);
            Ui.Fixed(pile.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x, y), new Vector2(108f, 132f));

            var back = Ui.Ticket("Back", pile.transform, 4, Theme.WithAlpha(Theme.PanelRaised, 0.5f), Color.clear, 0);
            Ui.Fixed(back.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -8f), new Vector2(78f, 56f));

            var cap = Ui.Label("Cap", pile.transform, caption, Theme.Caption, Theme.TextDim, TextAlignmentOptions.Center);
            cap.characterSpacing = 3f;
            Ui.Fixed(cap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(96f, 26f));

            var count = Ui.Label("Count", pile.transform, "0", Theme.H2, Theme.Paper, TextAlignmentOptions.Center);
            Ui.Fixed(count.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -12f), new Vector2(90f, 54f));

            return count;
        }

        #endregion

        #region 玩家

        private void BuildPlayer()
        {
            // 玩家立于左中场，面向右上方的敌人——不再缩在角落的小面板里
            var halo = Ui.Panel("PlayerHalo", Root, SpriteForge.Glow(256, Theme.WithAlpha(Theme.Accent, 0.5f)), Color.white);
            Ui.Fixed(halo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, PortraitY - 4f), new Vector2(330f, 330f));

            playerPortrait = Ui.Panel("PlayerPortrait", Root, null, Color.white);
            Sprite heroArt = ArtLib.Hero;
            playerPortrait.sprite = heroArt != null
                ? heroArt
                : SpriteForge.Slime(220, Theme.Accent, Theme.BgDeep, 4242, false, SlimeFace.Neutral);
            playerPortrait.preserveAspect = true;
            // 立绘素材本身朝左，而玩家站在战场左侧、敌人站在右侧 ——
            // 不镜像的话主角是背对着敌人打的。
            playerPortrait.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Ui.Fixed(playerPortrait.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, PortraitY), new Vector2(PortraitSize, PortraitSize));
            playerBaseScale = playerPortrait.rectTransform.localScale;
            playerBasePos = playerPortrait.rectTransform.anchoredPosition;

            // 脚下的影子，把立绘"放"在地上
            var shadow = Ui.Panel("PlayerShadow", Root, SpriteForge.Glow(128, Theme.WithAlpha(Color.black, 0.5f)), Color.white);
            Ui.Fixed(shadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, PortraitY - PortraitSize * 0.5f - 16f), new Vector2(250f, 54f));

            // 与敌人完全同构的信息列：名字 / 血条 / 护盾与增益（chips 流式）
            var nameLabel = Ui.Label("PlayerName", Root, "你", Theme.H2, Theme.Text, TextAlignmentOptions.Center);
            Ui.Fixed(nameLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, NameY), new Vector2(460f, 40f));

            var hpBack = Ui.Ticket("HpBar", Root, 8, Theme.PanelSunken, Theme.WithAlpha(Theme.Danger, 0.45f), 1);
            Ui.Fixed(hpBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX, HpY), new Vector2(HpBarW, 30f));

            playerHpFill = Ui.Panel("HpFill", hpBack.transform, SpriteForge.Bar(64, 22, 8, Theme.Hp), Color.white);
            playerHpFill.type = Image.Type.Sliced;
            Ui.Fixed(playerHpFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(HpBarW - 8f, 22f));

            playerHpText = Ui.Label("HpText", hpBack.transform, string.Empty, Theme.Caption, Theme.Text, TextAlignmentOptions.Center);
            Ui.Stretch(playerHpText.rectTransform, 0f, 0f, 0f, 1f);

            // 增益：与血条左缘对齐，流式排布，护盾作为第一枚 chip 混排。
            // 拖拽出牌时会临时淡出——这块地方正好和出牌区重叠，不淡出会糊成一片。
            playerBuffs = Ui.Node("Buffs", Root);
            playerBuffsFade = playerBuffs.gameObject.AddComponent<CanvasGroup>();
            Ui.Fixed(playerBuffs, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f),
                new Vector2(-StageX - HpBarW * 0.5f, StatusY), new Vector2(HpBarW, 80f));

            // 魔力宝石：左下角，一颗大宝石 + 数字
            manaRow = Ui.Node("ManaRow", Root);
            Ui.Fixed(manaRow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(ManaX, ManaY), new Vector2(240f, 120f));

            BuildSummonSlot();
        }

        /// <summary>玩家侧召唤槽：字形徽章 + 攻击数字 + 生命条，不写文字标签；无召唤时不占位。</summary>
        private void BuildSummonSlot()
        {
            summonRoot = Ui.Node("SummonSlot", Root);
            summonFade = summonRoot.gameObject.AddComponent<CanvasGroup>();
            summonFade.alpha = 0f;
            Ui.Fixed(summonRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-StageX - 304f, PortraitY - 26f), new Vector2(176f, 128f));

            summonBadge = Ui.Panel("Badge", summonRoot,
                SpriteForge.Circle(88, Theme.WithAlpha(Theme.Darken(Theme.SeriesSpirit, 0.72f), 0.95f), Theme.SeriesSpirit, 2),
                Color.white);
            Ui.Fixed(summonBadge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-44f, 18f), new Vector2(84f, 84f));

            summonArt = Ui.Panel("Art", summonBadge.transform, null, Theme.WithAlpha(Color.white, 0.30f));
            summonArt.preserveAspect = true;
            Ui.Fixed(summonArt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(54f, 54f));

            summonGlyph = Ui.Label("Glyph", summonBadge.transform, string.Empty, 40, Theme.Paper,
                TextAlignmentOptions.Center);
            summonGlyph.fontStyle = FontStyles.Bold;
            Ui.Stretch(summonGlyph.rectTransform, 0f, 0f, 0f, 0f);

            summonAtkLabel = Ui.Label("Atk", summonRoot, string.Empty, 46, Theme.Gold, TextAlignmentOptions.Left);
            summonAtkLabel.fontStyle = FontStyles.Bold;
            Ui.Fixed(summonAtkLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(40f, 18f), new Vector2(80f, 58f));

            var hpBack = Ui.Ticket("HpBack", summonRoot, 6,
                Theme.WithAlpha(Theme.PanelSunken, 0.95f), Theme.WithAlpha(Theme.SeriesSpirit, 0.55f), 1);
            Ui.Fixed(hpBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -40f), new Vector2(156f, 18f));

            summonHpFill = Ui.Panel("HpFill", hpBack.transform, SpriteForge.Bar(32, 12, 4, Theme.Hp), Color.white);
            Ui.Fixed(summonHpFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(3f, 0f), new Vector2(150f, 12f));

            summonRoot.gameObject.SetActive(false);
        }

        private static Color SummonAccent(SummonDef def)
        {
            switch (def.Id)
            {
                case "mud": return Theme.SeriesTemper;
                case "flame": return Theme.SeriesFire;
                case "shade": return Theme.SeriesSpirit;
                default: return Theme.SeriesSpirit;
            }
        }

        private void RefreshSummon()
        {
            if (summonRoot == null)
            {
                return;
            }

            var cur = session.Summon;
            bool curExists = cur != null && cur.Def != null;

            if (curExists && ReferenceEquals(cur, shownSummon))
            {
                ApplySummonValues(cur);
                return;
            }

            if (!curExists && shownSummon == null && !summonFadingOut)
            {
                return;
            }

            // 替换或离场：旧召唤物先 0.12 秒淡出，再切到新状态淡入
            if (summonAlpha > 0.001f)
            {
                pendingSummon = curExists ? cur : null;
                summonFadingOut = true;
                return;
            }

            SwitchSummon(curExists ? cur : null);
        }

        private void SwitchSummon(SummonUnit cur)
        {
            summonFadingOut = false;
            shownSummon = cur;

            if (cur == null || cur.Def == null)
            {
                shownSummon = null;
                summonAlpha = 0f;
                summonFade.alpha = 0f;
                if (summonRoot != null)
                {
                    summonRoot.gameObject.SetActive(false);
                }

                return;
            }

            var def = cur.Def;
            Color accent = SummonAccent(def);
            summonRoot.gameObject.SetActive(true);
            summonAlpha = 0f;
            summonFade.alpha = 0f;

            summonBadge.sprite = SpriteForge.Circle(88,
                Theme.WithAlpha(Theme.Darken(accent, 0.72f), 0.95f), accent, 2);
            summonBadge.color = Color.white;

            Sprite art = ArtLib.Summon(def.Sprite);
            summonArt.sprite = art != null ? art : SpriteForge.Summon(128, def.Id, accent);
            summonGlyph.text = def.Glyph;
            summonGlyph.color = Theme.Lighten(accent, 0.55f);
            ApplySummonValues(cur);
        }

        private void ApplySummonValues(SummonUnit cur)
        {
            if (cur == null || cur.Def == null || summonAtkLabel == null)
            {
                return;
            }

            int atk = Mathf.Max(0, cur.Def.Attack + session.SummonAttackBonus);
            string atkText = atk.ToString();
            if (summonAtkLabel.text != atkText)
            {
                summonAtkLabel.text = atkText;
            }

            float pct = cur.HpMax > 0 ? Mathf.Clamp01((float)cur.Hp / cur.HpMax) : 0f;
            Ui.Fixed(summonHpFill.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(3f, 0f), new Vector2(Mathf.Max(0f, 150f * pct), 12f));
        }

        /// <summary>召唤槽淡入淡出：每帧推进 alpha，离场/替换用 Theme.Fast（0.12 秒）。</summary>
        private void TickSummon(float dt)
        {
            if (summonRoot == null)
            {
                return;
            }

            float target = summonFadingOut || shownSummon == null ? 0f : 1f;
            if (!Mathf.Approximately(summonAlpha, target))
            {
                summonAlpha = Mathf.MoveTowards(summonAlpha, target, dt / Theme.Fast);
                summonFade.alpha = summonAlpha;
            }

            if (summonFadingOut && summonAlpha <= 0.001f)
            {
                var next = pendingSummon;
                pendingSummon = null;
                SwitchSummon(next);
            }
        }

        private void RefreshPlayer()
        {
            var p = session.Player;

            var fillRt = playerHpFill.rectTransform;
            Ui.Fixed(fillRt, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(3f, 0f),
                new Vector2(Mathf.Max(0f, (HpBarW - 8f) * p.HealthPercent), 22f));

            Color hpColor = Color.Lerp(Theme.Danger, Theme.Hp, p.HealthPercent);
            playerHpFill.sprite = SpriteForge.Bar(64, 22, 8, hpColor);
            playerHpFill.type = Image.Type.Sliced;
            playerHpFill.color = Color.white;

            playerHpText.text = p.Hp + " / " + p.HpMax;

            RebuildMana();
            RebuildBuffs(playerBuffs, p);
            RefreshSummon();
        }

        private void RebuildMana()
        {
            Ui.ClearChildren(manaRow);

            var p = session.Player;

            // 一颗大宝石替代整排珠子：当前能量写在宝石里，上限跟在右侧
            var gem = Ui.Panel("ManaGem", manaRow,
                SpriteForge.Circle(72, Theme.Mana, Theme.Lighten(Theme.Mana, 0.45f), 4), Color.white);
            Ui.Fixed(gem.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-42f, 0f), new Vector2(84f, 84f));

            var manaText = Ui.Label("ManaText", gem.transform, p.Energy.ToString(), Theme.H3,
                Theme.BgDeep, TextAlignmentOptions.Center);
            Ui.Stretch(manaText.rectTransform, 0f, 0f, 0f, 0f);

            var value = Ui.Label("ManaValue", manaRow, "/ " + p.EnergyMax, Theme.H3, Theme.Text,
                TextAlignmentOptions.Left);
            Ui.Fixed(value.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(14f, 0f), new Vector2(120f, 40f));
        }

        #endregion

        #region 底部：手牌与结束回合

        private void BuildFooter()
        {
            handRoot = Ui.Node("Hand", Root);

            // 结束回合：贴右缘、垂直居中偏下，纸白实心块墨字；可用性改用整体明暗表达。
            endTurnImage = Ui.Ticket("EndTurn", Root, 12, Theme.Paper, Theme.Paper, 0, true);

            Ui.Fixed(endTurnImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(EndTurnX, EndTurnY), new Vector2(264f, 78f));

            endTurnButton = endTurnImage.gameObject.AddComponent<Button>();
            endTurnButton.targetGraphic = endTurnImage;
            endTurnButton.onClick.AddListener(OnEndTurnClicked);

            endTurnLabel = Ui.Label("EndTurnLabel", endTurnImage.transform, "结 束 回 合", Theme.H3,
                Theme.Ink, TextAlignmentOptions.Center);
            endTurnLabel.fontStyle = FontStyles.Bold;
            endTurnLabel.characterSpacing = 2f;
            Ui.Stretch(endTurnLabel.rectTransform, 0f, 0f, 0f, 0f);

            // 手牌出空时，提示语正好落在出牌区的位置上——那块地方空着总得说明它为什么空
            emptyHint = Ui.Label("EmptyHand", Root, "手 牌 已 空", Theme.H3,
                Theme.WithAlpha(Theme.TextFaint, 0.92f), TextAlignmentOptions.Center);
            Ui.Fixed(emptyHint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(HandCenterX, ZoneY), new Vector2(760f, 40f));
            emptyHint.gameObject.SetActive(false);
        }

        /// <summary>
        /// 拖拽层 = 出牌释放区 + 目标指示环 + 被拖起来的牌。
        /// 它在最上层，平时完全不可见/不挡射线，一旦开始拖动才浮出来。
        /// </summary>
        private void BuildDragLayer()
        {
            dragLayer = Ui.Node("DragLayer", Root);

            // ---- 出牌释放区 ----
            dropZone = Ui.Node("DropZone", dragLayer);
            Ui.Fixed(dropZone, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, ZoneY), new Vector2(ZoneW, ZoneH));

            dropZoneFill = Ui.Ticket("ZoneFill", dropZone, 18,
                Theme.WithAlpha(Theme.AccentDeep, 0.18f), Theme.WithAlpha(Theme.Accent, 0.55f), 2);
            Ui.Stretch(dropZoneFill.rectTransform, 0f, 0f, 0f, 0f);

            // 内圈细边线，强化"这是一个投放口"
            dropZoneBorderImage = Ui.Ticket("ZoneInner", dropZone, 12,
                Theme.WithAlpha(Theme.PanelSunken, 0.08f), Theme.WithAlpha(Theme.Accent, 0.26f), 1);
            Ui.Stretch(dropZoneBorderImage.rectTransform, 12f, 12f, 12f, 12f);

            dropZoneLabel = Ui.Label("ZoneLabel", dropZone, "拖 到 此 处 打 出", Theme.H3,
                Theme.Paper, TextAlignmentOptions.Center);
            Ui.Fixed(dropZoneLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -16f), new Vector2(ZoneW - 80f, 40f));

            dropZone.gameObject.SetActive(false);

            // ---- 目标指示环：拖起来时告诉玩家这张牌会打在谁身上 ----
            targetRing = Ui.Node("TargetRing", dragLayer);
            Ui.Fixed(targetRing, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(StageX, PortraitY), new Vector2(PortraitSize + 76f, PortraitSize + 76f));

            targetRingImage = Ui.Panel("RingArt", targetRing, null, Color.white);
            Ui.Stretch(targetRingImage.rectTransform, 0f, 0f, 0f, 0f);

            targetRing.gameObject.SetActive(false);
        }

        #endregion

        #region 出牌区反馈

        /// <summary>拖起来的瞬间：出牌区淡入 + 目标环标出落点。</summary>
        private void ShowDropZone(CardInstance card)
        {
            bool enemyTarget = !IsSelfTargeted(card);
            Color accent = enemyTarget ? Theme.Danger : Theme.Accent;

            dropZone.gameObject.SetActive(true);
            zoneShownAt = Time.unscaledTime;

            var fill = Theme.WithAlpha(Theme.AccentDeep, 0.18f);
            var border = Theme.WithAlpha(Theme.Accent, 0.55f);
            dropZoneFill.sprite = SpriteForge.CutPanel(18, fill, border, 2);
            dropZoneFill.type = Image.Type.Sliced;
            dropZoneFill.color = Color.white;

            dropZoneBorderImage.sprite = SpriteForge.CutPanel(12,
                Theme.WithAlpha(Theme.PanelSunken, 0.08f), Theme.WithAlpha(Theme.Accent, 0.26f), 1);
            dropZoneBorderImage.type = Image.Type.Sliced;
            dropZoneBorderImage.color = Color.white;

            dropZoneLabel.text = "拖 到 此 处 打 出";
            dropZoneLabel.color = Theme.Paper;

            // 入场：从 0.94 倍弹到 1 倍，配合整体缩放做一个"展开"感
            dropZone.localScale = Vector3.one * 0.94f;
            Tween.Scale(dropZone, 0.94f, 1f, 0.2f, Easing.OutBack);
            Tween.FadeIn(dropZoneFill, 0.18f, 0f, 0f, 1f);
            Tween.FadeIn(dropZoneLabel, 0.18f, 0f, 0f, 1f);

            // 目标环
            Ui.Fixed(targetRing, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(enemyTarget ? StageX : -StageX, PortraitY),
                new Vector2(PortraitSize + 76f, PortraitSize + 76f));
            targetRingImage.sprite = SpriteForge.Circle(256, Color.clear, Theme.WithAlpha(accent, 0.85f), 6);
            targetRingImage.color = Color.white;
            targetRing.gameObject.SetActive(true);
            targetRing.localScale = Vector3.one * 0.7f;
            Tween.Scale(targetRing, 0.7f, 1f, 0.24f, Easing.OutBack);
        }

        /// <summary>拖动过程中刷新"能不能在这里松手"的反馈。</summary>
        private void UpdateDropFeedback(CardView view, bool inside)
        {
            var card = view.Instance;
            bool affordable = card.Cost <= session.Player.Energy;
            bool blocked = inside && !affordable;

            if (inside == dropHot && blocked == dropBlocked)
            {
                return;
            }

            dropHot = inside;
            dropBlocked = blocked;
            view.SetHot(inside && affordable);

            // 呼吸感：进入热区时脉冲一次，别一直闪
            if (inside && affordable)
            {
                Tween.Punch(dropZone, 0.030f, 0.22f);
            }

            Color accent = blocked ? Theme.Danger : Theme.Accent;
            Color fill = blocked
                ? Theme.WithAlpha(Theme.Danger, 0.22f)
                : (inside ? Theme.WithAlpha(Theme.AccentDeep, 0.36f) : Theme.WithAlpha(Theme.AccentDeep, 0.18f));
            Color border = blocked
                ? Theme.WithAlpha(Theme.Danger, 0.95f)
                : (inside ? Theme.Gold : Theme.WithAlpha(Theme.Accent, 0.55f));

            dropZoneFill.sprite = SpriteForge.CutPanel(18, fill, border, inside || blocked ? 3 : 2);
            dropZoneFill.type = Image.Type.Sliced;
            dropZoneFill.color = Color.white;

            if (blocked)
            {
                dropZoneLabel.text = "魔 力 不 足";
                dropZoneLabel.color = Theme.Danger;

                var flash = Theme.WithAlpha(Theme.Danger, 0.9f);
                targetRingImage.sprite = SpriteForge.Circle(256, Color.clear, flash, 6);
            }
            else if (inside)
            {
                bool enemyTarget = !IsSelfTargeted(card);
                dropZoneLabel.text = "松 手 · 对 " + (enemyTarget ? session.EnemyInfo.Name : "自己") + " 使用";
                dropZoneLabel.color = Theme.Gold;
            }
            else
            {
                dropZoneLabel.text = "拖 到 此 处 打 出";
                dropZoneLabel.color = Theme.Paper;
            }
        }

        private void HideDropZone()
        {
            dropHot = false;
            dropBlocked = false;

            if (lesson != null)
            {
                // 教程里不收起出牌区，只把拖拽时的高亮文字复位成常驻底态。
                zoneShownAt = 0f;
                if (dropZone != null)
                {
                    dropZone.gameObject.SetActive(true);
                    dropZone.localScale = Vector3.one;
                }

                if (dropZoneLabel != null)
                {
                    dropZoneLabel.text = "拖 到 此 处 打 出";
                    dropZoneLabel.color = Theme.Paper;
                }

                if (dropZoneFill != null)
                {
                    dropZoneFill.sprite = SpriteForge.CutPanel(18,
                        Theme.WithAlpha(Theme.AccentDeep, 0.18f), Theme.WithAlpha(Theme.Accent, 0.55f), 2);
                    dropZoneFill.color = Color.white;
                }
            }
            else if (dropZone != null && dropZone.gameObject.activeSelf)
            {
                Tween.Scale(dropZone, dropZone.localScale.x, 0.94f, 0.16f, Easing.OutQuad,
                    () => { if (dropZone != null) { dropZone.gameObject.SetActive(false); } });
            }

            if (targetRing != null && targetRing.gameObject.activeSelf)
            {
                Tween.Scale(targetRing, targetRing.localScale.x, 0.7f, 0.16f, Easing.OutQuad,
                    () => { if (targetRing != null) { targetRing.gameObject.SetActive(false); } });
            }
        }

        /// <summary>把屏幕坐标换算成拖拽层的 anchoredPosition（锚点同为底边中心）。</summary>
        private Vector2 PointerToAnchored(PointerEventData data)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    dragLayer, data.position, data.pressEventCamera, out local))
            {
                return Vector2.zero;
            }

            Rect rect = dragLayer.rect;
            float refX = Mathf.Lerp(rect.xMin, rect.xMax, 0.5f);
            float refY = Mathf.Lerp(rect.yMin, rect.yMax, 0f);
            return local - new Vector2(refX, refY);
        }

        /// <summary>指针是否落在出牌释放区内（判定放宽 ZoneSlack）。</summary>
        private bool PointerInsideZone(PointerEventData data)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    dragLayer, data.position, data.pressEventCamera, out local))
            {
                return false;
            }

            float halfW = ZoneW * 0.5f + ZoneSlack;
            float halfH = ZoneH * 0.5f + ZoneSlack;
            float cy = ZoneY;   // dragLayer 中心即屏幕中心，出牌区在中心下方 ZoneY

            // local 是以父矩形中心为原点的坐标（pivot 0.5/0.5）
            return Mathf.Abs(local.x) <= halfW && Mathf.Abs(local.y - cy) <= halfH;
        }

        #endregion

        #region 拖动接口实现

        public bool CanDragCard(CardView view)
        {
            return !busy
                   && dragView == null
                   && session != null
                   && session.Phase == BattlePhase.PlayerTurn
                   && !session.Finished
                   && view != null
                   && view.Instance != null
                   && view.Instance.Def.Kind != CardKind.Curse;
        }

        public void OnCardDragBegin(CardView view, PointerEventData data)
        {
            int index = handViews.IndexOf(view);
            if (index < 0)
            {
                return;
            }

            dragView = view;
            dragIndex = index;
            hoverIndex = -1;

            // 打断这张牌可能还在跑的飞入动画：tween 闭包每帧写 anchoredPosition，
            // 不杀掉的话会把拖拽中的牌拽回手牌位（表现成"卡脱手"）。
            Tween.Kill(view.Root);

            // 抓住哪就从哪跟手：先记下手指相对卡片锚点的偏移（重排前读，否则读到的是合拢后的位）
            Vector2 pointer = PointerToAnchored(data);
            Vector2 cardPos = view.Root.anchoredPosition;
            dragGrab = pointer - cardPos;

            // 把这张牌从手牌数组里摘出去：手牌顺势合拢空位，
            // 出牌成功时手牌与 session.Hand 正好同步各少一张，顺序仍然一一对应。
            handViews.RemoveAt(index);
            LayoutHand(true);

            // 换到最上层（两块节点的尺寸与锚点完全一致，重父之后位置不跳）
            view.BeginDragVisual(dragLayer, cardPos);

            SetStatusFade(0.12f);
            ShowDropZone(view.Instance);
            GameApp.I.Audio.PlaySfx("ui_click");
        }

        /// <summary>拖拽期间把两侧 buff 状态行压暗——出牌区正好压在它们头上，不淡出会糊成一片。</summary>
        private void SetStatusFade(float alpha)
        {
            if (playerBuffsFade != null)
            {
                playerBuffsFade.alpha = alpha;
            }

            if (enemyStatusFade != null)
            {
                enemyStatusFade.alpha = alpha;
            }
        }

        public void OnCardDragMove(CardView view, PointerEventData data)
        {
            if (dragView != view)
            {
                return;
            }

            Vector2 anchored = PointerToAnchored(data);
            view.DragTo(new Vector2(anchored.x - dragGrab.x, anchored.y - dragGrab.y));
            UpdateDropFeedback(view, PointerInsideZone(data));
        }

        public void OnCardDragEnd(CardView view, PointerEventData data)
        {
            if (dragView != view)
            {
                return;
            }

            Debug.Log("[DragProbe] OnCardDragEnd fired: " + view.Instance.Name);
            bool inside = PointerInsideZone(data);
            bool affordable = view.Instance.Cost <= session.Player.Energy;

            HideDropZone();
            SetStatusFade(1f);

            if (inside && affordable)
            {
                PlayFromDrag(view);
                return;
            }

            // 取消：把牌插回原来的位置再回弹，手牌顺序不会乱
            if (inside && !affordable)
            {
                GameApp.I.Toast("魔力不足：" + view.Instance.Name + " 需要 " + view.Instance.Cost + " 点");
                GameApp.I.Audio.PlaySfx("poison");
            }

            var released = view;
            int backIndex = dragIndex;
            dragView = null;
            dragIndex = -1;

            released.ReturnHome(() =>
            {
                if (backIndex >= 0 && backIndex <= handViews.Count)
                {
                    handViews.Insert(backIndex, released);
                }
                else
                {
                    handViews.Add(released);
                }

                RefreshHand();
            });
        }

        /// <summary>
        /// 编辑器调试入口：把某张手牌直接摆成"正在被拖动"的样子，用于截图验收拖放交互与释放反馈。
        /// mode = over（出牌区内·可打出）/ blocked（出牌区内·魔力不足）/ out（出牌区外）。
        /// </summary>
        public string DebugDrag(string mode)
        {
            string m = (mode ?? string.Empty).Trim().ToLowerInvariant();

            if (m == "status")
            {
                if (dragView == null)
                {
                    return "no drag; hand=" + handViews.Count + " sessionHand=" + session.Player.Hand.Count;
                }

                var rt2 = dragView.Root;
                var corners = new Vector3[4];
                rt2.GetWorldCorners(corners);
                return "drag=" + dragView.Instance.Name
                     + " anchored=" + rt2.anchoredPosition
                     + " parent=" + rt2.parent.name
                     + " worldBL=" + corners[0] + " worldTR=" + corners[2]
                     + " scale=" + rt2.localScale
                     + " hand=" + handViews.Count + " sessionHand=" + session.Player.Hand.Count;
            }

            if (m == "verbose")
            {
                if (dragView == null)
                {
                    return "no drag";
                }

                var rt2 = dragView.Root;
                var p = rt2.parent as RectTransform;
                return "anchored=" + rt2.anchoredPosition
                     + " aMin=" + rt2.anchorMin + " aMax=" + rt2.anchorMax
                     + " pivot=" + rt2.pivot
                     + " offMin=" + rt2.offsetMin + " offMax=" + rt2.offsetMax
                     + " localPos=" + rt2.localPosition
                     + " parentRect=" + (p != null ? p.rect.ToString() : "null")
                     + " parentScale=" + (p != null ? p.lossyScale.ToString() : "null");
            }

            if (dragView != null)
            {
                return "already dragging";
            }

            int index = 0;

            if (m == "blocked")
            {
                // 找一张非零费牌，再把魔力清空，逼出"红色不可用"的释放反馈
                index = -1;
                for (int i = 0; i < handViews.Count; i++)
                {
                    if (handViews[i].Instance.Cost > 0)
                    {
                        index = i;
                        break;
                    }
                }

                if (index < 0)
                {
                    return "no non-zero-cost card in hand";
                }

                session.Player.Energy = 0;
            }
            else
            {
                session.Player.Energy = 30;
            }

            if (index < 0 || index >= handViews.Count)
            {
                return "index out of range: " + index + " / " + handViews.Count;
            }

            var view = handViews[index];
            // 打断这张牌可能还在跑的飞入/落位动画——否则后续帧的 tween 会把拖拽写入的位置覆盖回去
            Tween.Kill(view.Root);
            OnCardDragBegin(view, new PointerEventData(EventSystem.current));
            if (dragView == null)
            {
                return "begin refused";
            }

            bool inside = m != "out";
            // 卡锚是"卡底、参照父底边"：anchored.y = 中心坐标目标 + 半屏高。
            // 悬停在出牌区上沿之上一点，卡体罩住出牌区又不挡住文案。
            float halfH = dragLayer != null ? dragLayer.rect.height * 0.5f : 540f;
            float hoverY = ZoneY + ZoneH * 0.5f + 14f;
            Vector2 target = inside
                ? new Vector2(0f, hoverY + halfH)
                : new Vector2(430f, 240f + halfH);

            dragView.DragTo(target);
            UpdateDropFeedback(dragView, inside);

            if (m == "play")
            {
                // 完整走一遍"松手生效"：结算 + 卡片飞向目标 + 手牌刷新
                var rt3 = dragView.Root;
                string name3 = dragView.Instance.Name;
                PlayFromDrag(dragView);
                return "played " + name3 + " worldY=" + rt3.position.y;
            }

            var rt = dragView.Root;
            return "dragging " + view.Instance.Name + " mode=" + m
                 + " anchored=" + rt.anchoredPosition
                 + " parent=" + rt.parent.name
                 + " sizeDr=" + rt.sizeDelta
                 + " worldY=" + rt.position.y;
        }

        public void OnCardHover(CardView view, bool entered)
        {
            int index = handViews.IndexOf(view);
            if (index < 0)
            {
                return;
            }

            int next = entered ? index : (hoverIndex == index ? -1 : hoverIndex);
            if (next == hoverIndex)
            {
                return;
            }

            hoverIndex = next;
            LayoutHand();
        }

        public void OnCardTapped(CardView view)
        {
            // 诅咒牌不可打出：给一次明确的拒绝反馈，而不是静默无反应
            if (view != null && view.Instance != null && view.Instance.Def.Kind == CardKind.Curse)
            {
                GameApp.I.Audio.PlaySfx("ui_click");
                GameApp.I.Toast("诅咒牌无法打出");
                if (view.Root != null)
                {
                    Tween.Punch(view.Root, 0.04f, 0.16f);
                }

                return;
            }

            // 轻点不出牌——但把出牌区抖一下，明确告诉玩家"要拖过去"
            if (!CanDragCard(view))
            {
                return;
            }

            GameApp.I.Audio.PlaySfx("ui_click");

            dropZone.gameObject.SetActive(true);
            dropZone.localScale = Vector3.one * 0.94f;
            Tween.Scale(dropZone, 0.94f, 1f, 0.2f, Easing.OutBack);

            dropZoneFill.sprite = SpriteForge.CutPanel(18,
                Theme.WithAlpha(Theme.Gold, 0.2f), Theme.WithAlpha(Theme.Gold, 0.9f), 3);
            dropZoneFill.type = Image.Type.Sliced;
            dropZoneFill.color = Color.white;

            dropZoneLabel.text = "把 这 张 牌 拖 到 这 里";
            dropZoneLabel.color = Theme.Gold;

            zoneShownAt = Time.unscaledTime;
            GameApp.I.Toast("按住卡牌拖到出牌区，松手打出");
        }

        #endregion

        #region 出牌

        /// <summary>从拖拽释放区成功出牌：先结算，再让卡片飞向目标。</summary>
        private void PlayFromDrag(CardView view)
        {
            var card = view.Instance;
            bool attack = !IsSelfTargeted(card);
            int index = dragIndex;

            dragView = null;
            dragIndex = -1;
            SetStatusFade(1f);

            if (index < 0 || !session.PlayCard(index))
            {
                // 结算失败（极端情况）：原样弹回去，别让卡片凭空消失
                handViews.Insert(Mathf.Clamp(index, 0, handViews.Count), view);
                view.ReturnHome(RefreshHand);
                return;
            }

            lesson?.OnCardPlayed(session);

            // 五系法术各走专属音；攻击/自用牌再落回通用斩击/出牌音
            string seriesSfx = card.Def != null ? SeriesSfx(card.Def.Series) : null;
            GameApp.I.Audio.PlaySfx(seriesSfx ?? (attack ? "slash" : "play_card"));

            // 飞出目标：攻击牌飞向敌人立绘，自用牌飞回玩家立绘。
            // 卡锚点是"卡底、参照父底边"：anchored.y = 目标中心坐标 + 半屏高。
            // PortraitY=150（中心坐标）→ 卡底落在立绘中心上，视觉正好。
            float halfH = dragLayer != null ? dragLayer.rect.height * 0.5f : 540f;
            Vector2 target = attack
                ? new Vector2(StageX, PortraitY + halfH)
                : new Vector2(-StageX, PortraitY + halfH);

            Tween.Punch(endTurnImage.rectTransform, 0.06f, 0.2f);

            view.FlyOut(target, () =>
            {
                view.Destroy();
                RefreshAll();
            });

            DrainEvents();
            UpdateLog("你打出《" + card.Name + "》");

            if (session.Finished)
            {
                GameApp.I.Run(FinishAfterDelay(0.6f, session.Victory));
            }
        }

        private void OnEndTurnClicked()
        {
            if (busy || session.Phase != BattlePhase.PlayerTurn || session.Finished)
            {
                return;
            }

            hoverIndex = -1;
            RefreshHand();
            lesson?.OnEndTurn();
            GameApp.I.Run(EnemyTurnRoutine());
        }

        private void OnQuitClicked()
        {
            GameApp.I.Audio.PlaySfx("ui_click");
            if (lesson != null)
            {
                lesson.Skip();
                return;
            }

            // 认输即本局结束：走统一的失败结算，而不是只记一次战斗
            GameApp.I.Director.SettleDefeat(session);
            GameApp.I.PersistMeta();
            GameApp.I.Replace(new ResultScreen(false, session));
        }

        #endregion

        #region 刷新

        private void RefreshAll()
        {
            RefreshEnemy();
            RefreshPlayer();
            RefreshHand();
            RefreshCenter();
            RefreshStageChip();
        }

        private void RefreshCenter()
        {
            turnLabel.text = "第 " + session.TurnNumber + " 回合 · " +
                (session.Phase == BattlePhase.PlayerTurn ? "你的行动"
                    : (session.Phase == BattlePhase.EnemyTurn ? "敌方行动中…" : "对决结束"));
            drawPileCount.text = session.Player.DrawPile.Count.ToString();
            discardPileCount.text = session.Player.DiscardPile.Count.ToString();

            // 回合胶囊是状态信息不是敌人属性：字色统一正文白，
            // 只有「敌方行动中」这一种情况用暖色提醒「轮不到你」。
            turnLabel.color = session.Phase == BattlePhase.EnemyTurn
                ? Theme.Lighten(Theme.SeriesBlade, 0.3f)
                : Theme.Paper;
        }

        private void RefreshHand()
        {
            // 拖动进行中绝不重建手牌：此刻手上"少一张"是暂态，
            // 一旦重建就会把布局与 session.Hand 的对应关系拧乱，还会把拖拽中的牌孤儿化。
            if (dragView != null)
            {
                return;
            }

            var hand = session.Player.Hand;

            // 拖拽中的牌不在 handViews 里，这里的手牌数与数组长度天然同步
            while (handViews.Count > hand.Count)
            {
                var last = handViews[handViews.Count - 1];
                last.Destroy();
                handViews.RemoveAt(handViews.Count - 1);
            }

            var fresh = new List<CardView>();
            while (handViews.Count < hand.Count)
            {
                var view = CardView.Create(handRoot, hand[handViews.Count], null);
                handViews.Add(view);
                fresh.Add(view);
            }

            for (int i = 0; i < handViews.Count; i++)
            {
                var view = handViews[i];
                if (view.Instance != hand[i])
                {
                    view.Destroy();
                    handViews[i] = CardView.Create(handRoot, hand[i], null);
                    view = handViews[i];
                }

                view.SetVisible(true);
                view.SetAffordable(hand[i].Cost <= session.Player.Energy);
                view.SetInteractive(!busy && session.Phase == BattlePhase.PlayerTurn);
                view.AttachDrag(this);
            }

            LayoutHand();

            // 新抽的牌从抽牌堆位置飞入手牌区（动画目标 = LayoutHand 排好的最终位）
            foreach (var view in fresh)
            {
                if (view.Root == null)
                {
                    continue;
                }

                var rt = view.Root;
                Vector2 target = rt.anchoredPosition;
                float targetRot = rt.localRotation.eulerAngles.z;
                if (targetRot > 180f)
                {
                    targetRot -= 360f;
                }

                // 从左下角抽牌堆飞入（抽牌堆在手牌坐标系里约 x=-840、y=148）
                rt.anchoredPosition = new Vector2(-860f, target.y + 140f);
                rt.localRotation = Quaternion.Euler(0f, 0f, -25f);
                rt.localScale = Vector3.one * (HandScale * 0.7f);
                Tween.LocalMove(rt, rt.anchoredPosition, target, 0.36f, Easing.OutCubic);
                Tween.Scale(rt, HandScale * 0.7f, HandScale, 0.36f, Easing.OutBack);
                Tween.To(0.36f, k => { if (rt != null) { rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-25f, targetRot, k)); } }, Easing.OutCubic);
            }

            RefreshEndTurnButton();

            if (emptyHint != null)
            {
                emptyHint.gameObject.SetActive(hand.Count == 0 && !session.Finished);
            }
        }

        private void LayoutHand(bool animate = false)
        {
            // 以"实际摆在手上的张数"为准：拖动时被摘掉一张，手牌会顺势合拢
            int n = handViews.Count;
            if (n == 0)
            {
                return;
            }

            // 手牌锚在屏幕下沿：spacing 决定总宽度。
            // 卡宽 216×0.9=194，间距必须 >=194 才不会盖住相邻卡面——一旦小于这个数，
            // 每张牌右侧的描述文字就会被下一张压掉，五张手牌时整排全是糊的。
            // 5 张以内给满间距（4×200=800 < 820 可用宽度），更多时才逐步收窄叠压。
            const float cardWidth = 216f * HandScale;
            float full = cardWidth + 6f;
            float spacing = n <= 5 ? full : Mathf.Min(full, HandMaxWidth / (n - 1f));
            float total = spacing * (n - 1);
            float left = HandCenterX - total * 0.5f;

            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.5f : i / (float)(n - 1);
                float x = left + spacing * i;
                // 扇形收敛：弧高 16、摆角 ±3.5°。摆角一大，相邻卡的内侧描述文字
                // 会被斜着的卡边切出锯齿，读起来比叠压还难受。
                float arc = Mathf.Sin(t * Mathf.PI) * 16f;
                float rot = Mathf.Lerp(3.5f, -3.5f, t);
                float y = HandBottom + arc;

                // 悬停的那张抬起来并拉平，是"牌是活的"最直接的暗示
                if (i == hoverIndex && !busy)
                {
                    y += HandHoverLift;
                    rot *= 0.25f;
                }

                handViews[i].SetLayout(new Vector2(x, y), rot, HandScale, animate);
            }
        }

        private void RefreshEndTurnButton()
        {
            bool on = !busy && session.Phase == BattlePhase.PlayerTurn && !session.Finished;
            endTurnButton.interactable = on;
            endTurnLabel.color = on ? Theme.Ink : Theme.TextFaint;

            var fill = on ? Theme.Paper : Theme.WithAlpha(Theme.PanelRaised, 0.92f);
            var border = on ? Theme.Paper : Theme.WithAlpha(Theme.Paper, 0.16f);
            endTurnImage.sprite = SpriteForge.CutPanel(12, fill, border, on ? 0 : 1);
            endTurnImage.type = Image.Type.Sliced;
            endTurnImage.color = Color.white;
        }

        /// <summary>打向敌人还是自己：看卡定义的目标，不再靠猜 op 名字。</summary>
        private static bool IsSelfTargeted(CardInstance card)
        {
            return card.Def.Target != CardTarget.Enemy;
        }

        private void RebuildStatus(RectTransform row, BattleUnit unit, bool onEnemy)
        {
            Ui.ClearChildren(row);

            float x = 0f;
            float y = 0f;

            if (unit.Shield > 0)
            {
                MakeChip(row, "护盾 " + unit.Shield, Theme.Shield, ref x, y, StatusKind.None);
            }

            // 状态统一按层数计量，增益与减益分色显示
            foreach (var pair in unit.Status)
            {
                if (pair.Value <= 0)
                {
                    continue;
                }

                bool isBuff = Statuses.IsBuff(pair.Key);
                Color color = isBuff ? Theme.Gold : Theme.Danger;
                MakeChip(row, Statuses.DisplayName(pair.Key) + " " + pair.Value, color, ref x, y, pair.Key);
            }

            // 居中排布
            float total = x;
            var rect = row;
            for (int i = 0; i < rect.childCount; i++)
            {
                var child = rect.GetChild(i) as RectTransform;
                if (child == null)
                {
                    continue;
                }

                float cx = child.anchoredPosition.x;
                child.anchoredPosition = new Vector2(cx - total * 0.5f, 0f);
            }
        }

        /// <summary>
        /// 状态标记。可点开机制说明 —— 「中毒 6」本身不告诉你它什么时候掉血、
        /// 会不会被护盾挡住，而那正是决定「现在引爆还是再攒一轮」的关键。
        /// </summary>
        private void MakeChip(RectTransform row, string text, Color color, ref float x, float y, StatusKind kind)
        {
            int width = Mathf.Clamp(24 + text.Length * 15, 76, 300);
            var chip = Ui.Ticket("Chip", row, 6,
                Theme.WithAlpha(Theme.Darken(color, 0.72f), 0.92f), Theme.WithAlpha(color, 0.65f), 1, true);
            // 锚在父节点中心，x 先按累加宽度摆放，最后统一左移一半做整体居中
            Ui.Fixed(chip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x + width * 0.5f, y), new Vector2(width, 32f));

            var label = Ui.Label("ChipText", chip.transform, text, Theme.Caption, Theme.Lighten(color, 0.35f), TextAlignmentOptions.Center);
            Ui.Stretch(label.rectTransform, 8f, 1f, 8f, 1f);

            // 没有对应词条时不挂点击，避免点出空面板
            var entry = kind == StatusKind.None ? Glossary.ByName("护盾") : Glossary.ForStatus(kind);
            if (entry != null)
            {
                var btn = chip.gameObject.AddComponent<Button>();
                btn.targetGraphic = chip;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
                colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                colors.fadeDuration = 0.08f;
                btn.colors = colors;
                btn.onClick.AddListener(() =>
                {
                    App.Audio.PlaySfx("ui_click");
                    MechanicPopup.Show(Root, entry);
                });
            }

            x += width + 8f;
        }

        private void RebuildBuffs(RectTransform row, BattleUnit unit)
        {
            Ui.ClearChildren(row);

            var items = new List<KeyValuePair<string, Color>>();

            // 护盾作为第一枚 chip 混进增益流，不再单独占一行
            if (unit.Shield > 0)
            {
                items.Add(new KeyValuePair<string, Color>("护盾 " + unit.Shield, Theme.Shield));
            }

            // 增益按层数统一显示。这里只列增益侧，减益走敌人那一行的 RebuildStatus。
            foreach (var pair in unit.Status)
            {
                if (pair.Value <= 0 || !Statuses.IsBuff(pair.Key))
                {
                    continue;
                }

                items.Add(new KeyValuePair<string, Color>(
                    Statuses.DisplayName(pair.Key) + "  " + pair.Value, Theme.Gold));
            }

            // 已生效的能力牌。没有这一行，玩家打出「每回合抽 1 张」之后
            // 场上完全看不到它，只能靠数手牌猜效果有没有在跑。
            for (int i = 0; i < unit.Powers.Count; i++)
            {
                var power = unit.Powers[i];
                if (power.Def == null)
                {
                    continue;
                }

                items.Add(new KeyValuePair<string, Color>(power.Def.Name, Theme.Mana));
            }

            // 流式排布：从左缘起依次摆，超出 380 就换行
            float x = 0f;
            float y = 0f;
            for (int i = 0; i < items.Count && i < 8; i++)
            {
                int width = Mathf.Clamp(30 + items[i].Key.Length * 21, 104, 280);
                if (x > 0f && x + width > 380f)
                {
                    x = 0f;
                    y -= 42f;
                }

                var chip = Ui.Ticket("Buff", row, 6,
                    Theme.WithAlpha(Theme.Darken(items[i].Value, 0.72f), 0.92f), Theme.WithAlpha(items[i].Value, 0.6f), 1);
                Ui.Fixed(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, y), new Vector2(width, 36f));

                var label = Ui.Label("BuffText", chip.transform, items[i].Key, 20,
                    Theme.Lighten(items[i].Value, 0.4f), TextAlignmentOptions.Center);
                Ui.Stretch(label.rectTransform, 6f, 1f, 6f, 1f);

                x += width + 8f;
            }
        }

        #endregion

        #region 敌方回合

        private IEnumerator EnemyTurnRoutine()
        {
            busy = true;
            RefreshHand();
            RefreshEndTurnButton();

            session.EndPlayerTurn();
            DrainEvents();
            RefreshAll();
            UpdateLog("敌方回合");

            yield return new WaitForSeconds(0.45f);

            session.StartEnemyTurn();
            DrainEvents();
            RefreshAll();

            // 逐条执行意图：敌人可能一回合多动，逐段演出比一次性结算更好读
            int guard = 0;
            while (session.Phase == BattlePhase.EnemyTurn && !session.Finished && guard++ < 12)
            {
                if (!session.EnemyActOnce())
                {
                    break;
                }

                GameApp.I.Audio.PlaySfx("slash");
                DrainEvents();
                RefreshAll();
                yield return new WaitForSeconds(0.72f);
            }

            if (session.Finished)
            {
                busy = false;
                GameApp.I.Run(FinishAfterDelay(0.5f, session.Victory));
                yield break;
            }

            // EnemyActOnce 已经把相位推进到玩家回合，这里不能再调一次结束
            DrainEvents();
            RefreshAll();
            yield return new WaitForSeconds(0.4f);

            lesson?.OnPlayerTurnStart(session);
            session.StartPlayerTurn();
            DrainEvents();
            RefreshAll();
            UpdateLog("第 " + session.TurnNumber + " 回合，你的行动。");

            busy = false;
            RefreshHand();
            RefreshEndTurnButton();
        }

        private IEnumerator FinishAfterDelay(float delay, bool victory)
        {
            busy = true;
            RefreshHand();
            EnableEndSkip(victory);
            yield return new WaitForSeconds(delay);
            GoResult(victory);
        }

        /// <summary>
        /// 收尾加速：战斗一结束就铺一层透明的全屏按钮，点一下直接跳到结算——
        /// 胜负已定之后的那点演出（顿帧、死亡淡出）不值得让急性子干等。
        /// </summary>
        private void EnableEndSkip(bool victory)
        {
            if (endSkipCatcher != null)
            {
                return;
            }

            endSkipCatcher = Ui.Solid("EndSkip", Root, new Color(0f, 0f, 0f, 0f), true).gameObject;
            var btn = endSkipCatcher.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() =>
            {
                if (resultShown)
                {
                    return;
                }

                ShowResult(victory);
            });
        }

        private void GoResult(bool victory)
        {
            if (resultShown)
            {
                return;
            }

            // 死亡演出只播一次：先把倒下的一方淡出下沉，再走结算换屏。
            // 等不及的玩家点任意处直接跳过（见 EnableEndSkip）。
            if (!deathAnimPlayed)
            {
                deathAnimPlayed = true;
                PlayDeath(victory, () =>
                {
                    if (resultShown)
                    {
                        return;
                    }

                    resultShown = true;
                    ShowResult(victory);
                });
                return;
            }

            resultShown = true;
            ShowResult(victory);
        }

        private void ShowResult(bool victory)
        {
            if (endSkipCatcher != null)
            {
                Object.Destroy(endSkipCatcher);
                endSkipCatcher = null;
            }

            if (lesson != null)
            {
                lesson.OnResult(victory);
                return;
            }

            var app = GameApp.I;
            var director = app.Director;

            if (victory)
            {
                director.SettleVictory(session);
                app.PersistMeta();

                if (director.Phase == RunPhase.Reward)
                {
                    // 带着奖励回章节卡牌屏，弹层直接盖在上面选，不再单独切战利品屏
                    app.Replace(new ChapterScreen(session));
                }
                else if (director.Phase == RunPhase.Chapter)
                {
                    // 击败章节 Boss 后进入下一章。这里必须直接回章节：
                    // 若走结算屏，玩家只能选「再来一局」（会清空当前进度）或「返回主页」，
                    // 等于逼着人多点两下才能继续，还很容易误点把这一局丢掉。
                    // 无限年同走此分支（段终继续往下发牌）：报的是「无限年 · 第 N 层」。
                    app.Toast(director.Endless
                        ? "无限年 · 第 " + (director.Floor + 1) + " 层"
                        : "第 " + director.Chapter + " 章　" + director.ChapterName);
                    app.Replace(new ChapterScreen());
                }
                else
                {
                    app.Replace(new ResultScreen(true, session));
                }
            }
            else
            {
                director.SettleDefeat(session);
                app.PersistMeta();
                app.Replace(new ResultScreen(false, session));
            }
        }

        #endregion

        #region 事件与飘字

        protected override void OnDestroyed()
        {
            gameObjectUnused();
        }

        private void gameObjectUnused()
        {
        }

        private void DrainEvents()
        {
            var events = session.TakeEvents();
            if (events == null)
            {
                return;
            }

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                // 飘字起点压在立绘的胸口中部（而不是头顶）：从立绘上缘起飞的话，
                // 上升满 100 多像素后就贴到顶部回合条上，和赛程信息糊在一起。
                Vector2 at = new Vector2(e.OnEnemy ? StageX : -StageX, PortraitY + PortraitSize * 0.26f);

                switch (e.Kind)
                {
                    case EventKind.Damage:
                        SpawnFloat(e.Text, Theme.Danger, at + new Vector2(Random.Range(-40f, 40f), 0f), 1.65f, 104f, 0.9f);
                        Flash(e.OnEnemy);
                        HitPunch(e.OnEnemy, 0.12f);
                        // 事件按「谁挨打」标记：敌人挨打 → 出手的是玩家 → 玩家突进
                        StartLunge(!e.OnEnemy);
                        GameApp.I.Audio.PlaySfx("slash");
                        Tween.Shake(Root, e.OnEnemy ? 6f : 11f, 0.3f);
                        break;
                    case EventKind.Heal:
                        SpawnFloat(e.Text, Theme.Accent, at + new Vector2(Random.Range(-30f, 30f), 0f), 1.15f, 92f);
                        StartCast(e.OnEnemy);
                        GameApp.I.Audio.PlaySfx("heal");
                        break;
                    case EventKind.Shield:
                        SpawnFloat(e.Text, Theme.Shield, at + new Vector2(Random.Range(-30f, 30f), 24f), 1.05f, 74f);
                        StartCast(e.OnEnemy);
                        GameApp.I.Audio.PlaySfx("shield");
                        break;
                    case EventKind.Energy:
                        SpawnFloat(e.Text, Theme.Mana, at + new Vector2(Random.Range(-30f, 30f), 44f), 0.95f, 66f);
                        StartCast(false);
                        GameApp.I.Audio.PlaySfx("mana");
                        break;
                    case EventKind.Draw:
                        GameApp.I.Audio.PlaySfx("draw");
                        break;
                    case EventKind.Discard:
                        // 回合结束整手牌会进弃牌堆。不给提示的话，
                        // 玩家只会看到手牌「凭空消失」，以为牌被吞了。
                        UpdateLog(e.Text);
                        break;
                    case EventKind.Play:
                        GameApp.I.Audio.PlaySfx("play_card");
                        UpdateLog(e.Text);
                        break;
                    case EventKind.Debuff:
                        SpawnFloat(e.Text, Theme.SeriesDark, at + new Vector2(0f, 64f), 1.0f, 78f);
                        // 上负面的一方在「施法」：目标在自己对面
                        StartCast(!e.OnEnemy);
                        GameApp.I.Audio.PlaySfx("poison");
                        break;
                    case EventKind.Status:
                        // 状态变化不走飘字 —— 敌人每回合施加状态也发这个事件，
                        // 飘字会和伤害数字挤在一起互相盖住。写进日志即可。
                        UpdateLog(e.Text);
                        break;
                    case EventKind.Payoff:
                        // 兑现时刻：攒了半天的层数/护盾一次换成了伤害，
                        // 这是玩家理解自己构筑强度的唯一机会，必须给足反馈。
                        SpawnFloat(e.Text, Theme.SeriesLight, at + new Vector2(0f, 54f), 1.95f, 104f, 1.2f);
                        Flash(e.OnEnemy);
                        HitPunch(e.OnEnemy, 0.18f);
                        StartLunge(!e.OnEnemy);
                        // 兑现是爆发时刻：雷暴声压得住场面（mana 铃声太轻，配不上「攒了半天一次打出去」）
                        GameApp.I.Audio.PlaySfx("thunder");
                        Tween.Shake(Root, e.OnEnemy ? 9f : 5f, 0.34f);
                        UpdateLog(e.Text);
                        break;
                }
            }
        }

        /// <summary>
        /// 战斗飘字。字号直接决定真机上能不能读到，所以基数用 H2（44）再乘系数：
        /// 伤害最高（约 73），护盾/能量最低也在 40 以上 —— 旧版基数 H4（28）
        /// 乘完只有 27~42，在手机上是一行看不清的小字。
        /// </summary>
        /// <param name="scale">字号系数。</param>
        /// <param name="rise">整条飘字上升的总高度（像素）。</param>
        /// <param name="life">存活时长（秒）。</param>
        private void SpawnFloat(string text, Color color, Vector2 at, float scale, float rise = 96f, float life = 0.95f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            int size = Mathf.RoundToInt(Theme.H2 * scale);
            // 宽度按字数给足：TMP 在窄框里会把中文折成竖排，一个「护盾消散 12」能变成三行。
            float width = Mathf.Clamp(text.Length * size * 1.05f + 60f, 320f, 1400f);
            var box = new Vector2(width, size * 1.7f);

            // 一次结算常常连发好几条事件（多段伤害、护盾 + 灼烧 + 生命流失），
            // 而「敌方回合出招」和「下回合开始回能量」也几乎同时发生。
            // 只靠时间错开不够：每条要飘 0.9 秒，先出来的还没走，后一条已经在同一位置炸开了。
            // 所以给飘字分三条行，挑当前空着的那条，读起来像连击计数。
            float now = Time.unscaledTime;
            int lane = 0;
            float earliest = float.MaxValue;
            for (int i = 0; i < laneFreeAt.Length; i++)
            {
                if (laneFreeAt[i] <= now)
                {
                    lane = i;
                    break;
                }

                if (laneFreeAt[i] < earliest)
                {
                    earliest = laneFreeAt[i];
                    lane = i;
                }
            }

            laneFreeAt[lane] = now + life * 0.8f;

            // 后来的往下排，不往上。
            // 飘字本身一直在上升，如果后出现的排在更高处，先出现的那条一定会追上来撞进它的位置
            // （0.3 秒就能升 90 像素，比任何行间距都大）。往下排则永远越离越远。
            var origin = at - new Vector2(0f, lane * 74f);

            var rt = Ui.Node("Float", Root);
            Ui.Fixed(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), origin, box);
            rt.localScale = Vector3.zero;

            // 影子替身代替 TMP outline：outline 需要每个实例一份 material（几十份材质实例会拖 GC），
            // 一层偏右下的黑色副本同样能把数字从花哨的立绘背景上压出来。
            var shadow = Ui.Label("Shadow", rt, text, size, Theme.WithAlpha(Color.black, 0.6f), TextAlignmentOptions.Center);
            shadow.margin = new Vector4(4f, 5f, 0f, 0f);

            var main = Ui.Label("Main", rt, text, size, color, TextAlignmentOptions.Center);

            // 每条再错开 90ms 出场，避免同一帧冒出三四个数字
            float spawnAt = Mathf.Max(now, nextFloatAt);
            nextFloatAt = spawnAt + 0.09f;

            floats.Add(new Floating
            {
                rt = rt,
                main = main,
                shadow = shadow,
                tint = color,
                origin = origin,
                spawnAt = spawnAt,
                bornAt = now,
                live = false,
                rise = rise,
                sway = Random.Range(-34f, 34f),
                tilt = Random.Range(-9f, 9f),
                life = life,
            });
        }

        /// <summary>命中反馈：被击者立绘压扁一下弹回。按基础缩放乘系数，玩家立绘的镜像不会丢。</summary>
        private void HitPunch(bool onEnemy, float amp)
        {
            RectTransform rt = onEnemy
                ? (enemyPortrait != null ? enemyPortrait.rectTransform : null)
                : (playerPortrait != null ? playerPortrait.rectTransform : null);
            if (rt == null)
            {
                return;
            }

            hitPunches.Add(new PortraitPunch
            {
                rt = rt,
                baseScale = onEnemy ? enemyBaseScale : playerBaseScale,
                bornAt = Time.unscaledTime,
                amp = amp,
            });
        }

        private void Flash(bool onEnemy)
        {
            if (onEnemy && enemyHitFlash != null)
            {
                enemyHitFlash.color = Theme.WithAlpha(Color.white, 0.7f);
            }
        }

        #region 立绘动效

        /// <summary>
        /// 待机呼吸：缩放与上下浮动都按 sin 事件驱动，两位错开相位，
        /// 场上才不会像两块贴图在同步打拍子。幅度刻意压小——呼吸是氛围，
        /// 抢了受击挤压与突进的戏就变成噪声了。死亡演出接管后立即停写。
        /// </summary>
        private void TickBreathing()
        {
            float t = Time.unscaledTime;

            if (playerPortrait != null && !playerDeathAnimating)
            {
                float breathe = 1f + Mathf.Sin(t * 2.1f) * 0.016f;
                playerPortrait.rectTransform.localScale = new Vector3(
                    playerBaseScale.x * breathe,
                    playerBaseScale.y * (1f + Mathf.Sin(t * 2.1f) * 0.02f),
                    playerBaseScale.z);
                if (!HasAct(playerPortrait.rectTransform))
                {
                    playerPortrait.rectTransform.anchoredPosition = playerBasePos +
                        new Vector2(0f, Mathf.Sin(t * 2.1f) * 3.5f);
                }
            }

            if (enemyPortrait != null && !enemyDeathAnimating)
            {
                float breathe = 1f + Mathf.Sin(t * 2.3f + 1.7f) * 0.016f;
                enemyPortrait.rectTransform.localScale = new Vector3(
                    enemyBaseScale.x * breathe,
                    enemyBaseScale.y * (1f + Mathf.Sin(t * 2.3f + 1.7f) * 0.02f),
                    enemyBaseScale.z);
                if (!HasAct(enemyPortrait.rectTransform))
                {
                    enemyPortrait.rectTransform.anchoredPosition = enemyBasePos +
                        new Vector2(0f, Mathf.Sin(t * 2.3f + 1.7f) * 3.5f);
                }
            }
        }

        /// <summary>该立绘有没有正在路上的一次性动作（有则呼吸不写位置，避免打架）。</summary>
        private bool HasAct(RectTransform rt)
        {
            if (rt == null)
            {
                return false;
            }

            for (int i = 0; i < portraitActs.Count; i++)
            {
                if (portraitActs[i].rt == rt)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>突进：攻击者朝目标方向探身再收回来。0.36 秒一轮，不阻塞结算。</summary>
        private void StartLunge(bool playerActing)
        {
            var rt = playerActing
                ? (playerPortrait != null ? playerPortrait.rectTransform : null)
                : (enemyPortrait != null ? enemyPortrait.rectTransform : null);
            if (rt == null)
            {
                return;
            }

            portraitActs.Add(new PortraitAct
            {
                rt = rt,
                basePos = playerActing ? playerBasePos : enemyBasePos,
                bornAt = Time.unscaledTime,
                dur = 0.36f,
                amp = playerActing ? 58f : -58f,
                vertical = false,
                dir = 1,
            });
        }

        /// <summary>施法：轻缓的上浮再落回。回复/护盾/上状态共用，节奏比突进慢半拍。</summary>
        private void StartCast(bool onEnemy)
        {
            var rt = onEnemy
                ? (enemyPortrait != null ? enemyPortrait.rectTransform : null)
                : (playerPortrait != null ? playerPortrait.rectTransform : null);
            if (rt == null)
            {
                return;
            }

            portraitActs.Add(new PortraitAct
            {
                rt = rt,
                basePos = onEnemy ? enemyBasePos : playerBasePos,
                bornAt = Time.unscaledTime,
                dur = 0.5f,
                amp = 14f,
                vertical = true,
                dir = 1,
            });
        }

        private void TickActs()
        {
            float now = Time.unscaledTime;
            for (int i = portraitActs.Count - 1; i >= 0; i--)
            {
                var a = portraitActs[i];
                if (a.rt == null)
                {
                    portraitActs.RemoveAt(i);
                    continue;
                }

                float t = (now - a.bornAt) / a.dur;
                if (t >= 1f)
                {
                    a.rt.anchoredPosition = a.basePos;
                    portraitActs.RemoveAt(i);
                    continue;
                }

                // 出去快（OutQuad 0..0.35）、回来慢——「探身出手」的力道感
                float offset = t < 0.35f
                    ? Easing.OutQuad(t / 0.35f)
                    : 1f - Easing.OutQuad((t - 0.35f) / 0.65f);
                var delta = a.vertical
                    ? new Vector2(0f, a.amp * offset * a.dir)
                    : new Vector2(a.amp * offset * a.dir, 0f);
                a.rt.anchoredPosition = a.basePos + delta;
            }
        }

        /// <summary>
        /// 死亡演出：倒下一方淡出、下沉、微微倾倒。接管该立绘的全部逐帧动画
        /// （呼吸/动作立即停写），播完通过 <paramref name="done"/> 交还结算流程。
        /// </summary>
        private void PlayDeath(bool enemyDied, System.Action done)
        {
            var rt = enemyDied
                ? (enemyPortrait != null ? enemyPortrait.rectTransform : null)
                : (playerPortrait != null ? playerPortrait.rectTransform : null);
            if (rt == null)
            {
                done?.Invoke();
                return;
            }

            if (enemyDied)
            {
                enemyDeathAnimating = true;
            }
            else
            {
                playerDeathAnimating = true;
            }

            Tween.Kill(rt);
            portraitActs.RemoveAll(a => a.rt == rt);
            var img = rt.GetComponent<Image>();

            Vector2 from = rt.anchoredPosition;
            Vector3 fromScale = rt.localScale;
            Color fromColor = img != null ? img.color : Color.white;

            // 先顿 0.15 秒：死亡要有「反应时间」，淡出立刻开始反而像切屏
            Tween.To(0.75f, k =>
            {
                if (rt == null)
                {
                    return;
                }

                rt.anchoredPosition = from + new Vector2(0f, -44f * k);
                rt.localScale = Vector3.LerpUnclamped(fromScale,
                    new Vector3(fromScale.x * 0.82f, fromScale.y * 0.86f, fromScale.z), k);
                if (img != null)
                {
                    var c = Color.LerpUnclamped(fromColor, new Color(fromColor.r, fromColor.g, fromColor.b, 0.12f), k);
                    img.color = c;
                }

                rt.localRotation = Quaternion.Euler(0f, 0f, (enemyDied ? -7f : 7f) * k);
            }, Easing.OutQuad, done, 0.15f);
        }

        #endregion

        /// <summary>战报只在有事时短暂出现（胶囊下方一行），不占常驻版面。</summary>
        private void UpdateLog(string line)
        {
            if (string.IsNullOrEmpty(line) || banner == null)
            {
                return;
            }

            banner.text = line;
            banner.color = Theme.WithAlpha(Theme.TextDim, 0.95f);
            bannerUntil = Time.unscaledTime + 1.5f;
        }

        private void TickBanner()
        {
            if (banner == null || banner.color.a <= 0.01f)
            {
                return;
            }

            float left = bannerUntil - Time.unscaledTime;
            if (left <= 0f)
            {
                var gone = banner.color;
                gone.a = Mathf.Max(0f, gone.a - 0.06f);
                banner.color = gone;
            }
            else if (left < 0.35f)
            {
                var c = banner.color;
                c.a = 0.95f * (left / 0.35f);
                banner.color = c;
            }
        }

        private void TickFloats(float dt)
        {
            float now = Time.unscaledTime;

            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i];
                if (f.rt == null || f.main == null)
                {
                    floats.RemoveAt(i);
                    continue;
                }

                // 排队中的先隐身等自己的出场时刻
                if (!f.live)
                {
                    if (now < f.spawnAt)
                    {
                        continue;
                    }

                    f.live = true;
                    f.bornAt = now;
                }

                float t = (now - f.bornAt) / f.life;
                if (t >= 1f)
                {
                    Object.Destroy(f.rt.gameObject);
                    floats.RemoveAt(i);
                    continue;
                }

                // 弹入分两段：0.35 倍炸到 1.3 倍（过冲），再落回 1 倍。
                // 单段 OutBack 的过冲在 40 号字上基本看不出来，必须显式做这两段。
                float s;
                if (t < 0.14f)
                {
                    s = Mathf.LerpUnclamped(0.35f, 1.3f, Easing.OutQuad(t / 0.14f));
                }
                else if (t < 0.3f)
                {
                    s = Mathf.LerpUnclamped(1.3f, 1f, Easing.OutQuad((t - 0.14f) / 0.16f));
                }
                else
                {
                    s = 1f;
                }

                // 上升前快后慢（强缓出），停在高处淡出；横向给一点正弦摆动，
                // 避免连续几条数字走同一条竖线。旋转从随机倾斜回正，带一点"甩上去"的力道。
                float up = 1f - Mathf.Pow(1f - t, 2.6f);
                float side = f.sway * Mathf.Sin(Mathf.Min(1f, t * 1.25f) * Mathf.PI);
                f.rt.anchoredPosition = f.origin + new Vector2(side, f.rise * up);
                f.rt.localScale = Vector3.one * s;
                f.rt.localRotation = Quaternion.Euler(0f, 0f, f.tilt * (1f - up));

                // 出场瞬间偏白（受击闪光感），16% 时落回该事件的主题色
                float settle = Mathf.Clamp01(t / 0.16f);
                float alpha = t < 0.6f ? 1f : Mathf.Clamp01(1f - (t - 0.6f) / 0.4f);
                f.main.color = Theme.WithAlpha(Color.Lerp(Color.white, f.tint, settle), alpha);
                f.shadow.color = Theme.WithAlpha(Color.black, 0.6f * alpha);

                floats[i] = f;   // struct 是值类型，live / bornAt 不写回就会被每帧重置
            }

            for (int i = hitPunches.Count - 1; i >= 0; i--)
            {
                var p = hitPunches[i];
                if (p.rt == null)
                {
                    hitPunches.RemoveAt(i);
                    continue;
                }

                float t = (now - p.bornAt) / 0.26f;
                if (t >= 1f)
                {
                    p.rt.localScale = p.baseScale;
                    hitPunches.RemoveAt(i);
                    continue;
                }

                float k = 1f - p.amp * Mathf.Sin(t * Mathf.PI);
                p.rt.localScale = new Vector3(p.baseScale.x * k, p.baseScale.y * k, p.baseScale.z);
                hitPunches[i] = p;
            }

            if (enemyHitFlash != null && enemyHitFlash.color.a > 0.01f)
            {
                var c = enemyHitFlash.color;
                c.a = Mathf.Max(0f, c.a - dt * 3.2f);
                enemyHitFlash.color = c;
            }
        }

        #endregion

        public override void Tick(float deltaTime)
        {
            if (startDelay > 0f)
            {
                startDelay -= deltaTime;
                if (startDelay > 0f)
                {
                    return;
                }

                GameApp.I.Audio.PlayMusic("battle1");
                DrainEvents();
                RefreshAll();
                GameApp.I.RunSelfDamage = 0;
            }

            TickBreathing();
            TickActs();
            TickFloats(deltaTime);
            TickBanner();
            TickDropZoneHint();
            TickSummon(deltaTime);

            if (settlePending)
            {
                settleTimer -= deltaTime;
                if (settleTimer <= 0f)
                {
                    settlePending = false;
                    if (!busy && session.Phase == BattlePhase.PlayerTurn && !session.Finished)
                    {
                        OnEndTurnClicked();
                    }
                }
            }
        }

        /// <summary>轻点提示出来的出牌区，1.8 秒没人用就自己收回去，免得挡住牌桌。</summary>
        private void TickDropZoneHint()
        {
            // 教程的出牌区是常驻教学锚点，不参与 1.8 秒自动收起。
            if (lesson != null)
            {
                return;
            }

            if (dragView != null || dropZone == null || !dropZone.gameObject.activeSelf)
            {
                return;
            }

            if (zoneShownAt > 0f && Time.unscaledTime - zoneShownAt > 1.8f)
            {
                zoneShownAt = 0f;
                HideDropZone();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public BattleSession DebugSession { get { return session; } }

        public void DebugRefresh()
        {
            DrainEvents();
            RefreshAll();
        }

        public void DebugSetEnergy(int amount)
        {
            session.Player.Energy = amount;
            DebugRefresh();
        }
#endif
    }
}
