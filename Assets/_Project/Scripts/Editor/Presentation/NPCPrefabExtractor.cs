using System;
using NarrativeEchoes.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把 TestPlayground 中的六个正式 NPC 根对象抽取为可复用预制体，
    /// 并就地替换为预制体实例（保留原场景位置）。
    /// </summary>
    public static class NPCPrefabExtractor
    {
        public const string PrefabRoot =
            "Assets/_Project/Prefabs/Characters/NPC";

        private const string ScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";
        private const string GuardianVisualName = "GuardianVisual";

        /// <summary>单个 NPC 的场景名、预制体名与守护者模型 ID。</summary>
        public struct NpcEntry
        {
            public string SceneName;
            public string PrefabName;
            public string GuardianId;
        }

        public static readonly NpcEntry[] Entries =
        {
            new NpcEntry
            {
                SceneName = "NPC_Yan",
                PrefabName = "NPC_Yan",
                GuardianId = "mon_mossling"
            },
            new NpcEntry
            {
                SceneName = "NPC_Zhuo",
                PrefabName = "NPC_Zhuo",
                GuardianId = "mon_emberkit"
            },
            new NpcEntry
            {
                SceneName = "NPC_Lan",
                PrefabName = "NPC_Lan",
                GuardianId = "mon_dewfin"
            },
            new NpcEntry
            {
                SceneName = "NPC_Ya",
                PrefabName = "NPC_Ya",
                GuardianId = "mon_vespera_baby"
            },
            new NpcEntry
            {
                SceneName = "NPC_Plain",
                PrefabName = "NPC_Plain",
                GuardianId = "mon_vespera"
            },
            new NpcEntry
            {
                // 历史测试夹具名；预制体与正式实例统一改用守门者语义名。
                SceneName = "TestNPC",
                PrefabName = "NPC_Gatekeeper",
                GuardianId = "mon_vespera_ult"
            }
        };

        [MenuItem("NarrativeEchoes/Presentation/Extract NPC Prefabs")]
        public static void ExtractFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            ExtractAll();
        }

        /// <summary>
        /// 批处理入口：
        /// -executeMethod NarrativeEchoes.Editor.Presentation.NPCPrefabExtractor.ExtractAll
        /// </summary>
        public static void ExtractAll()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    OpenSceneMode.Single);
            }

            // 先整体校验，避免中途失败留下半成品。
            for (int index = 0; index < Entries.Length; index++)
            {
                ValidateSource(scene, Entries[index]);
            }

            EnsureFolder(PrefabRoot);

            int extracted = 0;
            int skipped = 0;

            for (int index = 0; index < Entries.Length; index++)
            {
                if (ExtractOne(scene, Entries[index]))
                {
                    extracted++;
                }
                else
                {
                    skipped++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[NPCPrefabExtractor] 完成：抽取/更新 " + extracted +
                " 个，跳过 " + skipped + " 个。");
        }

        private static void ValidateSource(Scene scene, NpcEntry entry)
        {
            GameObject root = FindRoot(scene, entry.PrefabName);

            if (root == null)
            {
                root = FindRoot(scene, entry.SceneName);
            }

            if (root == null)
            {
                throw new InvalidOperationException(
                    "场景中找不到 NPC 根对象：" + entry.SceneName);
            }

            if (root.transform.parent != null)
            {
                throw new InvalidOperationException(
                    "NPC 必须是场景根对象：" + root.name);
            }

            if (root.GetComponent<NPCInteractable>() == null)
            {
                throw new InvalidOperationException(
                    root.name + " 缺少 NPCInteractable。");
            }

            if (root.GetComponent<CapsuleCollider>() == null)
            {
                throw new InvalidOperationException(
                    root.name + " 缺少 CapsuleCollider。");
            }

            if (root.transform.Find(GuardianVisualName) == null)
            {
                throw new InvalidOperationException(
                    root.name + " 缺少子物体 " + GuardianVisualName + "。");
            }
        }

        private static bool ExtractOne(Scene scene, NpcEntry entry)
        {
            string prefabPath =
                PrefabRoot + "/" + entry.PrefabName + ".prefab";
            GameObject root = FindRoot(scene, entry.PrefabName);

            if (root == null)
            {
                root = FindRoot(scene, entry.SceneName);
            }

            if (PrefabUtility.IsPartOfPrefabInstance(root))
            {
                UnityEngine.Object source =
                    PrefabUtility.GetCorrespondingObjectFromSource(root);

                if (source == null ||
                    AssetDatabase.GetAssetPath(source) != prefabPath)
                {
                    throw new InvalidOperationException(
                        root.name + " 属于其他预制体实例，请检查后再抽取。");
                }

                Debug.Log(
                    "[NPCPrefabExtractor] 已是目标预制体实例，跳过：" +
                    entry.PrefabName);
                return false;
            }

            string originalName = root.name;
            Vector3 position = root.transform.position;
            Quaternion rotation = root.transform.rotation;
            Vector3 localScale = root.transform.localScale;
            GameObject prefab = null;

            try
            {
                root.name = entry.PrefabName;
                // 预制体根节点归零，场景摆放位置作为实例覆盖保存。
                root.transform.position = Vector3.zero;
                prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                    root,
                    prefabPath,
                    InteractionMode.AutomatedAction);
            }
            catch
            {
                if (!PrefabUtility.IsPartOfPrefabInstance(root))
                {
                    root.name = originalName;
                }

                root.transform.position = position;
                root.transform.rotation = rotation;
                root.transform.localScale = localScale;
                throw;
            }

            root.transform.position = position;
            root.transform.rotation = rotation;
            root.transform.localScale = localScale;

            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "NPC 预制体保存失败：" + prefabPath);
            }

            if (!PrefabUtility.IsPartOfPrefabInstance(root) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                    root) != prefabPath)
            {
                throw new InvalidOperationException(
                    "NPC 预制体实例连接失败：" + entry.PrefabName);
            }

            Debug.Log(
                "[NPCPrefabExtractor] 已抽取预制体：" + entry.PrefabName +
                "（来源 " + entry.SceneName + "，位置 " + position + "）");
            return true;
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

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folderPath)
                .Replace('\\', '/');
            string folderName = System.IO.Path.GetFileName(folderPath);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
