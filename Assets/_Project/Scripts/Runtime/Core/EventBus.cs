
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

        public static void Subscribe<T>(Action<T> handler)
            where T : struct
        {
            if (handler == null)
                return;

            Type eventType = typeof(T);

            Handlers.TryGetValue(eventType, out Delegate existing);

            Action<T> currentHandlers = existing as Action<T>;

            Handlers[eventType] = currentHandlers + handler;
        }

        public static void Unsubscribe<T>(Action<T> handler)
            where T : struct
        {
            if (handler == null)
                return;

            Type eventType = typeof(T);

            if (!Handlers.TryGetValue(eventType, out Delegate existing))
                return;

            Action<T> currentHandlers = existing as Action<T>;

            if (currentHandlers == null)
                return;

            Action<T> nextHandlers = currentHandlers - handler;

            if (nextHandlers == null)
            {
                Handlers.Remove(eventType);
            }
            else
            {
                Handlers[eventType] = nextHandlers;
            }
        }

        public static void Raise<T>(in T evt)
            where T : struct
        {
            if (!Handlers.TryGetValue(typeof(T), out Delegate existing))
                return;

            Action<T> callback = existing as Action<T>;

            callback?.Invoke(evt);
        }

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            Handlers.Clear();
        }
    }
}
