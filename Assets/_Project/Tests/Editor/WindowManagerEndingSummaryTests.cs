using NarrativeEchoes.Core;
using NarrativeEchoes.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Tests
{
    public class WindowManagerEndingSummaryTests
    {
        private GameObject _root;
        private WindowManager _windowManager;
        private GameObject _inventoryPanel;
        private GameObject _questPanel;
        private GameObject _saveMenuPanel;
        private GameObject _endingSummaryPanel;
        private readonly System.Collections.Generic.List<bool> _windowStates =
            new System.Collections.Generic.List<bool>();

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _windowStates.Clear();

            _root = new GameObject("WindowManagerEndingSummaryTests_Root");

            _inventoryPanel = CreatePanel("InventoryPanel");
            _questPanel = CreatePanel("QuestPanel");
            _saveMenuPanel = CreatePanel("SaveMenuPanel");
            _endingSummaryPanel = CreatePanel("EndingSummaryPanel");

            GameObject managerObject = new GameObject("WindowManager");
            managerObject.transform.SetParent(_root.transform, false);
            _windowManager = managerObject.AddComponent<WindowManager>();

            SetSerializedField(_windowManager, "_inventoryPanel", _inventoryPanel);
            SetSerializedField(_windowManager, "_questPanel", _questPanel);
            SetSerializedField(_windowManager, "_saveMenuPanel", _saveMenuPanel);
            SetSerializedField(
                _windowManager,
                "_endingSummaryPanel",
                _endingSummaryPanel);

            EventBus.Subscribe<UIWindowStateChangedEvent>(OnWindowStateChanged);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();

            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void SetEndingSequenceActive_MakesIsAnyWindowOpenTrue()
        {
            Assert.IsFalse(_windowManager.IsAnyWindowOpen);
            Assert.IsFalse(_windowManager.IsEndingSequenceActive);

            _windowManager.SetEndingSequenceActive(true);

            Assert.IsTrue(_windowManager.IsEndingSequenceActive);
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);
            Assert.That(_windowStates, Is.EqualTo(new[] { true }));

            _windowManager.SetEndingSequenceActive(false);

            Assert.IsFalse(_windowManager.IsAnyWindowOpen);
            Assert.That(_windowStates, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void EndingSequenceLock_BlocksInventoryQuestSaveShortcuts()
        {
            _windowManager.SetEndingSequenceActive(true);

            _windowManager.ToggleInventory();
            _windowManager.ToggleQuest();
            _windowManager.ToggleSave();

            Assert.IsFalse(_inventoryPanel.activeSelf);
            Assert.IsFalse(_questPanel.activeSelf);
            Assert.IsFalse(_saveMenuPanel.activeSelf);
        }

        [Test]
        public void ShowEndingSummaryPanel_ClosesOtherWindows()
        {
            _inventoryPanel.SetActive(true);
            _questPanel.SetActive(true);
            _saveMenuPanel.SetActive(true);

            _windowManager.ShowEndingSummaryPanel();

            Assert.IsFalse(_inventoryPanel.activeSelf);
            Assert.IsFalse(_questPanel.activeSelf);
            Assert.IsFalse(_saveMenuPanel.activeSelf);
            Assert.IsTrue(_endingSummaryPanel.activeSelf);
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);
        }

        [Test]
        public void HideEndingSummaryPanel_SyncsStateWithoutReleasingLock()
        {
            _windowManager.SetEndingSequenceActive(true);
            _windowManager.ShowEndingSummaryPanel();
            _windowStates.Clear();

            _windowManager.HideEndingSummaryPanel();

            Assert.IsFalse(_endingSummaryPanel.activeSelf);
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);
            Assert.AreEqual(0, _windowStates.Count);

            _windowManager.SetEndingSequenceActive(false);

            Assert.IsFalse(_windowManager.IsAnyWindowOpen);
            Assert.That(_windowStates, Is.EqualTo(new[] { false }));
        }

        [Test]
        public void UnlockEndingSequence_RestoresNormalShortcuts()
        {
            _windowManager.SetEndingSequenceActive(true);
            _windowManager.ToggleInventory();
            Assert.IsFalse(_inventoryPanel.activeSelf);

            _windowManager.SetEndingSequenceActive(false);

            _windowManager.ToggleInventory();
            Assert.IsTrue(_inventoryPanel.activeSelf);

            _windowManager.ToggleQuest();
            Assert.IsTrue(_questPanel.activeSelf);
            Assert.IsFalse(_inventoryPanel.activeSelf);

            _windowManager.ToggleSave();
            Assert.IsTrue(_saveMenuPanel.activeSelf);
            Assert.IsFalse(_questPanel.activeSelf);
        }

        [Test]
        public void NullEndingSummaryPanel_IsCompatibleWithSandbox()
        {
            SetSerializedField(_windowManager, "_endingSummaryPanel", null);

            Assert.DoesNotThrow(() => _windowManager.ShowEndingSummaryPanel());
            Assert.DoesNotThrow(() => _windowManager.HideEndingSummaryPanel());
            Assert.IsFalse(_windowManager.IsAnyWindowOpen);

            _windowManager.SetEndingSequenceActive(true);
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);

            Assert.DoesNotThrow(() => _windowManager.ShowEndingSummaryPanel());
            Assert.DoesNotThrow(() => _windowManager.HideEndingSummaryPanel());
            // 流程锁仍在时 IsAnyWindowOpen 保持为 true，不因面板引用为空而被误解锁
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);

            _windowManager.SetEndingSequenceActive(false);
            Assert.IsFalse(_windowManager.IsAnyWindowOpen);
            _windowManager.ToggleInventory();
            Assert.IsTrue(_inventoryPanel.activeSelf);
        }

        private GameObject CreatePanel(string name)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(_root.transform, false);
            panel.SetActive(false);
            return panel;
        }

        private void OnWindowStateChanged(UIWindowStateChangedEvent evt)
        {
            _windowStates.Add(evt.IsAnyOpen);
        }

        private static void SetSerializedField(
            Component target,
            string fieldName,
            Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            Assert.IsNotNull(property, "找不到序列化字段：" + fieldName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
