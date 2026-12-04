
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Core
{
    /// <summary>
    /// 全局事件总线。
    /// 仅用于跨模块的事件通知。
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers =
            new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null)
            {
                Debug.LogWarning("[EventBus] 尝试订阅空事件处理器" + typeof(T).Name);
                return;
            }

            Handlers.TryGetValue(typeof(T), out Delegate existing);
            Action<T> currentHandlers = existing as Action<T>;

            //检查是否已经订阅过相同的处理器，避免重复订阅
            if (currentHandlers != null)
            {
                foreach (Delegate subscriber in currentHandlers.GetInvocationList())
                {
                    if (subscriber.Equals(handler))
                    {
                        Debug.LogWarning($"[EventBus] 重复订阅 {typeof(T).Name}");
                        return;
                    }
                }
            }
            Handlers[typeof(T)] = currentHandlers + handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
            where T : struct
        {
            if (handler == null)
            {
                Debug.LogWarning("[EventBus] 尝试取消订阅空事件处理器" + typeof(T).Name);
                return; 
            }

            if (!Handlers.TryGetValue(typeof(T), out Delegate existing))
                return;

            Action<T> currentHandlers = existing as Action<T>;

            if (currentHandlers == null)
                return;

            Action<T> nextHandlers = currentHandlers - handler;

            if (nextHandlers == null)
            {
                Handlers.Remove(typeof(T));
            }
            else
            {
                Handlers[typeof(T)] = nextHandlers;
            }
        }

        public static void Raise<T>(in T evt) where T : struct
        {
            if (!Handlers.TryGetValue(typeof(T), out Delegate existing))
                return;

            Action<T> callback = existing as Action<T>;
            if(callback == null)
                return;
            Delegate[] subscribers = callback.GetInvocationList();
            foreach (Delegate subscriber in subscribers)
            {
                try
                {
                    ((Action<T>)subscriber).Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            Handlers.Clear();
        }
        /// <summary>
        /// 清空全部订阅。用途：① P7 读档重置 ② EditMode 测试隔离
        /// （RuntimeInitializeOnLoadMethod 在 EditMode 下不触发，只能靠显式调用）
        /// </summary>
        public static void ClearAll() => Handlers.Clear();

    }
}
