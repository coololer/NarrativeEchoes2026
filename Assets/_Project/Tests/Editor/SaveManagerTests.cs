using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Save.Tests
{
    public class SaveManagerTests
    {
        private string _testDirectory;
        private SaveManager _saveManager;

        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "NarrativeEchoes_SaveTests_" + Guid.NewGuid().ToString("N"));

            _saveManager = new SaveManager(_testDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);
        }

        [Test]
        public void GetSlotPath_ShouldReturnCorrectFileName()
        {
            Assert.That(
                Path.GetFileName(_saveManager.GetSlotPath(1)),
                Is.EqualTo("slot_01.json"));

            Assert.That(
                Path.GetFileName(_saveManager.GetSlotPath(2)),
                Is.EqualTo("slot_02.json"));

            Assert.That(
                Path.GetFileName(_saveManager.GetSlotPath(3)),
                Is.EqualTo("slot_03.json"));
        }

        [Test]
        public void SaveAndLoad_ShouldPreserveData()
        {
            SaveData original = CreateSampleSaveData();

            _saveManager.Save(1, original);
            SaveData loaded = _saveManager.Load(1);

            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded.SaveVersion, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(75));
            Assert.That(loaded.PlayerData.CurrentMP, Is.EqualTo(30));
            Assert.That(loaded.PlayerData.PositionX, Is.EqualTo(1.5f));
            Assert.That(loaded.InventoryData.Capacity, Is.EqualTo(12));
            Assert.That(loaded.InventoryData.Slots.Count, Is.EqualTo(1));
            Assert.That(
                loaded.InventoryData.Slots[0].ItemId,
                Is.EqualTo("potion"));
            Assert.That(
                loaded.InventoryData.Slots[0].Amount,
                Is.EqualTo(3));
            Assert.That(loaded.NarrativeData.Variables.Count, Is.EqualTo(1));
            Assert.That(
                loaded.NarrativeData.Variables[0].Key,
                Is.EqualTo("guard_trust"));
            Assert.That(
                loaded.NarrativeData.Variables[0].Value,
                Is.EqualTo(2));
        }

        [Test]
        public void Save_ShouldCreateDirectoryAndFile()
        {
            Assert.That(Directory.Exists(_testDirectory), Is.False);

            _saveManager.Save(1, CreateSampleSaveData());

            Assert.That(Directory.Exists(_testDirectory), Is.True);
            Assert.That(_saveManager.Exists(1), Is.True);
        }

        [Test]
        public void Save_ShouldSetSaveTimeInUtcRoundTripFormat()
        {
            SaveData data = CreateSampleSaveData();

            _saveManager.Save(1, data);

            Assert.That(
                DateTime.TryParse(
                    data.SaveTimeUtc,
                    null,
                    System.Globalization.DateTimeStyles.RoundtripKind,
                    out DateTime parsedTime),
                Is.True);

            Assert.That(parsedTime.Kind, Is.EqualTo(DateTimeKind.Utc));
        }

        [Test]
        public void Save_ShouldOverwriteExistingSlot()
        {
            SaveData first = CreateSampleSaveData();
            _saveManager.Save(1, first);

            SaveData second = CreateSampleSaveData();
            second.PlayerData.CurrentHP = 25;

            _saveManager.Save(1, second);

            SaveData loaded = _saveManager.Load(1);

            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(25));
            Assert.That(File.Exists(_saveManager.GetSlotPath(1)), Is.True);
        }

        [Test]
        public void Delete_ShouldRemoveSlotFile()
        {
            _saveManager.Save(2, CreateSampleSaveData());

            Assert.That(_saveManager.Exists(2), Is.True);

            _saveManager.Delete(2);

            Assert.That(_saveManager.Exists(2), Is.False);
        }

        [Test]
        public void Save_ThreeSlots_ShouldKeepDataIndependent()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            _saveManager.Save(2, CreateMarkedSaveData(22));
            _saveManager.Save(3, CreateMarkedSaveData(33));

            SaveData slot1 = _saveManager.Load(1);
            SaveData slot2 = _saveManager.Load(2);
            SaveData slot3 = _saveManager.Load(3);

            Assert.That(slot1.PlayerData.CurrentHP, Is.EqualTo(11));
            Assert.That(slot2.PlayerData.CurrentHP, Is.EqualTo(22));
            Assert.That(slot3.PlayerData.CurrentHP, Is.EqualTo(33));

            Assert.That(slot1.InventoryData.Slots[0].ItemId, Is.EqualTo("item_11"));
            Assert.That(slot2.InventoryData.Slots[0].ItemId, Is.EqualTo("item_22"));
            Assert.That(slot3.InventoryData.Slots[0].ItemId, Is.EqualTo("item_33"));

            Assert.That(slot1.NarrativeData.Variables[0].Value, Is.EqualTo(11));
            Assert.That(slot2.NarrativeData.Variables[0].Value, Is.EqualTo(22));
            Assert.That(slot3.NarrativeData.Variables[0].Value, Is.EqualTo(33));
        }

        [Test]
        public void Save_OverwriteOneSlot_ShouldNotAffectOtherSlots()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            _saveManager.Save(2, CreateMarkedSaveData(22));
            _saveManager.Save(3, CreateMarkedSaveData(33));

            string slot1Before = File.ReadAllText(_saveManager.GetSlotPath(1));
            string slot3Before = File.ReadAllText(_saveManager.GetSlotPath(3));

            _saveManager.Save(2, CreateMarkedSaveData(99));

            Assert.That(_saveManager.Load(2).PlayerData.CurrentHP, Is.EqualTo(99));
            Assert.That(_saveManager.Load(1).PlayerData.CurrentHP, Is.EqualTo(11));
            Assert.That(_saveManager.Load(3).PlayerData.CurrentHP, Is.EqualTo(33));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(slot1Before));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(3)), Is.EqualTo(slot3Before));
        }

        [Test]
        public void Delete_OneSlot_ShouldNotAffectOtherSlots()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            _saveManager.Save(2, CreateMarkedSaveData(22));
            _saveManager.Save(3, CreateMarkedSaveData(33));

            string slot1Before = File.ReadAllText(_saveManager.GetSlotPath(1));
            string slot3Before = File.ReadAllText(_saveManager.GetSlotPath(3));

            _saveManager.Delete(2);

            Assert.That(_saveManager.Exists(2), Is.False);
            Assert.That(_saveManager.Exists(1), Is.True);
            Assert.That(_saveManager.Exists(3), Is.True);
            Assert.That(_saveManager.Load(1).PlayerData.CurrentHP, Is.EqualTo(11));
            Assert.That(_saveManager.Load(3).PlayerData.CurrentHP, Is.EqualTo(33));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(slot1Before));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(3)), Is.EqualTo(slot3Before));
        }

        [Test]
        public void Exists_ShouldReturnFalseWhenSlotDoesNotExist()
        {
            Assert.That(_saveManager.Exists(1), Is.False);
        }

        [Test]
        public void Save_ShouldThrowWhenDataIsNull()
        {
            Assert.Throws<ArgumentNullException>(
                () => _saveManager.Save(1, null));
        }

        [Test]
        public void GetSlotPath_ShouldRejectInvalidSlot()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => _saveManager.GetSlotPath(0));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _saveManager.GetSlotPath(4));
        }

        [Test]
        public void Load_ShouldThrowWhenFileDoesNotExist()
        {
            Assert.Throws<FileNotFoundException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_ShouldRejectEmptyFile()
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(1), "");

            Assert.Throws<InvalidDataException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_ShouldRejectInvalidJson()
        {
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                "{ invalid json");

            Assert.Throws<JsonReaderException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_ShouldRejectUnsupportedSaveVersion()
        {
            SaveData data = CreateSampleSaveData();
            data.SaveVersion = SaveData.CurrentVersion + 1;

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(data));

            Assert.Throws<InvalidDataException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_WhenPrimaryMissingAndBackupExists_ShouldRecoverFromBackup()
        {
            _saveManager.Save(1, CreateSampleSaveData());
            string primaryPath = _saveManager.GetSlotPath(1);
            string backupPath = primaryPath + ".bak";

            // 模拟保存时 File.Move(finalPath, backupPath) 之后异常中断：
            // 主存档缺失，只留下完整的 .bak。
            File.Move(primaryPath, backupPath);
            Assert.That(File.Exists(primaryPath), Is.False);

            LogAssert.Expect(
                LogType.Warning,
                new Regex("已从备份文件恢复读取"));

            SaveData loaded = _saveManager.Load(1);

            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(75));
            Assert.That(File.Exists(primaryPath), Is.True);
            Assert.That(File.Exists(backupPath), Is.True);

            // 主存档已从备份修复，再次读取不再触发回退。
            Assert.That(
                _saveManager.Load(1).PlayerData.CurrentHP,
                Is.EqualTo(75));
        }

        [TestCase("")]
        [TestCase("{ broken json")]
        public void Load_WhenPrimaryDamagedAndBackupExists_ShouldFallbackToBackup(
            string damagedContent)
        {
            _saveManager.Save(1, CreateSampleSaveData());
            string primaryPath = _saveManager.GetSlotPath(1);
            string backupPath = primaryPath + ".bak";

            File.Copy(primaryPath, backupPath);
            File.WriteAllText(primaryPath, damagedContent);

            LogAssert.Expect(
                LogType.Warning,
                new Regex("已从备份文件恢复读取"));

            SaveData loaded = _saveManager.Load(1);

            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(75));
            Assert.That(File.Exists(primaryPath), Is.True);
            Assert.That(
                JsonConvert.DeserializeObject<SaveData>(
                    File.ReadAllText(primaryPath)),
                Is.Not.Null);
            Assert.That(
                _saveManager.Load(1).PlayerData.CurrentHP,
                Is.EqualTo(75));
        }

        [Test]
        public void Load_WhenPrimaryDamagedAndBackupAlsoDamaged_ShouldThrowPrimaryError()
        {
            Directory.CreateDirectory(_testDirectory);
            string primaryPath = _saveManager.GetSlotPath(1);

            File.WriteAllText(primaryPath, "{ broken json");
            File.WriteAllText(primaryPath + ".bak", "also broken");

            Assert.Throws<JsonReaderException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_WhenPrimaryMissingAndBackupDamaged_ShouldThrowFileNotFound()
        {
            Directory.CreateDirectory(_testDirectory);
            string primaryPath = _saveManager.GetSlotPath(1);

            File.WriteAllText(primaryPath + ".bak", "also broken");

            Assert.Throws<FileNotFoundException>(
                () => _saveManager.Load(1));
        }

        [Test]
        public void Load_WhenPrimaryValidAndBackupExists_ShouldPreferPrimary()
        {
            _saveManager.Save(1, CreateSampleSaveData());
            string primaryPath = _saveManager.GetSlotPath(1);

            File.WriteAllText(
                primaryPath + ".bak",
                JsonConvert.SerializeObject(CreateMarkedSaveData(11)));

            SaveData loaded = _saveManager.Load(1);

            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(75));
        }

        [Test]
        public void Load_WhenUnsupportedVersionAndBackupExists_ShouldNotFallbackToBackup()
        {
            SaveData future = CreateSampleSaveData();
            future.SaveVersion = SaveData.CurrentVersion + 1;

            Directory.CreateDirectory(_testDirectory);
            string primaryPath = _saveManager.GetSlotPath(1);
            string backupPath = primaryPath + ".bak";
            string futureJson = JsonConvert.SerializeObject(future);

            File.WriteAllText(primaryPath, futureJson);
            File.WriteAllText(
                backupPath,
                JsonConvert.SerializeObject(CreateSampleSaveData()));

            Assert.Throws<InvalidDataException>(
                () => _saveManager.Load(1));

            // 高版本存档不是损坏，不允许被旧备份覆盖。
            Assert.That(File.ReadAllText(primaryPath), Is.EqualTo(futureJson));
            Assert.That(File.Exists(backupPath), Is.True);
        }

        [Test]
        public void Exists_WhenOnlyBackupExists_ShouldReturnTrue()
        {
            _saveManager.Save(2, CreateSampleSaveData());
            string primaryPath = _saveManager.GetSlotPath(2);

            File.Move(primaryPath, primaryPath + ".bak");

            Assert.That(_saveManager.Exists(2), Is.True);
        }

        [Test]
        public void Save_WhenPrimaryMissingAndStaleBackupExists_ShouldCleanStaleBackup()
        {
            _saveManager.Save(1, CreateMarkedSaveData(11));
            string primaryPath = _saveManager.GetSlotPath(1);
            string backupPath = primaryPath + ".bak";

            File.Move(primaryPath, backupPath);

            _saveManager.Save(1, CreateMarkedSaveData(25));

            Assert.That(File.Exists(primaryPath), Is.True);
            Assert.That(File.Exists(backupPath), Is.False);
            Assert.That(
                _saveManager.Load(1).PlayerData.CurrentHP,
                Is.EqualTo(25));
        }

        [Test]
        public void SaveManager_Load_WhenOldVersionAndMigrationRegistered_ShouldUpgrade()
        {
            SaveData oldSave = CreateSampleSaveData();
            oldSave.SaveVersion = 1;

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(oldSave));

            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            registry.Register(new FakeSaveMigration(1, data =>
            {
                data.PlayerData.CurrentHP = 42;
                return data;
            }));

            SaveManager manager = new SaveManager(_testDirectory, registry, 2);

            SaveData loaded = manager.Load(1);

            Assert.That(loaded.SaveVersion, Is.EqualTo(2));
            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(42));
        }

        [Test]
        public void SaveManager_Load_WhenMigrationMissing_ShouldThrowInvalidDataException()
        {
            SaveData oldSave = CreateSampleSaveData();
            oldSave.SaveVersion = 1;

            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(
                _saveManager.GetSlotPath(1),
                JsonConvert.SerializeObject(oldSave));

            SaveManager manager = new SaveManager(
                _testDirectory,
                new SaveMigrationRegistry(),
                2);

            Assert.Throws<InvalidDataException>(() => manager.Load(1));
        }

        [Test]
        public void SaveManager_Load_WhenBackupOlderVersion_ShouldMigrateRecoveredData()
        {
            SaveData oldSave = CreateSampleSaveData();
            oldSave.SaveVersion = 1;

            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            registry.Register(new FakeSaveMigration(1, data =>
            {
                data.PlayerData.CurrentHP = 42;
                return data;
            }));

            SaveManager manager = new SaveManager(_testDirectory, registry, 2);

            Directory.CreateDirectory(_testDirectory);
            string primaryPath = manager.GetSlotPath(1);
            File.WriteAllText(
                primaryPath + ".bak",
                JsonConvert.SerializeObject(oldSave));

            LogAssert.Expect(
                LogType.Warning,
                new Regex("已从备份文件恢复读取"));

            SaveData loaded = manager.Load(1);

            Assert.That(loaded.SaveVersion, Is.EqualTo(2));
            Assert.That(loaded.PlayerData.CurrentHP, Is.EqualTo(42));
        }

        [Test]
        public void SaveMigrationRegistry_Migrate_ShouldApplyChainedMigrationsInOrder()
        {
            List<int> appliedSteps = new List<int>();
            SaveMigrationRegistry registry = new SaveMigrationRegistry();

            registry.Register(new FakeSaveMigration(1, data =>
            {
                appliedSteps.Add(1);
                data.PlayerData.CurrentHP += 1;
                return data;
            }));
            registry.Register(new FakeSaveMigration(2, data =>
            {
                appliedSteps.Add(2);
                data.PlayerData.CurrentHP *= 2;
                return data;
            }));

            SaveData migrated = registry.Migrate(CreateSampleSaveData(), 3);

            Assert.That(appliedSteps, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(migrated.SaveVersion, Is.EqualTo(3));
            Assert.That(migrated.PlayerData.CurrentHP, Is.EqualTo(152));
        }

        [Test]
        public void SaveMigrationRegistry_Migrate_WhenSameVersion_ShouldReturnSameInstance()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            SaveData data = CreateSampleSaveData();

            SaveData result = registry.Migrate(
                data,
                SaveData.CurrentVersion);

            Assert.That(result, Is.SameAs(data));
        }

        [Test]
        public void SaveMigrationRegistry_Migrate_WhenSaveIsNewerThanTarget_ShouldThrow()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            SaveData data = CreateSampleSaveData();
            data.SaveVersion = 2;

            Assert.Throws<InvalidDataException>(
                () => registry.Migrate(data, 1));
        }

        [Test]
        public void SaveMigrationRegistry_Migrate_WhenMigrationReturnsNull_ShouldThrow()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            registry.Register(new FakeSaveMigration(1, data => null));

            Assert.Throws<InvalidDataException>(
                () => registry.Migrate(CreateSampleSaveData(), 2));
        }

        [Test]
        public void SaveMigrationRegistry_Migrate_WhenMigrationThrows_ShouldWrapAndThrow()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();
            registry.Register(new FakeSaveMigration(1, data =>
                throw new InvalidOperationException("boom")));

            Assert.Throws<InvalidDataException>(
                () => registry.Migrate(CreateSampleSaveData(), 2));
        }

        [Test]
        public void SaveMigrationRegistry_Register_ShouldRejectInvalidMigration()
        {
            SaveMigrationRegistry registry = new SaveMigrationRegistry();

            Assert.Throws<ArgumentNullException>(
                () => registry.Register(null));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => registry.Register(new FakeSaveMigration(0)));

            Assert.Throws<ArgumentException>(
                () => registry.Register(new FakeSaveMigration(1, null, 3)));

            registry.Register(new FakeSaveMigration(1));

            Assert.Throws<InvalidOperationException>(
                () => registry.Register(new FakeSaveMigration(1)));
        }

        private static SaveData CreateSampleSaveData()
        {
            SaveData data = new SaveData();

            data.PlayerData.CurrentHP = 75;
            data.PlayerData.CurrentMP = 30;
            data.PlayerData.PositionX = 1.5f;
            data.PlayerData.PositionY = 2f;
            data.PlayerData.PositionZ = 3.5f;
            data.PlayerData.RotationY = 90f;

            data.InventoryData.Capacity = 12;
            data.InventoryData.Slots.Add(
                new InventorySlotSaveData
                {
                    ItemId = "potion",
                    Amount = 3
                });

            data.NarrativeData.Variables.Add(
                new StoryVariableSaveData
                {
                    Key = "guard_trust",
                    Value = 2
                });

            return data;
        }

        /// <summary>
        /// 为每个槽位生成带可识别标记的存档数据，便于验证互不串扰。
        /// </summary>
        private static SaveData CreateMarkedSaveData(int marker)
        {
            SaveData data = CreateSampleSaveData();

            data.PlayerData.CurrentHP = marker;
            data.PlayerData.CurrentMP = marker + 1;
            data.PlayerData.PositionX = marker * 1.5f;
            data.PlayerData.RotationY = marker * 10f;

            data.InventoryData.Slots[0].ItemId = "item_" + marker;
            data.InventoryData.Slots[0].Amount = marker;
            data.NarrativeData.Variables[0].Key = "key_" + marker;
            data.NarrativeData.Variables[0].Value = marker;

            return data;
        }

        private sealed class FakeSaveMigration : ISaveMigration
        {
            private readonly Func<SaveData, SaveData> _migrate;

            public FakeSaveMigration(
                int fromVersion,
                Func<SaveData, SaveData> migrate = null,
                int? toVersion = null)
            {
                FromVersion = fromVersion;
                ToVersion = toVersion ?? fromVersion + 1;
                _migrate = migrate;
            }

            public int FromVersion { get; }

            public int ToVersion { get; }

            public SaveData Migrate(SaveData data)
            {
                return _migrate != null ? _migrate(data) : data;
            }
        }
    }
}