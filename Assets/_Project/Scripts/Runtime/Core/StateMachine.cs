using System;
using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Core
{
    /// <summary>
    /// 通用状态机 负责保存当前状态 管理状态切换并通知订阅者
    /// 不依赖unity 可供战斗 任务系统复用
    /// </summary>
    public class StateMachine<TState> where TState : struct, Enum
    {
        private TState _currentState;
        /// <summary>状态机是否已经初始化</summary>
        public bool IsInitialized { get; private set; }
        /// <summary>当前状态 初始化之前不允许读取</summary>
        public TState CurrentState
        {
            get
            {
                if (!IsInitialized)
                {
                    throw new InvalidOperationException("未初始化 不能读取");
                }
                return _currentState;
            }
        }
        /// <summary> 状态切换成功后触发 </summary>
        public event Action<TState, TState> StateChanged;

        /// <summary> 初始化状态机 </summary>
        public void Initialize(TState initialState)
        {
            if (IsInitialized)
            {
                throw new InvalidOperationException("已初始化 不能重复");
            }
            _currentState = initialState;
            IsInitialized = true;
        }
        /// <remarks>当前状态与指定状态相同时不会触发状态变更。</remarks>
        /// <param name="nextState">要切换到的下一个状态。</param>
        /// <returns>状态已成功切换时为 true；状态未发生变化时为 false。</returns>
        public bool ChangeState(TState nextState)
        {
            if (!IsInitialized)
            {
                throw new InvalidOperationException("未初始化 不能切换状态");
            }
            if (EqualityComparer<TState>.Default.Equals(_currentState, nextState))
            {
                return false;
            }
            TState previousState = _currentState;
            _currentState = nextState;
            StateChanged?.Invoke(previousState, nextState);
            return true;
        }
    }
}