using UnityEngine;
using SlimePuzzle.Element; // 🌟 必须引入元素命名空间

namespace SlimePuzzle.Mechanism
{
    public class WindFan : MonoBehaviour
    {
        [Header("状态与参数")]
        [SerializeField] private bool isOn = true;
        [SerializeField] private Vector2 windDirection = Vector2.up;

        [Tooltip("风力大小，建议 20-50 之间，之前 100000 会飞出宇宙")]
        [SerializeField] private float windForce = 25f;

        [Header("检测范围 (用Trigger Box)")]
        [SerializeField] private Vector2 areaSize = new Vector2(2f, 5f);
        [SerializeField] private LayerMask targetLayers; // 依然需要，用于性能优化（只检测特定层）

        private BoxCollider2D windArea;

        private void Awake()
        {
            windArea = GetComponent<BoxCollider2D>();
            if (windArea == null) windArea = gameObject.AddComponent<BoxCollider2D>();

            windArea.isTrigger = true;
            windArea.size = areaSize;
            windArea.offset = new Vector2(0, areaSize.y / 2f); // 默认向上偏移
        }

        private void FixedUpdate()
        {
            if (!isOn) return;

            // 1. 获取风扇范围内的所有碰撞体
            Collider2D[] hits = Physics2D.OverlapBoxAll(
                (Vector2)transform.position + windArea.offset,
                areaSize,
                0,
                targetLayers
            );

            // 2. 遍历这些碰撞体
            foreach (var hit in hits)
            {
                // 3. 🌟 核心判断：获取物体身上的元素状态
                ElementState es = hit.GetComponent<ElementState>();
                if (es == null) es = hit.GetComponentInParent<ElementState>();

                // 4. 如果找到了元素状态，并且当前元素是风（Air）
                if (es != null && es.CurrentElement == ElementType.Air)
                {
                    Rigidbody2D rb = hit.attachedRigidbody;
                    if (rb != null)
                    {
                        // 5. 施加持续向上的力
                        rb.AddForce(windDirection.normalized * windForce, ForceMode2D.Force);
                    }
                }
            }
        }

        // 供按钮绑定
        public void TurnOn() { isOn = true; }
        public void TurnOff() { isOn = false; }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position + (Vector3)new Vector2(0, areaSize.y / 2f), areaSize);
        }
    }
}