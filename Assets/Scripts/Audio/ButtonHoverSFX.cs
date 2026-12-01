using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlimePuzzle.UI
{
    /// <summary>
    /// UI 按钮悬停效果（放大 + 音效）。
    ///
    /// 【使用方法 —— 每个 UI 类（面板）底下各装一个】
    /// 1. 在某个面板（如 MainMenuPanel）下新建空物体
    ///    "ButtonHoverSFX"。
    /// 2. 在该空物体上：
    ///    - 挂本脚本 ButtonHoverSFX；
    ///    - 加一个 AudioSource 组件
    ///      （PlayOnAwake 关掉，不需要 Loop）；
    ///    - 把悬停音效拖入 hoverClip。
    /// 3. 本脚本会自动找到该面板下所有 Button，
    ///    给它们挂上悬停监听。
    /// 4. hoverClip 为空时只放大、不播放音效；
    ///    AudioSource 为空时只放大、不播放音效。
    ///
    /// 实现方式说明：
    /// 没有使用 Unity 自带的 EventTrigger（可视化配置繁琐、
    /// 每个按钮要单独拖），而是在代码里给每个 Button
    /// 添加一个内部组件 UIButtonHoverHandler，
    /// 由它实现 IPointerEnterHandler / IPointerExitHandler 接口。
    /// </summary>
    public class ButtonHoverSFX : MonoBehaviour
    {
        [Header("悬停音效（可为空）")]

        [Tooltip("鼠标移入按钮时播放的音效。不填则不播放。")]
        [SerializeField] private AudioClip hoverClip;

        [Header("放大设置")]

        [Tooltip("悬停时按钮放大的倍率，例如 1.1 表示放大 10%。")]
        [SerializeField] private float hoverScaleMultiplier = 1.1f;

        [Tooltip("缩放动画时长（秒）。")]
        [SerializeField] private float scaleDuration = 0.1f;

        // 本面板自带的 AudioSource（如果没有就不播放音效）。
        private AudioSource audioSource;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        private void Start()
        {
            // 自动给本面板下所有按钮装上悬停处理器。
            WireUpButtons();
        }

        // ------------------------------------------------------------
        // 给子物体中所有 Button 挂载悬停处理器
        // ------------------------------------------------------------

        private void WireUpButtons()
        {
            // GetComponentsInChildren<Button>(true)：
            // true 表示连隐藏状态的按钮一起找出来，
            // 防止面板初始隐藏时漏掉。
            Button[] buttons =
                GetComponentsInChildren<Button>(true);

            foreach (Button button in buttons)
            {
                if (button == null)
                {
                    continue;
                }

                // 防止重复挂载（例如面板反复开关不会重复加）。
                if (button.GetComponent<UIButtonHoverHandler>() != null)
                {
                    continue;
                }

                UIButtonHoverHandler handler =
                    button.gameObject.AddComponent<UIButtonHoverHandler>();

                handler.Initialize(this);
            }
        }

        // ------------------------------------------------------------
        // 供 UIButtonHoverHandler 回调的方法
        // ------------------------------------------------------------

        /// <summary>鼠标移入按钮时调用。</summary>
        public void OnButtonHoverEnter(RectTransform buttonRect)
        {
            // 1. 播放悬停音效。
            //
            //    PlayOneShot 适合这类短音效：
            //    快速连续移过多个按钮时，新的播放
            //    会叠加在旧的上面，不会被截断。
            //
            //    没有配置音效或播放器时静默跳过 —— 对应需求
            //    "如果没有音效就不播放"。
            if (audioSource != null && hoverClip != null)
            {
                audioSource.PlayOneShot(hoverClip);
            }

            // 2. 放大动画。
            StopScaleCoroutine(buttonRect);
            StartCoroutine(ScaleRoutine(
                buttonRect,
                buttonRect.localScale,
                Vector3.one * hoverScaleMultiplier));
        }

        /// <summary>鼠标移出按钮时调用。</summary>
        public void OnButtonHoverExit(RectTransform buttonRect)
        {
            StopScaleCoroutine(buttonRect);
            StartCoroutine(ScaleRoutine(
                buttonRect,
                buttonRect.localScale,
                Vector3.one));
        }

        // ------------------------------------------------------------
        // 缩放协程：用 Lerp 平滑过渡，避免突兀的跳变
        // ------------------------------------------------------------

        private IEnumerator ScaleRoutine(
            RectTransform target,
            Vector3 from,
            Vector3 to)
        {
            float timer = 0f;

            // duration 为 0 时直接设为目标值，防止除零。
            float duration = Mathf.Max(0.0001f, scaleDuration);

            while (timer < duration)
            {
                timer += Time.unscaledDeltaTime;

                // 注意用 unscaledDeltaTime：
                // 暂停菜单（timeScale = 0）里按钮仍然要能缩放。
                float t = Mathf.Clamp01(timer / duration);

                // SmoothStep 让放大先快后慢，手感更柔和。
                float eased = Mathf.SmoothStep(0f, 1f, t);

                if (target == null)
                {
                    yield break;
                }

                target.localScale = Vector3.Lerp(from, to, eased);

                yield return null;
            }

            if (target != null)
            {
                target.localScale = to;
            }
        }

        // 管理进行中的缩放协程，避免同一按钮叠多个动画。
        private readonly System.Collections.Generic.Dictionary
            <RectTransform, Coroutine> activeRoutines =
            new System.Collections.Generic.Dictionary
            <RectTransform, Coroutine>();

        private void StopScaleCoroutine(RectTransform target)
        {
            if (target == null)
            {
                return;
            }

            if (activeRoutines.TryGetValue(target, out Coroutine routine) &&
                routine != null)
            {
                StopCoroutine(routine);
            }
        }

        // ------------------------------------------------------------
        // 内部组件：真正挂在每个按钮上的悬停监听
        // ------------------------------------------------------------

        /// <summary>
        /// 挂在每个 Button 上的小型处理器。
        /// 实现 UGUI 的指针进入 / 离开接口。
        /// </summary>
        private class UIButtonHoverHandler :
            MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            private ButtonHoverSFX owner;

            public void Initialize(ButtonHoverSFX owner)
            {
                this.owner = owner;
            }

            public void OnPointerEnter(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnButtonHoverEnter(
                        (RectTransform)transform);
                }
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (owner != null)
                {
                    owner.OnButtonHoverExit(
                        (RectTransform)transform);
                }
            }
        }
    }
}