using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using SlimePuzzle.Element;
using SlimePuzzle.Player;

namespace SlimePuzzle.Mechanism
{
    [RequireComponent(typeof(Collider2D))]
    public class ElementMechanism : MonoBehaviour
    {
        [Header("机关需要的元素 (可多选)")]
        [SerializeField] private List<ElementType> requiredElements = new List<ElementType>();

        [Header("是否匹配所有元素")]
        [Tooltip("勾选后，无论角色是什么元素，触碰都会触发 (优先级最高)。")]
        [SerializeField] private bool matchAll = true;

        [Header("匹配成功事件")]
        [SerializeField] private UnityEvent onElementMatched;

        [Header("触发方式设置")]
        public bool enableContactTrigger = true;
        public bool enablePressZTrigger = false;
        public KeyCode interactKey = KeyCode.Z;

        private readonly Dictionary<ElementState, ElementType> trackedStates = new Dictionary<ElementState, ElementType>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ElementState playerElementState = other.GetComponent<ElementState>();
            if (playerElementState == null) playerElementState = other.GetComponentInParent<ElementState>();
            if (playerElementState == null) return;

            trackedStates[playerElementState] = playerElementState.CurrentElement;

            if (enableContactTrigger) TryMatchElement(playerElementState);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            ElementState playerElementState = other.GetComponent<ElementState>();
            if (playerElementState == null) playerElementState = other.GetComponentInParent<ElementState>();

            if (playerElementState != null) trackedStates.Remove(playerElementState);
        }

        private void Update()
        {
            // 检测范围内元素变化
            if (trackedStates.Count > 0)
            {
                List<ElementState> changedStates = null;
                foreach (var pair in trackedStates)
                {
                    if (pair.Key.CurrentElement != pair.Value)
                    {
                        if (changedStates == null) changedStates = new List<ElementState>();
                        changedStates.Add(pair.Key);
                    }
                }

                if (changedStates != null)
                {
                    for (int i = 0; i < changedStates.Count; i++)
                    {
                        ElementState state = changedStates[i];
                        trackedStates[state] = state.CurrentElement;
                        if (enableContactTrigger) TryMatchElement(state);
                    }
                }
            }

            // 按 Z 触发
            if (enablePressZTrigger && trackedStates.Count > 0 && Input.GetKeyDown(interactKey))
            {
                List<ElementState> statesToCheck = new List<ElementState>(trackedStates.Keys);
                for (int i = 0; i < statesToCheck.Count; i++)
                {
                    TryMatchElement(statesToCheck[i]);
                }
            }
        }

        private void TryMatchElement(ElementState playerElementState)
        {
            bool isMatched = matchAll || requiredElements.Count == 0 || requiredElements.Contains(playerElementState.CurrentElement);

            if (isMatched)
            {
                Debug.Log("机关触发成功！当前元素：" + playerElementState.CurrentElement);
                onElementMatched?.Invoke();
            }
        }
    }
}