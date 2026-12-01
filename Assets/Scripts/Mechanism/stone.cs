using UnityEngine;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class PushableObstacle : MonoBehaviour
    {
        [Header("推动设置")]
        [SerializeField] private ElementType pushableElement = ElementType.Earth;
        public float pushSpeed = 1.5f;

        private Rigidbody2D rb;
        private bool isBeingPushed = false;
        private float originalMass;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            // 标准动态刚体，自然掉落
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.freezeRotation = true;
            rb.gravityScale = 1f;

            originalMass = rb.mass;

            // 极高摩擦力，防止其他元素物理挤压
            Collider2D col = GetComponent<Collider2D>();
            if (col.sharedMaterial == null)
            {
                PhysicsMaterial2D mat = new PhysicsMaterial2D("StoneMat");
                mat.friction = 0.5f;
                mat.bounciness = 0f;
                col.sharedMaterial = mat;
            }
        }

        private void FixedUpdate()
        {
            // 如果正在被推，直接使用 MovePosition 强制执行水平位移
            if (isBeingPushed)
            {
                float moveInputX = Input.GetAxisRaw("Horizontal");

                // 限制一下 X 轴的移动速度，不要超过最大推力速度
                float newX = rb.position.x + (moveInputX * pushSpeed * Time.fixedDeltaTime);

                // 强制执行位置，无视摩擦力，手感极其平滑
                rb.MovePosition(new Vector2(newX, rb.position.y));
            }
            else
            {
                // 没被推时，强制水平速度归零，防止滑行
                if (Mathf.Abs(rb.velocity.x) > 0.05f)
                {
                    rb.velocity = new Vector2(0f, rb.velocity.y);
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            ElementState playerState = collision.gameObject.GetComponent<ElementState>();
            if (playerState == null) playerState = collision.gameObject.GetComponentInParent<ElementState>();
            if (playerState == null) return;

            Vector2 contactNormal = collision.GetContact(0).normal;

            //踩头防飞锁
            if (contactNormal.y < -0.5f)
            {
                Rigidbody2D playerRb = playerState.GetComponent<Rigidbody2D>();
                if (playerRb != null)
                {
                    playerRb.velocity = new Vector2(playerRb.velocity.x, 0f);
                }
                return;
            }

            if (playerState.CurrentElement != pushableElement)
            {
                isBeingPushed = false;
                rb.mass = 999999f;
                return;
            }

            rb.mass = originalMass;

            float moveInputX = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(moveInputX) < 0.1f)
            {
                isBeingPushed = false;
                return;
            }

            // 侧面推
            if (Mathf.Abs(contactNormal.x) > 0.5f)
            {
                if (Mathf.Sign(moveInputX) == Mathf.Sign(-contactNormal.x))
                {
                    isBeingPushed = true;
                }
            }
            else
            {
                isBeingPushed = false;
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            isBeingPushed = false;
            rb.mass = originalMass;
        }
    }
}