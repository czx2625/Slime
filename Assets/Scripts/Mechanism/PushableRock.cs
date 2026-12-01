using UnityEngine;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PushableRock : MonoBehaviour
    {
        [Header("推动所需质量")]
        [SerializeField] private float requiredMass = 1.1f;

        [Header("推动速度")]
        [SerializeField] private float pushSpeed = 3f;

        private Rigidbody2D rb;
        private bool isPlayerOnTop = false; // 🌟 头顶是否有人

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
            rb.drag = 10f;
        }

        // 供顶部感应器调用
        public void SetPlayerOnTop(bool state)
        {
            isPlayerOnTop = state;

            // 如果人上来了，立刻锁死X轴并清空速度
            if (isPlayerOnTop)
            {
                rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
                rb.velocity = new Vector2(0, rb.velocity.y);
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                // 🌟 核心：如果头顶有人，什么推不推的，直接锁死，绝对不让动！
                if (isPlayerOnTop) return;

                Rigidbody2D playerRb = collision.gameObject.GetComponent<Rigidbody2D>();
                if (playerRb == null) return;

                // 如果头顶没人，才允许侧面推（判断质量）
                if (playerRb.mass >= requiredMass)
                {
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation; // 解除X轴锁定
                    float dir = Mathf.Sign(collision.transform.position.x - transform.position.x);
                    rb.velocity = new Vector2(-dir * pushSpeed, rb.velocity.y);
                }
                else
                {
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
                    rb.velocity = new Vector2(0, rb.velocity.y);
                }
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                rb.velocity = new Vector2(0, rb.velocity.y);
                // 如果头顶还有人，不要恢复锁定
                if (!isPlayerOnTop)
                {
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation | RigidbodyConstraints2D.FreezePositionX;
                }
            }
        }
    }
}