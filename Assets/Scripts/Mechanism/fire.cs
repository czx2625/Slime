using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class ElementObstacle : MonoBehaviour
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

        // ===== 记录当前在触发范围内的元素状态，及其上一次被识别时的元素类型 =====
        private readonly Dictionary<ElementState, ElementType> trackedStates = new Dictionary<ElementState, ElementType>();

        // 缓存障碍物自身的碰撞体和渲染器，用于开关
        private Collider2D[] allColliders;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            // 获取障碍物上的所有碰撞体
            allColliders = GetComponents<Collider2D>();
            // 获取渲染器
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        // ===== 接触触发：玩家进入触发范围时的识别逻辑 =====
        private void OnTriggerEnter2D(Collider2D other)
        {
            // 第一步：检查进入机关的是否为 Player
            if (!other.CompareTag("Player"))
                return;

            // 第二步：读取玩家元素状态
            ElementState playerElementState = other.GetComponent<ElementState>();

            // 如果玩家的 ElementState 挂在父物体上，也尝试查找
            if (playerElementState == null)
            {
                playerElementState = other.GetComponentInParent<ElementState>();
            }

            // 没有元素状态就无法判断
            if (playerElementState == null)
                return;

            // ===== 开始跟踪该元素状态，用于检测范围内元素变化 =====
            trackedStates[playerElementState] = playerElementState.CurrentElement;

            // ===== 立即进行一次元素识别 =====
            TryMatchElement(playerElementState);
        }

        // ===== 离开还原：玩家离开触发范围时，移除跟踪并重置状态 =====
        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;

            ElementState playerElementState = other.GetComponent<ElementState>();

            if (playerElementState == null)
            {
                playerElementState = other.GetComponentInParent<ElementState>();
            }

            if (playerElementState == null)
                return;

            // ===== 元素离开范围，取消跟踪 =====
            trackedStates.Remove(playerElementState);

            // ===== 重置障碍物状态（碰撞箱重新出现，外观恢复） =====
            // 只有当没有任何玩家在范围内时，才恢复障碍物
            if (trackedStates.Count == 0)
            {
                ResetObstacleState();
            }
        }

        private void Update()
        {
            // ===== 范围内元素变化检测 =====
            // 如果玩家在范围内切换了元素，需要实时判断是否满足障碍物要求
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
                        ElementType newElement = state.CurrentElement;

                        // ===== 更新记录的最新元素类型 =====
                        trackedStates[state] = newElement;

                        // ===== 范围内元素变化后自动重新识别 =====
                        TryMatchElement(state);
                    }
                }
            }
        }

        // ===== 统一的元素识别与反应逻辑 =====
        private void TryMatchElement(ElementState playerElementState)
        {
            if (playerElementState.CurrentElement == requiredElement)
            {
                // ===== 识别到对应元素！障碍物碰撞消失 =====
                Debug.Log("障碍物解除成功: " + requiredElement);

                // 触发 Inspector 中配置的 UnityEvent
                onElementMatched?.Invoke();

                // 执行障碍物消失逻辑
                DisableObstacle();
            }
            else
            {
                Debug.Log(
                    "元素不匹配！障碍物需要: " + requiredElement +
                    ", 当前: " + playerElementState.CurrentElement
                );

                // 元素不匹配，恢复障碍物状态
                ResetObstacleState();
            }
        }

        // 关闭障碍物 (碰撞箱消失，外观消失)
        private void DisableObstacle()
        {
            foreach (var col in allColliders)
            {
                // 注意：不要禁用 Trigger 碰撞体，否则无法检测玩家离开
                if (col.isTrigger) continue;

                if (disableOtherCollidersOnMatch)
                    col.enabled = false;
            }

            if (hideVisualOnMatch && spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }
        }

        // 恢复障碍物 (碰撞箱重新出现，外观恢复)
        private void ResetObstacleState()
        {
            foreach (var col in allColliders)
            {
                col.enabled = true;
            }

            if (hideVisualOnMatch && spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }
        }
    }
}