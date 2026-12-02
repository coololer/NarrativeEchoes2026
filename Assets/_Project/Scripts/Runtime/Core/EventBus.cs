using System;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Core
{
    /// <summary>
    /// 全局事件总线。跨系统通信的唯一入口，禁止再用散落在业务类里的静态事件。
    /// 订阅方只依赖本类，不依赖事件的发布者。
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>();

        /// <summary>
        /// 订阅事件。必须在 OnEnable 中调用，并与 Unsubscribe 成对出现。
        /// </summary>
        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            Handlers.TryGetValue(typeof(T), out Delegate existing);
            Handlers[typeof(T)] = (Action<T>)existing + handler;
        }

        /// <summary>
        /// 退订事件。必须在 OnDisable 中调用，参数与订阅时是同一个方法引用。
        /// </summary>
        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (!Handlers.TryGetValue(typeof(T), out Delegate existing))
            {
                return;
            }

            Delegate next = (Action<T>)existing - handler;
            if (next == null)
            {
                Handlers.Remove(typeof(T));
            }
            else
            {
                Handlers[typeof(T)] = next;
            }
        }

        /// <summary>
        /// 发布事件。没有订阅者时安全返回，不抛异常。
        /// </summary>
        public static void Raise<T>(in T evt) where T : struct
        {
            if (Handlers.TryGetValue(typeof(T), out Delegate existing))
            {
                ((Action<T>)existing)?.Invoke(evt);
            }
        }

        /// <summary>
        /// 进入 Play 模式时清空全部订阅。
        /// 关闭 Domain Reload 后静态字段不会重置，不清空会导致第二次运行时收到重复事件。
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            Handlers.Clear();
        }
    }
}
