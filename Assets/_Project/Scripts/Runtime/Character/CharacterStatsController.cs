using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 运行时属性对象的持有者。Stats 用惰性属性创建：
    /// 场景加载时各对象的 Awake 与 OnEnable 顺序不保证，UI 可能先于本组件 Awake 订阅。
    /// </summary>
    public class CharacterStatsController : MonoBehaviour
    {
        [SerializeField]
        private CharacterStatsData _initialData;

        private CharacterStats _stats;

        public CharacterStats Stats
        {
            get
            {
                if (_stats == null)
                {
                    if (_initialData == null)
                    {
                        Debug.LogError("[Stats] 未配置初始属性资产", this);
                        return null;
                    }

                    _stats = new CharacterStats(_initialData);
                }

                return _stats;
            }
        }

        private void Awake()
        {
            // 主动取一次，让配置错误在进入播放时立刻暴露，而不是等谁来取
            _ = Stats;
        }
    }
}