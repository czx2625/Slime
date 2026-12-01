using System.Collections;
using UnityEngine;
using SlimePuzzle.Element;

namespace SlimePuzzle.Player
{
    public class SlimeVisual : MonoBehaviour
    {

        [Header("图层强制锁定")]
        [Tooltip("强制将该视觉子物体固定在指定的图层顺序")]
        [SerializeField] private int forcedSortingOrder = 10; 

        [Header("Animator 参数名")]
        [SerializeField] private string speedParamName = "Speed";
        [SerializeField] private string groundedParamName = "IsGrounded";
        [SerializeField] private string jumpStartBoolName = "JumpStart";
        [SerializeField] private string jumpBoolName = "Jump";
        [SerializeField] private string yVelocityParamName = "YVelocity";


        [Header("组件引用")]
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        private Rigidbody2D parentRb; // 获取父物体的刚体

        // ==========================================
        // 【新增】常态果冻抖动参数
        // ==========================================
        [Header("果冻常态抖动 Jelly Wobble")]
        [Tooltip("基础抖动频率（越大抖得越快）")]
        public float wobbleFrequency = 4f;
        [Tooltip("静止时的抖动幅度（明显一点）")]
        public float idleWobbleAmount = 0.06f;
        [Tooltip("移动时的抖动幅度（轻微一点）")]
        public float moveWobbleAmount = 0.025f;
        [Tooltip("触发移动状态的速度阈值")]
        public float speedThreshold = 1.5f;

        // ==========================================
        // 内部缩放变量
        // ==========================================
        private Vector3 originalScale;
        private Vector3 actionScaleOffset = Vector3.one; // 记录起跳/落地的瞬间形变
        private Vector3 wobbleScaleOffset = Vector3.one; // 记录常态呼吸/移动抖动

        private Coroutine jellyCoroutine;



        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();

            // 获取父物体（SlimeController所在物体）的 Rigidbody2D 来读取速度
            parentRb = GetComponentInParent<Rigidbody2D>();

            // 记录最原始的干净大小
            originalScale = transform.localScale;

            if (spriteRenderer != null) spriteRenderer.sortingOrder = forcedSortingOrder;


        }

        // ==========================================
        // 🌟 核心：统一在 LateUpdate 处理所有缩放叠加
        // ==========================================
        private void LateUpdate()
        {
            // 1. 计算常态果冻抖动 (使用 Mathf.Sin 产生周期性的挤压拉伸)
            if (parentRb != null)
            {
                if (spriteRenderer != null && spriteRenderer.sortingOrder != forcedSortingOrder)
                {
                    spriteRenderer.sortingOrder = forcedSortingOrder;
                }

                float vx = Mathf.Abs(parentRb.velocity.x);
                float vy = Mathf.Abs(parentRb.velocity.y);

                // 判断是否处于“移动”状态
                bool isMoving = (vx > speedThreshold || vy > speedThreshold);

                // 根据状态选择振幅和频率
                float currentAmount = isMoving ? moveWobbleAmount : idleWobbleAmount;
                float currentFreq = isMoving ? wobbleFrequency * 1.5f : wobbleFrequency;

                // 计算正弦波 (-1 到 1 之间)
                float wave = Mathf.Sin(Time.time * currentFreq) * currentAmount;

                // X轴拉伸时Y轴压扁，Y轴拉伸时X轴压扁，形成果冻感
                wobbleScaleOffset = new Vector3(1f + wave, 1f - wave, 1f);
            }

            // 2. 最终缩放 = 原始大小 * 瞬间动作形变 * 常态抖动
            // 使用 Vector3.Scale 进行逐分量乘法，完美融合不打架
            transform.localScale = Vector3.Scale(originalScale, Vector3.Scale(actionScaleOffset, wobbleScaleOffset));
        }

        // ==========================================
        // 供 SlimeController 调用的方法
        // ==========================================

        public void UpdateAnimatorParams(float horizontalInput, bool isGrounded, float yVelocity)
        {
            if (animator == null) return;

            if (!string.IsNullOrEmpty(speedParamName))
                animator.SetFloat(speedParamName, Mathf.Abs(horizontalInput));

            if (!string.IsNullOrEmpty(groundedParamName))
                animator.SetBool(groundedParamName, isGrounded);

            if (!string.IsNullOrEmpty(yVelocityParamName))
                animator.SetFloat(yVelocityParamName, yVelocity);

            if (Mathf.Abs(horizontalInput) > 0.01f)
                spriteRenderer.flipX = horizontalInput < 0f;
        }

        public void SetJumpBools(bool jumpStart, bool jump)
        {
            if (animator == null) return;
            if (!string.IsNullOrEmpty(jumpStartBoolName)) animator.SetBool(jumpStartBoolName, jumpStart);
            if (!string.IsNullOrEmpty(jumpBoolName)) animator.SetBool(jumpBoolName, jump);
        }

        public void PlayTransformEffect(Color startColor, Color targetColor, float duration, float scaleMultiplier)
        {
         
            if (jellyCoroutine != null) StopCoroutine(jellyCoroutine);
            jellyCoroutine = StartCoroutine(TransformRoutine(startColor, targetColor, duration, scaleMultiplier));
        }

        private IEnumerator TransformRoutine(Color startColor, Color targetColor, float duration, float scaleMultiplier)
        {
            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = duration <= 0f ? 1f : Mathf.Clamp01(timer / duration);

                spriteRenderer.color = Color.Lerp(startColor, targetColor, progress);

                // 用 actionScaleOffset 记录脉冲，不再直接改 localScale
                float pulse = Mathf.Sin(progress * Mathf.PI);
                float targetMultiplier = 1f + pulse * (scaleMultiplier - 1f);
                actionScaleOffset = new Vector3(targetMultiplier, targetMultiplier, 1f);

                yield return null;
            }

            spriteRenderer.color = targetColor;
            actionScaleOffset = Vector3.one;
            jellyCoroutine = null;
        }

        public void PlayJelly(float xScale, float yScale, float duration = 0.25f)
        {
            if (jellyCoroutine != null) StopCoroutine(jellyCoroutine);
            jellyCoroutine = StartCoroutine(JellyRoutine(xScale, yScale, duration));
        }

        private IEnumerator JellyRoutine(float xScale, float yScale, float duration)
        {
            Vector3 startScale = new Vector3(xScale, yScale, 1f);
            actionScaleOffset = startScale;

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                float progress = timer / duration;
                float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

                // 从形变状态恢复为原始 1
                actionScaleOffset = Vector3.Lerp(startScale, Vector3.one, smoothProgress);
                yield return null;
            }

            actionScaleOffset = Vector3.one;
            jellyCoroutine = null;
        }
    }
}