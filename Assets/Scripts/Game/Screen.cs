using UnityEngine;

namespace Slime.Game
{
    /// <summary>屏幕基类。每个屏幕自我构建，不依赖任何场景预制体。</summary>
    public abstract class Screen
    {
        /// <summary>
        /// 屏幕四边的安全内边距。所有屏共用同一套数值，别在单个屏里另写一套。
        /// 40 是「元素到屏幕边缘」的绝对下限；真机刘海与手势条再叠一层（见 Attach 里的 safeArea）。
        /// </summary>
        protected const float EdgeMargin = 48f;

        public RectTransform Root { get; private set; }

        /// <summary>
        /// 本屏的场景背景图 key（Art/Bg 下）。null = 默认主城背景。
        /// 由 GameApp 在 Push/Pop/PopTo 时统一应用，屏幕自己不用管切换时机。
        /// </summary>
        public virtual string BgKey { get { return null; } }

        protected GameApp App { get { return GameApp.I; } }

        public void Attach(RectTransform parent)
        {
            Root = Ui.Node(GetType().Name, parent);

            // 安全区必须在建任何子节点之前套上：之后所有 Fixed/Stretch 都是相对 Root 的，
            // 先套安全区等于给整屏留出了刘海与手势条的位置，子节点无需各自处理。
            Ui.ApplySafeArea(Root, 1920f, 1080f);

            Build();
        }

        protected abstract void Build();

        public virtual void Tick(float deltaTime)
        {
        }

        public virtual void SetVisible(bool visible)
        {
            if (Root != null)
            {
                Root.gameObject.SetActive(visible);
            }
        }

        public void Destroy()
        {
            OnDestroyed();
            if (Root != null)
            {
                Object.Destroy(Root.gameObject);
                Root = null;
            }
        }

        protected virtual void OnDestroyed()
        {
        }
    }
}
