using System;
using System.Collections.Generic;

namespace SlimePuzzle.Element
{
    // 元素事件总线
    // 使用静态类，让游戏中的所有对象都能访问同一个事件系统
    public static class ElementEventBus
    {
        // 每一种元素都拥有自己的事件订阅列表
        private static readonly Dictionary<
            ElementType,
            Action<ElementEventContext>
        > eventChannels = new Dictionary<
            ElementType,
            Action<ElementEventContext>
        >();

        // 订阅某个元素通道
        public static void Subscribe(
            ElementType element,
            Action<ElementEventContext> callback)
        {
            if (callback == null)
                return;

            // 如果通道不存在，就创建通道
            if (!eventChannels.ContainsKey(element))
            {
                eventChannels[element] = null;
            }

            // 使用 -= 后再 +=，避免重复订阅同一个回调
            eventChannels[element] -= callback;
            eventChannels[element] += callback;
        }

        // 取消订阅某个元素通道
        public static void Unsubscribe(
            ElementType element,
            Action<ElementEventContext> callback)
        {
            if (callback == null)
                return;

            if (!eventChannels.ContainsKey(element))
                return;

            eventChannels[element] -= callback;

            // 没有订阅者时，删除空通道
            if (eventChannels[element] == null)
            {
                eventChannels.Remove(element);
            }
        }

        // 发布元素变化事件
        public static void Publish(
            ElementType element,
            ElementEventContext context)
        {
            if (context == null)
                return;

            if (!eventChannels.ContainsKey(element))
                return;

            // 使用局部变量，避免回调过程中修改订阅列表影响本次发布
            Action<ElementEventContext> callbacks =
                eventChannels[element];

            callbacks?.Invoke(context);
        }

        // 清理全部事件
        // 主要用于重新开始游戏或调试时清理静态事件
        public static void ClearAll()
        {
            eventChannels.Clear();
        }
    }
}