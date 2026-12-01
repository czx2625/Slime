using System.Collections.Generic;
using UnityEngine;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class ElementWaterZone : MonoBehaviour
    {
        [Header("水域需要的元素")]
        [SerializeField] private ElementType passableElement = ElementType.Water;
        [SerializeField] private ElementType sinkElement = ElementType.Earth;

        [Header("水元素：浮力设置")]
        public float waterBuoyancyForce = 30f;
        public float waterDrag = 5f;
        public float diveSpeed = 4f;
        public float maxFloatSpeed = 10f;

        [Header("暴力破解：防卡头机制")]
        [Tooltip("检测头顶的射线长度")]
        public float ceilingRayLength = 0.15f;

        [Tooltip("卡头时间达到多少秒后，强制瞬移往下掉")]
        public float forceDropTimer = 0.3f;

        [Tooltip("每次瞬移往下移动的距离（格）")]
        public float forceDropDistance = 0.15f;

        [Header("土元素：水中阻力设置")]
        public float earthWaterDrag = 6f;

        private float actualWaterSurfaceY = 0f;

        private class PlayerPhysicsData
        {
            public float originalGravityScale;
            public float originalDrag;
            public float currentCeilingTimer; // 记录当前卡头的时间
        }
        private readonly Dictionary<ElementState, PlayerPhysicsData> trackedPlayers = new Dictionary<ElementState, PlayerPhysicsData>();
        private readonly HashSet<ElementState> deadPlayers = new HashSet<ElementState>();

        private void Start()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
                actualWaterSurfaceY = col.bounds.max.y;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ElementState playerElementState = other.GetComponent<ElementState>();
            if (playerElementState == null) playerElementState = other.GetComponentInParent<ElementState>();
            if (playerElementState == null) return;

            Rigidbody2D rb = playerElementState.GetComponent<Rigidbody2D>();
            if (rb != null && !trackedPlayers.ContainsKey(playerElementState))
            {
                trackedPlayers.Add(playerElementState, new PlayerPhysicsData
                {
                    originalGravityScale = rb.gravityScale,
                    originalDrag = rb.drag,
                    currentCeilingTimer = 0f
                });
            }
            deadPlayers.Remove(playerElementState);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ElementState playerElementState = other.GetComponent<ElementState>();
            if (playerElementState == null) playerElementState = other.GetComponentInParent<ElementState>();
            if (playerElementState == null) return;

            Rigidbody2D rb = playerElementState.GetComponent<Rigidbody2D>();

            if (rb != null && trackedPlayers.ContainsKey(playerElementState))
            {
                rb.gravityScale = trackedPlayers[playerElementState].originalGravityScale;
                rb.drag = trackedPlayers[playerElementState].originalDrag;
                trackedPlayers.Remove(playerElementState);
                deadPlayers.Remove(playerElementState);
            }
        }

        private void Update()
        {
            if (trackedPlayers.Count == 0) return;

            List<ElementState> playersToEvaluate = new List<ElementState>(trackedPlayers.Keys);
            foreach (var playerState in playersToEvaluate)
            {
                if (playerState == null || !trackedPlayers.ContainsKey(playerState)) continue;
                EvaluatePlayerState(playerState);
            }
        }

        private void EvaluatePlayerState(ElementState playerState)
        {
            Rigidbody2D rb = playerState.GetComponent<Rigidbody2D>();
            if (rb == null) return;

            PlayerPhysicsData physicsData = trackedPlayers[playerState];
            Collider2D playerCol = playerState.GetComponent<Collider2D>();
            float playerTopY = playerCol != null ? playerCol.bounds.max.y : playerState.transform.position.y;

            // ==========================================
            // 1. 水元素逻辑
            // ==========================================
            if (playerState.CurrentElement == passableElement)
            {
                rb.gravityScale = physicsData.originalGravityScale;
                rb.drag = waterDrag;

                // --- 暴力破解：头顶检测 ---
                bool isHittingCeiling = false;
                if (playerCol != null)
                {
                    RaycastHit2D hit = Physics2D.Raycast(
                        new Vector2(playerCol.bounds.center.x, playerTopY),
                        Vector2.up,
                        ceilingRayLength
                    );

                    if (hit.collider != null && !hit.collider.isTrigger && !hit.collider.CompareTag("Player"))
                    {
                        isHittingCeiling = true;
                    }
                }

                if (isHittingCeiling)
                {
                    // 【碰到头了】
                    physicsData.currentCeilingTimer += Time.deltaTime;

                    // 1. 强制停止向上，并给一个向下的力
                    if (rb.velocity.y > 0) rb.velocity = new Vector2(rb.velocity.x, 0f);

                    // 2. 暴力瞬移（如果卡了超过 0.3 秒）
                    if (physicsData.currentCeilingTimer >= forceDropTimer)
                    {
                        // 强行往下瞬移
                        rb.position = new Vector2(rb.position.x, rb.position.y - forceDropDistance);
                        // 给一个向下的初速度，确保脱离
                        rb.velocity = new Vector2(rb.velocity.x, -3f);

                        // 重置计时器（瞬移后大概率就脱离天花板了）
                        physicsData.currentCeilingTimer = 0f;
                    }

                    // 3. 在卡头期间，绝对不能施加向上的浮力！
                }
                else
                {
                    // 【没碰到头，计时器清零】
                    physicsData.currentCeilingTimer = 0f;

                    // --- 正常浮力逻辑 ---
                    if (playerTopY >= actualWaterSurfaceY - 0.1f)
                    {
                        // 水面悬浮
                        float gravityForce = rb.mass * Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
                        rb.AddForce(Vector2.up * gravityForce, ForceMode2D.Force);
                        if (Mathf.Abs(rb.velocity.y) < 0.2f) rb.velocity = new Vector2(rb.velocity.x, 0f);
                    }
                    else
                    {
                        // 深水上浮
                        rb.AddForce(Vector2.up * waterBuoyancyForce, ForceMode2D.Force);
                        if (rb.velocity.y > maxFloatSpeed) rb.velocity = new Vector2(rb.velocity.x, maxFloatSpeed);
                    }
                }

                // 下潜按键
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S))
                {
                    rb.velocity = new Vector2(rb.velocity.x, -diveSpeed);
                }
                return;
            }

            // ==========================================
            // 2. 土元素：阻力减速
            // ==========================================
            if (playerState.CurrentElement == sinkElement)
            {
                rb.gravityScale = physicsData.originalGravityScale;
                rb.drag = earthWaterDrag;
                return;
            }

            // ==========================================
            // 3. 其余错误元素：死亡
            // ==========================================
            if (!deadPlayers.Contains(playerState))
            {
                deadPlayers.Add(playerState);
                KillPlayer(playerState);

                rb.gravityScale = physicsData.originalGravityScale;
                rb.drag = physicsData.originalDrag;
            }
        }

        private void KillPlayer(ElementState playerState)
        {
            SlimeController playerController = playerState.GetComponent<SlimeController>();
            if (playerController == null) playerController = playerState.GetComponentInParent<SlimeController>();

            if (playerController != null && !playerController.IsFrozen)
            {
                playerController.FreezePlayer();
            }

            if (SlimePuzzle.Audio.AudioManager.Instance != null)
            {
                SlimePuzzle.Audio.AudioManager.Instance.PlayFailureSound();
            }

            if (SlimePuzzle.UI.UIManager.Instance != null)
            {
                SlimePuzzle.UI.UIManager.Instance.ShowGameOverPanel();
            }
        }
    }
}