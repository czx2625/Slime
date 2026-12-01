using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class ElementObstacle_Permanent : MonoBehaviour
    {
        [Header("障碍物需要的元素")]
        [SerializeField]
        private ElementType requiredElement = ElementType.Fire;

        [Header("匹配成功事件 (可选)")]
        [SerializeField]
        private UnityEvent onElementMatched;

        [Header("障碍物外观/状态设置")]
        [Tooltip("匹配成功时，是否需要隐藏物体的渲染器 (SpriteRenderer)")]
        public bool hideVisualOnMatch = true;

        [Tooltip("匹配成功时，是否要禁用物体上的实体碰撞体 (不包含Trigger)")]
        public bool disableOtherCollidersOnMatch = true;

        // 记录是否已经成功匹配过，防止重复触发
        private bool isUnlocked = false;

        // ===== 记录当前在触发范围内的元素状态，及其上一次被识别时的元素类型 =====
        private readonly Dictionary<ElementState, ElementType> trackedStates = new Dictionary<ElementState, ElementType>();

        // 缓存障碍物自身的碰撞体和渲染器，用于开关
        private Collider2D[] allColliders;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            allColliders = GetComponents<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isUnlocked) return; // 如果已经解锁，就不再响应任何碰撞

            if (!other.CompareTag("Player"))
                return;

            ElementState playerElementState = other.GetComponent<ElementState>();

            if (playerElementState == null)
            {
                playerElementState = other.GetComponentInParent<ElementState>();
            }

            if (playerElementState == null)
                return;

            // 记录状态（用于Update里检测玩家原地切换元素）
            trackedStates[playerElementState] = playerElementState.CurrentElement;

            // 尝试匹配
            TryMatchElement(playerElementState);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (isUnlocked) return;

            if (!other.CompareTag("Player"))
                return;

            ElementState playerElementState = other.GetComponent<ElementState>();

            if (playerElementState == null)
            {
                playerElementState = other.GetComponentInParent<ElementState>();
            }

            if (playerElementState == null)
                return;

            // 移除跟踪
            trackedStates.Remove(playerElementState);

            // 注意：这里不做任何 ResetObstacleState()，因为障碍物不再出现
        }

        private void Update()
        {
            if (isUnlocked) return; // 如果已经解锁，不再检测元素变化

            if (trackedStates.Count > 0)
            {
                List<ElementState> changedStates = null;

                foreach (var pair in trackedStates)
                {
                    if (pair.Key.CurrentElement != pair.Value)
                    {
                        if (changedStates == null)
                            changedStates = new List<ElementState>();

                        changedStates.Add(pair.Key);
                    }
                }

                if (changedStates != null)
                {
                    for (int i = 0; i < changedStates.Count; i++)
                    {
                        ElementState state = changedStates[i];
                        // 更新最新元素
                        trackedStates[state] = state.CurrentElement;

                        // 尝试重新匹配
                        TryMatchElement(state);
                    }
                }
            }
        }

        private void TryMatchElement(ElementState playerElementState)
        {
            if (playerElementState.CurrentElement == requiredElement)
            {
                // 识别到对应元素！
                Debug.Log("障碍物永久解除: " + requiredElement);

                // 标记为已解锁
                isUnlocked = true;

                // 触发 UnityEvent
                onElementMatched?.Invoke();

                // 执行永久消失逻辑
                DisableObstaclePermanently();
            }
            else
            {
                Debug.Log("元素不匹配: " + playerElementState.CurrentElement);
                // ⚠️ 注意：这里删除了 ResetObstacleState()
                // 因为当玩家带着错误元素碰到障碍物时，障碍物本身（实体碰撞体）默认就是存在的，不需要额外恢复。
            }
        }

        // 永久关闭障碍物
        private void DisableObstaclePermanently()
        {
            // 1. 禁用除 Trigger 外的所有实体碰撞体（允许玩家穿过）
            foreach (var col in allColliders)
            {
                if (col.isTrigger) continue; // 保留 Trigger 以防万一，也可根据需求全关

                if (disableOtherCollidersOnMatch)
                    col.enabled = false;
            }

            // 2. 隐藏外观
            if (hideVisualOnMatch && spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            // 3. 可选：如果连 Trigger 都不想留，可以把所有碰撞体都关了，甚至直接摧毁这个物体
            // foreach(var col in allColliders) col.enabled = false;
            // gameObject.SetActive(false); 
        }
    }
}