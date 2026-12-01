using UnityEngine;
using SlimePuzzle.Element;
using SlimePuzzle.Player;
using SlimePuzzle.Audio;
using SlimePuzzle.UI;

namespace SlimePuzzle.Mechanism
{
    public class DeathTrap : MonoBehaviour
    {
        // ====================================================
        // 陷阱设置
        // ====================================================

        [Header("陷阱秒杀设置")]
        [Tooltip("勾选后：无视任何元素，只要碰到就死（用于死亡线、深渊）。\n不勾选：只有特定元素才会死。")]
        [SerializeField] private bool killAnyElement = false;

        [Header("陷阱危险属性")]
        [Tooltip("当 killAnyElement 未勾选时生效：只有这个元素的史莱姆碰到才会死。")]
        [SerializeField] private ElementType deadlyElement;

        // 防止同一个陷阱重复触发失败逻辑。
        private bool hasTriggered = false;

        // ====================================================
        // 触发器碰撞检测
        // ====================================================
        private void OnTriggerEnter2D(Collider2D other)
        {
            // 如果这个陷阱已经触发过，就不再执行。
            if (hasTriggered)
            {
                return;
            }

            // 寻找玩家控制器
            SlimeController player = other.GetComponentInParent<SlimeController>();
            if (player == null || !player.gameObject.CompareTag("Player") || player.IsFrozen)
            {
                return;
            }

            // 获取玩家身上的 ElementState。
            ElementState elementState = player.GetComponent<ElementState>();
            if (elementState == null)
            {
                Debug.LogError("DeathTrap：Player 缺少 ElementState 组件！");
                return;
            }

            // ====================================================
            // 核心逻辑：判断是否触发死亡
            // ====================================================

            // 1. 如果是"全秒杀"死亡线，直接死
            if (killAnyElement)
            {
                TriggerGameOver(player);
                return;
            }

            // 2. 如果是特定元素陷阱，判断元素是否匹配
            ElementType currentElement = elementState.CurrentElement;
            if (currentElement == deadlyElement)
            {
                TriggerGameOver(player);
            }
            // 如果元素不同，就安全通过
        }

        // ====================================================
        // 失败处理
        // ====================================================
        private void TriggerGameOver(SlimeController player)
        {
            hasTriggered = true;
            player.FreezePlayer();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayFailureSound();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowGameOverPanel();
            }
            else
            {
                Debug.LogWarning("DeathTrap：场景中没有找到 UIManager！");
            }

            Debug.Log($"游戏失败：史莱姆碰到了危险陷阱（全秒杀模式: {killAnyElement}）！");
        }
    }
}