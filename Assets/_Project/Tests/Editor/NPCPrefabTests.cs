using System.Collections.Generic;
using NarrativeEchoes.Editor.Presentation;
using NarrativeEchoes.Interaction;
using NarrativeEchoes.LLM;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Tests
{
    /// <summary>
    /// Day 60 NPC 预制体引用检查：六个正式 NPC 预制体的组件、
    /// 对话配置、人设引用与嵌套视觉模型必须与场景分离方案一致。
    /// </summary>
    public sealed class NPCPrefabTests
    {
        private const string PrefabRoot = NPCPrefabExtractor.PrefabRoot;
        private const string GuardianRoot =
            "Assets/_Project/Prefabs/Characters/Guardians";
        private const string DialogueDataRoot = "Assets/_Project/Data/NPC";
        private const string ScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";

        private static readonly Dictionary<string, Vector3> ExpectedPositions =
            new Dictionary<string, Vector3>
            {
                { "NPC_Yan", new Vector3(-3f, 1f, 4.5f) },
                { "NPC_Zhuo", new Vector3(3f, 1f, 4.5f) },
                { "NPC_Lan", new Vector3(-6f, 1f, 9f) },
                { "NPC_Ya", new Vector3(6f, 1f, 9f) },
                { "NPC_Plain", new Vector3(5f, 1f, -1f) },
                { "NPC_Gatekeeper", new Vector3(0.06f, 1f, 12.41f) }
            };

        [TestCase(
            "NPC_Yan", "yan", "砚", "", true,
            "NPCDialogueData_Yan", "mon_mossling", 0)]
        [TestCase(
            "NPC_Zhuo", "zhuo", "灼", "", true,
            "NPCDialogueData_Zhuo", "mon_emberkit", 0)]
        [TestCase(
            "NPC_Lan", "lan", "澜", "", true,
            "NPCDialogueData_Lan", "mon_dewfin", 0)]
        [TestCase(
            "NPC_Ya", "ya", "芽", "", true,
            "NPCDialogueData_Ya", "mon_vespera_baby", 0)]
        [TestCase(
            "NPC_Plain", "plain_guard", "地方守卫", "", false,
            null, "mon_vespera", 2)]
        [TestCase(
            "NPC_Gatekeeper", "npc_ruins_guard", "守门者·砚",
            "ruins_guard_secret", false, null, "mon_vespera_ult", 2)]
        public void Prefab_HasExpectedComponentsAndReferences(
            string prefabName,
            string npcId,
            string npcName,
            string narrativeId,
            bool useAiDialogue,
            string dialogueDataName,
            string guardianId,
            int dialogueLineCount)
        {
            string prefabPath =
                PrefabRoot + "/" + prefabName + ".prefab";
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            Assert.IsNotNull(prefab, "缺少 NPC 预制体：" + prefabPath);
            Assert.AreEqual(prefabName, prefab.name);
            Assert.AreEqual(Vector3.zero, prefab.transform.localPosition);
            Assert.AreEqual(Vector3.zero, prefab.transform.localEulerAngles);
            Assert.AreEqual(Vector3.one, prefab.transform.localScale);

            NPCInteractable interactable =
                prefab.GetComponent<NPCInteractable>();
            Assert.IsNotNull(
                interactable,
                prefabName + " 缺少 NPCInteractable。");

            CapsuleCollider collider =
                prefab.GetComponent<CapsuleCollider>();
            Assert.IsNotNull(
                collider,
                prefabName + " 缺少 CapsuleCollider。");
            Assert.AreEqual(0.5f, collider.radius, 0.0001f);
            Assert.AreEqual(2f, collider.height, 0.0001f);
            Assert.AreEqual(Vector3.zero, collider.center);

            SerializedObject serialized = new SerializedObject(interactable);
            Assert.AreEqual(
                npcId,
                serialized.FindProperty("_npcId").stringValue);
            Assert.AreEqual(
                npcName,
                serialized.FindProperty("_npcName").stringValue);
            Assert.AreEqual(
                narrativeId,
                serialized.FindProperty("_narrativeId").stringValue);
            Assert.AreEqual(
                useAiDialogue,
                serialized.FindProperty("_useAIDialogue").boolValue);
            Assert.AreEqual(
                dialogueLineCount,
                serialized.FindProperty("_dialogueLines").arraySize);

            NPCDialogueData dialogueData =
                serialized.FindProperty("_aiDialogueData")
                    .objectReferenceValue as NPCDialogueData;

            if (useAiDialogue)
            {
                Assert.IsNotNull(
                    dialogueData,
                    prefabName + " 缺少 AI 人设引用。");
                Assert.AreEqual(
                    DialogueDataRoot + "/" + dialogueDataName + ".asset",
                    AssetDatabase.GetAssetPath(dialogueData),
                    prefabName + " 的 AI 人设引用不符。");
            }
            else
            {
                Assert.IsNull(
                    dialogueData,
                    prefabName + " 不应绑定 AI 人设。");
            }

            Transform visual = prefab.transform.Find("GuardianVisual");
            Assert.IsNotNull(
                visual,
                prefabName + " 缺少 GuardianVisual。");
            Assert.IsTrue(
                PrefabUtility.IsPartOfPrefabInstance(visual.gameObject),
                prefabName + " 的 GuardianVisual 应为嵌套预制体实例。");
            Assert.AreEqual(
                GuardianRoot + "/" + guardianId + ".prefab",
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                    visual.gameObject),
                prefabName + " 的视觉模型来源不符。");
        }

        [Test]
        public void TestPlayground_UsesSixNpcPrefabInstances()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;

            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    OpenSceneMode.Additive);
            }

            try
            {
                for (int index = 0;
                    index < NPCPrefabExtractor.Entries.Length;
                    index++)
                {
                    NPCPrefabExtractor.NpcEntry entry =
                        NPCPrefabExtractor.Entries[index];
                    GameObject root = FindRoot(scene, entry.PrefabName);

                    Assert.IsNotNull(
                        root,
                        "场景缺少 NPC：" + entry.PrefabName);
                    Assert.IsTrue(
                        PrefabUtility.IsPartOfPrefabInstance(root),
                        entry.PrefabName + " 不是预制体实例。");
                    Assert.AreEqual(
                        PrefabRoot + "/" + entry.PrefabName + ".prefab",
                        PrefabUtility
                            .GetPrefabAssetPathOfNearestInstanceRoot(
                                root),
                        entry.PrefabName + " 引用的预制体不符。");

                    Vector3 expected = ExpectedPositions[entry.PrefabName];
                    Assert.AreEqual(
                        expected.x,
                        root.transform.position.x,
                        0.0001f,
                        entry.PrefabName + " 的 X 位置不符。");
                    Assert.AreEqual(
                        expected.y,
                        root.transform.position.y,
                        0.0001f,
                        entry.PrefabName + " 的 Y 位置不符。");
                    Assert.AreEqual(
                        expected.z,
                        root.transform.position.z,
                        0.0001f,
                        entry.PrefabName + " 的 Z 位置不符。");
                    Assert.AreEqual(
                        Quaternion.identity,
                        root.transform.rotation);
                    Assert.AreEqual(
                        Vector3.one,
                        root.transform.localScale);
                }

                Assert.IsNull(
                    FindRoot(scene, "TestNPC"),
                    "场景中仍存在旧名 TestNPC。");
            }
            finally
            {
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();

            for (int index = 0; index < roots.Length; index++)
            {
                if (roots[index].name == name)
                {
                    return roots[index];
                }
            }

            return null;
        }
    }
}
