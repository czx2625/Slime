using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace SlimePuzzle.UI
{
    /// <summary>
    /// 通用 UI 按钮动画脚本。
    ///
    /// 挂载到每一个需要动画效果的 Button 上。
    ///
    /// 实现的接口：
    /// IPointerEnterHandler：鼠标进入按钮。
    /// IPointerExitHandler：鼠标离开按钮。
    /// IPointerDownHandler：鼠标按下按钮。
    /// IPointerUpHandler：鼠标释放按钮。
    ///
    /// 所有缩放动画使用 unscaledDeltaTime，
    /// 因此暂停时 Time.timeScale = 0，
    /// 按钮动画依然能够播放。
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class UIButtonEffect : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        // =========================================================
        // Inspector 参数
        // =========================================================

        [Header("Scale Settings 缩放设置")]

        [Tooltip("鼠标悬停时的缩放倍率。")]
        [SerializeField] private float hoverScale = 1.12f;

        [Tooltip("鼠标按下时的缩放倍率。")]
        [SerializeField] private float clickScale = 0.92f;

        [Tooltip("缩放动画持续时间。")]
        [SerializeField] private float scaleDuration = 0.12f;

        [Header("Click Delay 点击延迟")]

        [Tooltip("点击后等待多少秒再执行 Button.onClick。")]
        [SerializeField] private float clickDelay = 0.3f;

        // =========================================================
        // 内部变量
        // =========================================================

        private Button button;

        private RectTransform rectTransform;

        // 记录按钮初始大小。
        private Vector3 originalScale;

        // 是否正在鼠标悬停。
        private bool isPointerInside;

        // 是否已经按下按钮。
        private bool isPointerDown;

        // 是否正在等待点击延迟。
        private bool isClickLocked;

        // 记录按钮原来的 interactable 状态。
        private bool originalInteractable;

        // 当前缩放协程。
        private Coroutine scaleCoroutine;

        // 当前点击协程。
        private Coroutine clickCoroutine;

        // =========================================================
        // Awake
        // =========================================================

        private void Awake()
        {
            // 获取当前物体上的 Button。
            button = GetComponent<Button>();

            // 获取当前物体的 RectTransform。
            rectTransform = GetComponent<RectTransform>();

            // 保存原始缩放大小。
            originalScale = rectTransform.localScale;

            // 记录按钮原本是否可以点击。
            originalInteractable = button.interactable;
        }

        // =========================================================
        // 鼠标进入按钮
        // =========================================================

        public void OnPointerEnter(PointerEventData eventData)
        {
            isPointerInside = true;

            if (isClickLocked || isPointerDown)
                return;

            // 鼠标悬停时放大。
            AnimateScale(originalScale * hoverScale);
        }

        // =========================================================
        // 鼠标离开按钮
        // =========================================================

        public void OnPointerExit(PointerEventData eventData)
        {
            isPointerInside = false;

            if (isClickLocked || isPointerDown)
                return;

            // 鼠标离开后恢复原始大小。
            AnimateScale(originalScale);
        }

        // =========================================================
        // 鼠标按下按钮
        // =========================================================

        public void OnPointerDown(PointerEventData eventData)
        {
            if (button == null)
                return;

            // 如果正在等待上一次点击，不允许再次触发。
            if (isClickLocked)
                return;

            // 如果按钮原本不可点击，就不执行。
            if (!button.interactable)
                return;

            isPointerDown = true;
            isClickLocked = true;

            // 记录按钮原本是否可以点击。
            originalInteractable = button.interactable;

            // 临时禁用 Button 的自动点击响应。
            // 防止 Unity 在鼠标释放时立即执行 OnClick。
            button.interactable = false;

            // 点击时缩小。
            AnimateScale(originalScale * clickScale);
        }

        // =========================================================
        // 鼠标释放按钮
        // =========================================================

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isPointerDown)
                return;

            isPointerDown = false;

            // 判断鼠标释放时是否仍然位于按钮区域。
            bool releasedInside = RectTransformUtility
                .RectangleContainsScreenPoint(
                    rectTransform,
                    eventData.position,
                    eventData.pressEventCamera
                );

            // 如果在按钮外释放，就取消本次点击。
            if (!releasedInside)
            {
                button.interactable = originalInteractable;
                isClickLocked = false;

                AnimateScale(originalScale);
                return;
            }

            // 开始延迟执行点击事件。
            if (clickCoroutine != null)
                StopCoroutine(clickCoroutine);

            clickCoroutine = StartCoroutine(
                DelayedClick()
            );
        }

        // =========================================================
        // 延迟执行点击事件
        // =========================================================

        private IEnumerator DelayedClick()
        {
            // 使用 WaitForSecondsRealtime。
            // 即使 Time.timeScale = 0，等待时间也会正常流逝。
            yield return new WaitForSecondsRealtime(clickDelay);

            // 恢复按钮原本的可点击状态。
            button.interactable = originalInteractable;

            // 解除点击锁定。
            isClickLocked = false;

            // 根据鼠标当前状态恢复按钮大小。
            if (isPointerInside)
            {
                AnimateScale(originalScale * hoverScale);
            }
            else
            {
                AnimateScale(originalScale);
            }

            // 执行 Button Inspector 中绑定的所有 OnClick 事件。
            // 例如 UIManager.StartNewGame()。
            button.onClick.Invoke();

            clickCoroutine = null;
        }

        // =========================================================
        // 平滑缩放动画
        // =========================================================

        private void AnimateScale(Vector3 targetScale)
        {
            if (scaleCoroutine != null)
                StopCoroutine(scaleCoroutine);

            scaleCoroutine = StartCoroutine(
                ScaleRoutine(targetScale)
            );
        }

        private IEnumerator ScaleRoutine(Vector3 targetScale)
        {
            Vector3 startScale = rectTransform.localScale;

            float timer = 0f;

            while (timer < scaleDuration)
            {
                // 使用不受 Time.timeScale 影响的时间增量。
                timer += Time.unscaledDeltaTime;

                float progress = scaleDuration <= 0f
                    ? 1f
                    : Mathf.Clamp01(timer / scaleDuration);

                // SmoothStep 让缩放变化更加平滑。
                float smoothProgress = Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

                rectTransform.localScale = Vector3.Lerp(
                    startScale,
                    targetScale,
                    smoothProgress
                );

                yield return null;
            }

            // 确保最终大小准确。
            rectTransform.localScale = targetScale;

            scaleCoroutine = null;
        }

        // =========================================================
        // 物体禁用时清理
        // =========================================================

        private void OnDisable()
        {
            // 防止面板关闭时按钮还处于缩小状态。
            if (rectTransform != null)
                rectTransform.localScale = originalScale;

            // 只有在按钮正处于点击锁定状态时才需要恢复。
            if (isClickLocked && button != null)
            {
                button.interactable = originalInteractable;
            }

            if (scaleCoroutine != null)
            {
                StopCoroutine(scaleCoroutine);
                scaleCoroutine = null;
            }

            if (clickCoroutine != null)
            {
                StopCoroutine(clickCoroutine);
                clickCoroutine = null;
            }

            isPointerInside = false;
            isPointerDown = false;
            isClickLocked = false;
        }
    }
}