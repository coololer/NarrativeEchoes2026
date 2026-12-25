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
        [Test]
        public void TryPrepareRestore_DoesNotModifyCurrentState()
        {
            _stats.AddModifier(CreateModifier("existing"));

            int originalHP = _stats.CurrentHP;
            int originalMP = _stats.CurrentMP;
            int originalModifierCount = _stats.Modifiers.Count;

            bool result = _stats.TryPrepareRestore(
                originalHP - 10,
                originalMP - 5,
                new List<StatModifier>
                {
            CreateModifier("restored")
                },
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);
            Assert.IsNotNull(prepared);

            // Prepare 只准备数据，不得修改角色当前状态。
            Assert.AreEqual(originalHP, _stats.CurrentHP);
            Assert.AreEqual(originalMP, _stats.CurrentMP);
            Assert.AreEqual(originalModifierCount, _stats.Modifiers.Count);
            Assert.AreEqual("existing", _stats.Modifiers[0].ModifierId);
        }

        [Test]
        public void TryPrepareRestore_RejectsInvalidStatType()
        {
            var modifiers = new List<StatModifier>
    {
        CreateModifier(
            "invalid_stat",
            (StatType)999,
            ModifierType.Additive)
    };

            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP,
                _stats.CurrentMP,
                modifiers,
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsFalse(result);
            Assert.IsNull(prepared);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryPrepareRestore_RejectsInvalidModifierType()
        {
            var modifiers = new List<StatModifier>
    {
        CreateModifier(
            "invalid_modifier",
            StatType.Attack,
            (ModifierType)999)
    };

            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP,
                _stats.CurrentMP,
                modifiers,
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsFalse(result);
            Assert.IsNull(prepared);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryPrepareRestore_RejectsDuplicateModifierIds()
        {
            var modifiers = new List<StatModifier>
    {
        CreateModifier("duplicate"),
        CreateModifier("duplicate")
    };

            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP,
                _stats.CurrentMP,
                modifiers,
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsFalse(result);
            Assert.IsNull(prepared);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryPrepareRestore_DeepCopiesModifiers()
        {
            var sourceModifier = CreateModifier(
                "restore_attack",
                value: 10f);

            var modifiers = new List<StatModifier>
    {
        sourceModifier
    };

            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP - 10,
                _stats.CurrentMP,
                modifiers,
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);

            // 修改调用方的原始数据。
            sourceModifier.Value = 999;
            sourceModifier.ModifierId = "changed";

            // 准备数据不能受到原始对象后续修改的影响。
            _stats.ApplyPreparedRestore(prepared);

            Assert.AreEqual(1, _stats.Modifiers.Count);
            Assert.AreEqual("restore_attack", _stats.Modifiers[0].ModifierId);
            Assert.AreEqual(10, _stats.Modifiers[0].Value);
        }

        [Test]
        public void ApplyPreparedRestore_UpdatesRuntimeState()
        {
            int targetHP = _stats.MaxHP - 20;
            int targetMP = _stats.MaxMP - 10;

            var modifiers = new List<StatModifier>
    {
        CreateModifier("restored_attack", value: 8f)
    };

            bool result = _stats.TryPrepareRestore(
                targetHP,
                targetMP,
                modifiers,
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);

            _stats.ApplyPreparedRestore(prepared);

            Assert.AreEqual(targetHP, _stats.CurrentHP);
            Assert.AreEqual(targetMP, _stats.CurrentMP);
            Assert.AreEqual(1, _stats.Modifiers.Count);
            Assert.AreEqual(
                "restored_attack",
                _stats.Modifiers[0].ModifierId);
        }

        [Test]
        public void ApplyPreparedRestore_CanDelayNotifications()
        {
            int healthEvents = 0;
            int manaEvents = 0;

            _stats.HealthChanged += (_, __) => healthEvents++;
            _stats.ManaChanged += (_, __) => manaEvents++;

            bool result = _stats.TryPrepareRestore(
                _stats.MaxHP - 10,
                _stats.MaxMP - 5,
                new List<StatModifier>(),
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);

            // 静默应用：状态改变，但不通知监听者。
            _stats.ApplyPreparedRestore(prepared, false);

            Assert.AreEqual(_stats.MaxHP - 10, _stats.CurrentHP);
            Assert.AreEqual(_stats.MaxMP - 5, _stats.CurrentMP);
            Assert.AreEqual(0, healthEvents);
            Assert.AreEqual(0, manaEvents);

            // 统一通知阶段。
            _stats.NotifyPreparedRestore(prepared);

            Assert.AreEqual(1, healthEvents);
            Assert.AreEqual(1, manaEvents);
        }

        [Test]
        public void ApplyPreparedRestore_RejectsApplyingSamePlanTwice()
        {
            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP - 1,
                _stats.CurrentMP,
                new List<StatModifier>(),
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);

            _stats.ApplyPreparedRestore(prepared);

            Assert.Throws<System.InvalidOperationException>(
                () => _stats.ApplyPreparedRestore(prepared));
        }

        [Test]
        public void NotifyPreparedRestore_RejectsNotificationBeforeApply()
        {
            bool result = _stats.TryPrepareRestore(
                _stats.CurrentHP - 1,
                _stats.CurrentMP,
                new List<StatModifier>(),
                out CharacterStats.PreparedRestoreState prepared,
                out string error);

            Assert.IsTrue(result, error);

            Assert.Throws<System.InvalidOperationException>(
                () => _stats.NotifyPreparedRestore(prepared));
        }
    }
}