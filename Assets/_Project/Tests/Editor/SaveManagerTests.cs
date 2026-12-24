using System;
using System.IO;
using Newtonsoft.Json;
using NUnit.Framework;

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
    }
}