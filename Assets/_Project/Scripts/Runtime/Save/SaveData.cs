using System;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 一份完整存档的根数据。
    /// 只包含可持久化的数据，不引用任何场景对象或 ScriptableObject。
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>
        /// 存档格式版本。
        /// 以后修改存档结构时，通过版本号判断是否需要迁移。
        /// </summary>
        public int SaveVersion = CurrentVersion;
        public const int CurrentVersion = 1;

        /// <summary>
        /// 存档创建时间，统一使用 UTC 时间字符串。
        /// </summary>
        public string SaveTimeUtc;

        public PlayerSaveData PlayerData = new PlayerSaveData();
        public InventorySaveData InventoryData = new InventorySaveData();
        public QuestSaveData QuestData = new QuestSaveData();
        public NarrativeSaveData NarrativeData = new NarrativeSaveData();
    }
}