using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using NarrativeEchoes.Core;
using UnityEditor;
using UnityEngine;
using System;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 事件驱动任务进度的集成测试：直接向 EventBus 发布真实事件，断言任务侧看到的进度与状态。
    /// 覆盖三层过滤（任务状态 → 目标类型 → TargetId）与订阅生命周期两件事——
    /// 它们是「换一条事件就串到别的任务」这类缺陷的唯一防线。
    /// </summary>
    public class QuestEventIntegrationTests
    {
        private readonly List<QuestData> _created = new List<QuestData>();
        private GameObject _managerObject;
        private QuestManager _manager;

        [SetUp]
        public void SetUp()
        {
            // 先清空再挂组件：上一轮若有残留委托，本节断言会被无关回调污染
            EventBus.ClearAll();
            _managerObject = new GameObject("QuestEventIntegrationTests");
            _manager = _managerObject.AddComponent<QuestManager>();

            // EditMode 不在 Play 循环里，AddComponent 不会驱动 OnEnable，订阅就永远建不起来
            // （表现为「所有该推进的用例都停在 0，只断言不推进的用例假绿」）。
            // 这里显式触发一次，走的仍是 OnEnable 里那段订阅代码；
            // EventBus 自带重复检测，若哪版 Unity 改成自动调用，也只会多一条告警而不会双份回调。
            EnableManager();
        }

        [TearDown]
        public void TearDown()
        {
            // 先手动退订再销毁：EditMode 下 DestroyImmediate 同样不会走 OnDisable，
            // 残留委托会被下一条用例的断言读到
            if (_managerObject != null)
            {
                DisableManager();
                UnityEngine.Object.DestroyImmediate(_managerObject);
                _managerObject = null;
                _manager = null;
            }

            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
            EventBus.ClearAll();
        }

        // ---------- 生命周期驱动 ----------
        // EditMode 测试不跑 Play 循环，Unity 的 ShouldRunBehaviour() 为 false，
        // AddComponent 不会发 Awake / OnEnable，SendMessage 也会被断言拦住
        // （Assertion failed: 'ShouldRunBehaviour()'，并作为 error 日志判红整条用例）。
        // 因此只能用反射直调这两个方法本体——测到的仍然是 QuestManager 里真实的订阅 / 退订代码。

        private static readonly MethodInfo EnableMethod = GetLifecycleMethod("OnEnable");
        private static readonly MethodInfo DisableMethod = GetLifecycleMethod("OnDisable");

        private static MethodInfo GetLifecycleMethod(string methodName)
        {
            MethodInfo method = typeof(QuestManager).GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);

            // 方法被改名时立刻抛在这里，而不是让整批用例静默地测了个空订阅
            if (method == null)
            {
                throw new MissingMethodException(typeof(QuestManager).FullName, methodName);
            }
            return method;
        }

        /// <summary>显式调用 OnEnable，等价于 Play 模式下组件被启用。</summary>
        private void EnableManager()
        {
            EnableMethod.Invoke(_manager, null);
        }

        /// <summary>显式调用 OnDisable，等价于 Play 模式下组件被禁用或销毁。</summary>
        private void DisableManager()
        {
            DisableMethod.Invoke(_manager, null);
        }

        // ---------- 造数 ----------

        /// <summary>造一份任务配置。QuestId 必填：留空会触发 OnValidate 警告，污染测试输出。</summary>
        private QuestData MakeQuest(
            string questId,
            params QuestObjectiveData[] objectives)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject serialized = new SerializedObject(data);
            serialized.FindProperty("_questId").stringValue = questId;
            serialized.FindProperty("_questTitle").stringValue = questId;
            serialized.FindProperty("_allowRepeat").boolValue = false;

            SerializedProperty list = serialized.FindProperty("_objectives");
            list.arraySize = objectives.Length;
            for (int i = 0; i < objectives.Length; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("ObjectiveId").stringValue = objectives[i].ObjectiveId;
                element.FindPropertyRelative("ObjectiveType").intValue = (int)objectives[i].ObjectiveType;
                element.FindPropertyRelative("TargetId").stringValue = objectives[i].TargetId;
                element.FindPropertyRelative("RequiredAmount").intValue = objectives[i].RequiredAmount;
                element.FindPropertyRelative("Description").stringValue = objectives[i].Description;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);
            return data;
        }

        private static QuestObjectiveData Objective(
            string objectiveId,
            QuestObjectiveType type,
            string targetId,
            int requiredAmount)
        {
            return new QuestObjectiveData
            {
                ObjectiveId = objectiveId,
                ObjectiveType = type,
                TargetId = targetId,
                RequiredAmount = requiredAmount,
                Description = objectiveId,
            };
        }

        /// <summary>注册并接取，返回运行时；接取失败直接让用例红，不给后续断言留假绿空间。</summary>
        private QuestRuntime StartQuest(QuestData data)
        {
            Assert.IsTrue(_manager.RegisterQuest(data), "注册应成功");
            Assert.AreEqual(
                QuestOperationResult.Success,
                _manager.AcceptQuest(data.QuestId),
                "接取应成功");

            QuestRuntime runtime = _manager.GetQuestRuntime(data.QuestId);
            Assert.IsNotNull(runtime, "接取后应能取到运行时");
            return runtime;
        }

        private static int AmountOf(QuestRuntime runtime, string objectiveId)
        {
            QuestObjectiveRuntime objective = runtime.FindObjective(objectiveId);
            Assert.IsNotNull(objective, "目标不存在：" + objectiveId);
            return objective.CurrentAmount;
        }

        // ---------- 1. 三类事件各自推进对应目标 ----------

        [Test]
        public void EnemyKilled_AdvancesKillObjective()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_kill",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(runtime, "kill_slime"), "一次击杀应推进 1 点");
            Assert.AreEqual(QuestState.InProgress, runtime.State, "3 只才完成，此时仍进行中");
        }

        [Test]
        public void ItemPickedUp_AdvancesCollectObjective()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_collect",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "Item_Potion", 3)));

            EventBus.Raise(new ItemPickedUpEvent("Item_Potion", "生命药水", 2));

            Assert.AreEqual(2, AmountOf(runtime, "collect_potion"),
                "应按本次实际入包数量推进，而不是按持有总数");
        }

        [Test]
        public void DialogueClosed_AdvancesTalkObjective()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_talk",
                Objective("talk_chief", QuestObjectiveType.TalkToNPC, "Chief", 1)));

            EventBus.Raise(new DialogueClosedEvent("Chief"));

            Assert.AreEqual(1, AmountOf(runtime, "talk_chief"));
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State, "唯一目标达成即待提交");
        }

        // ---------- 2. 过滤 ----------

        [Test]
        public void MismatchedTargetId_DoesNotAdvance()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_filter",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3),
                Objective("talk_chief", QuestObjectiveType.TalkToNPC, "Chief", 1)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Goblin", "哥布林"));
            // 没有 NPC 身份的对话（旁白等）不能被当成「和某个 NPC 谈完了」
            EventBus.Raise(new DialogueClosedEvent(string.Empty));

            Assert.AreEqual(0, AmountOf(runtime, "kill_slime"), "打死别的敌人不应推进");
            Assert.AreEqual(0, AmountOf(runtime, "talk_chief"), "无身份的对话不应推进");
        }

        [Test]
        public void ItemAddedEvent_DoesNotAdvanceCollectObjective()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_no_circle",
                Objective("collect_potion", QuestObjectiveType.CollectItem, "Item_Potion", 3)));

            // 奖励发放也走背包增物。若订阅 ItemAddedEvent，A 任务的奖励会推进 B 任务的收集目标
            EventBus.Raise(new ItemAddedEvent("Item_Potion", 1, 1));

            Assert.AreEqual(0, AmountOf(runtime, "collect_potion"),
                "收集目标只认拾取事件，不认背包增物");
        }

        // ---------- 3. 多任务并行与单次事件语义 ----------

        [Test]
        public void MultipleQuests_AdvanceFromSameEvent()
        {
            QuestRuntime first = StartQuest(MakeQuest("quest_kill_a",
                Objective("kill_a", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3)));
            QuestRuntime second = StartQuest(MakeQuest("quest_kill_b",
                Objective("kill_b", QuestObjectiveType.KillEnemy, "Enemy_Slime", 2)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(first, "kill_a"));
            Assert.AreEqual(1, AmountOf(second, "kill_b"));
        }

        [Test]
        public void SingleKillEvent_AdvancesExactlyOnePointOnMatchingObjective()
        {
            // 同一任务里两个击杀目标：一次击杀只推进匹配的那个，且只推进 1 点
            QuestRuntime runtime = StartQuest(MakeQuest("quest_two_kills",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3),
                Objective("kill_goblin", QuestObjectiveType.KillEnemy, "Enemy_Goblin", 3)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(runtime, "kill_slime"), "一次击杀只推进 1 点");
            Assert.AreEqual(0, AmountOf(runtime, "kill_goblin"), "另个击杀目标不应被推进");
        }

        // ---------- 4. 完成后的累加拦截 ----------

        [Test]
        public void CompletedObjective_DoesNotAccumulate()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_saturate",
                Objective("kill_one", QuestObjectiveType.KillEnemy, "Enemy_Slime", 1),
                Objective("talk_chief", QuestObjectiveType.TalkToNPC, "Chief", 1)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(runtime, "kill_one"), "已满目标不再累加");
            Assert.AreEqual(QuestState.InProgress, runtime.State, "对话目标未完成，任务仍在进行");
        }

        [Test]
        public void QuestNotInProgress_IgnoresFurtherEvents()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_done",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 2)));

            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);

            // 待提交阶段继续击杀：不应再改动进度
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));
            Assert.AreEqual(2, AmountOf(runtime, "kill_slime"), "待提交任务不再接受进度");

            Assert.AreEqual(
                QuestOperationResult.Success, _manager.TurnInQuest("quest_done"));

            // 已完成后继续击杀：状态与进度都不变
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));
            Assert.AreEqual(QuestState.Completed, runtime.State);
            Assert.AreEqual(2, AmountOf(runtime, "kill_slime"), "已完成任务不再接受进度");
        }

        // ---------- 5. 订阅生命周期 ----------

        [Test]
        public void DisabledManager_StopsReceivingEvents()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_disabled",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3)));

            // 不走 SetActive：EditMode 下它不触发 OnDisable，这里要验证的是退订逻辑本身
            DisableManager();
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(0, AmountOf(runtime, "kill_slime"), "退订后不应再推进");

            EnableManager();
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(runtime, "kill_slime"), "重新订阅后恢复接收");
        }

        [Test]
        public void ReEnabledManager_DoesNotSubscribeTwice()
        {
            QuestRuntime runtime = StartQuest(MakeQuest("quest_resubscribe",
                Objective("kill_slime", QuestObjectiveType.KillEnemy, "Enemy_Slime", 3)));

            DisableManager();
            EnableManager();
            EventBus.Raise(new EnemyKilledEvent("Enemy_Slime", "史莱姆"));

            Assert.AreEqual(1, AmountOf(runtime, "kill_slime"),
                "一事件只推进一次；出现 2 说明退订漏了或重复订阅");
        }
    }
}
