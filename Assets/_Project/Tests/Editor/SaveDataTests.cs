using NUnit.Framework;

namespace NarrativeEchoes.Save.Tests
{
    /// <summary>
    /// 存档 DTO 的基础结构测试。
    /// 不依赖场景、GameObject 或真实存档文件。
    /// </summary>
    public class SaveDataTests
    {
        [Test]
        public void NewSaveData_UsesCurrentVersion()
        {
            SaveData data = new SaveData();
            Assert.AreEqual(SaveData.CurrentVersion, data.SaveVersion);
            Assert.AreEqual(1, data.SaveVersion);
        }

        [Test]
        public void NewSaveData_InitializesAllSections()
        {
            SaveData data = new SaveData();
            Assert.IsNotNull(data.PlayerData);
            Assert.IsNotNull(data.InventoryData);
            Assert.IsNotNull(data.QuestData);
            Assert.IsNotNull(data.NarrativeData);
        }

        [Test]
        public void NewPlayerSaveData_InitializesModifierList()
        {
            PlayerSaveData data = new PlayerSaveData();
            Assert.IsNotNull(data.Modifiers);
            Assert.AreEqual(0, data.Modifiers.Count);
        }

        [Test]
        public void NewInventorySaveData_InitializesSlotList()
        {
            InventorySaveData data = new InventorySaveData();
            Assert.IsNotNull(data.Slots);
            Assert.AreEqual(0, data.Slots.Count);
        }

        [Test]
        public void NewQuestSaveData_InitializesQuestList()
        {
            QuestSaveData data = new QuestSaveData();
            Assert.IsNotNull(data.Quests);
            Assert.AreEqual(0, data.Quests.Count);
        }

        [Test]
        public void NewQuestEntrySaveData_InitializesChildLists()
        {
            QuestEntrySaveData data = new QuestEntrySaveData();
            Assert.IsNotNull(data.Objectives);
            Assert.IsNotNull(data.Rewards);
            Assert.AreEqual(0, data.Objectives.Count);
            Assert.AreEqual(0, data.Rewards.Count);
        }

        [Test]
        public void NewNarrativeSaveData_InitializesVariableList()
        {
            NarrativeSaveData data = new NarrativeSaveData();
            Assert.IsNotNull(data.Variables);
            Assert.AreEqual(0, data.Variables.Count);
        }
    }
}