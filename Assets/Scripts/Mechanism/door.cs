using UnityEngine;
using UnityEngine.Events;
using SlimePuzzle.Element;
using SlimePuzzle.Player;
using SlimePuzzle.Audio;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class IronDoor : MonoBehaviour
    {
        [Header("视觉设置")]
        [SerializeField] private Sprite normalSprite;   // 正常状态的铁网门贴图
        [SerializeField] private Sprite brokenSprite;   // 被土元素撞破后的贴图

        [Header("音效设置")]
        [SerializeField] private AudioClip waterPassClip; // 水穿过时的音效（如水声）
        [SerializeField] private AudioClip earthBreakClip; // 土撞破时的音效（如碎裂声）

        [Header("减速设置")]
        [Tooltip("水形态穿过时的速度倍率（0.5表示减速一半）")]
        public float waterSlowMultiplier = 0.4f;

        [Header("事件回调")]
        [SerializeField] private UnityEvent onDoorOpened;

        private Collider2D solidCollider;    // 实体阻挡碰撞体
        private Collider2D detectionCollider;// 触发器检测区
        private SpriteRenderer spriteRenderer;

        private bool isBroken = false;       // 门是否已被土元素彻底撞碎
        private bool isWaterInside = false;  // 水元素是否正在里面

        private void Awake()
        {
            Collider2D[] colliders = GetComponents<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            // 自动分配碰撞体
            foreach (var col in colliders)
            {
                if (col.isTrigger) detectionCollider = col;
                else solidCollider = col;
            }

            // 如果没有触发器，自动生成一个
            if (detectionCollider == null)
            {
                var triggerCol = gameObject.AddComponent<BoxCollider2D>();
                triggerCol.isTrigger = true;
                triggerCol.size = new Vector2(1.5f, 2f);
                detectionCollider = triggerCol;
            }

            if (normalSprite != null && spriteRenderer != null)
                spriteRenderer.sprite = normalSprite;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isBroken || !other.CompareTag("Player")) return;

            ElementState playerState = other.GetComponent<ElementState>();
            if (playerState == null) playerState = other.GetComponentInParent<ElementState>();
            if (playerState == null) return;

            SlimeController playerController = playerState.GetComponent<SlimeController>();

            // 🌟 土元素逻辑：直接撞碎门，换贴图，播声音
            if (playerState.CurrentElement == ElementType.Earth)
            {
                BreakDoor(playerController);
            }
            // 🌟 水元素逻辑：减速穿过去
            else if (playerState.CurrentElement == ElementType.Water)
            {
                EnterWaterMode(playerController);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ElementState playerState = other.GetComponent<ElementState>();
            if (playerState == null) playerState = other.GetComponentInParent<ElementState>();

            // 如果离开的是水元素，恢复它的速度
            if (playerState != null && playerState.CurrentElement == ElementType.Water)
            {
                ExitWaterMode(playerState.GetComponent<SlimeController>());
            }
        }

        // ==========================================
        // 土元素：彻底破坏
        // ==========================================
        private void BreakDoor(SlimeController playerController)
        {
            isBroken = true;

            // 1. 播放撞碎音效
            if (AudioManager.Instance != null && earthBreakClip != null)
                AudioManager.Instance.PlaySFX(earthBreakClip, 1f);

            // 2. 换成破碎的贴图
            if (spriteRenderer != null && brokenSprite != null)
                spriteRenderer.sprite = brokenSprite;

            // 3. 关掉实体碰撞，任何人都可以过了
            if (solidCollider != null) solidCollider.enabled = false;

            // 4. 如果水元素刚好在里面，恢复速度
            if (playerController != null && isWaterInside)
                ExitWaterMode(playerController);

            onDoorOpened?.Invoke();
            Debug.Log("土元素把铁网门撞碎了！");
        }

        // ==========================================
        // 水元素：减速穿透
        // ==========================================
        private void EnterWaterMode(SlimeController playerController)
        {
            if (isWaterInside) return;
            isWaterInside = true;

            // 1. 播放水穿过音效
            if (AudioManager.Instance != null && waterPassClip != null)
                AudioManager.Instance.PlaySFX(waterPassClip, 0.8f);

            // 2. 临时关闭实体碰撞，让水能穿过（如果不关，网眼太小物理引擎会卡住）
            if (solidCollider != null) solidCollider.enabled = false;

            // 3. 给玩家减速（这里假设你的 SlimeController 有减速接口）
            if (playerController != null)
            {
                // 🌟 你需要去 SlimeController 里加一个公开方法 SetSpeedMultiplier
                playerController.SetSpeedMultiplier(waterSlowMultiplier);
            }
        }

        private void ExitWaterMode(SlimeController playerController)
        {
            if (!isWaterInside || isBroken) return;
            isWaterInside = false;

            // 1. 离开后恢复实体碰撞，再次阻挡
            if (solidCollider != null) solidCollider.enabled = true;

            // 2. 恢复玩家速度
            if (playerController != null)
            {
                playerController.SetSpeedMultiplier(1f);
            }
        }
    }
}