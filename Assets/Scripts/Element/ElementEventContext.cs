using UnityEngine;

namespace SlimePuzzle.Element
{
    // 元素事件上下文
    // 用来告诉其他对象：谁的元素发生了什么变化
    public class ElementEventContext
    {
        // 发生元素变化的对象
        public ElementState Source { get; private set; }

        // 变化之前的元素
        public ElementType OldElement { get; private set; }

        // 变化之后的元素
        public ElementType NewElement { get; private set; }

        public ElementEventContext(
            ElementState source,
            ElementType oldElement,
            ElementType newElement)
        {
            Source = source;
            OldElement = oldElement;
            NewElement = newElement;
        }
    }
}