using System;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把守护者与敌人共用的 .star3d 原始模型烘焙成骨架绑定、九段动画与独立预制体。
    /// </summary>
    internal static class GuardianRigBaker
    {
        private const string SourceRoot =
            "Assets/_Project/Art/Models/Characters/Guardians/";
        private const string GeneratedRoot = SourceRoot + "Generated";
        private const string PrefabRoot =
            "Assets/_Project/Prefabs/Characters/Guardians";

        private struct GuardianEntry
        {
            public string Id;
            public float IdlePhase;
        }

        private static readonly GuardianEntry[] Guardians =
        {
            new GuardianEntry { Id = "mon_mossling", IdlePhase = 0.13f },
            new GuardianEntry { Id = "mon_emberkit", IdlePhase = 0.37f },
            new GuardianEntry { Id = "mon_dewfin", IdlePhase = 0.61f },
            new GuardianEntry { Id = "mon_vespera_baby", IdlePhase = 0.82f },
            new GuardianEntry { Id = "mon_vespera", IdlePhase = 0.05f },
            new GuardianEntry { Id = "mon_vespera_ult", IdlePhase = 0.47f },
            new GuardianEntry { Id = "mon_lumina_baby", IdlePhase = 0.29f },
            new GuardianEntry { Id = "mon_lumina", IdlePhase = 0.53f },
            new GuardianEntry { Id = "mon_lumina_ult", IdlePhase = 0.71f }
        };

        public static void Author()
        {
            EnsureFolder(GeneratedRoot);
            EnsureFolder(PrefabRoot);

            for (int index = 0; index < Guardians.Length; index++)
            {
                AuthorGuardian(Guardians[index]);
            }

            AssetDatabase.SaveAssets();
            Debug.Log(
                "[GuardianRigBaker] 已生成 " + Guardians.Length +
                " 只生物的绑定、动画与预制体。");
        }

        private static void AuthorGuardian(GuardianEntry entry)
        {
            string assetPath = SourceRoot + entry.Id + ".star3d";
            GameObject imported =
                AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

            if (imported == null)
            {
                AssetDatabase.ImportAsset(
                    assetPath,
                    ImportAssetOptions.ForceUpdate);
                imported =
                    AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            }

            if (imported == null)
            {
                throw new InvalidOperationException(
                    "守护者模型导入失败：" + assetPath);
            }

            string prefabPath =
                PrefabRoot + "/" + entry.Id + ".prefab";
            GameObject prefab = CreatureRigAuthor.Bake(
                imported,
                entry.Id,
                GeneratedRoot,
                prefabPath,
                entry.IdlePhase);

            if (prefab == null)
            {
                throw new InvalidOperationException(
                    "守护者预制体保存失败：" + prefabPath);
            }

            Debug.Log(
                "[GuardianRigBaker] 已完成 " +
                entry.Id + " → " + prefabPath);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = path.Substring(0, path.LastIndexOf('/'));
            EnsureFolder(parent);
            string name = path.Substring(path.LastIndexOf('/') + 1);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
