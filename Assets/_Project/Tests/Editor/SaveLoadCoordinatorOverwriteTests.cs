using System;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;

namespace NarrativeEchoes.Save.Tests
{
    /// <summary>
    /// 存档协调器的覆盖保护测试：
    /// 损坏、版本不兼容或结构不完整的旧存档不会被保存覆盖，原文件内容保持不变。
    /// </summary>
    public class SaveLoadCoordinatorOverwriteTests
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
                "NarrativeEchoes_OverwriteTests_" + Guid.NewGuid().ToString("N"));

            _saveManager = new SaveManager(_testDirectory);

            _host = new GameObject("SaveLoadCoordinatorOverwriteTests");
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
        public void TrySave_CorruptedSlot_RejectsAndPreservesFile()
        {
            const string original = "{ bad json";
            WriteSlotFile(1, original);

            bool saved = _coordinator.TrySave(1, out string error);

            Assert.That(saved, Is.False);
            Assert.That(error, Does.Contain("拒绝覆盖"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(original));
        }

        [Test]
        public void TrySave_UnsupportedVersionSlot_RejectsAndPreservesFile()
        {
            SaveData data = CreateSampleSaveData();
            data.SaveVersion = SaveData.CurrentVersion + 1;
            string original = JsonConvert.SerializeObject(data);
            WriteSlotFile(1, original);

            bool saved = _coordinator.TrySave(1, out string error);

            Assert.That(saved, Is.False);
            Assert.That(error, Does.Contain("拒绝覆盖"));
            Assert.That(error, Does.Contain("版本"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(original));
        }

        [Test]
        public void TrySave_IncompleteSlot_RejectsAndPreservesFile()
        {
            SaveData data = CreateSampleSaveData();
            data.PlayerData = null;
            string original = JsonConvert.SerializeObject(data);
            WriteSlotFile(1, original);

            bool saved = _coordinator.TrySave(1, out string error);

            Assert.That(saved, Is.False);
            Assert.That(error, Does.Contain("拒绝覆盖"));
            Assert.That(error, Does.Contain("角色数据"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(original));
        }

        private void WriteSlotFile(int slot, string content)
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(slot), content);
        }

        private static SaveData CreateSampleSaveData()
        {
            SaveData data = new SaveData
            {
                SaveTimeUtc = DateTime.UtcNow.ToString("O")
            };

            data.PlayerData.CurrentHP = 50;
            data.PlayerData.CurrentMP = 20;
            data.InventoryData.Capacity = 12;
            return data;
        }
    }
}
