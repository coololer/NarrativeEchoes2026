using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace NarrativeEchoes.Save.Tests
{
    /// <summary>
    /// 存档槽位摘要的测试：
    /// 空槽、有效存档、损坏 JSON、空文件、版本不兼容、时间缺失与越界槽位都不应抛异常。
    /// </summary>
    public class SaveLoadCoordinatorSlotInfoTests
    {
        private string _testDirectory;
        private SaveManager _saveManager;
        private GameObject _host;
        private SaveLoadCoordinator _coordinator;

        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "NarrativeEchoes_SlotInfoTests_" + Guid.NewGuid().ToString("N"));

            _saveManager = new SaveManager(_testDirectory);

            _host = new GameObject("SaveLoadCoordinatorSlotInfoTests");
            _coordinator = _host.AddComponent<SaveLoadCoordinator>();

            FieldInfo field = typeof(SaveLoadCoordinator).GetField(
                "_saveManager",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(_coordinator, _saveManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (_host != null)
                UnityEngine.Object.DestroyImmediate(_host);

            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);
        }

        [Test]
        public void GetSlotInfo_EmptySlot_ReturnsNoSave()
        {
            SaveSlotInfo info = _coordinator.GetSlotInfo(1);

            Assert.That(info, Is.Not.Null);
            Assert.That(info.SlotIndex, Is.EqualTo(1));
            Assert.That(info.HasSave, Is.False);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.SaveTimeText, Is.Empty);
            Assert.That(info.ErrorMessage, Is.Empty);
        }

        [Test]
        public void GetSlotInfo_ValidSave_ReturnsLocalTimeText()
        {
            _saveManager.Save(2, CreateSampleSaveData());

            SaveSlotInfo info = _coordinator.GetSlotInfo(2);

            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.True);
            Assert.That(info.ErrorMessage, Is.Empty);
            Assert.That(info.SaveTimeText, Is.Not.Empty);

            Assert.That(
                DateTime.TryParseExact(
                    info.SaveTimeText,
                    "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime shown),
                Is.True);

            Assert.That(
                (DateTime.Now - shown).Duration(),
                Is.LessThan(TimeSpan.FromMinutes(5)));
        }

        [Test]
        public void GetSlotInfo_CorruptedJson_ReturnsInvalidWithError()
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(1), "{ invalid json");

            SaveSlotInfo info = _coordinator.GetSlotInfo(1);

            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.SaveTimeText, Is.Empty);
            Assert.That(info.ErrorMessage, Is.Not.Empty);
        }

        [Test]
        public void GetSlotInfo_EmptyFile_ReturnsInvalidWithError()
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(1), string.Empty);

            SaveSlotInfo info = _coordinator.GetSlotInfo(1);

            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.ErrorMessage, Does.Contain("空"));
        }

        [Test]
        public void GetSlotInfo_UnsupportedVersion_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.SaveVersion = SaveData.CurrentVersion + 1;

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(data));

            SaveSlotInfo info = _coordinator.GetSlotInfo(1);

            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.ErrorMessage, Does.Contain("版本"));
        }

        [Test]
        public void GetSlotInfo_MissingSaveTime_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.SaveTimeUtc = string.Empty;

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(data));

            SaveSlotInfo info = _coordinator.GetSlotInfo(1);

            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.ErrorMessage, Is.EqualTo("存档时间信息缺失。"));
        }

        [Test]
        public void GetSlotInfo_InvalidSlot_DoesNotReportSave()
        {
            SaveSlotInfo zero = _coordinator.GetSlotInfo(0);
            SaveSlotInfo tooLarge = _coordinator.GetSlotInfo(SaveManager.SlotCount + 1);

            Assert.That(zero.HasSave, Is.False);
            Assert.That(zero.IsValid, Is.False);
            Assert.That(zero.ErrorMessage, Is.Not.Empty);

            Assert.That(tooLarge.HasSave, Is.False);
            Assert.That(tooLarge.IsValid, Is.False);
            Assert.That(tooLarge.ErrorMessage, Is.Not.Empty);
        }

        [Test]
        public void GetSlotInfo_MissingPlayerData_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.PlayerData = null;

            SaveSlotInfo info = WriteAndGetSlotInfo(data);

            AssertInvalidWithError(info, "存档缺少角色数据。");
        }

        [Test]
        public void GetSlotInfo_MissingInventoryData_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.InventoryData = null;

            SaveSlotInfo info = WriteAndGetSlotInfo(data);

            AssertInvalidWithError(info, "存档缺少背包数据。");
        }

        [Test]
        public void GetSlotInfo_MissingQuestData_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.QuestData = null;

            SaveSlotInfo info = WriteAndGetSlotInfo(data);

            AssertInvalidWithError(info, "存档缺少任务数据。");
        }

        [Test]
        public void GetSlotInfo_MissingNarrativeData_ReturnsInvalidWithError()
        {
            SaveData data = CreateSampleSaveData();
            data.NarrativeData = null;

            SaveSlotInfo info = WriteAndGetSlotInfo(data);

            AssertInvalidWithError(info, "存档缺少剧情数据。");
        }

        private SaveSlotInfo WriteAndGetSlotInfo(SaveData data)
        {
            data.SaveTimeUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(data));

            return _coordinator.GetSlotInfo(1);
        }

        private static void AssertInvalidWithError(SaveSlotInfo info, string expectedError)
        {
            Assert.That(info.HasSave, Is.True);
            Assert.That(info.IsValid, Is.False);
            Assert.That(info.SaveTimeText, Is.Empty);
            Assert.That(info.ErrorMessage, Is.EqualTo(expectedError));
        }

        private static SaveData CreateSampleSaveData()
        {
            SaveData data = new SaveData();

            data.PlayerData.CurrentHP = 50;
            data.PlayerData.CurrentMP = 20;

            data.InventoryData.Capacity = 12;

            data.NarrativeData.Variables.Add(
                new StoryVariableSaveData
                {
                    Key = "guard_trust",
                    Value = 1
                });

            return data;
        }
    }
}
