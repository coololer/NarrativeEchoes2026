using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace NarrativeEchoes.Save.Tests
{
    /// <summary>
    /// 三槽位删除隔离测试：
    /// TryDelete 只清理目标槽位，其余槽位内容保持不变；越界槽位返回失败。
    /// </summary>
    public class SaveLoadCoordinatorSlotIsolationTests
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
                "NarrativeEchoes_SlotIsolationTests_" + Guid.NewGuid().ToString("N"));

            _saveManager = new SaveManager(_testDirectory);

            _host = new GameObject("SaveLoadCoordinatorSlotIsolationTests");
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
        public void TryDelete_TargetSlot_RemovesOnlySelectedSlot()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            _saveManager.Save(2, CreateMarkedSaveData(22));
            _saveManager.Save(3, CreateMarkedSaveData(33));

            string slot1Before = File.ReadAllText(_saveManager.GetSlotPath(1));
            string slot3Before = File.ReadAllText(_saveManager.GetSlotPath(3));

            bool deleted = _coordinator.TryDelete(2, out string error);

            Assert.That(deleted, Is.True);
            Assert.That(error, Is.Null);

            Assert.That(_saveManager.Exists(2), Is.False);
            Assert.That(_coordinator.GetSlotInfo(2).HasSave, Is.False);

            Assert.That(_saveManager.Exists(1), Is.True);
            Assert.That(_saveManager.Exists(3), Is.True);
            Assert.That(_coordinator.GetSlotInfo(1).IsValid, Is.True);
            Assert.That(_coordinator.GetSlotInfo(3).IsValid, Is.True);
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(slot1Before));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(3)), Is.EqualTo(slot3Before));
        }

        [Test]
        public void TryDelete_CorruptedSlot_RemovesItAndLeavesOtherSlotsValid()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            WriteCorruptedSlot(2, "{ bad json");
            _saveManager.Save(3, CreateMarkedSaveData(33));

            Assert.That(_coordinator.GetSlotInfo(2).HasSave, Is.True);
            Assert.That(_coordinator.GetSlotInfo(2).IsValid, Is.False);

            bool deleted = _coordinator.TryDelete(2, out string error);

            Assert.That(deleted, Is.True);
            Assert.That(error, Is.Null);
            Assert.That(_saveManager.Exists(2), Is.False);
            Assert.That(_coordinator.GetSlotInfo(2).HasSave, Is.False);
            Assert.That(_coordinator.GetSlotInfo(1).IsValid, Is.True);
            Assert.That(_coordinator.GetSlotInfo(3).IsValid, Is.True);
        }

        [Test]
        public void TryDelete_InvalidSlot_ReturnsFalseAndLeavesSlotsUntouched()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            _saveManager.Save(2, CreateMarkedSaveData(22));
            _saveManager.Save(3, CreateMarkedSaveData(33));

            string contentsBefore = CaptureAllSlotContents();

            bool zeroDeleted = _coordinator.TryDelete(0, out string zeroError);
            bool tooLargeDeleted = _coordinator.TryDelete(
                SaveManager.SlotCount + 1,
                out string tooLargeError);

            Assert.That(zeroDeleted, Is.False);
            Assert.That(zeroError, Does.Contain("删除存档失败"));
            Assert.That(tooLargeDeleted, Is.False);
            Assert.That(tooLargeError, Does.Contain("删除存档失败"));
            Assert.That(CaptureAllSlotContents(), Is.EqualTo(contentsBefore));
        }

        private string CaptureAllSlotContents()
        {
            string combined = string.Empty;
            for (int slot = 1; slot <= SaveManager.SlotCount; slot++)
                combined += File.ReadAllText(_saveManager.GetSlotPath(slot)) + "|";

            return combined;
        }

        private void WriteCorruptedSlot(int slot, string content)
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(slot), content);
        }

        private static SaveData CreateMarkedSaveData(int marker)
        {
            SaveData data = new SaveData();
            data.PlayerData.CurrentHP = marker;
            data.PlayerData.CurrentMP = marker + 1;
            data.InventoryData.Capacity = 12;
            return data;
        }
    }
}
