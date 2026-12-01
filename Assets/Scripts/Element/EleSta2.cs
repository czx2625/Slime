using System;
using UnityEngine;
using UnityEngine.Tilemaps; // 【修改点1】新增 Tilemap 命名空间


/*
namespace SlimePuzzle.Element
{
    // 【修改点2】删除了 [RequireComponent(typeof(SpriteRenderer))]
    // 因为 Tilemap 没有 SpriteRenderer，加了这个会导致脚本无法挂载到 Tilemap 上
    public class EleSta2 : MonoBehaviour
    {
        [Header("当前元素")]
        [SerializeField]
        private ElementType currentElement = ElementType.Normal;

        [Header("元素颜色")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color fireColor = Color.red;
        [SerializeField] private Color waterColor = Color.blue;
        [SerializeField] private Color earthColor = new Color(0.5f, 0.3f, 0.15f);
        [SerializeField] private Color airColor = Color.cyan;

        private SpriteRenderer spriteRenderer;
        private Tilemap tilemap; // 【修改点3】新增 Tilemap 引用

        // 当前是否已经订阅元素事件
        private bool isSubscribed;

        // 对外提供元素变化事件
        public event Action<ElementEventContext> ElementChanged;

        // 外部只能读取，不能直接修改
        public ElementType CurrentElement
        {
            get { return currentElement; }
        }

        private void Awake()
        {
            // 尝试获取 SpriteRenderer 和 Tilemap
            spriteRenderer = GetComponent<SpriteRenderer>();
            tilemap = GetComponent<Tilemap>(); // 【修改点4】获取 Tilemap 组件
        }

        private void OnEnable()
        {
            SubscribeCurrentElement();
            UpdateColor();
        }

        private void OnDisable()
        {
            UnsubscribeCurrentElement();
        }

        private void OnDestroy()
        {
            // 再次确保取消订阅，避免对象销毁后仍保留回调
            UnsubscribeCurrentElement();

            // 清理对象自身的事件监听
            ElementChanged = null;
        }

        // 切换元素
        public void SetElement(ElementType newElement)
        {
            // 如果元素没有变化，就不重复执行
            if (currentElement == newElement)
                return;

            ElementType oldElement = currentElement;

            // 第一步：先取消旧元素的订阅
            UnsubscribeCurrentElement();

            // 第二步：修改当前元素
            currentElement = newElement;

            // 第三步：订阅新元素
            SubscribeCurrentElement();

            // 第四步：更新颜色
            UpdateColor();

            // 第五步：创建事件上下文
            ElementEventContext context =
                new ElementEventContext(this, oldElement, newElement);

            // 第六步：触发对象自身的元素变化事件
            ElementChanged?.Invoke(context);

            // 第七步：通知旧元素和新元素两个通道
            ElementEventBus.Publish(oldElement, context);

            if (newElement != oldElement)
            {
                ElementEventBus.Publish(newElement, context);
            }
        }

        // 订阅当前元素
        private void SubscribeCurrentElement()
        {
            if (isSubscribed)
                return;

            ElementEventBus.Subscribe(currentElement, OnElementEvent);
            isSubscribed = true;
        }

        // 取消当前元素订阅
        private void UnsubscribeCurrentElement()
        {
            if (!isSubscribed)
                return;

            ElementEventBus.Unsubscribe(currentElement, OnElementEvent);
            isSubscribed = false;
        }

        // 收到元素事件时执行
        private void OnElementEvent(ElementEventContext context)
        {
            // 这里预留给以后扩展元素事件逻辑
        }

        // 根据当前元素更新颜色
        public void UpdateColor()
        {
            // 获取当前元素对应的目标颜色
            Color targetColor = GetElementColor(currentElement);

            // 【修改点5】如果是普通 Sprite（比如史莱姆）
            if (spriteRenderer != null)
            {
                spriteRenderer.color = targetColor;
            }

            // 【修改点6】如果是 Tilemap（元素平台），使用 Tilemap 的染色方法
            if (tilemap != null)
            {
                tilemap.color = targetColor;
            }
        }

        // 根据元素取得对应颜色
        public Color GetElementColor(ElementType element)
        {
            switch (element)
            {
                case ElementType.Fire:
                    return fireColor;

                case ElementType.Water:
                    return waterColor;

                case ElementType.Earth:
                    return earthColor;

                case ElementType.Air:
                    return airColor;

                default:
                    return normalColor;
            }
        }
    }
}
*/