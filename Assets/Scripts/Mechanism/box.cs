using UnityEngine;
using UnityEngine.Events;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class BreakableBox : MonoBehaviour
    {
        [Header("破坏条件设置")]
        [Tooltip("允许踩碎它的元素（土）")]
        [SerializeField] private ElementType stompElement = ElementType.Earth;

        [Tooltip("允许靠近烧毁它的元素（火）")]
        [SerializeField] private ElementType burnElement = ElementType.Fire;

        [Tooltip("土元素踩踏时，下落速度达到多少才能破坏（防止轻轻蹭一下就碎）")]
        public float stompVelocityThreshold = 2f;

        [Header("破坏特效（可选）")]
        [Tooltip("箱子破坏时的特效")]
        public GameObject breakVFX;

        [Header("事件回调（可选）")]
        [SerializeField] private UnityEvent onBoxDestroyed;

        private bool isDestroyed = false;

        // 处理“踩踏（土）”逻辑
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isDestroyed) return;
            if (!collision.gameObject.CompareTag("Player")) return;

            // 获取玩家的元素状态
            ElementState playerState = collision.gameObject.GetComponent<ElementState>();
            if (playerState == null) playerState = collision.gameObject.GetComponentInParent<ElementState>();
            if (playerState == null) return;

            // 获取玩家刚体
            Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
            if (playerRb == null) playerRb = collision.gameObject.GetComponentInParent<Rigidbody2D>();

            // 判断是不是土元素，并且是从上面踩下来的
            if (playerState.CurrentElement == stompElement && playerRb != null)
            {
                // 获取碰撞法线（判断玩家是不是踩在箱子头顶）
                Vector2 contactNormal = collision.GetContact(0).normal;

                // 如果法线朝下（y < -0.5），说明玩家的脚踩在了箱子上
                if (contactNormal.y < -0.5f)
                {
                    // 判断玩家下落速度（如果你的游戏里玩家刚体在碰撞瞬间速度会被清零，
                    // 可以直接依靠接触法线判定，这里的速度门槛可以设为 0）
                    if (playerRb.velocity.y < -stompVelocityThreshold || stompVelocityThreshold == 0f)
                    {
                        Debug.Log("土元素踩碎了箱子！");
                        DestroyBox();
                    }
                }
            }
        }

        // 处理“靠近（火）”逻辑
        private void OnTriggerStay2D(Collider2D other)
        {
            if (isDestroyed) return;
            if (!other.CompareTag("Player")) return;

            // 获取玩家的元素状态
            ElementState playerState = other.GetComponent<ElementState>();
            if (playerState == null) playerState = other.GetComponentInParent<ElementState>();
            if (playerState == null) return;

            // 如果是火元素碰到了箱子，直接烧毁
            if (playerState.CurrentElement == burnElement)
            {
                Debug.Log("火元素烧毁了箱子！");
                DestroyBox();
            }
        }

        // 统一的销毁逻辑
        private void DestroyBox()
        {
            if (isDestroyed) return;
            isDestroyed = true;

            // 生成特效
            if (breakVFX != null)
            {
                Instantiate(breakVFX, transform.position, Quaternion.identity);
            }

            // 触发事件
            onBoxDestroyed?.Invoke();

            // 销毁箱子物体
            Destroy(gameObject);
        }
    }
}