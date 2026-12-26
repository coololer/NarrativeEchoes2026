using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Save;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI.Tests
{
    /// <summary>
    /// 存档菜单交互测试：
    /// 按钮可点态随槽位状态切换，无效槽位禁存禁读但可删，确认面板缺失时不执行待确认操作。
    /// </summary>
    public class SaveMenuPresenterTests
    {
        private string _testDirectory;
        private SaveManager _saveManager;
        private GameObject _coordinatorHost;
        private SaveLoadCoordinator _coordinator;

        private GameObject _panel;
        private SaveMenuPresenter _presenter;

        private SaveSlotView[] _slotViews;
        private TextMeshProUGUI[] _slotTitles;
        private TextMeshProUGUI[] _slotStatuses;
        private TextMeshProUGUI[] _slotTimes;
        private GameObject[] _slotIndicators;
        private Button[] _slotButtons;

        private Button _saveButton;
        private Button _loadButton;
        private Button _deleteButton;
        private Button _refreshButton;
        private Button _backButton;
        private Button _confirmButton;
        private Button _cancelButton;
        private TextMeshProUGUI _messageText;
        private TextMeshProUGUI _confirmationText;
        private GameObject _confirmationPanel;

        [SetUp]
        public void SetUp()
        {
            _testDirectory = Path.Combine(
                Path.GetTempPath(),
                "NarrativeEchoes_MenuTests_" + Guid.NewGuid().ToString("N"));

            _saveManager = new SaveManager(_testDirectory);

            _coordinatorHost = new GameObject("SaveMenuPresenterTests_Coordinator");
            _coordinator = _coordinatorHost.AddComponent<SaveLoadCoordinator>();

            FieldInfo managerField = typeof(SaveLoadCoordinator).GetField(
                "_saveManager",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(managerField, Is.Not.Null);
            managerField.SetValue(_coordinator, _saveManager);

            _panel = new GameObject("SaveMenuPanel", typeof(RectTransform));
            _panel.SetActive(false);

            BuildMenu();

            _presenter = _panel.AddComponent<SaveMenuPresenter>();

            SerializedObject serialized = new SerializedObject(_presenter);
            serialized.FindProperty("_coordinator").objectReferenceValue = _coordinator;

            SerializedProperty slotViews = serialized.FindProperty("_slotViews");
            slotViews.arraySize = _slotViews.Length;
            for (int i = 0; i < _slotViews.Length; i++)
                slotViews.GetArrayElementAtIndex(i).objectReferenceValue = _slotViews[i];

            serialized.FindProperty("_saveButton").objectReferenceValue = _saveButton;
            serialized.FindProperty("_loadButton").objectReferenceValue = _loadButton;
            serialized.FindProperty("_deleteButton").objectReferenceValue = _deleteButton;
            serialized.FindProperty("_refreshButton").objectReferenceValue = _refreshButton;
            serialized.FindProperty("_backButton").objectReferenceValue = _backButton;
            serialized.FindProperty("_messageText").objectReferenceValue = _messageText;
            serialized.FindProperty("_confirmationPanel").objectReferenceValue = _confirmationPanel;
            serialized.FindProperty("_confirmationText").objectReferenceValue = _confirmationText;
            serialized.FindProperty("_confirmButton").objectReferenceValue = _confirmButton;
            serialized.FindProperty("_cancelButton").objectReferenceValue = _cancelButton;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // EditMode 下 Unity 不驱动生命周期，显式调用 Awake / OnEnable。
            InvokeLifecycle(_presenter, "Awake");
            _panel.SetActive(true);
            InvokeLifecycle(_presenter, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null)
                InvokeLifecycle(_presenter, "OnDisable");

            if (_panel != null)
                UnityEngine.Object.DestroyImmediate(_panel);

            if (_coordinatorHost != null)
                UnityEngine.Object.DestroyImmediate(_coordinatorHost);

            if (Directory.Exists(_testDirectory))
                Directory.Delete(_testDirectory, true);
        }

        [Test]
        public void OnEnable_EmptySlots_DisablesLoadAndDelete()
        {
            Assert.That(_saveButton.interactable, Is.True);
            Assert.That(_loadButton.interactable, Is.False);
            Assert.That(_deleteButton.interactable, Is.False);

            Assert.That(_slotStatuses[0].text, Is.EqualTo("空槽位"));
            Assert.That(_slotTitles[0].text, Is.EqualTo("存档槽位 1"));
            Assert.That(_slotIndicators[0].activeSelf, Is.True);
            Assert.That(_slotIndicators[1].activeSelf, Is.False);
            Assert.That(_messageText.text, Is.EqualTo("已选择存档槽位 1。"));
        }

        [Test]
        public void HandleSlotSelected_ValidSlot_UpdatesSelectionAndButtons()
        {
            _saveManager.Save(2, CreateSampleSaveData());

            _refreshButton.onClick.Invoke();
            Assert.That(_slotStatuses[1].text, Is.EqualTo("已有存档"));

            _slotButtons[1].onClick.Invoke();

            Assert.That(_slotIndicators[1].activeSelf, Is.True);
            Assert.That(_slotIndicators[0].activeSelf, Is.False);
            Assert.That(_saveButton.interactable, Is.True);
            Assert.That(_loadButton.interactable, Is.True);
            Assert.That(_deleteButton.interactable, Is.True);
            Assert.That(_messageText.text, Is.EqualTo("已选择存档槽位 2。"));
            Assert.That(_slotTitles[1].text, Is.EqualTo("存档槽位 2"));
        }

        [Test]
        public void HandleSlotSelected_CorruptedSlot_DisablesSaveAndLoadButAllowsDelete()
        {
            const string original = "{ bad json";
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(3), original);

            _refreshButton.onClick.Invoke();

            Assert.That(_slotStatuses[2].text, Is.EqualTo("存档损坏或无法读取"));
            Assert.That(_slotTimes[2].text, Is.EqualTo("请删除该槽位"));

            _slotButtons[2].onClick.Invoke();

            Assert.That(_slotIndicators[2].activeSelf, Is.True);
            Assert.That(_saveButton.interactable, Is.False);
            Assert.That(_loadButton.interactable, Is.False);
            Assert.That(_deleteButton.interactable, Is.True);
            Assert.That(_messageText.text, Does.Contain("无法读取"));

            // 即使直接触发保存点击，也不得覆盖损坏文件。
            _saveButton.onClick.Invoke();
            Assert.That(_messageText.text, Does.Contain("不能直接保存"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(3)), Is.EqualTo(original));
        }

        [Test]
        public void HandleSlotSelected_UnsupportedVersionSlot_DisablesSaveAndLoadButAllowsDelete()
        {
            SaveData oldData = CreateSampleSaveData();
            oldData.SaveVersion = SaveData.CurrentVersion + 1;
            string original = Newtonsoft.Json.JsonConvert.SerializeObject(oldData);
            Directory.CreateDirectory(_testDirectory);
            File.WriteAllText(_saveManager.GetSlotPath(1), original);

            _refreshButton.onClick.Invoke();

            Assert.That(_slotStatuses[0].text, Is.EqualTo("存档损坏或无法读取"));
            Assert.That(_slotTimes[0].text, Is.EqualTo("请删除该槽位"));
            Assert.That(_saveButton.interactable, Is.False);
            Assert.That(_loadButton.interactable, Is.False);
            Assert.That(_deleteButton.interactable, Is.True);

            _slotButtons[0].onClick.Invoke();
            Assert.That(_slotIndicators[0].activeSelf, Is.True);
            Assert.That(_messageText.text, Does.Contain("版本"));

            // 即使直接触发保存点击，也不得覆盖版本不兼容的旧存档。
            _saveButton.onClick.Invoke();
            Assert.That(_messageText.text, Does.Contain("不能直接保存"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(original));
        }

        [Test]
        public void BeginConfirmation_WithoutPanel_DoesNotExecutePendingAction()
        {
            _saveManager.Save(1, CreateSampleSaveData());
            _refreshButton.onClick.Invoke();

            SerializedObject serialized = new SerializedObject(_presenter);
            serialized.FindProperty("_confirmationPanel").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _saveButton.onClick.Invoke();

            Assert.That(_messageText.text, Is.EqualTo("未配置确认面板，操作已取消。"));

            FieldInfo pendingField = typeof(SaveMenuPresenter).GetField(
                "_pendingAction",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(pendingField, Is.Not.Null);
            Assert.That(pendingField.GetValue(_presenter).ToString(), Is.EqualTo("None"));

            // 清理后点击确认不应执行任何待确认操作。
            _confirmButton.onClick.Invoke();
            Assert.That(_messageText.text, Is.EqualTo("未配置确认面板，操作已取消。"));
        }

        [Test]
        public void BackButton_Click_ClosesMenuPanel()
        {
            Assert.That(_panel.activeSelf, Is.True);

            _backButton.onClick.Invoke();

            Assert.That(_panel.activeSelf, Is.False);
        }

        [Test]
        public void DeleteConfirmation_RemovesOnlySelectedSlot()
        {
            SaveData slot1Data = CreateSampleSaveData();
            slot1Data.PlayerData.CurrentHP = 11;
            _saveManager.Save(1, slot1Data);
            SaveData slot2Data = CreateSampleSaveData();
            slot2Data.PlayerData.CurrentHP = 22;
            _saveManager.Save(2, slot2Data);

            string slot1Before = File.ReadAllText(_saveManager.GetSlotPath(1));

            _refreshButton.onClick.Invoke();
            _slotButtons[1].onClick.Invoke();
            _deleteButton.onClick.Invoke();

            Assert.That(_confirmationPanel.activeSelf, Is.True);
            Assert.That(_confirmationText.text, Does.Contain("存档槽位 2"));
            Assert.That(_saveManager.Exists(2), Is.True);

            _confirmButton.onClick.Invoke();

            Assert.That(_confirmationPanel.activeSelf, Is.False);
            Assert.That(_saveManager.Exists(2), Is.False);
            Assert.That(_slotStatuses[1].text, Is.EqualTo("空槽位"));
            Assert.That(_saveButton.interactable, Is.True);
            Assert.That(_loadButton.interactable, Is.False);
            Assert.That(_deleteButton.interactable, Is.False);
            Assert.That(_messageText.text, Is.EqualTo("存档槽位 2 已删除。"));

            Assert.That(_saveManager.Exists(1), Is.True);
            Assert.That(_slotStatuses[0].text, Is.EqualTo("已有存档"));
            Assert.That(File.ReadAllText(_saveManager.GetSlotPath(1)), Is.EqualTo(slot1Before));
        }

        [Test]
        public void CancelDeleteConfirmation_KeepsFileAndClearsPendingAction()
        {
            _saveManager.Save(1, CreateSampleSaveData());
            _refreshButton.onClick.Invoke();

            _deleteButton.onClick.Invoke();
            Assert.That(_confirmationPanel.activeSelf, Is.True);

            _cancelButton.onClick.Invoke();

            Assert.That(_confirmationPanel.activeSelf, Is.False);
            Assert.That(_saveManager.Exists(1), Is.True);

            // 取消后再次点击确认，不应执行此前待确认的删除操作。
            _confirmButton.onClick.Invoke();
            Assert.That(_saveManager.Exists(1), Is.True);
            Assert.That(_slotStatuses[0].text, Is.EqualTo("已有存档"));
        }

        private void BuildMenu()
        {
            _saveButton = CreateButton("SaveButton", _panel.transform);
            _loadButton = CreateButton("LoadButton", _panel.transform);
            _deleteButton = CreateButton("DeleteButton", _panel.transform);
            _refreshButton = CreateButton("RefreshButton", _panel.transform);
            _backButton = CreateButton("BackButton", _panel.transform);
            _messageText = CreateText("MessageText", _panel.transform);

            _confirmationPanel = new GameObject("ConfirmationPanel", typeof(RectTransform));
            _confirmationPanel.transform.SetParent(_panel.transform, false);
            _confirmationText = CreateText("ConfirmationText", _confirmationPanel.transform);
            _confirmButton = CreateButton("ConfirmButton", _confirmationPanel.transform);
            _cancelButton = CreateButton("CancelButton", _confirmationPanel.transform);

            _slotViews = new SaveSlotView[SaveManager.SlotCount];
            _slotTitles = new TextMeshProUGUI[SaveManager.SlotCount];
            _slotStatuses = new TextMeshProUGUI[SaveManager.SlotCount];
            _slotTimes = new TextMeshProUGUI[SaveManager.SlotCount];
            _slotIndicators = new GameObject[SaveManager.SlotCount];
            _slotButtons = new Button[SaveManager.SlotCount];

            for (int i = 0; i < SaveManager.SlotCount; i++)
            {
                GameObject slotObject = new GameObject(
                    "SaveSlot_" + (i + 1),
                    typeof(RectTransform));
                slotObject.transform.SetParent(_panel.transform, false);

                _slotTitles[i] = CreateText("Title", slotObject.transform);
                _slotStatuses[i] = CreateText("Status", slotObject.transform);
                _slotTimes[i] = CreateText("SaveTime", slotObject.transform);

                _slotIndicators[i] = new GameObject("Indicator", typeof(RectTransform));
                _slotIndicators[i].transform.SetParent(slotObject.transform, false);

                _slotButtons[i] = CreateButton("SelectButton", slotObject.transform);

                SaveSlotView view = slotObject.AddComponent<SaveSlotView>();
                SerializedObject slotSerialized = new SerializedObject(view);
                slotSerialized.FindProperty("_slotTitleText").objectReferenceValue = _slotTitles[i];
                slotSerialized.FindProperty("_statusText").objectReferenceValue = _slotStatuses[i];
                slotSerialized.FindProperty("_saveTimeText").objectReferenceValue = _slotTimes[i];
                slotSerialized.FindProperty("_selectButton").objectReferenceValue = _slotButtons[i];
                slotSerialized.FindProperty("_selectedIndicator").objectReferenceValue = _slotIndicators[i];
                slotSerialized.ApplyModifiedPropertiesWithoutUndo();

                InvokeLifecycle(view, "Awake");
                _slotViews[i] = view;
            }
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private static Button CreateButton(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<Button>();
        }

        private static void InvokeLifecycle(SaveMenuPresenter presenter, string methodName)
        {
            MethodInfo method = typeof(SaveMenuPresenter).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);
            method.Invoke(presenter, null);
        }

        private static void InvokeLifecycle(SaveSlotView view, string methodName)
        {
            MethodInfo method = typeof(SaveSlotView).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);
            method.Invoke(view, null);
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
