using UnityEngine;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism 
{
    [RequireComponent(typeof(Collider2D))]
    public class Star : MonoBehaviour
    {
        [Header("视觉效果（可选）")]
        [Tooltip("吃掉星星时的特效")]
        public GameObject collectVFX;

        private bool isCollected = false;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // 如果已经被吃过了，就不重复触发
            if (isCollected) return;

            // 检查碰到的是不是玩家
            if (!other.CompareTag("Player")) return;

            // 尝试获取玩家身上的收集管理器
            PlayerCollector collector = other.GetComponent<PlayerCollector>();
            if (collector == null) collector = other.GetComponentInParent<PlayerCollector>();

            if (collector != null)
            {
                // 1. 让玩家增加计数
                collector.CollectStar();

                // 2. 标记为已收集
                isCollected = true;

                if (collectVFX != null)
                {
                    Instantiate(collectVFX, transform.position, Quaternion.identity);
                }

                // 4. 星星消失 (销毁物体)
                Destroy(gameObject);
            }
        }
    }
}