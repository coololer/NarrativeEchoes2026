using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;

namespace NarrativeEchoes.Narrative.Tests
{
    /// <summary>
    /// 叙事条件测试：属性比较、物品拥有、任务状态、剧情变量与 AND / OR / NOT 组合。
    /// </summary>
    public class NarrativeConditionTests
    {
        private readonly List<Object> _created = new List<Object>();
        private readonly List<GameObject> _gameObjects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _gameObjects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            foreach (Object obj in _created)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }

            _gameObjects.Clear();
            _created.Clear();
        }

        private CharacterStats CreateStats(int willpower, int attack = 15, int defense = 10, int speed = 12)
        {
            CharacterStatsData data = ScriptableObject.CreateInstance<CharacterStatsData>();

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("_willpower").intValue = willpower;
            so.FindProperty("_attack").intValue = attack;
            so.FindProperty("_defense").intValue = defense;
            so.FindProperty("_speed").intValue = speed;
            so.ApplyModifiedPropertiesWithoutUndo();

            _created.Add(data);
            return new CharacterStats(data);
        }

        private InventoryManager CreateInventory()
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject itemSo = new SerializedObject(item);
            itemSo.FindProperty("_itemId").stringValue = "old_badge";
            itemSo.FindProperty("_maxStack").intValue = 99;
            itemSo.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(item);

            GameObject go = new GameObject("TestInventory");
            go.SetActive(false);
            _gameObjects.Add(go);

            InventoryManager inventory = go.AddComponent<InventoryManager>();

            SerializedObject so = new SerializedObject(inventory);
            so.FindProperty("_itemCatalog").arraySize = 1;
            so.FindProperty("_itemCatalog").GetArrayElementAtIndex(0).objectReferenceValue = item;
            so.ApplyModifiedPropertiesWithoutUndo();

            go.SetActive(true);
            return inventory;
        }

        private QuestManager CreateQuestManager(bool withObjective = false)
        {
            QuestData data = ScriptableObject.CreateInstance<QuestData>();
            SerializedObject dataSo = new SerializedObject(data);
            dataSo.FindProperty("_questId").stringValue = "quest_ruins";
            dataSo.FindProperty("_questTitle").stringValue = "遗迹调查";

            if (withObjective)
            {
                SerializedProperty objectives = dataSo.FindProperty("_objectives");
                objectives.arraySize = 1;

                SerializedProperty objective = objectives.GetArrayElementAtIndex(0);
                objective.FindPropertyRelative("ObjectiveId").stringValue = "objective_test";
                objective.FindPropertyRelative("ObjectiveType").intValue = (int)QuestObjectiveType.KillEnemy;
                objective.FindPropertyRelative("TargetId").stringValue = "Enemy_Test";
                objective.FindPropertyRelative("RequiredAmount").intValue = 1;
                objective.FindPropertyRelative("Description").stringValue = "测试目标";
            }

            dataSo.ApplyModifiedPropertiesWithoutUndo();
            _created.Add(data);

            GameObject go = new GameObject("TestQuestManager");
            go.SetActive(false);
            _gameObjects.Add(go);

            QuestManager manager = go.AddComponent<QuestManager>();
            //测试中通过正式公开接口注册任务 不依赖Inspector初始化时机
            Assert.IsTrue(manager.RegisterQuest(data));
            go.SetActive(true);
            return manager;
        }

        // =====================================================
        // 一、属性比较条件
        // =====================================================

        [Test]
        public void AttributeCondition_WillpowerEqualsTarget_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(15), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_WillpowerGreaterThanTarget_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(18), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.Greater,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_WillpowerBelowTarget_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(CreateStats(10), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.GreaterOrEqual,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_NotEqual_WhenDifferent_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(18), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.NotEqual,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_Less_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(15, defense: 10), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Defense,
                Comparison = ComparisonOperator.Less,
                TargetValue = 20
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_LessOrEqual_AtBoundary_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(15), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.LessOrEqual,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_GreaterOrEqual_AtBoundary_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(CreateStats(15), null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.GreaterOrEqual,
                TargetValue = 15
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_AttackDefenseSpeed_ReadCorrectStat()
        {
            // Arrange
            var context = new GameContext(CreateStats(15, attack: 21, defense: 7, speed: 13), null, null);

            // Act & Assert
            Assert.IsTrue(new AttributeCondition
            {
                Attribute = NarrativeAttribute.Attack,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 21
            }.Evaluate(context));

            Assert.IsTrue(new AttributeCondition
            {
                Attribute = NarrativeAttribute.Defense,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 7
            }.Evaluate(context));

            Assert.IsTrue(new AttributeCondition
            {
                Attribute = NarrativeAttribute.Speed,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 13
            }.Evaluate(context));
        }

        [Test]
        public void AttributeCondition_NullContext_ReturnsFalse()
        {
            // Arrange
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.GreaterOrEqual,
                TargetValue = 10
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(null));
        }

        [Test]
        public void AttributeCondition_NullStats_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new AttributeCondition
            {
                Attribute = NarrativeAttribute.Attack,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 0
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        // =====================================================
        // 二、物品拥有条件
        // =====================================================

        [Test]
        public void HasItemCondition_HasEnoughItems_ReturnsTrue()
        {
            // Arrange
            InventoryManager inventory = CreateInventory();
            Assert.AreEqual(3, inventory.AddItem("old_badge", 3));

            var context = new GameContext(null, inventory, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 2
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void HasItemCondition_NotEnoughItems_ReturnsFalse()
        {
            // Arrange
            InventoryManager inventory = CreateInventory();
            inventory.AddItem("old_badge", 1);

            var context = new GameContext(null, inventory, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 2
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void HasItemCondition_ItemNotOwned_ReturnsFalse()
        {
            // Arrange
            InventoryManager inventory = CreateInventory();
            var context = new GameContext(null, inventory, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 1
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void HasItemCondition_NullInventory_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 1
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        // =====================================================
        // 三、任务状态条件
        // =====================================================

        [Test]
        public void QuestStateCondition_MatchingState_ReturnsTrue()
        {
            // Arrange
            QuestManager quests = CreateQuestManager();
            Assert.AreEqual(QuestOperationResult.Success, quests.AcceptQuest("quest_ruins"));

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_NotAccepted_ReturnsFalse()
        {
            // Arrange
            QuestManager quests = CreateQuestManager();

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_StateMismatch_ReturnsFalse()
        {
            // Arrange
            QuestManager quests = CreateQuestManager();
            Assert.AreEqual(QuestOperationResult.Success, quests.AcceptQuest("quest_ruins"));

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.Completed
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_CompletedState_ReturnsTrue()
        {
            // Arrange
            QuestManager quests = CreateQuestManager(withObjective: true);
            Assert.AreEqual(QuestOperationResult.Success, quests.AcceptQuest("quest_ruins"));

            QuestRuntime runtime = quests.GetQuestRuntime("quest_ruins");
            Assert.IsNotNull(runtime);
            runtime.AddProgress("objective_test", 1);
            Assert.AreEqual(QuestState.ReadyToTurnIn, runtime.State);

            quests.TurnInQuest("quest_ruins");
            Assert.AreEqual(QuestState.Completed, runtime.State);

            var context = new GameContext(null, null, quests);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.Completed
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void QuestStateCondition_NullQuestManager_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        // =====================================================
        // 四、剧情变量条件
        // =====================================================

        [Test]
        public void StoryVariableCondition_UnsetVariable_ExpectedTrue_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = true
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void StoryVariableCondition_UnsetVariable_ExpectedFalse_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = false
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void StoryVariableCondition_NonZeroValue_IsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            context.SetStoryVariable("knows_secret", 1);

            // Act & Assert
            Assert.IsTrue(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = true
            }.Evaluate(context));

            Assert.IsFalse(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = false
            }.Evaluate(context));
        }

        [Test]
        public void StoryVariableCondition_ZeroValue_IsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            context.SetStoryVariable("knows_secret", 0);

            // Act & Assert
            Assert.IsFalse(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = true
            }.Evaluate(context));

            Assert.IsTrue(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = false
            }.Evaluate(context));
        }

        [Test]
        public void StoryVariableCondition_EmptyKey_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            context.SetStoryVariable("knows_secret", 1);

            // Act & Assert
            Assert.IsFalse(new StoryVariableCondition
            {
                VariableKey = "  ",
                ExpectedTrue = false
            }.Evaluate(context));
        }

        [Test]
        public void StoryVariableCondition_NullContext_ReturnsFalse()
        {
            // Arrange
            var condition = new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = false
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(null));
        }

        // =====================================================
        // 五、AND / OR / NOT 组合条件
        // =====================================================

        [Test]
        public void CompositeCondition_And_AllTrue_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true),
                    new FixedCondition(true)
                }
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_And_OneFalse_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true),
                    new FixedCondition(false)
                }
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_And_Empty_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>()
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_And_NullChild_TreatedAsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true),
                    null
                }
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Or_OneTrue_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Or,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(false),
                    new FixedCondition(true)
                }
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Or_AllFalse_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Or,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(false),
                    new FixedCondition(false)
                }
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Or_Empty_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Or,
                Conditions = new List<ICondition>()
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Not_AllTrue_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Not,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true),
                    new FixedCondition(true)
                }
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Not_AnyFalse_ReturnsTrue()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Not,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true),
                    new FixedCondition(false)
                }
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_Not_Empty_ReturnsFalse()
        {
            // Arrange
            var context = new GameContext(null, null, null);
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.Not,
                Conditions = new List<ICondition>()
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(context));
        }

        [Test]
        public void CompositeCondition_NullContext_ReturnsFalse()
        {
            // Arrange
            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>
                {
                    new FixedCondition(true)
                }
            };

            // Act & Assert
            Assert.IsFalse(condition.Evaluate(null));
        }

        [Test]
        public void CompositeCondition_NestedWithRealConditions_ReturnsExpected()
        {
            // Arrange：AND(Willpower >= 15, OR(变量为真, Attack == 15))
            var context = new GameContext(CreateStats(18, attack: 15), null, null);
            context.SetStoryVariable("knows_secret", 0);

            var condition = new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition>
                {
                    new AttributeCondition
                    {
                        Attribute = NarrativeAttribute.Willpower,
                        Comparison = ComparisonOperator.GreaterOrEqual,
                        TargetValue = 15
                    },
                    new CompositeCondition
                    {
                        Operator = CompositeOperator.Or,
                        Conditions = new List<ICondition>
                        {
                            new StoryVariableCondition
                            {
                                VariableKey = "knows_secret",
                                ExpectedTrue = true
                            },
                            new AttributeCondition
                            {
                                Attribute = NarrativeAttribute.Attack,
                                Comparison = ComparisonOperator.Equal,
                                TargetValue = 15
                            }
                        }
                    }
                }
            };

            // Act & Assert
            Assert.IsTrue(condition.Evaluate(context));
        }

        // =====================================================
        // 六、空上下文与无副作用
        // =====================================================

        [Test]
        public void Conditions_NullContext_ReturnFalseWithoutException()
        {
            // Act & Assert
            Assert.IsFalse(new AttributeCondition
            {
                Attribute = NarrativeAttribute.Willpower,
                Comparison = ComparisonOperator.GreaterOrEqual,
                TargetValue = 0
            }.Evaluate(null));

            Assert.IsFalse(new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 1
            }.Evaluate(null));

            Assert.IsFalse(new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            }.Evaluate(null));

            Assert.IsFalse(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = true
            }.Evaluate(null));

            Assert.IsFalse(new CompositeCondition
            {
                Operator = CompositeOperator.And,
                Conditions = new List<ICondition> { new FixedCondition(true) }
            }.Evaluate(null));
        }

        [Test]
        public void Conditions_Evaluating_DoesNotChangeGameState()
        {
            // Arrange
            CharacterStats stats = CreateStats(18, attack: 20);
            InventoryManager inventory = CreateInventory();
            Assert.AreEqual(3, inventory.AddItem("old_badge", 3));

            QuestManager quests = CreateQuestManager();
            Assert.AreEqual(QuestOperationResult.Success, quests.AcceptQuest("quest_ruins"));

            var context = new GameContext(stats, inventory, quests);
            context.SetStoryVariable("knows_secret", 1);

            // Act
            Assert.IsTrue(new AttributeCondition
            {
                Attribute = NarrativeAttribute.Attack,
                Comparison = ComparisonOperator.Equal,
                TargetValue = 20
            }.Evaluate(context));

            Assert.IsTrue(new HasItemCondition
            {
                ItemId = "old_badge",
                Amount = 3
            }.Evaluate(context));

            Assert.IsTrue(new QuestStateCondition
            {
                QuestId = "quest_ruins",
                RequiredState = QuestState.InProgress
            }.Evaluate(context));

            Assert.IsTrue(new StoryVariableCondition
            {
                VariableKey = "knows_secret",
                ExpectedTrue = true
            }.Evaluate(context));

            // Assert：属性、背包、任务状态均未被条件判断改变
            Assert.AreEqual(20, stats.Attack);
            Assert.AreEqual(18, stats.Willpower);
            Assert.AreEqual(3, inventory.GetItemCount("old_badge"));
            Assert.IsTrue(quests.TryGetQuestState("quest_ruins", out QuestState state));
            Assert.AreEqual(QuestState.InProgress, state);
        }

        /// <summary>
        /// 测试用固定结果条件，用于验证组合逻辑本身。
        /// </summary>
        private sealed class FixedCondition : ICondition
        {
            private readonly bool _result;

            public FixedCondition(bool result)
            {
                _result = result;
            }

            public bool Evaluate(GameContext context)
            {
                return _result;
            }
        }
    }
}
