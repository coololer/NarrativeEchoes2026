using NarrativeEchoes.Character;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Character.Tests
{
    public class CharacterStatsRestoreTests
    {
        private CharacterStatsData _data;
        private CharacterStats _stats;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<CharacterStatsData>();
            _created.Add(_data);

            SerializedObject serializedObject = new SerializedObject(_data);
            serializedObject.FindProperty("_characterId").stringValue = "TestCharacter";
            serializedObject.FindProperty("_attack").intValue = 20;
            serializedObject.FindProperty("_defense").intValue = 10;
            serializedObject.FindProperty("_speed").intValue = 12;
            serializedObject.ApplyModifiedPropertiesWithoutUndo();

            _stats = new CharacterStats(_data);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in _created)
            {
                if (item != null)
                    Object.DestroyImmediate(item);
            }

            _created.Clear();
        }

        private static StatModifier CreateModifier(
            string id,
            StatType statType = StatType.Attack,
            ModifierType modifierType = ModifierType.Additive,
            float value = 5f)
        {
            return new StatModifier(id, statType, modifierType, (int)value);
        }

        [Test]
        public void RestoreRuntimeState_RestoresHealthManaAndModifiers()
        {
            var modifiers = new List<StatModifier>
            {
                CreateModifier("restore_attack", value: 8f),
                CreateModifier(
                    "restore_defense",
                    StatType.Defense,
                    ModifierType.Additive,
                    3f)
            };

            bool result = _stats.RestoreRuntimeState(
                _stats.MaxHP - 10,
                _stats.MaxMP - 5,
                modifiers);

            Assert.IsTrue(result);
            Assert.AreEqual(_stats.MaxHP - 10, _stats.CurrentHP);
            Assert.AreEqual(_stats.MaxMP - 5, _stats.CurrentMP);
            Assert.AreEqual(2, _stats.Modifiers.Count);
            Assert.AreEqual("restore_attack", _stats.Modifiers[0].ModifierId);
            Assert.AreEqual("restore_defense", _stats.Modifiers[1].ModifierId);
        }

        [Test]
        public void RestoreRuntimeState_ReplacesExistingModifiers()
        {
            _stats.AddModifier(CreateModifier("old_modifier"));

            var restoredModifiers = new List<StatModifier>
            {
                CreateModifier("new_modifier", value: 10f)
            };

            bool result = _stats.RestoreRuntimeState(
                _stats.MaxHP,
                _stats.MaxMP,
                restoredModifiers);

            Assert.IsTrue(result);
            Assert.AreEqual(1, _stats.Modifiers.Count);
            Assert.AreEqual("new_modifier", _stats.Modifiers[0].ModifierId);
        }

        [Test]
        public void RestoreRuntimeState_RejectsHealthOutOfRange()
        {
            int originalHP = _stats.CurrentHP;
            int originalMP = _stats.CurrentMP;

            bool result = _stats.RestoreRuntimeState(
                -1,
                originalMP,
                new List<StatModifier>());

            Assert.IsFalse(result);
            Assert.AreEqual(originalHP, _stats.CurrentHP);
            Assert.AreEqual(originalMP, _stats.CurrentMP);
        }

        [Test]
        public void RestoreRuntimeState_RejectsManaOutOfRange()
        {
            int originalHP = _stats.CurrentHP;
            int originalMP = _stats.CurrentMP;

            bool result = _stats.RestoreRuntimeState(
                originalHP,
                _stats.MaxMP + 1,
                new List<StatModifier>());

            Assert.IsFalse(result);
            Assert.AreEqual(originalHP, _stats.CurrentHP);
            Assert.AreEqual(originalMP, _stats.CurrentMP);
        }

        [Test]
        public void RestoreRuntimeState_RejectsNullModifierList()
        {
            int originalHP = _stats.CurrentHP;
            int originalMP = _stats.CurrentMP;

            bool result = _stats.RestoreRuntimeState(
                originalHP - 1,
                originalMP,
                null);

            Assert.IsFalse(result);
            Assert.AreEqual(originalHP, _stats.CurrentHP);
            Assert.AreEqual(originalMP, _stats.CurrentMP);
        }

        [Test]
        public void RestoreRuntimeState_RejectsNullModifier()
        {
            var modifiers = new List<StatModifier>
            {
                CreateModifier("valid"),
                null
            };

            int originalHP = _stats.CurrentHP;

            bool result = _stats.RestoreRuntimeState(
                originalHP - 1,
                _stats.CurrentMP,
                modifiers);

            Assert.IsFalse(result);
            Assert.AreEqual(originalHP, _stats.CurrentHP);
            Assert.AreEqual(0, _stats.Modifiers.Count);
        }

        [Test]
        public void RestoreRuntimeState_RejectsDuplicateModifierIds()
        {
            var modifiers = new List<StatModifier>
            {
                CreateModifier("duplicate"),
                CreateModifier("duplicate", value: 10f)
            };

            bool result = _stats.RestoreRuntimeState(
                _stats.CurrentHP - 1,
                _stats.CurrentMP,
                modifiers);

            Assert.IsFalse(result);
            Assert.AreEqual(0, _stats.Modifiers.Count);
        }

        [Test]
        public void RestoreRuntimeState_RejectsEmptyModifierId()
        {
            var modifiers = new List<StatModifier>
            {
                CreateModifier(" ")
            };

            bool result = _stats.RestoreRuntimeState(
                _stats.CurrentHP - 1,
                _stats.CurrentMP,
                modifiers);

            Assert.IsFalse(result);
            Assert.AreEqual(0, _stats.Modifiers.Count);
        }

        [Test]
        public void RestoreRuntimeState_NotifiesWhenHealthOrManaChanges()
        {
            int healthEvents = 0;
            int manaEvents = 0;

            _stats.HealthChanged += (_, __) => healthEvents++;
            _stats.ManaChanged += (_, __) => manaEvents++;

            bool result = _stats.RestoreRuntimeState(
                _stats.MaxHP - 10,
                _stats.MaxMP - 5,
                new List<StatModifier>());

            Assert.IsTrue(result);
            Assert.AreEqual(1, healthEvents);
            Assert.AreEqual(1, manaEvents);
        }

        [Test]
        public void RestoreRuntimeState_DoesNotNotifyWhenHealthAndManaAreUnchanged()
        {
            int healthEvents = 0;
            int manaEvents = 0;

            _stats.HealthChanged += (_, __) => healthEvents++;
            _stats.ManaChanged += (_, __) => manaEvents++;

            bool result = _stats.RestoreRuntimeState(
                _stats.CurrentHP,
                _stats.CurrentMP,
                new List<StatModifier>());

            Assert.IsTrue(result);
            Assert.AreEqual(0, healthEvents);
            Assert.AreEqual(0, manaEvents);
        }
    }
}