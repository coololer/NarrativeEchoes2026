using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 叙事系统的持久化数据。
    /// 当前版本只保存 GameContext 已实现的整数剧情变量。
    /// </summary>
    [Serializable]
    public class NarrativeSaveData
    {
        public List<StoryVariableSaveData> Variables = new List<StoryVariableSaveData>();
    }

    [Serializable]
    public class StoryVariableSaveData
    {
        public string Key;
        public int Value;
    }
}