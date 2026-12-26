using System;
using System.Collections.Generic;
using Slime.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slime.Game
{
    /// <summary>应用根。构建画布与分层，持有服务与流程状态，管理屏幕栈。</summary>
    public sealed class GameApp : MonoBehaviour
    {
        public static GameApp I { get; private set; }

        public TapService Tap { get; private set; }
        public AudioService Audio { get; private set; }
        public RunDirector Director { get; private set; }
        public CardDatabase Cards { get; private set; }
        public AchievementDatabase Achievements { get; private set; }
        public MetaState Meta { get; private set; }
        public SaveData Save { get; private set; }
        /// <summary>本局累计自伤，用于"受着"成就。</summary>
        public int RunSelfDamage { get; set; }

        public RectTransform Root { get; private set; }
        public RectTransform BackgroundLayer { get; private set; }
        public RectTransform ScreenLayer { get; private set; }
        public RectTransform OverlayLayer { get; private set; }
        public RectTransform FadeLayer { get; private set; }

        private readonly List<Screen> stack = new List<Screen>();
        private readonly List<ToastEntry> toasts = new List<ToastEntry>();
        private Canvas canvas;
        private Image fadeImage;
        private Image bgArtImage;
        private Image bgShadeTop;
        private Image bgGlow;
        private Image toastBox;
        private TextMeshProUGUI toastLabel;

        private struct ToastEntry
        {
            public float bornAt;
            public TextMeshProUGUI label;
            public Image box;
        }

        public Screen Current
        {
            get { return stack.Count > 0 ? stack[stack.Count - 1] : null; }
        }

        public int Depth { get { return stack.Count; } }

        private void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }

            I = this;
            Application.targetFrameRate = 60;

            BuildCamera();
            BuildEventSystem();
            BuildCanvas();
            BuildServices();
        }

        private void Start()
        {
            Push(new BootScreen());
        }

        private Vector2 lastCanvasSize;

        private void Update()
        {
            if (Root != null && bgArtImage != null && Root.rect.size != lastCanvasSize)
            {
                lastCanvasSize = Root.rect.size;
                FitBackground(bgArtImage.sprite);
            }

            float dt = Time.deltaTime;
            if (Current != null)
            {
                Current.Tick(dt);
            }

            TickToasts();
        }

        private void OnDestroy()
        {
            if (Tap != null)
            {
                Tap.Shutdown();
            }

            if (I == this)
            {
                I = null;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                PersistMeta();
            }
        }

        private void OnApplicationQuit()
        {
            PersistMeta();
        }

        #region 初始化

        private void BuildCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera));
                go.tag = "MainCamera";
                cam = go.GetComponent<Camera>();
            }

            // 场景里只有 GameApp 一个对象，相机与音频监听者都在运行时补齐。
            // 缺少 AudioListener 时 Unity 会持续刷 "There are no audio listeners in the scene"，
            // 且所有 AudioSource 都听不见——这里跟着相机一起建。
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.BgDeep;
        }

        private void BuildEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));

            // 工程使用新输入系统：用反射挂载对应模块，避免硬依赖与旧模块报错。
            var moduleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (moduleType != null)
            {
                go.AddComponent(moduleType);
            }
            else
            {
                go.AddComponent<StandaloneInputModule>();
            }
        }

        private void BuildCanvas()
        {
            var go = new GameObject("UICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // Expand：保证逻辑宽 ≥1920、逻辑高 ≥1080，任何屏幕比例都不缩小画布。
            // 宽于 16:9 的手机（20:9 等）逻辑高恒为 1080，多出的宽度由右锚元素贴右、居中元素居中吸收；
            // 不会像 MatchWidthOrHeight(0.5) 那样把逻辑高压到 966 导致底部按钮与列表重叠。
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            Root = (RectTransform)go.transform;

            BackgroundLayer = Ui.Node("Background", Root);
            ScreenLayer = Ui.Node("Screens", Root);
            OverlayLayer = Ui.Node("Overlays", Root);
            FadeLayer = Ui.Node("Fade", Root);

            var bg = Ui.Solid("BgFill", BackgroundLayer, Theme.BgDeep);
            bg.raycastTarget = false;

            // 真·背景图（月夜城堡剪影）。原图 1440×645（2.23:1），屏幕是 16:9（1.78:1）。
            // 直接 Stretch 铺满会把纵向拉伸 1.67 倍、横向 1.33 倍，月亮从正圆变成椭圆。
            // 改为「按高度等比放大、横向溢出」，裁掉两侧多余的空白，形状才不走样。
            Sprite bgArt = ArtLib.BgMain;
            if (bgArt != null)
            {
                bgArtImage = Ui.Panel("BgArt", BackgroundLayer, bgArt, new Color(0.86f, 0.9f, 0.92f, 1f));
                bgArtImage.raycastTarget = false;
                FitBackground(bgArt);

                // 顶部压暗必须是一条竖直渐变，不能再用径向 Glow：径向光只会把正中间压暗，
                // 两边照样亮着。月亮本身已从 bg_main 原图补掉（backup/2026-11-21/）。
                bgShadeTop = Ui.Panel("BgShadeTop", BackgroundLayer,
                    SpriteForge.Scrim(32, 256, Theme.BgDeep, 0.92f, 0f), Color.white);
                bgShadeTop.raycastTarget = false;
                var topRt = bgShadeTop.rectTransform;
                topRt.anchorMin = new Vector2(0f, 1f);
                topRt.anchorMax = new Vector2(1f, 1f);
                topRt.pivot = new Vector2(0.5f, 1f);
                topRt.offsetMin = new Vector2(0f, -360f);
                topRt.offsetMax = Vector2.zero;

                var shadeBottom = Ui.Panel("BgShadeBottom", BackgroundLayer, SpriteForge.Glow(64, Theme.BgDeep), Theme.WithAlpha(Color.white, 0.75f));
                shadeBottom.raycastTarget = false;
                var bottomRt = shadeBottom.rectTransform;
                bottomRt.anchorMin = new Vector2(0f, 0f);
                bottomRt.anchorMax = new Vector2(1f, 0f);
                bottomRt.pivot = new Vector2(0.5f, 0f);
                bottomRt.offsetMin = new Vector2(0f, 140f);
                bottomRt.offsetMax = new Vector2(0f, 780f);
            }

            // 氛围补光：一团斜向柔光，让剪影夜景不至于死板。
            // 尺寸必须是横向拉长的椭圆——正圆放在 16:9 屏幕上只会露出一个边缘清晰的圆盘，
            // 看起来像贴了张圆形贴纸，而不是打在背景上的光。
            bgGlow = Ui.Panel("GlowA", BackgroundLayer,
                SpriteForge.Glow(256, Theme.Accent), Theme.WithAlpha(Color.white, 0.10f));
            Ui.Fixed(bgGlow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(240f, -40f), new Vector2(2200f, 1500f));

            var vignette = Ui.Panel("Vignette", BackgroundLayer, SpriteForge.Vignette(512, Theme.BgDeep), Color.white);
            vignette.raycastTarget = false;
            Ui.Stretch(vignette.rectTransform, 0f, 0f, 0f, 0f);

            fadeImage = Ui.Solid("FadeFill", FadeLayer, Theme.WithAlpha(Theme.BgDeep, 0f));
            fadeImage.raycastTarget = false;

            toastBox = Ui.Flat("ToastBox", OverlayLayer,
                Theme.WithAlpha(Theme.Ink, 0.94f), Theme.WithAlpha(Theme.Paper, 0.20f), 1);
            Ui.Fixed(toastBox.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(760f, 58f));

            var toastMark = Ui.Solid("ToastMark", toastBox.transform, Theme.Accent);
            toastMark.raycastTarget = false;
            toastMark.rectTransform.anchorMin = new Vector2(0f, 0f);
            toastMark.rectTransform.anchorMax = new Vector2(0f, 1f);
            toastMark.rectTransform.offsetMin = new Vector2(0f, 0f);
            toastMark.rectTransform.offsetMax = new Vector2(5f, 0f);

            toastLabel = Ui.Label("Toast", toastBox.transform, string.Empty, Theme.H4, Theme.Paper, TextAlignmentOptions.Center);
            Ui.Stretch(toastLabel.rectTransform, 24f, 6f, 22f, 6f);
            toastBox.gameObject.SetActive(false);
        }

        /// <summary>按当前 sprite 宽高比 cover 铺满画布实际尺寸：短边铺满、长边溢出，超宽屏两侧不露黑边。</summary>
        private void FitBackground(Sprite s)
        {
            if (s == null || bgArtImage == null)
            {
                return;
            }

            // cover 铺满当前画布实际尺寸：超宽屏逻辑宽可能是 2400，写死 1920 会在两侧露出黑边。
            float rw = Mathf.Max(Root != null ? Root.rect.width : 1920f, 1920f);
            float rh = Mathf.Max(Root != null ? Root.rect.height : 1080f, 1080f);
            float aspect = s.rect.width / s.rect.height;
            float w = rh * aspect;
            float h = rh;
            if (w < rw)
            {
                w = rw;
                h = rw / aspect;
            }

            Ui.Fixed(bgArtImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(w, h));
        }

        /// <summary>
        /// 切换场景背景：key 为 null 回默认主城背景，key 对应 Art/Bg 下图名，缺图自动回退。
        /// 叠加色与顶部压暗强度跟屏走（Screen.BgTint / BgShadeScale），默认值让夜景退到文字后面。
        /// </summary>
        public void SetBackground(Screen screen)
        {
            if (bgArtImage == null)
            {
                return;
            }

            string key = screen == null ? null : screen.BgKey;
            Sprite s = key == null ? ArtLib.BgMain : ArtLib.Bg(key);
            if (s == null)
            {
                s = ArtLib.BgMain;
            }

            Color tint = screen == null ? new Color(0.86f, 0.9f, 0.92f, 1f) : screen.BgTint;
            bgArtImage.color = tint;
            if (bgShadeTop != null)
            {
                Color c = bgShadeTop.color;
                c.a = screen == null ? 1f : screen.BgShadeScale;
                bgShadeTop.color = c;
            }

            if (bgGlow != null)
            {
                bgGlow.color = screen == null ? Theme.WithAlpha(Theme.Accent, 0.10f) : screen.BgGlow;
            }

            if (s == null || bgArtImage.sprite == s)
            {
                return;
            }

            bgArtImage.sprite = s;
            FitBackground(s);
        }

        private void BuildServices()
        {
            Tween.Init(gameObject);
            Save = SaveService.Current;
            Meta = SaveService.ToMeta(Save);
            Cards = ContentService.LoadCards();
            PruneDiscoveries();
            // 角色分析要知道整个卡池里有哪些兑现手段，才能判断「这张攒层牌值不值得拿」
            CardRoles.PoolSource = Cards;
            Achievements = ContentService.LoadAchievements();
            Audio = new AudioService(gameObject);
            Tap = new TapService();

            Director = new RunDirector(Cards, Achievements, Meta, Environment.TickCount);
            Director.EnsureRun();
        }

        /// <summary>
        /// 清掉存档里指向「已不在当前卡池 / 怪物表」的图鉴记录。
        ///
        /// 图鉴进度是直接数集合元素个数，而集合只增不减：
        /// 卡池或怪物表换过几轮后，旧 id 会一直堆在里面，界面于是显示成
        /// 「155 / 144」——进度比总数还多。载入后按当前数据过一遍即可。
        /// </summary>
        private void PruneDiscoveries()
        {
            if (Meta == null)
            {
                return;
            }

            bool dirty = false;
            if (Cards != null && Meta.DiscoveredCards.Count > 0)
            {
                var alive = new HashSet<int>();
                var all = Cards.All;
                for (int i = 0; i < all.Count; i++)
                {
                    alive.Add(all[i].Id);
                }

                int removed = Meta.DiscoveredCards.RemoveWhere(id => !alive.Contains(id));
                if (removed > 0)
                {
                    dirty = true;
                    Debug.Log("图鉴清理：移除 " + removed + " 条已不在卡池的卡牌记录");
                }
            }

            if (Meta.DiscoveredEnemies.Count > 0)
            {
                var aliveEnemies = new HashSet<string>();
                var enemies = EnemyRoster.All;
                for (int i = 0; i < enemies.Count; i++)
                {
                    aliveEnemies.Add(enemies[i].Id);
                }

                int removed = Meta.DiscoveredEnemies.RemoveWhere(id => !aliveEnemies.Contains(id));
                if (removed > 0)
                {
                    dirty = true;
                    Debug.Log("图鉴清理：移除 " + removed + " 条已不在怪物表的敌人记录");
                }
            }

            if (dirty)
            {
                PersistMeta();
            }
        }

        #endregion

        #region 屏幕栈

        public void Push(Screen screen)
        {
            if (screen == null)
            {
                return;
            }

            if (Current != null)
            {
                Current.SetVisible(false);
            }

            stack.Add(screen);
            screen.Attach(ScreenLayer);
            screen.SetVisible(true);
            SetBackground(screen);
        }

        public void Pop()
        {
            if (stack.Count == 0)
            {
                return;
            }

            var top = stack[stack.Count - 1];
            stack.RemoveAt(stack.Count - 1);
            top.Destroy();

            if (Current != null)
            {
                Current.SetVisible(true);
                SetBackground(Current);
            }
        }

        /// <summary>只替换栈顶屏，保留下层屏幕；从新屏返回时仍能回到原入口。</summary>
        public void ReplaceTop(Screen screen)
        {
            if (screen == null)
            {
                return;
            }

            if (stack.Count > 0)
            {
                var top = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                top.Destroy();
            }

            Push(screen);
        }

        public void Replace(Screen screen)
        {
            while (stack.Count > 0)
            {
                var top = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                top.Destroy();
            }

            Push(screen);
        }

        public void PopTo<T>() where T : Screen
        {
            while (stack.Count > 1 && !(stack[stack.Count - 1] is T))
            {
                var top = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                top.Destroy();
            }

            if (Current != null)
            {
                Current.SetVisible(true);
                SetBackground(Current);
            }
        }

        /// <summary>
        /// 登录后的统一落点：首次运行先打一场 Gove 的新手教程，完成后把旗标写进存档；
        /// 之后每次启动直接进标题屏。开屏的登录恢复与登录屏都走这里，避免两条链路判断不一致。
        /// </summary>
        public void EnterMain()
        {
            Replace(TutorialLesson.NeedsTutorial(Meta)
                ? (Screen)new BattleScreen(new TutorialLesson())
                : new HomeScreen());
        }

        #endregion

        #region 覆盖层

        /// <summary>
        /// 通用二次确认框。用于不可撤回的操作（放弃本局、清空存档）。
        /// 遮罩会吃掉点击，避免误触到下面的按钮。
        /// </summary>
        public void ShowConfirm(string message, string confirmCaption, string cancelCaption, Action onConfirm)
        {
            var shade = Ui.Solid("ConfirmShade", OverlayLayer, Theme.WithAlpha(Theme.BgDeep, 0.82f), true);
            shade.rectTransform.SetAsLastSibling();

            var panel = Ui.Flat("ConfirmPanel", shade.transform,
                Theme.WithAlpha(Theme.PanelRaised, 0.99f), Theme.WithAlpha(Theme.Paper, 0.16f), 1);
            Ui.Fixed(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 340f));
            Tween.PopIn(panel.rectTransform, 0f, 0.9f);

            // 左上朱红短杠 + 小标，说明这是需要停一下的确认，而不是普通弹层
            var mark = Ui.Solid("ConfirmMark", panel.transform, Theme.Seal);
            mark.raycastTarget = false;
            Ui.Fixed(mark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -54f), new Vector2(72f, 5f));

            var text = Ui.Label("Message", panel.transform, message, Theme.H3,
                Theme.Paper, TextAlignmentOptions.TopLeft);
            text.textWrappingMode = TextWrappingModes.Normal;
            Ui.Fixed(text.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -84f), new Vector2(740f, 124f));

            var close = new Action(() => UnityEngine.Object.Destroy(shade.gameObject));

            var cancel = Ui.GhostButton("Cancel", panel.transform, cancelCaption, Theme.Body, () =>
            {
                Audio.PlaySfx("ui_back");
                close();
            });
            Ui.Fixed(cancel.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-320f, 40f), new Vector2(240f, 64f));

            var confirm = Ui.TextButton("Confirm", panel.transform, confirmCaption, Theme.Body,
                Theme.Seal, Theme.Paper, () =>
                {
                    Audio.PlaySfx("ui_click");
                    close();
                    if (onConfirm != null)
                    {
                        onConfirm();
                    }
                });
            Ui.Fixed(confirm.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-56f, 40f), new Vector2(240f, 64f));
        }

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            toastLabel.text = message;
            toastBox.gameObject.SetActive(true);
            toastLabel.gameObject.SetActive(true);
            toastLabel.color = Theme.Paper;
            toastBox.color = Color.white;

            toasts.Clear();
            toasts.Add(new ToastEntry { bornAt = Time.unscaledTime, label = toastLabel, box = toastBox });
        }

        private void TickToasts()
        {
            if (toasts.Count == 0)
            {
                return;
            }

            float age = Time.unscaledTime - toasts[0].bornAt;
            if (age > 2.2f)
            {
                toasts[0].label.gameObject.SetActive(false);
                toasts[0].box.gameObject.SetActive(false);
                toasts.Clear();
                return;
            }

            float alpha = age < 1.4f ? 1f : Mathf.Clamp01(1f - (age - 1.4f) / 0.8f);
            var textColor = Theme.Paper;
            textColor.a = alpha;
            toasts[0].label.color = textColor;

            var boxColor = Color.white;
            boxColor.a = alpha;
            toasts[0].box.color = boxColor;
        }

        public void Fade(float from, float to, float duration, Action done)
        {
            StartCoroutine(FadeRoutine(from, to, duration, done));
        }

        /// <summary>屏幕不是 MonoBehaviour，协程统一挂到应用根上跑。</summary>
        public Coroutine Run(System.Collections.IEnumerator routine)
        {
            return routine == null ? null : StartCoroutine(routine);
        }

        public void Stop(Coroutine routine)
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
        }

        private System.Collections.IEnumerator FadeRoutine(float from, float to, float duration, Action done)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                fadeImage.color = Theme.WithAlpha(Theme.BgDeep, Mathf.Lerp(from, to, k));
                yield return null;
            }

            fadeImage.color = Theme.WithAlpha(Theme.BgDeep, to);
            if (done != null)
            {
                done();
            }
        }

        #endregion

        #region 持久化

        public void PersistMeta()
        {
            SaveService.FromMeta(Save, Meta);
            SaveService.Save();
        }

        /// <summary>成就达成后上报 TapTap（本地解锁记录已在 RunDirector 内写进 Meta）。</summary>
        public void ReportAchievement(AchievementDef def)
        {
            if (def == null)
            {
                return;
            }

            Toast("成就达成 · " + def.Name);
            Tap.ReportAchievement(def.Id, def.Threshold);
            PersistMeta();
        }

        /// <summary>结算后刷新一次"可兑换成就"并持久化。</summary>
        public void EvaluateAndFlush()
        {
            Director.CollectNewlyReady();
            PersistMeta();
        }

        #endregion
    }
}
