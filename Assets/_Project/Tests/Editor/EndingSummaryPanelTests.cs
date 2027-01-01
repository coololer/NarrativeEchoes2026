using System.Reflection;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace NarrativeEchoes.Tests
{
    public class EndingSummaryPanelTests
    {
        private GameObject _root;
        private GameObject _host;
        private GameObject _panelContainer;
        private GameObject _panelRoot;
        private GameObject _windowManagerObject;
        private GameObject _presenterObject;
        private GameObject _stagerObject;
        private GameObject _followObject;
        private GameObject _inventoryPanel;
        private GameObject _questPanel;
        private GameObject _saveMenuPanel;

        private EndingSummaryPanel _panel;
        private WindowManager _windowManager;
        private NarrativePresenter _presenter;
        private DuskCourtEndingStager _stager;
        private CameraFollow _cameraFollow;
        private GameContext _context;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _descriptionText;
        private TextMeshProUGUI _unlockCountText;
        private TextMeshProUGUI _reachedNamesText;
        private Button _continueButton;

        private bool _panelEnabled;
        private bool _stagerEnabled;

        private AmbientMode _originAmbientMode;
        private Color _originAmbient;
        private bool _originFog;
        private Color _originFogColor;
        private float _originFogDensity;

        [SetUp]
        public void SetUp()
        {
            _originAmbientMode = RenderSettings.ambientMode;
            _originAmbient = RenderSettings.ambientLight;
            _originFog = RenderSettings.fog;
            _originFogColor = RenderSettings.fogColor;
            _originFogDensity = RenderSettings.fogDensity;
            EventBus.ClearAll();

            _root = new GameObject("EndingSummaryPanelTests_Root");

            _panelContainer = new GameObject("PanelContainer");
            _panelContainer.transform.SetParent(_root.transform, false);

            _panelRoot = new GameObject(
                "EndingSummaryPanel",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            _panelRoot.transform.SetParent(_panelContainer.transform, false);
            _panelRoot.SetActive(false);

            _inventoryPanel = CreateInactiveObject("InventoryPanel");
            _questPanel = CreateInactiveObject("QuestPanel");
            _saveMenuPanel = CreateInactiveObject("SaveMenuPanel");

            _windowManagerObject = new GameObject("WindowManager");
            _windowManagerObject.transform.SetParent(_root.transform, false);
            _windowManager = _windowManagerObject.AddComponent<WindowManager>();
            SetSerializedField(_windowManager, "_inventoryPanel", _inventoryPanel);
            SetSerializedField(_windowManager, "_questPanel", _questPanel);
            SetSerializedField(_windowManager, "_saveMenuPanel", _saveMenuPanel);
            SetSerializedField(
                _windowManager,
                "_endingSummaryPanel",
                _panelRoot);

            _presenterObject = new GameObject("NarrativePresenter");
            _presenterObject.transform.SetParent(_root.transform, false);
            _presenter = _presenterObject.AddComponent<NarrativePresenter>();
            _context = new GameContext(null, null, null);
            SetPrivateField(_presenter, "_gameContext", _context);

            _followObject = new GameObject("CameraFollow");
            _followObject.transform.SetParent(_root.transform, false);
            _cameraFollow = _followObject.AddComponent<CameraFollow>();
            _cameraFollow.enabled = true;

            _stagerObject = new GameObject("DuskCourtEndingStager");
            _stagerObject.transform.SetParent(_root.transform, false);
            _stager = _stagerObject.AddComponent<DuskCourtEndingStager>();
            SetSerializedField(_stager, "_cameraFollow", _cameraFollow);

            _titleText = CreateText("TitleText");
            _descriptionText = CreateText("DescriptionText");
            _unlockCountText = CreateText("UnlockCountText");
            _reachedNamesText = CreateText("ReachedNamesText");
            _continueButton = CreateButton("ContinueButton");

            _host = new GameObject("PanelHost");
            _host.transform.SetParent(_root.transform, false);
            _panel = _host.AddComponent<EndingSummaryPanel>();
            SetSerializedField(_panel, "_panelRoot", _panelRoot);
            SetSerializedField(_panel, "_titleText", _titleText);
            SetSerializedField(_panel, "_descriptionText", _descriptionText);
            SetSerializedField(_panel, "_unlockCountText", _unlockCountText);
            SetSerializedField(_panel, "_reachedEndingNamesText", _reachedNamesText);
            SetSerializedField(_panel, "_continueButton", _continueButton);
            SetSerializedField(_panel, "_narrativePresenter", _presenter);
            SetSerializedField(_panel, "_endingStager", _stager);
            SetSerializedField(_panel, "_windowManager", _windowManager);

            InvokeLifecycle(_panel, "OnEnable");
            _panelEnabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            if (_panelEnabled && _panel != null)
            {
                InvokeLifecycle(_panel, "OnDisable");
                _panelEnabled = false;
            }

            if (_stagerEnabled && _stager != null)
            {
                InvokeLifecycle(_stager, "OnDisable");
                _stagerEnabled = false;
            }

            EventBus.ClearAll();
            RenderSettings.ambientMode = _originAmbientMode;
            RenderSettings.ambientLight = _originAmbient;
            RenderSettings.fog = _originFog;
            RenderSettings.fogColor = _originFogColor;
            RenderSettings.fogDensity = _originFogDensity;

            if (_root != null)
            {
                Object.DestroyImmediate(_root);
            }
        }

        [Test]
        public void OnEndingReached_ImmediatelyLocksInput()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsTrue(_windowManager.IsEndingSequenceActive);
            Assert.IsTrue(_windowManager.IsAnyWindowOpen);
            Assert.IsTrue(_panel.IsWaitingForStage);
            Assert.IsFalse(_panel.IsShown);
        }

        [Test]
        public void OnEndingReached_DoesNotShowPanelBeforeStageCompletes()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            // TMP_Text 未赋值时 text 默认为 null，此处只要求未被写入任何标题
            Assert.That(_titleText.text, Is.Null.Or.Empty);
        }

        [Test]
        public void MatchingStageCompleted_ShowsTitleAndDescription()
        {
            EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.SealEndingId,
                out string expectedTitle,
                out string expectedDescription);

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsTrue(_panel.IsShown);
            Assert.IsFalse(_panel.IsWaitingForStage);
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual(expectedTitle, _titleText.text);
            Assert.AreEqual(expectedDescription, _descriptionText.text);
            Assert.IsNotEmpty(_descriptionText.text);
        }

        [TestCase(DuskCourtEndingPalette.SealEndingId, "封存核心")]
        [TestCase(DuskCourtEndingPalette.RestartEndingId, "重启回声")]
        [TestCase(DuskCourtEndingPalette.RetellEndingId, "共述回声")]
        public void AllEndings_ShowExpectedTitle(
            string endingId,
            string expectedTitle)
        {
            EventBus.Raise(new EndingReachedEvent(endingId));
            EventBus.Raise(new EndingStageCompletedEvent(endingId));

            Assert.IsTrue(_panel.IsShown);
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual(expectedTitle, _titleText.text);
        }

        [Test]
        public void UnmatchedStageCompleted_DoesNotShowPanel()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            Assert.IsTrue(_panel.IsWaitingForStage);
        }

        [Test]
        public void StageCompleted_WithoutPending_IsIgnored()
        {
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            Assert.That(_titleText.text, Is.Null.Or.Empty);
            Assert.IsFalse(_windowManager.IsEndingSequenceActive);
        }

        [Test]
        public void EndingReached_WithoutStager_ShowsImmediately()
        {
            SetSerializedField(_panel, "_endingStager", null);

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsFalse(_panel.IsWaitingForStage);
            Assert.IsTrue(_panel.IsShown);
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual("封存核心", _titleText.text);
        }

        [Test]
        public void ShowSummary_DisplaysReachedCountAndNames()
        {
            _context.SetStoryVariable("ending_seal_reached", 1);
            _context.SetStoryVariable("ending_retell_reached", 1);
            _context.SetStoryVariable("ending_restart_reached", 0);
            _context.SetStoryVariable("testimony_yan", 1);

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.AreEqual("当前存档结局：2 / 3", _unlockCountText.text);
            StringAssert.Contains("封存核心", _reachedNamesText.text);
            StringAssert.Contains("共述回声", _reachedNamesText.text);
            StringAssert.DoesNotContain("重启回声", _reachedNamesText.text);
            Assert.IsTrue(_context.TryGetStoryVariable("testimony_yan", out int testimony));
            Assert.AreEqual(1, testimony);
        }

        [Test]
        public void ShowSummary_NullContext_ShowsZero()
        {
            SetPrivateField(_presenter, "_gameContext", null);

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.AreEqual("当前存档结局：0 / 3", _unlockCountText.text);
            Assert.AreEqual("已达成结局：尚未达成", _reachedNamesText.text);
            Assert.IsTrue(_panel.IsShown);
        }

        [Test]
        public void RepeatedEndingEvents_ReuseSinglePanelInstance()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));
            Assert.AreEqual("封存核心", _titleText.text);

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.RestartEndingId));
            Assert.IsFalse(_panelRoot.activeSelf);

            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            Assert.AreEqual(1, _panelContainer.transform.childCount);
            Assert.AreSame(
                _panelRoot,
                _panelContainer.transform.GetChild(0).gameObject);
            Assert.AreEqual(1, _root.GetComponentsInChildren<EndingSummaryPanel>(true).Length);
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual("重启回声", _titleText.text);
        }

        [Test]
        public void StaleStageCompleted_DoesNotShowNewPendingEnding()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            // 旧结局的完成事件不得显示新 pending 结局
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            Assert.IsTrue(_panel.IsWaitingForStage);
            Assert.AreEqual(
                DuskCourtEndingPalette.RestartEndingId,
                _panel.PendingEndingId);

            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual("重启回声", _titleText.text);
        }

        [Test]
        public void ContinueExploring_HidesPanelAndUnlocksInput()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.IsTrue(_windowManager.IsEndingSequenceActive);

            _continueButton.onClick.Invoke();

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            Assert.IsFalse(_panel.IsWaitingForStage);
            Assert.AreEqual(string.Empty, _panel.PendingEndingId);
            Assert.IsFalse(_windowManager.IsEndingSequenceActive);
            Assert.IsFalse(_windowManager.IsAnyWindowOpen);

            // 重复点击安全
            _continueButton.onClick.Invoke();
            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_windowManager.IsAnyWindowOpen);
        }

        [Test]
        public void ContinueExploring_RestoresCameraFollowOriginalState()
        {
            _cameraFollow.enabled = true;
            InvokeLifecycle(_stager, "OnEnable");
            _stagerEnabled = true;

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.RetellEndingId));

            Assert.IsTrue(_stager.IsPlaying);
            Assert.IsFalse(_cameraFollow.enabled);

            AdvanceStager(10f);

            Assert.IsTrue(_panel.IsShown);
            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.AreEqual("共述回声", _titleText.text);

            _continueButton.onClick.Invoke();

            Assert.IsTrue(_cameraFollow.enabled);
            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_windowManager.IsEndingSequenceActive);
        }

        [Test]
        public void OnDisable_StopsReceivingEvents()
        {
            InvokeLifecycle(_panel, "OnDisable");
            _panelEnabled = false;

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.IsFalse(_panelRoot.activeSelf);
            Assert.IsFalse(_panel.IsShown);
            Assert.IsFalse(_windowManager.IsEndingSequenceActive);
            Assert.That(_titleText.text, Is.Null.Or.Empty);
            Assert.AreEqual(string.Empty, _panel.PendingEndingId);
        }

        [Test]
        public void OnDisable_RemovesContinueButtonListener()
        {
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));
            EventBus.Raise(new EndingStageCompletedEvent(
                DuskCourtEndingPalette.SealEndingId));

            InvokeLifecycle(_panel, "OnDisable");
            _panelEnabled = false;

            _panelRoot.SetActive(true);
            _windowManager.SetEndingSequenceActive(true);

            _continueButton.onClick.Invoke();

            Assert.IsTrue(_panelRoot.activeSelf);
            Assert.IsTrue(_windowManager.IsEndingSequenceActive);
        }

        private void AdvanceStager(float deltaTime)
        {
            MethodInfo method = typeof(DuskCourtEndingStager).GetMethod(
                "Advance",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "找不到 Advance 方法");
            method.Invoke(_stager, new object[] { deltaTime });
        }

        private GameObject CreateInactiveObject(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.SetActive(false);
            return go;
        }

        private TextMeshProUGUI CreateText(string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            return go.AddComponent<TextMeshProUGUI>();
        }

        private Button CreateButton(string name)
        {
            GameObject go = new GameObject(
                name,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button));
            go.transform.SetParent(_root.transform, false);
            return go.GetComponent<Button>();
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "找不到方法：" + methodName);
            method.Invoke(target, null);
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

        private static void SetPrivateField(
            object target,
            string fieldName,
            object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "找不到私有字段：" + fieldName);
            field.SetValue(target, value);
        }
    }
}
