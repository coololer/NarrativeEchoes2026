using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace NarrativeEchoes.UI.Tests
{
    /// <summary>
    /// 叙事选项界面的测试。锁住三件事：
    /// ① 进入 Choice 时对话框收起、进入下一段对话时重新显示；
    /// ② 点选选项先隐藏并清理旧按钮，再转发选择事件（Choice → Choice 不会被误隐藏）；
    /// ③ 选项显示期间由 ChoiceUI 接管 ESC 取消入口，且对话框不会重复触发取消。
    ///
    /// EditMode 下生命周期不会自动驱动，Awake / OnEnable / OnDisable / Update 均用反射显式调用。
    /// </summary>
    public sealed class NarrativeChoiceUITests
    {
        private static readonly MethodInfo DialogueAwake = GetLifecycleMethod(typeof(DialogueUI), "Awake");
        private static readonly MethodInfo DialogueEnable = GetLifecycleMethod(typeof(DialogueUI), "OnEnable");
        private static readonly MethodInfo DialogueDisable = GetLifecycleMethod(typeof(DialogueUI), "OnDisable");
        private static readonly MethodInfo ChoiceAwake = GetLifecycleMethod(typeof(ChoiceUI), "Awake");
        private static readonly MethodInfo ChoiceEnable = GetLifecycleMethod(typeof(ChoiceUI), "OnEnable");
        private static readonly MethodInfo ChoiceDisable = GetLifecycleMethod(typeof(ChoiceUI), "OnDisable");
        private static readonly MethodInfo ChoiceUpdate = GetLifecycleMethod(typeof(ChoiceUI), "Update");
        private static readonly MethodInfo ChoiceCancel = GetLifecycleMethod(typeof(ChoiceUI), "CancelCurrentChoice");

        private GameObject _root;
        private GameObject _dialoguePanel;
        private GameObject _choicePanel;
        private GameObject _prefabObject;
        private DialogueUI _dialogueUI;
        private ChoiceUI _choiceUI;
        private bool _dialogueEnabled;
        private bool _choiceEnabled;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            LogAssert.ignoreFailingMessages = false;

            _root = new GameObject("NarrativeChoiceUITests_Root");

            _dialoguePanel = new GameObject("DialoguePanel");
            _dialoguePanel.transform.SetParent(_root.transform, false);

            _choicePanel = new GameObject("ChoicePanel");
            _choicePanel.transform.SetParent(_root.transform, false);

            GameObject container = new GameObject("ButtonContainer");
            container.transform.SetParent(_choicePanel.transform, false);

            _prefabObject = new GameObject("ChoiceButtonPrefab", typeof(RectTransform), typeof(Button));

            _dialogueUI = _root.AddComponent<DialogueUI>();
            SetField(_dialogueUI, "_dialoguePanel", _dialoguePanel);
            DialogueAwake.Invoke(_dialogueUI, null);
            DialogueEnable.Invoke(_dialogueUI, null);
            _dialogueEnabled = true;

            _choiceUI = _root.AddComponent<ChoiceUI>();
            SetField(_choiceUI, "_choicePanel", _choicePanel);
            SetField(_choiceUI, "_buttonContainer", container.transform);
            SetField(_choiceUI, "_buttonPrefab", _prefabObject.GetComponent<Button>());
            ChoiceAwake.Invoke(_choiceUI, null);
            ChoiceEnable.Invoke(_choiceUI, null);
            _choiceEnabled = true;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;

            if (_choiceEnabled && _choiceUI != null)
            {
                ChoiceDisable.Invoke(_choiceUI, null);
            }
            _choiceEnabled = false;

            if (_dialogueEnabled && _dialogueUI != null)
            {
                DialogueDisable.Invoke(_dialogueUI, null);
            }
            _dialogueEnabled = false;

            if (_root != null)
            {
                UnityEngine.Object.DestroyImmediate(_root);
                _root = null;
            }
            if (_prefabObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_prefabObject);
                _prefabObject = null;
            }

            _dialoguePanel = null;
            _choicePanel = null;
            _dialogueUI = null;
            _choiceUI = null;

            EventBus.ClearAll();
        }

        [Test]
        public void DialogueUI_OnChoicePresented_HidesPanelAndReopensOnNextDialogue()
        {
            EventBus.Raise(new NarrativeDialoguePresentedEvent(
                "遗迹守卫", "你来这里做什么？", "npc_ruins_guard"));
            Assert.IsTrue(_dialoguePanel.activeSelf, "对话节点应显示对话框");

            EventBus.Raise(new NarrativeChoicePresentedEvent(
                new[] { "option_a", "option_b" },
                new[] { "调查遗迹", "离开这里" }));

            Assert.IsFalse(_dialoguePanel.activeSelf, "进入选项节点时对话框应收起");
            Assert.IsFalse(GetField<bool>(_dialogueUI, "_isOpen"),
                "收起后对话框不应再响应空格或 ESC");

            EventBus.Raise(new NarrativeDialoguePresentedEvent(
                "遗迹守卫", "你发现了遗迹中的秘密", "npc_ruins_guard"));

            Assert.IsTrue(_dialoguePanel.activeSelf, "选项后进入下一段对话时对话框应重新显示");
        }

        [Test]
        public void ChoiceUI_ClickOption_HidesPanelAndClearsButtonsBeforeForwarding()
        {
            List<string> selectedOptionIds = new List<string>();
            bool panelActiveWhenSelected = true;
            int buttonCountWhenSelected = -1;

            void OnSelected(NarrativeChoiceSelectedEvent evt)
            {
                selectedOptionIds.Add(evt.OptionId);
                panelActiveWhenSelected = _choicePanel.activeSelf;
                buttonCountWhenSelected = GetCreatedButtons().Count;
            }

            EventBus.Subscribe<NarrativeChoiceSelectedEvent>(OnSelected);
            try
            {
                EventBus.Raise(new NarrativeChoicePresentedEvent(
                    new[] { "option_a", "option_b" },
                    new[] { "调查遗迹", "离开这里" }));

                Assert.IsTrue(_choicePanel.activeSelf, "收到选项后应显示选项面板");
                List<Button> buttons = GetCreatedButtons();
                Assert.AreEqual(2, buttons.Count, "应生成两个选项按钮");
                Button clickedButton = buttons[0];
                GameObject clickedObject = clickedButton.gameObject;

                // EditMode 下 Object.Destroy 会输出一条编辑器错误日志，本用例只验证运行时行为
                LogAssert.ignoreFailingMessages = true;
                try
                {
                    clickedButton.onClick.Invoke();
                }
                finally
                {
                    LogAssert.ignoreFailingMessages = false;
                }

                Assert.AreEqual(1, selectedOptionIds.Count, "应转发一次选择事件");
                Assert.AreEqual("option_a", selectedOptionIds[0], "转发的选项 ID 应正确");
                Assert.IsFalse(_choicePanel.activeSelf, "点选后选项面板应立即隐藏");
                Assert.AreEqual(0, GetCreatedButtons().Count, "点选后旧按钮应立即从列表清理");
                Assert.IsTrue(clickedObject == null || !clickedObject.activeSelf,
                    "旧按钮应先失活，避免 Destroy 延迟到帧末造成当帧残留");
                Assert.IsFalse(panelActiveWhenSelected,
                    "选择事件发出前选项面板应已隐藏（保证 Choice → Choice 不被误隐藏）");
                Assert.AreEqual(0, buttonCountWhenSelected,
                    "选择事件发出前旧按钮应已清理");
            }
            finally
            {
                EventBus.Unsubscribe<NarrativeChoiceSelectedEvent>(OnSelected);
            }
        }

        [Test]
        public void ChoiceUI_CancelCurrentChoice_HidesPanelAndRaisesAbortOnce()
        {
            // EditMode 下手动注入键盘后 wasPressedThisFrame 会随编辑器更新步数恢复而失效，
            // 因此直接调用 ESC 分支的取消入口，并验证 Update 的守卫与防重复
            _choicePanel.SetActive(true);

            int abortedCount = 0;
            void OnAborted(DialogueAbortedEvent evt)
            {
                abortedCount++;
            }

            EventBus.Subscribe<DialogueAbortedEvent>(OnAborted);
            try
            {
                bool escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
                Assert.IsFalse(escapePressed, "测试前提：当前未按下 ESC");

                ChoiceUpdate.Invoke(_choiceUI, null);
                Assert.AreEqual(0, abortedCount, "未按 ESC 时 Update 不应触发取消");
                Assert.IsTrue(_choicePanel.activeSelf, "未按 ESC 时选项面板应保持显示");

                ChoiceCancel.Invoke(_choiceUI, null);

                Assert.AreEqual(1, abortedCount, "ESC 取消入口应只触发一次取消事件");
                Assert.IsFalse(_choicePanel.activeSelf, "取消后选项面板应隐藏");

                ChoiceUpdate.Invoke(_choiceUI, null);
                Assert.AreEqual(1, abortedCount, "面板隐藏后 Update 不应再次触发取消");
            }
            finally
            {
                EventBus.Unsubscribe<DialogueAbortedEvent>(OnAborted);
            }
        }

        private List<Button> GetCreatedButtons()
        {
            return GetField<List<Button>>(_choiceUI, "_createdButtons");
        }

        private static MethodInfo GetLifecycleMethod(System.Type type, string name)
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{type.Name} 缺少方法 {name}");
            return method;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name} 缺少字段 {fieldName}");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name} 缺少字段 {fieldName}");
            return (T)field.GetValue(target);
        }
    }
}
