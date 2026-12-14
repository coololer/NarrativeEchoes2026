using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NarrativeEchoes.Quest;
using UnityEngine;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Quest.Tests
{
    /// <summary>
    /// 任务配置的编辑期校验测试。OnValidate 只做「提示 + 就地纠正」，不是运行时防线，
    /// 但它决定了策划配错时能不能立刻看见，因此忠告必须真的发出来、纠正必须真的生效。
    ///
    /// 造数刻意用反射写私有字段，而不是 SerializedObject：
    /// ApplyModifiedProperties 在编辑器下会自己触发 OnValidate，构造阶段的告警会变成
    /// 「未预期日志」，后面每条 Expect 都无从对应。反射写入不触发校验，时机完全可控。
    /// </summary>
    public class QuestDataTests
    {
        private static readonly MethodInfo OnValidateMethod = GetOnValidate();

        private readonly List<QuestData> _created = new List<QuestData>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                // 显式限定：文件同时引了 System 与 UnityEngine，裸 Object 会歧义
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        // ---------- 默认值 ----------

        [Test]
        public void NewAsset_HasEmptyConfigAndRepeatDisabled()
        {
            QuestData data = NewQuest("quest_default");

            Assert.AreEqual("quest_default", data.QuestId);
            Assert.IsNotNull(data.Objectives, "目标列表不应为 null");
            Assert.AreEqual(0, data.Objectives.Count, "新资产不应自带目标");
            Assert.IsNotNull(data.ItemRewards, "奖励列表不应为 null");
            Assert.AreEqual(0, data.ItemRewards.Count, "新资产不应自带奖励");
            Assert.IsFalse(data.AllowRepeat, "默认不可重复接取");
        }

        // ---------- 合法配置 ----------

        /// <summary>
        /// 合法配置不应被「纠正」改写。这条锁的是误报：
        /// 一旦校验条件写反，合法配置会在每次保存资产时被悄悄改值。
        /// </summary>
        [Test]
        public void ValidConfig_DoesNotMutateFields()
        {
            QuestData data = MakeValid("quest_valid");
            QuestObjectiveData objective = data.Objectives[0];
            objective.RequiredAmount = 3;

            InvokeOnValidate(data);

            Assert.AreEqual(3, objective.RequiredAmount, "合法数量不应被改写");
            Assert.AreEqual("Enemy", objective.TargetId, "合法 TargetId 不应被改写");
            Assert.AreEqual(1, data.Objectives.Count, "目标数量不应变化");
        }

        // ---------- 身份校验 ----------

        [Test]
        public void EmptyQuestId_IsWarned()
        {
            QuestData data = MakeValid(string.Empty);

            LogAssert.Expect(LogType.Warning, new Regex("未填写 QuestId"));
            InvokeOnValidate(data);
        }

        [Test]
        public void EmptyTitle_IsWarned()
        {
            QuestData data = MakeValid("quest_no_title");
            SetField(data, "_questTitle", string.Empty);

            LogAssert.Expect(LogType.Warning, new Regex("未填写标题"));
            InvokeOnValidate(data);
        }

        // ---------- 目标校验 ----------

        [Test]
        public void NoObjectives_IsWarned()
        {
            QuestData data = MakeValid("quest_no_objective");
            SetField(data, "_objectives", new List<QuestObjectiveData>());

            LogAssert.Expect(LogType.Warning, new Regex("没有任何目标"));
            InvokeOnValidate(data);
        }

        [Test]
        public void NullObjectiveEntry_IsWarned()
        {
            QuestData data = MakeValid("quest_null_objective");
            SetField(data, "_objectives", new List<QuestObjectiveData> { null });

            LogAssert.Expect(LogType.Warning, new Regex("目标为空"));
            InvokeOnValidate(data);
        }

        /// <summary>
        /// 重复 ObjectiveId 会让两个目标的进度共用同一个键，
        /// 表现为「打一只怪两个目标一起涨」或「一个目标永远不满」，必须拦在配置期。
        /// </summary>
        [Test]
        public void DuplicateObjectiveId_IsWarned()
        {
            QuestData data = MakeValid("quest_duplicate_objective");
            SetField(data, "_objectives", new List<QuestObjectiveData>
            {
                Objective("kill_enemy", "Enemy", 1),
                Objective("kill_enemy", "Enemy", 2),
            });

            LogAssert.Expect(LogType.Warning, new Regex("目标 ID 重复"));
            InvokeOnValidate(data);
        }

        [Test]
        public void EmptyTargetId_IsWarned()
        {
            QuestData data = MakeValid("quest_no_target");
            SetField(data, "_objectives", new List<QuestObjectiveData>
            {
                Objective("kill_enemy", string.Empty, 1),
            });

            LogAssert.Expect(LogType.Warning, new Regex("缺少 TargetId"));
            InvokeOnValidate(data);
        }

        /// <summary>
        /// 数量小于 1 必须就地纠正为 1：留着 0 会让目标「一开始就算完成」，
        /// 任务接取瞬间进入待提交——这是最容易被误判成「任务系统有 bug」的配置错误。
        /// </summary>
        [Test]
        public void RequiredAmountBelowOne_IsCorrectedToOne()
        {
            QuestData data = MakeValid("quest_zero_amount");
            QuestObjectiveData objective = Objective("kill_enemy", "Enemy", 0);
            SetField(data, "_objectives", new List<QuestObjectiveData> { objective });

            LogAssert.Expect(LogType.Warning, new Regex("数量小于 1，已纠正为 1"));
            InvokeOnValidate(data);

            Assert.AreEqual(1, objective.RequiredAmount, "数量应被纠正为 1");
        }

        // ---------- 奖励校验 ----------

        [Test]
        public void EmptyRewardItemId_IsWarned()
        {
            QuestData data = MakeValid("quest_empty_reward");
            SetField(data, "_itemRewards", new List<QuestItemRewardData>
            {
                new QuestItemRewardData { ItemId = string.Empty, Amount = 1 },
            });

            LogAssert.Expect(LogType.Warning, new Regex("缺少 ItemId"));
            InvokeOnValidate(data);
        }

        [Test]
        public void RewardAmountBelowOne_IsCorrectedToOne()
        {
            QuestData data = MakeValid("quest_zero_reward");
            QuestItemRewardData reward = new QuestItemRewardData { ItemId = "HealthPotion", Amount = 0 };
            SetField(data, "_itemRewards", new List<QuestItemRewardData> { reward });

            LogAssert.Expect(LogType.Warning, new Regex("数量小于 1，已纠正为 1"));
            InvokeOnValidate(data);

            Assert.AreEqual(1, reward.Amount, "奖励数量应被纠正为 1");
        }

        // ---------- 造数与工具 ----------

        private QuestData NewQuest(string questId)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SetField(data, "_questId", questId);
            SetField(data, "_questTitle", "测试任务");
            _created.Add(data);
            return data;
        }

        /// <summary>造一份「只可能触发指定问题」的配置：其余字段全部合法，告警数才可预期。</summary>
        private QuestData MakeValid(string questId)
        {
            QuestData data = NewQuest(questId);
            SetField(data, "_objectives", new List<QuestObjectiveData>
            {
                Objective("kill_enemy", "Enemy", 1),
            });
            return data;
        }

        private static QuestObjectiveData Objective(string id, string target, int amount)
        {
            return new QuestObjectiveData
            {
                ObjectiveId = id,
                ObjectiveType = QuestObjectiveType.KillEnemy,
                TargetId = target,
                RequiredAmount = amount,
                Description = "击败敌人",
            };
        }

        private static void InvokeOnValidate(QuestData data)
        {
            OnValidateMethod.Invoke(data, null);
        }

        private static MethodInfo GetOnValidate()
        {
            // OnValidate 包在 #if UNITY_EDITOR 里，EditMode 测试程序集能看到它；
            // 拿不到说明条件编译或方法名变了，这时应当立刻失败而不是跳过
            MethodInfo method = typeof(QuestData).GetMethod(
                "OnValidate", BindingFlags.Instance | BindingFlags.NonPublic);

            if (method == null)
            {
                throw new MissingMethodException(typeof(QuestData).FullName, "OnValidate");
            }
            return method;
        }

        /// <summary>反射写私有序列化字段，不触发 OnValidate，校验时机完全由测试决定。</summary>
        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);

            Assert.IsNotNull(field, "字段不存在：" + fieldName);
            field.SetValue(target, value);
        }
    }
}
