using UnityEngine;
using System;
using SlimePuzzle.Element;

namespace SlimePuzzle.Platform
{
    [RequireComponent(typeof(ElementState))]
    [RequireComponent(typeof(Collider2D))]
    public class ElementPlatform : MonoBehaviour
    {
        private ElementState elementState;

        // 提供平台的元素状态给史莱姆读取
        public ElementState State
        {
            get { return elementState; }
        }

        // 平台元素发生变化时，可以通知其他系统
        public event Action<ElementEventContext> PlatformElementChanged;

        private void Awake()
        {
            elementState = GetComponent<ElementState>();
        }

        private void OnEnable()
        {
            if (elementState != null)
            {
                elementState.ElementChanged += OnPlatformElementChanged;
            }
        }

        private void OnDisable()
        {
            if (elementState != null)
            {
                elementState.ElementChanged -= OnPlatformElementChanged;
            }
        }

        private void OnDestroy()
        {
            if (elementState != null)
            {
                elementState.ElementChanged -= OnPlatformElementChanged;
            }

            PlatformElementChanged = null;
        }

        // 获取当前平台元素
        public ElementType CurrentElement
        {
            get
            {
                if (elementState == null)
                    return ElementType.Normal;

                return elementState.CurrentElement;
            }
        }

        // 设置平台元素
        public void SetElement(ElementType newElement)
        {
            if (elementState == null)
                return;

            // 调用 ElementState 统一管理元素变化
            // 不直接修改枚举，避免漏掉颜色和事件订阅
            elementState.SetElement(newElement);
        }

        // 平台元素发生变化时执行
        private void OnPlatformElementChanged(
            ElementEventContext context)
        {
            // ElementState 已经完成：
            // 1. 取消旧元素订阅
            // 2. 订阅新元素
            // 3. 更新平台颜色
            // 4. 发布 ElementChanged 事件

            // 这里额外通知平台自己的监听者
            PlatformElementChanged?.Invoke(context);
        }
    }
}