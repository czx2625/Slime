using SlimePuzzle.Audio;
using SlimePuzzle.Checkpoint;
using SlimePuzzle.Element;
using SlimePuzzle.Platform;
using SlimePuzzle.UI;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SlimePuzzle.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(ElementState))]
    public class SlimeController : MonoBehaviour
    {
        [Header("视觉子对象")]
        [SerializeField] private SlimeVisual visual; // 把 Visual 拖进来

        [Header("基础移动参数")]
        [SerializeField] private float baseMoveAcceleration = 30f;
        [SerializeField] private float baseMaxSpeed = 6f;
        [SerializeField] private float baseJumpVelocity = 12f;

        [Header("跳跃参数")]
        [SerializeField] private float jumpDelay = 0.15f;
        [SerializeField] private float jumpBoolHoldTime = 0.2f;
        [SerializeField] private float jumpBufferTime = 0.15f;
        [SerializeField] private float jumpCooldown = 0.1f;

        [Header("基础物理参数")]
        [SerializeField] private float baseGravityScale = 3f;
        [SerializeField] private float baseMass = 1f;
        [SerializeField] private float airGravityScaleMultiplier = 0.6f;

        [Header("元素切换参数")]
        [SerializeField] private float transformDuration = 0.4f;
        [SerializeField] private float transformScaleMultiplier = 1.2f;

        private Rigidbody2D rb;
        private ElementState elementState;

        private float horizontalInput;
        private bool jumpRequested;
        private bool isJumpPreparing;
        private bool isTransforming;
        private float lastTransformTime = -999f;
        private float jumpCooldownTimer = 0f;
        private float jumpBufferTimer;
        private float lastGroundedTime = 0f;

        private HashSet<Collider2D> groundColliders = new HashSet<Collider2D>();
        private HashSet<ElementPlatform> touchingPlatforms = new HashSet<ElementPlatform>();

        private float currentMaxSpeed;
        private float currentAcceleration;

        public bool IsFrozen { get; private set; }
        public int isGroundCount { get; private set; }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            elementState = GetComponent<ElementState>();

            // 如果忘了拖，自动在子物体里找
            if (visual == null) visual = GetComponentInChildren<SlimeVisual>();
        }

        private void OnEnable()
        {
            if (elementState != null) elementState.ElementChanged += OnElementChanged;
        }

        private void Start()
        {
            ApplyElementTraits();
            isGroundCount = GetMaxJumpCount();
            lastGroundedTime = Time.time;
        }

        private void OnDisable()
        {
            if (elementState != null) elementState.ElementChanged -= OnElementChanged;
            StopAllCoroutines();
            if (visual != null) visual.SetJumpBools(false, false);
            if (AudioManager.Instance != null) AudioManager.Instance.StopMoveSound();
        }

        private void Update()
        {
            if (jumpCooldownTimer > 0) jumpCooldownTimer -= Time.deltaTime;
            if (IsFrozen) return;

            if (isTransforming)
            {
                horizontalInput = 0f;
                jumpRequested = false;
                if (AudioManager.Instance != null) AudioManager.Instance.StopMoveSound();
                return;
            }

            // 1. 读取移动
            horizontalInput = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);

            // 2. 读取跳跃
            jumpBufferTimer -= Time.deltaTime;
            if (jumpBufferTimer <= 0f) jumpRequested = false;

            if (!isJumpPreparing && jumpCooldownTimer <= 0f && Input.GetKeyDown(KeyCode.UpArrow))
            {
                jumpRequested = true;
                jumpBufferTimer = jumpBufferTime;
            }

            // 3. 读取变色
            if (Input.GetKeyDown(KeyCode.RightShift) || Input.GetKeyDown(KeyCode.LeftShift))
            {
                TryTransformElement();
            }

            // 4. 驱动视觉表现（把状态传给子物体）
            if (visual != null)
            {
                visual.UpdateAnimatorParams(horizontalInput, IsGrounded(), rb.velocity.y);
            }

            // 5. 音效
            UpdateMoveAudio();

            // 6. 存档点
            if (Input.GetKeyDown(KeyCode.Z) && !IsFrozen && Time.timeScale > 0)
            {
                // 避免和 UI 里的确认按钮冲突，确保没有面板在弹着
                if (UIManager.Instance == null || (!UIManager.Instance.IsPanelOpen))
                {
                    CheckpointManager.Instance.SaveCurrentCheckpoint();
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsFrozen || isTransforming) { jumpRequested = false; return; }
            Move();

            if (jumpRequested && jumpBufferTimer > 0f)
            {
                if (TryJump())
                {
                    jumpRequested = false;
                    jumpBufferTimer = 0f;
                }
            }
            else jumpRequested = false;
        }

        private void Move()
        {
            float targetSpeed = horizontalInput * currentMaxSpeed;
            float newVelocityX = Mathf.MoveTowards(rb.velocity.x, targetSpeed, currentAcceleration * Time.fixedDeltaTime);
            rb.velocity = new Vector2(newVelocityX, rb.velocity.y);
        }

        private bool TryJump()
        {
            if (isJumpPreparing || isGroundCount <= 0) return false;
            isGroundCount = Mathf.Max(0, isGroundCount - 1);
            StartCoroutine(JumpWithAnticipation());
            return true;
        }

        private IEnumerator JumpWithAnticipation()
        {
            isJumpPreparing = true;
            if (visual != null) visual.SetJumpBools(true, false);
            yield return new WaitForSeconds(jumpDelay);

            if (IsFrozen || isTransforming) { isJumpPreparing = false; yield break; }

            rb.velocity = new Vector2(rb.velocity.x, baseJumpVelocity);

            if (visual != null)
            {
                visual.SetJumpBools(false, true);
                visual.PlayJelly(0.7f, 1.3f, 0.3f); // 起跳拉伸
            }

            if (AudioManager.Instance != null) AudioManager.Instance.PlayJumpSound(elementState.CurrentElement);

            yield return new WaitForSeconds(jumpBoolHoldTime);
            if (visual != null) visual.SetJumpBools(false, false);
            isJumpPreparing = false;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            Collider2D otherCollider = collision.collider;
            if (!otherCollider.CompareTag("Ground")) return;

            bool isCollidingFromTop = false;
            float selfBottomY = collision.otherCollider != null ? collision.otherCollider.bounds.min.y : transform.position.y;

            foreach (ContactPoint2D contact in collision.contacts)
            {
                if (contact.normal.y > 0.5f && contact.point.y <= selfBottomY + 0.1f)
                {
                    isCollidingFromTop = true;
                    break;
                }
            }
            if (!isCollidingFromTop) return;

            bool added = groundColliders.Add(otherCollider);
            if (!added) return;

            bool wasInAir = Time.time >= lastGroundedTime + 0.1f;

            if (wasInAir && !isJumpPreparing)
            {
                isGroundCount = GetMaxJumpCount();
                jumpCooldownTimer = jumpCooldown;

                if (visual != null)
                {
                    visual.SetJumpBools(false, false);
                    visual.PlayJelly(1.3f, 0.7f, 0.25f); // 落地压扁
                }

                if (AudioManager.Instance != null) AudioManager.Instance.PlayLandSound(elementState.CurrentElement);
            }

            // 记录平台交互逻辑(略，保持你原来的)
            ElementPlatform platform = otherCollider.GetComponent<ElementPlatform>() ?? otherCollider.GetComponentInParent<ElementPlatform>();
            if (platform != null) touchingPlatforms.Add(platform);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            Collider2D otherCollider = collision.collider;
            if (!otherCollider.CompareTag("Ground")) return;
            groundColliders.Remove(otherCollider);

            ElementPlatform platform = otherCollider.GetComponent<ElementPlatform>() ?? otherCollider.GetComponentInParent<ElementPlatform>();
            if (platform != null)
            {
                bool stillTouching = false;
                foreach (var col in groundColliders)
                {
                    var p = col.GetComponent<ElementPlatform>() ?? col.GetComponentInParent<ElementPlatform>();
                    if (p == platform) { stillTouching = true; break; }
                }
                if (!stillTouching) touchingPlatforms.Remove(platform);
            }
        }

        private void TryTransformElement()
        {
            if (isTransforming || isJumpPreparing || Time.time < lastTransformTime + 0.7f) return;

            foreach (ElementPlatform platform in touchingPlatforms)
            {
                if (platform == null || !platform.isActiveAndEnabled || platform.State == null) continue;

                ElementType oldSlimeElement = elementState.CurrentElement;
                ElementType oldPlatformElement = platform.State.CurrentElement;

                if (oldSlimeElement == oldPlatformElement) continue;

                lastTransformTime = Time.time;
                StartCoroutine(TransformElements(platform, oldSlimeElement, oldPlatformElement));
                return;
            }
        }

        private IEnumerator TransformElements(ElementPlatform platform, ElementType oldSlimeElement, ElementType oldPlatformElement)
        {
            isTransforming = true;
            jumpRequested = false;
            isJumpPreparing = false;
            horizontalInput = 0f;

            if (AudioManager.Instance != null) AudioManager.Instance.PlayTransformSound(oldPlatformElement);

            Color startColor = elementState.GetElementColor(oldSlimeElement);
            Color targetColor = elementState.GetElementColor(oldPlatformElement);

            // 🌟 核心分离：命令子物体去表演颜色渐变和Q弹
            if (visual != null)
            {
                visual.PlayTransformEffect(startColor, targetColor, transformDuration, transformScaleMultiplier);
            }

            yield return new WaitForSeconds(transformDuration);

            if (platform != null && platform.isActiveAndEnabled && platform.State != null)
            {
                if (elementState.CurrentElement == oldSlimeElement && platform.State.CurrentElement == oldPlatformElement)
                {
                    elementState.SetElement(oldPlatformElement);
                    platform.State.SetElement(oldSlimeElement);
                }
            }

            elementState.UpdateColor();
            isTransforming = false;
        }

        private void OnElementChanged(ElementEventContext context)
        {
            ApplyElementTraits();
            int maxJumpCount = GetMaxJumpCount();
            isGroundCount = IsGrounded() ? maxJumpCount : Mathf.Clamp(isGroundCount, 0, maxJumpCount);
        }

        private bool IsGrounded()
        {
            groundColliders.RemoveWhere(c => c == null || !c.enabled);
            if (groundColliders.Count > 0) { lastGroundedTime = Time.time; return true; }
            return Time.time < lastGroundedTime + 0.1f;
        }

        private int GetMaxJumpCount() => elementState.CurrentElement == ElementType.Air ? 2 : 1;

        private void ApplyElementTraits()
        {
            float speedMultiplier = 1f, accelMultiplier = 1f, massMultiplier = 1f, gravityMultiplier = 1f;
            switch (elementState.CurrentElement)
            {
                case ElementType.Fire: speedMultiplier = 1.5f; accelMultiplier = 1.2f; break;
                case ElementType.Water: massMultiplier = 0.8f; break;
                case ElementType.Air: massMultiplier = 0.6f; gravityMultiplier = Mathf.Clamp(airGravityScaleMultiplier, 0.01f, 1f); break;
                case ElementType.Earth: massMultiplier = 1.2f; gravityMultiplier = 1.2f; speedMultiplier = 0.8f; accelMultiplier = 0.8f; break;
            }
            currentMaxSpeed = baseMaxSpeed * speedMultiplier * externalSpeedMultiplier;
            currentAcceleration = baseMoveAcceleration * accelMultiplier;
            rb.mass = baseMass * massMultiplier;
            rb.gravityScale = baseGravityScale * gravityMultiplier;
        }

        private void UpdateMoveAudio()
        {
            if (AudioManager.Instance == null) return;
            bool isMoving = !isTransforming && !isJumpPreparing && Mathf.Abs(horizontalInput) > 0.01f && rb.velocity.y <= 0.01f && IsGrounded();
            AudioManager.Instance.UpdateMoveSound(isMoving, elementState.CurrentElement);
        }

        public void FreezePlayer()
        {
            if (IsFrozen) return;
            IsFrozen = true;
            jumpRequested = false;
            isJumpPreparing = false;
            jumpBufferTimer = 0f;
            horizontalInput = 0f;
            StopAllCoroutines();
            if (visual != null) visual.SetJumpBools(false, false);
            if (AudioManager.Instance != null) AudioManager.Instance.StopMoveSound();
            rb.velocity = Vector2.zero;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        public void UnfreezeAtPosition(Vector3 position)
        {
            // 1. 恢复刚体约束（保留 Z 轴旋转冻结，如果你不想让它动 X/Y，就只写 FreezeRotation）
            // 这句话的意思是：允许位置移动，但绝对锁死旋转（防止歪倒）
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            // 2. 传送前清零速度
            rb.velocity = Vector2.zero;
            rb.angularVelocity = 0f; // 

            // 3. 传送（确保 Z 轴是 0，不要跑到背景后面去）
            transform.position = new Vector3(position.x, position.y, 0f);

            // 4. 解除冻结标记，恢复输入
            IsFrozen = false;
            jumpCooldownTimer = 0f;
            isGroundCount = GetMaxJumpCount();
        }

        private float externalSpeedMultiplier = 1f;

        public void SetSpeedMultiplier(float multiplier)
        {
            externalSpeedMultiplier = multiplier;
            // 强制重新计算当前最大速度
            ApplyElementTraits();
        }
    }
}