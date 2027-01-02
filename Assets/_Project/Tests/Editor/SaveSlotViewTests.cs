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
        private Image _indicatorImage;

        private static readonly Color SelectedGold = new Color32(214, 173, 98, 255);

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
            _indicatorImage = _indicator.AddComponent<Image>();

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

        /// <summary>
        /// 选中态：指示底板覆盖为不透明品牌金，主文字 / 状态 / 时间全部切换为深色墨字，
        /// 与底板对比度均需达到 4.5:1 以上（原金底叠金字约 3.2:1）。
        /// </summary>
        [Test]
        public void SetInfo_ValidSaveSelected_UsesDarkTextOnGoldWithEnoughContrast()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 1,
                HasSave = true,
                IsValid = true,
                SaveTimeText = "2027-01-01 19:30"
            };

            _view.SetInfo(info, true);

            Assert.That(_indicator.activeSelf, Is.True);
            AssertColor(_indicatorImage.color, 214, 173, 98);

            Assert.That(Contrast(_titleText.color, SelectedGold), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(Contrast(_statusText.color, SelectedGold), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(Contrast(_saveTimeText.color, SelectedGold), Is.GreaterThanOrEqualTo(4.5f));

            // 深色字：亮度显著低于底板
            Assert.That(Luminance(_statusText.color), Is.LessThan(Luminance(SelectedGold)));
        }

        /// <summary>
        /// 取消选中后必须还原未选中配色：标题回到原始字色，状态回到暖金，时间回到次要灰，
        /// 指示底板隐藏。不能在卡片上残留深色字。
        /// </summary>
        [Test]
        public void SetInfo_Deselected_RestoresUnselectedColors()
        {
            Color originalTitle = _titleText.color;
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 2,
                HasSave = true,
                IsValid = true,
                SaveTimeText = "2027-01-01 19:30"
            };

            _view.SetInfo(info, true);
            _view.SetInfo(info, false);

            Assert.That(_indicator.activeSelf, Is.False);
            Assert.That(_titleText.color, Is.EqualTo(originalTitle));
            AssertColor(_statusText.color, 214, 173, 98);
            AssertColor(_saveTimeText.color, 169, 176, 188);
        }

        /// <summary>
        /// 选中损坏槽位时仍保持红色语义（文字红通道占优），同时换成深红满足对比度；
        /// 取消选中后回到原来的警示红。
        /// </summary>
        [Test]
        public void SetInfo_InvalidSaveSelected_KeepsRedSemanticWithEnoughContrast()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 3,
                HasSave = true,
                IsValid = false
            };

            _view.SetInfo(info, true);

            Assert.That(_statusText.text, Is.EqualTo("存档损坏或无法读取"));
            Assert.That(_statusText.color.r, Is.GreaterThan(_statusText.color.g));
            Assert.That(Contrast(_statusText.color, SelectedGold), Is.GreaterThanOrEqualTo(4.5f));
            Assert.That(Contrast(_saveTimeText.color, SelectedGold), Is.GreaterThanOrEqualTo(4.5f));

            _view.SetInfo(info, false);
            AssertColor(_statusText.color, 201, 76, 76);
        }

        /// <summary>未选中态有效存档的原有语义色保持不变，避免影响未选中卡片观感。</summary>
        [Test]
        public void SetInfo_ValidSaveUnselected_KeepsOriginalSemanticColors()
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = 1,
                HasSave = true,
                IsValid = true,
                SaveTimeText = "2027-01-01 19:30"
            };

            _view.SetInfo(info, false);

            AssertColor(_statusText.color, 214, 173, 98);
            AssertColor(_saveTimeText.color, 169, 176, 188);
        }

        private static void AssertColor(Color actual, byte r, byte g, byte b)
        {
            Assert.That(actual.r * 255f, Is.EqualTo((float)r).Within(0.6f));
            Assert.That(actual.g * 255f, Is.EqualTo((float)g).Within(0.6f));
            Assert.That(actual.b * 255f, Is.EqualTo((float)b).Within(0.6f));
        }

        private static float Luminance(Color color)
        {
            return 0.2126f * ToLinear(color.r) +
                0.7152f * ToLinear(color.g) +
                0.0722f * ToLinear(color.b);
        }

        private static float ToLinear(float channel)
        {
            return channel <= 0.03928f
                ? channel / 12.92f
                : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }

        private static float Contrast(Color first, Color second)
        {
            float a = Luminance(first);
            float b = Luminance(second);
            float lighter = Mathf.Max(a, b);
            float darker = Mathf.Min(a, b);
            return (lighter + 0.05f) / (darker + 0.05f);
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
