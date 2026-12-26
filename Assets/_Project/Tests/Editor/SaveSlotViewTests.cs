using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NarrativeEchoes.Save;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NarrativeEchoes.UI.Tests
{
    /// <summary>
    /// 存档槽位视图的状态映射测试：
    /// 有效、空槽、损坏三种状态显示固定短文案，选中指示与点击事件正确。
    /// </summary>
    public class SaveSlotViewTests
    {
        private GameObject _root;
        private SaveSlotView _view;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _statusText;
        private TextMeshProUGUI _saveTimeText;
        private Button _selectButton;
        private GameObject _indicator;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("SaveSlotViewTests", typeof(RectTransform));

            _titleText = CreateText("Title");
            _statusText = CreateText("Status");
            _saveTimeText = CreateText("SaveTime");

            _selectButton = CreateButton("SelectButton");

            _indicator = new GameObject("Indicator", typeof(RectTransform));
            _indicator.transform.SetParent(_root.transform, false);

            _view = _root.AddComponent<SaveSlotView>();

            SerializedObject serialized = new SerializedObject(_view);
            serialized.FindProperty("_slotTitleText").objectReferenceValue = _titleText;
            serialized.FindProperty("_statusText").objectReferenceValue = _statusText;
            serialized.FindProperty("_saveTimeText").objectReferenceValue = _saveTimeText;
            serialized.FindProperty("_selectButton").objectReferenceValue = _selectButton;
            serialized.FindProperty("_selectedIndicator").objectReferenceValue = _indicator;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // EditMode 下 Unity 不驱动生命周期，显式调用 Awake 绑定按钮监听。
            InvokeLifecycle(_view, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
        }

        [Test]
        public void SetInfo_ValidSave_DisplaysInfoAndSelection()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 2,
                HasSave = true,
                IsValid = true,
                SaveTimeText = "2026-12-27 00:45"
            };

            _view.SetInfo(info, true);

            Assert.That(_titleText.text, Is.EqualTo("存档槽位 2"));
            Assert.That(_statusText.text, Is.EqualTo("已有存档"));
            Assert.That(_saveTimeText.text, Is.EqualTo("2026-12-27 00:45"));
            Assert.That(_indicator.activeSelf, Is.True);

            _view.SetInfo(info, false);
            Assert.That(_indicator.activeSelf, Is.False);
        }

        [Test]
        public void SetInfo_EmptySlot_DisplaysEmptyState()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 1,
                HasSave = false,
                IsValid = false,
                ErrorMessage = "不应显示的旧错误"
            };

            _view.SetInfo(info, false);

            Assert.That(_titleText.text, Is.EqualTo("存档槽位 1"));
            Assert.That(_statusText.text, Is.EqualTo("空槽位"));
            Assert.That(_saveTimeText.text, Is.Empty);
        }

        [Test]
        public void SetInfo_InvalidSave_DisplaysShortHintInsteadOfRawError()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 3,
                HasSave = true,
                IsValid = false,
                ErrorMessage = "不支持的存档版本：2。这是一段不应该塞进卡片的长错误信息。"
            };

            _view.SetInfo(info, true);

            Assert.That(_statusText.text, Is.EqualTo("存档损坏或无法读取"));
            Assert.That(_saveTimeText.text, Is.EqualTo("请删除该槽位"));
            Assert.That(_saveTimeText.text, Is.Not.EqualTo(info.ErrorMessage));
        }

        [Test]
        public void SetInfo_ValidSaveWithoutTime_DisplaysEmptyText()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 1,
                HasSave = true,
                IsValid = true,
                SaveTimeText = null
            };

            _view.SetInfo(info, false);

            Assert.That(_saveTimeText.text, Is.Empty);
        }

        [Test]
        public void SetInfo_NullInfo_KeepsPreviousContent()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 2,
                HasSave = true,
                IsValid = true,
                SaveTimeText = "2026-12-27 00:45"
            };

            _view.SetInfo(info, false);

            LogAssert.Expect(
                LogType.Error,
                new Regex("槽位信息为空"));

            _view.SetInfo(null, true);

            Assert.That(_titleText.text, Is.EqualTo("存档槽位 2"));
            Assert.That(_statusText.text, Is.EqualTo("已有存档"));
            Assert.That(_saveTimeText.text, Is.EqualTo("2026-12-27 00:45"));
            Assert.That(_indicator.activeSelf, Is.False);
        }

        [Test]
        public void SelectButton_InvokesOnSelectedWithSlotIndex()
        {
            int selected = 0;
            _view.OnSelected += slot => selected = slot;

            _view.SetInfo(
                new SaveSlotInfo
                {
                    SlotIndex = 2,
                    HasSave = false,
                    IsValid = false
                },
                false);

            _selectButton.onClick.Invoke();

            Assert.That(selected, Is.EqualTo(2));
        }

        private TextMeshProUGUI CreateText(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private Button CreateButton(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            return go.AddComponent<Button>();
        }

        private static void InvokeLifecycle(SaveSlotView view, string methodName)
        {
            MethodInfo method = typeof(SaveSlotView).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.That(method, Is.Not.Null);
            method.Invoke(view, null);
        }
    }
}
