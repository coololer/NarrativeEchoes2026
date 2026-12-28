using System.Collections.Generic;
using NarrativeEchoes.Interaction;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 搭建暮色回声庭的终局叙事：北端回响核心的三结局叙事图、四名守护者的证词留声灯，
    /// 改写守门者「砚」的开场叙事，并把全部叙事图注册到场景中的 NarrativePresenter。
    /// 所有步骤幂等：重复执行只覆盖内容，不新增重复资产或场景对象。
    /// </summary>
    internal static class DuskCourtNarrativeBuilder
    {
        public const string NarrativeFolder =
            "Assets/_Project/Data/Narrative";

        public const string EndingsNarrativeId = "dusk_court_endings";
        public const string TestimonyYanNarrativeId = "dusk_testimony_yan";
        public const string TestimonyZhuoNarrativeId = "dusk_testimony_zhuo";
        public const string TestimonyLanNarrativeId = "dusk_testimony_lan";
        public const string TestimonyYaNarrativeId = "dusk_testimony_ya";

        public const string TestimonyYanVariable = "testimony_yan";
        public const string TestimonyZhuoVariable = "testimony_zhuo";
        public const string TestimonyLanVariable = "testimony_lan";
        public const string TestimonyYaVariable = "testimony_ya";

        public const string KeysItemId = "AncientKey";
        public const string LogItemId = "EncryptedLog";

        private const string RootName = "DuskCourtNarrative";
        private const string InteractableLayerName = "Interactable";
        private const string CoreSpeaker = "回响核心";
        private const string GuardNpcName = "守门者·砚";
        private const string GuardRootName = "TestNPC";
        private const string CoreNpcId = "dusk_core";
        private const string CoreNpcName = "回响核心";

        private const string YanSpeaker = "守门者·砚";
        private const string ZhuoSpeaker = "司火者·灼";
        private const string LanSpeaker = "听水者·澜";
        private const string YaSpeaker = "小回声·芽";

        /// <summary>
        /// 重建全部终局叙事资产与场景交互物。
        /// </summary>
        public static void Build()
        {
            BuildGraphs();
            BuildSceneInteractables();
            RegisterGraphs();
        }

        // =====================================================
        // 一、叙事图资产
        // =====================================================

        private static void BuildGraphs()
        {
            RewriteGuardOpening();
            BuildEndingsGraph();
            BuildTestimonyGraph(
                "NG_DuskCourt_Testimony_Yan",
                TestimonyYanNarrativeId,
                TestimonyYanVariable,
                YanSpeaker,
                "……封存是我提出的。有些真相一旦被所有人重新想起，会再伤他们一次。"
                    + "我隐瞒的，是我自己也曾在场。",
                false,
                string.Empty);
            BuildTestimonyGraph(
                "NG_DuskCourt_Testimony_Zhuo",
                TestimonyZhuoNarrativeId,
                TestimonyZhuoVariable,
                ZhuoSpeaker,
                "核心曾被强行维持，我只知道最后一次维护之后，小回声就不再完整了。"
                    + "我主张重启——让每一份记录重新流通，哪怕要重新疼一次。",
                false,
                string.Empty);
            BuildTestimonyGraph(
                "NG_DuskCourt_Testimony_Lan",
                TestimonyLanNarrativeId,
                TestimonyLanVariable,
                LanSpeaker,
                "加密日志对上了我的记录：记忆不是意外丢失的，是有人主动删去的。"
                    + "我的证词是——我们四人，都曾在场。",
                true,
                "我保存着彼此矛盾的记录。可若没看到那份加密日志，我什么也不会补充。");
            BuildTestimonyGraph(
                "NG_DuskCourt_Testimony_Ya",
                TestimonyYaNarrativeId,
                TestimonyYaVariable,
                YaSpeaker,
                "我不知道自己是原本的居民，还是居民留下的副本……"
                    + "可如果你愿意把所有人的话都记下来，我就相信你能找到第三条路。",
                false,
                string.Empty);
        }

        /// <summary>
        /// NG_Ruins_Guard 改写为守门者「砚」的开幕提示，
        /// 保留原有节点 ID、两个选项与空 EndingId。
        /// </summary>
        private static void RewriteGuardOpening()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>();
            List<NarrativeNodePositionData> positions =
                new List<NarrativeNodePositionData>();

            AddNode(
                nodes,
                positions,
                new StartNode { NodeId = "node_start", NextNodeId = "node_dialogue" },
                -140f,
                0f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "node_dialogue",
                    Speaker = GuardNpcName,
                    Text = "回响树开始失声了。核心自己上了锁——"
                        + "想弄清缘由，先去庭中找齐三把古旧钥匙。",
                    NextNodeId = "choice_01"
                },
                132f,
                0f);
            AddNode(
                nodes,
                positions,
                new ChoiceNode
                {
                    NodeId = "choice_01",
                    Options = new List<ChoiceOptionData>
                    {
                        new ChoiceOptionData
                        {
                            OptionId = "option_a",
                            DisplayText = "钥匙在什么地方",
                            NextNodeId = "dialogue_a"
                        },
                        new ChoiceOptionData
                        {
                            OptionId = "option_b",
                            DisplayText = "我再去看看",
                            NextNodeId = "dialogue_b"
                        }
                    }
                },
                374f,
                5f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "dialogue_a",
                    Speaker = GuardNpcName,
                    Text = "它们散落在庭院的灯影里。找齐后去北端回响核心；"
                        + "不过钥匙只是让你有资格回答，不是替你回答。",
                    NextNodeId = "end_a"
                },
                622f,
                -53f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "dialogue_b",
                    Speaker = GuardNpcName,
                    Text = "去吧。记住，有些记忆被删去，是有人不希望它再被想起。",
                    NextNodeId = "end_b"
                },
                622f,
                146f);
            AddNode(
                nodes,
                positions,
                new EndNode { NodeId = "end_a", EndingId = string.Empty },
                904f,
                -53f);
            AddNode(
                nodes,
                positions,
                new EndNode { NodeId = "end_b", EndingId = string.Empty },
                904f,
                146f);

            EnsureGraph(
                "NG_Ruins_Guard",
                "ruins_guard_secret",
                "node_start",
                nodes,
                positions);
        }

        /// <summary>
        /// 回响核心的结局选择图：先校验三把钥匙的入场门槛，
        /// 再对封存 / 重启 / 共述三条结局分别说明缺少什么或进入结局 End 节点。
        /// </summary>
        private static void BuildEndingsGraph()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>();
            List<NarrativeNodePositionData> positions =
                new List<NarrativeNodePositionData>();

            AddNode(
                nodes,
                positions,
                new StartNode { NodeId = "node_start", NextNodeId = "gate_keys" },
                0f,
                0f);
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = "gate_keys",
                    Condition = new HasItemCondition
                    {
                        ItemId = KeysItemId,
                        Amount = 3
                    },
                    TrueNodeId = "core_intro",
                    FalseNodeId = "intro_locked"
                },
                200f,
                0f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "intro_locked",
                    Speaker = CoreSpeaker,
                    Text = "核心被三道锁链紧紧缠住，还缺少三把古旧钥匙。",
                    NextNodeId = "end_locked"
                },
                420f,
                220f);
            AddNode(
                nodes,
                positions,
                new EndNode { NodeId = "end_locked", EndingId = string.Empty },
                640f,
                220f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "core_intro",
                    Speaker = CoreSpeaker,
                    Text = "三把古旧钥匙在灯下泛着微光。"
                        + "核心低声道：「你打算如何回答这段被删去的记忆？」",
                    NextNodeId = "choice_endings"
                },
                420f,
                -160f);
            AddNode(
                nodes,
                positions,
                new ChoiceNode
                {
                    NodeId = "choice_endings",
                    Options = new List<ChoiceOptionData>
                    {
                        new ChoiceOptionData
                        {
                            OptionId = "option_seal",
                            DisplayText = "封存核心",
                            NextNodeId = "check_seal"
                        },
                        new ChoiceOptionData
                        {
                            OptionId = "option_restart",
                            DisplayText = "重启回声",
                            NextNodeId = "check_restart"
                        },
                        new ChoiceOptionData
                        {
                            OptionId = "option_retell",
                            DisplayText = "共述回声",
                            NextNodeId = "check_retell_keys"
                        },
                        new ChoiceOptionData
                        {
                            OptionId = "option_leave",
                            DisplayText = "暂且离开",
                            NextNodeId = "leave_dialogue"
                        }
                    }
                },
                640f,
                -160f);
            AddNode(
                nodes,
                positions,
                new JumpNode
                {
                    NodeId = "jump_back_choice",
                    TargetNodeId = "choice_endings"
                },
                760f,
                400f);

            // 封存：只需三把钥匙
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = "check_seal",
                    Condition = new HasItemCondition
                    {
                        ItemId = KeysItemId,
                        Amount = 3
                    },
                    TrueNodeId = "dialogue_seal",
                    FalseNodeId = "hint_seal"
                },
                880f,
                -520f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "hint_seal",
                    Speaker = CoreSpeaker,
                    Text = "要封存核心，需要集齐三把古旧钥匙。",
                    NextNodeId = "jump_back_choice"
                },
                1120f,
                -420f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "dialogue_seal",
                    Speaker = CoreSpeaker,
                    Text = "钥匙逐一嵌入锁孔。温室停止了衰败，所有记忆被完好冻结——"
                        + "安全、有序，可再没有人能决定自己的记忆。",
                    NextNodeId = "end_seal"
                },
                1120f,
                -600f);
            AddNode(
                nodes,
                positions,
                new EndNode
                {
                    NodeId = "end_seal",
                    EndingId = DuskCourtEndingPalette.SealEndingId
                },
                1360f,
                -600f);

            // 重启：只需三把钥匙
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = "check_restart",
                    Condition = new HasItemCondition
                    {
                        ItemId = KeysItemId,
                        Amount = 3
                    },
                    TrueNodeId = "dialogue_restart",
                    FalseNodeId = "hint_restart"
                },
                880f,
                -240f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "hint_restart",
                    Speaker = CoreSpeaker,
                    Text = "要重启回声，需要集齐三把古旧钥匙。",
                    NextNodeId = "jump_back_choice"
                },
                1120f,
                -140f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "dialogue_restart",
                    Speaker = CoreSpeaker,
                    Text = "三把钥匙同时转动，回响树重新运转。所有真实记录重新流通——"
                        + "居民重获事实，也必须重新承受曾被隐藏的疼痛。",
                    NextNodeId = "end_restart"
                },
                1120f,
                -320f);
            AddNode(
                nodes,
                positions,
                new EndNode
                {
                    NodeId = "end_restart",
                    EndingId = DuskCourtEndingPalette.RestartEndingId
                },
                1360f,
                -320f);

            // 共述：三把钥匙 + 加密日志 + 四段证词，逐项说明缺什么
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = "check_retell_keys",
                    Condition = new HasItemCondition
                    {
                        ItemId = KeysItemId,
                        Amount = 3
                    },
                    TrueNodeId = "check_retell_log",
                    FalseNodeId = "hint_retell_keys"
                },
                880f,
                40f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "hint_retell_keys",
                    Speaker = CoreSpeaker,
                    Text = "要共述回声，需要集齐三把古旧钥匙。",
                    NextNodeId = "jump_back_choice"
                },
                880f,
                220f);
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = "check_retell_log",
                    Condition = new HasItemCondition
                    {
                        ItemId = LogItemId,
                        Amount = 1
                    },
                    TrueNodeId = "check_retell_yan",
                    FalseNodeId = "hint_retell_log"
                },
                1100f,
                40f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "hint_retell_log",
                    Speaker = CoreSpeaker,
                    Text = "还缺那份加密日志——它记录着记忆被删去的真相。",
                    NextNodeId = "jump_back_choice"
                },
                1100f,
                220f);
            AddTestimonyGate(
                nodes,
                positions,
                "check_retell_yan",
                TestimonyYanVariable,
                "check_retell_zhuo",
                "hint_retell_yan",
                "守门者砚还没有说出他的证词。去聆听砚的留声灯。",
                1320f);
            AddTestimonyGate(
                nodes,
                positions,
                "check_retell_zhuo",
                TestimonyZhuoVariable,
                "check_retell_lan",
                "hint_retell_zhuo",
                "司火者灼还没有说出他的证词。去聆听灼的留声灯。",
                1540f);
            AddTestimonyGate(
                nodes,
                positions,
                "check_retell_lan",
                TestimonyLanVariable,
                "check_retell_ya",
                "hint_retell_lan",
                "听水者澜还没有说出她的证词。去聆听澜的留声灯。",
                1760f);
            AddTestimonyGate(
                nodes,
                positions,
                "check_retell_ya",
                TestimonyYaVariable,
                "dialogue_retell",
                "hint_retell_ya",
                "小回声芽还没有说出她的证词。去聆听芽的留声灯。",
                1980f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "dialogue_retell",
                    Speaker = CoreSpeaker,
                    Text = "提灯亮起，四份证词被并排安放在灯下。"
                        + "小回声不再作为证据被保存，而成为能继续改写自己故事的守护者。"
                        + "核心轻声道：「这一次，没有谁替所有人做出回答。」",
                    NextNodeId = "end_retell"
                },
                2200f,
                40f);
            AddNode(
                nodes,
                positions,
                new EndNode
                {
                    NodeId = "end_retell",
                    EndingId = DuskCourtEndingPalette.RetellEndingId
                },
                2420f,
                40f);

            // 暂且离开
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = "leave_dialogue",
                    Speaker = CoreSpeaker,
                    Text = "你向后退了一步，让核心继续在暮色里低鸣。",
                    NextNodeId = "end_leave"
                },
                880f,
                520f);
            AddNode(
                nodes,
                positions,
                new EndNode { NodeId = "end_leave", EndingId = string.Empty },
                1120f,
                520f);

            EnsureGraph(
                "NG_DuskCourt_Endings",
                EndingsNarrativeId,
                "node_start",
                nodes,
                positions);
        }

        private static void AddTestimonyGate(
            List<NarrativeNode> nodes,
            List<NarrativeNodePositionData> positions,
            string conditionNodeId,
            string variableKey,
            string trueNodeId,
            string hintNodeId,
            string hintText,
            float x)
        {
            AddNode(
                nodes,
                positions,
                new ConditionNode
                {
                    NodeId = conditionNodeId,
                    Condition = new StoryVariableCondition
                    {
                        VariableKey = variableKey,
                        ExpectedTrue = true
                    },
                    TrueNodeId = trueNodeId,
                    FalseNodeId = hintNodeId
                },
                x,
                40f);
            AddNode(
                nodes,
                positions,
                new DialogueNode
                {
                    NodeId = hintNodeId,
                    Speaker = CoreSpeaker,
                    Text = hintText,
                    NextNodeId = "jump_back_choice"
                },
                x,
                220f);
        }

        private static void BuildTestimonyGraph(
            string assetName,
            string narrativeId,
            string variableKey,
            string speaker,
            string testimonyText,
            bool requiresLog,
            string lockedText)
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>();
            List<NarrativeNodePositionData> positions =
                new List<NarrativeNodePositionData>();

            if (requiresLog)
            {
                AddNode(
                    nodes,
                    positions,
                    new StartNode { NodeId = "node_start", NextNodeId = "gate_log" },
                    0f,
                    0f);
                AddNode(
                    nodes,
                    positions,
                    new ConditionNode
                    {
                        NodeId = "gate_log",
                        Condition = new HasItemCondition
                        {
                            ItemId = LogItemId,
                            Amount = 1
                        },
                        TrueNodeId = "event_testimony",
                        FalseNodeId = "dialogue_locked"
                    },
                    220f,
                    0f);
                AddNode(
                    nodes,
                    positions,
                    new DialogueNode
                    {
                        NodeId = "dialogue_locked",
                        Speaker = speaker,
                        Text = lockedText,
                        NextNodeId = "node_end"
                    },
                    440f,
                    120f);
                AddNode(
                    nodes,
                    positions,
                    new EventNode
                    {
                        NodeId = "event_testimony",
                        Actions = new List<IStoryAction>
                        {
                            new SetStoryVariableAction
                            {
                                VariableKey = variableKey,
                                Value = 1
                            }
                        },
                        NextNodeId = "dialogue_testimony"
                    },
                    440f,
                    -100f);
                AddNode(
                    nodes,
                    positions,
                    new DialogueNode
                    {
                        NodeId = "dialogue_testimony",
                        Speaker = speaker,
                        Text = testimonyText,
                        NextNodeId = "node_end"
                    },
                    660f,
                    -100f);
                AddNode(
                    nodes,
                    positions,
                    new EndNode { NodeId = "node_end", EndingId = string.Empty },
                    880f,
                    0f);
            }
            else
            {
                AddNode(
                    nodes,
                    positions,
                    new StartNode { NodeId = "node_start", NextNodeId = "event_testimony" },
                    0f,
                    0f);
                AddNode(
                    nodes,
                    positions,
                    new EventNode
                    {
                        NodeId = "event_testimony",
                        Actions = new List<IStoryAction>
                        {
                            new SetStoryVariableAction
                            {
                                VariableKey = variableKey,
                                Value = 1
                            }
                        },
                        NextNodeId = "dialogue_testimony"
                    },
                    220f,
                    0f);
                AddNode(
                    nodes,
                    positions,
                    new DialogueNode
                    {
                        NodeId = "dialogue_testimony",
                        Speaker = speaker,
                        Text = testimonyText,
                        NextNodeId = "node_end"
                    },
                    440f,
                    0f);
                AddNode(
                    nodes,
                    positions,
                    new EndNode { NodeId = "node_end", EndingId = string.Empty },
                    660f,
                    0f);
            }

            EnsureGraph(assetName, narrativeId, "node_start", nodes, positions);
        }

        private static void AddNode(
            List<NarrativeNode> nodes,
            List<NarrativeNodePositionData> positions,
            NarrativeNode node,
            float x,
            float y)
        {
            nodes.Add(node);
            positions.Add(new NarrativeNodePositionData
            {
                NodeId = node.NodeId,
                Position = new Vector2(x, y)
            });
        }

        private static NarrativeGraphData EnsureGraph(
            string assetName,
            string narrativeId,
            string startNodeId,
            List<NarrativeNode> nodes,
            List<NarrativeNodePositionData> positions)
        {
            string path = NarrativeFolder + "/" + assetName + ".asset";
            NarrativeGraphData graph =
                AssetDatabase.LoadAssetAtPath<NarrativeGraphData>(path);

            if (graph == null)
            {
                graph = ScriptableObject.CreateInstance<NarrativeGraphData>();
                AssetDatabase.CreateAsset(graph, path);
            }

            SerializedObject serialized = new SerializedObject(graph);
            serialized.FindProperty("NarrativeId").stringValue = narrativeId;
            serialized.FindProperty("StartNodeId").stringValue = startNodeId;

            SerializedProperty nodesProperty = serialized.FindProperty("Nodes");
            nodesProperty.ClearArray();
            nodesProperty.arraySize = nodes.Count;

            for (int i = 0; i < nodes.Count; i++)
            {
                nodesProperty.GetArrayElementAtIndex(i).managedReferenceValue =
                    nodes[i];
            }

            SerializedProperty positionsProperty =
                serialized.FindProperty("NodePositions");
            positionsProperty.ClearArray();
            positionsProperty.arraySize = positions.Count;

            for (int i = 0; i < positions.Count; i++)
            {
                SerializedProperty entry =
                    positionsProperty.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("NodeId").stringValue =
                    positions[i].NodeId;
                entry.FindPropertyRelative("Position").vector2Value =
                    positions[i].Position;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(graph);
            return graph;
        }

        // =====================================================
        // 二、场景交互物
        // =====================================================

        private static void BuildSceneInteractables()
        {
            RemovePreviousRoot();

            int layer = LayerMask.NameToLayer(InteractableLayerName);

            if (layer < 0)
            {
                throw new System.InvalidOperationException(
                    "场景缺少名为 " + InteractableLayerName + " 的 Layer。");
            }

            Transform root = new GameObject(RootName).transform;

            BuildInteractable(
                root,
                "CoreInteractable",
                new Vector3(4.2f, 1f, 39f),
                layer,
                CoreNpcId,
                CoreNpcName,
                EndingsNarrativeId,
                1.35f);
            BuildInteractable(
                root,
                "TestimonyYan",
                new Vector3(-5.2f, 1f, 4.3f),
                layer,
                "testimony_yan",
                "砚的留声灯",
                TestimonyYanNarrativeId,
                1f);
            BuildInteractable(
                root,
                "TestimonyZhuo",
                new Vector3(5.2f, 1f, 4.3f),
                layer,
                "testimony_zhuo",
                "灼的留声灯",
                TestimonyZhuoNarrativeId,
                1f);
            BuildInteractable(
                root,
                "TestimonyLan",
                new Vector3(-8.2f, 1f, 8.6f),
                layer,
                "testimony_lan",
                "澜的留声灯",
                TestimonyLanNarrativeId,
                1f);
            BuildInteractable(
                root,
                "TestimonyYa",
                new Vector3(8.2f, 1f, 8.6f),
                layer,
                "testimony_ya",
                "芽的留声灯",
                TestimonyYaNarrativeId,
                1f);

            RenameGuardInteractable();
        }

        private static void RenameGuardInteractable()
        {
            GameObject guard = FindRoot(GuardRootName);
            NPCInteractable interactable =
                guard.GetComponent<NPCInteractable>();

            if (interactable == null)
            {
                throw new System.InvalidOperationException(
                    GuardRootName + " 缺少 NPCInteractable 组件。");
            }

            SerializedObject serialized = new SerializedObject(interactable);
            serialized.FindProperty("_npcName").stringValue = GuardNpcName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(interactable);
        }

        private static void BuildInteractable(
            Transform parent,
            string name,
            Vector3 position,
            int layer,
            string npcId,
            string npcName,
            string narrativeId,
            float visualScale)
        {
            GameObject target = new GameObject(name);
            target.transform.SetParent(parent, false);
            target.transform.position = position;
            target.layer = layer;

            CapsuleCollider collider = target.AddComponent<CapsuleCollider>();
            collider.center = Vector3.zero;
            collider.radius = 0.5f;
            collider.height = 2f;
            collider.isTrigger = false;

            NPCInteractable interactable =
                target.AddComponent<NPCInteractable>();
            SerializedObject serialized = new SerializedObject(interactable);
            serialized.FindProperty("_npcId").stringValue = npcId;
            serialized.FindProperty("_npcName").stringValue = npcName;
            serialized.FindProperty("_narrativeId").stringValue = narrativeId;
            serialized.FindProperty("_useAIDialogue").boolValue = false;

            SerializedProperty lines = serialized.FindProperty("_dialogueLines");
            lines.arraySize = 0;

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(interactable);

            BuildLampVisual(target.transform, visualScale);
        }

        private static void BuildLampVisual(Transform host, float visualScale)
        {
            Material stone = DuskCourtAssetFactory.LoadMaterial("CourtStone");
            Material brass = DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(host, false);
            visual.localPosition = new Vector3(0f, -1f, 0f);
            visual.localScale = Vector3.one * visualScale;

            AddShape(
                visual,
                "Base",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.26f, 0f),
                new Vector3(0.44f, 0.26f, 0.44f),
                stone);
            AddShape(
                visual,
                "Rim",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.54f, 0f),
                new Vector3(0.30f, 0.03f, 0.30f),
                brass,
                true);
            AddShape(
                visual,
                "Glow",
                PrimitiveType.Sphere,
                new Vector3(0f, 0.78f, 0f),
                new Vector3(0.30f, 0.30f, 0.30f),
                amber,
                true);
        }

        private static GameObject AddShape(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPosition,
            Vector3 localScale,
            Material material,
            bool noShadow = false)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.identity;
            part.transform.localScale = localScale;

            Collider collider = part.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            if (noShadow)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return part;
        }

        // =====================================================
        // 三、注册到 NarrativePresenter
        // =====================================================

        private static void RegisterGraphs()
        {
            NarrativePresenter presenter =
                Object.FindFirstObjectByType<NarrativePresenter>();

            if (presenter == null)
            {
                throw new System.InvalidOperationException(
                    "场景中找不到 NarrativePresenter。");
            }

            string[] paths =
            {
                NarrativeFolder + "/NG_Ruins_Guard.asset",
                NarrativeFolder + "/NG_DuskCourt_Endings.asset",
                NarrativeFolder + "/NG_DuskCourt_Testimony_Yan.asset",
                NarrativeFolder + "/NG_DuskCourt_Testimony_Zhuo.asset",
                NarrativeFolder + "/NG_DuskCourt_Testimony_Lan.asset",
                NarrativeFolder + "/NG_DuskCourt_Testimony_Ya.asset"
            };

            SerializedObject serialized = new SerializedObject(presenter);
            SerializedProperty graphs = serialized.FindProperty("_narrativeGraphs");
            graphs.arraySize = paths.Length;

            for (int i = 0; i < paths.Length; i++)
            {
                NarrativeGraphData graph =
                    AssetDatabase.LoadAssetAtPath<NarrativeGraphData>(paths[i]);

                if (graph == null)
                {
                    throw new System.InvalidOperationException(
                        "叙事图资产缺失：" + paths[i]);
                }

                graphs.GetArrayElementAtIndex(i).objectReferenceValue = graph;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(presenter);
        }

        private static void RemovePreviousRoot()
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static GameObject FindRoot(string name)
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    return roots[i];
                }
            }

            throw new System.InvalidOperationException(
                "场景中找不到根对象：" + name);
        }
    }
}
