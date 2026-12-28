using System;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把教程工程的环境道具 .star3d 烘焙成底部贴地、水平居中并按公开高度缩放的静态预制体。
    /// </summary>
    internal static class DuskCourtPropBaker
    {
        private const string SourceRoot =
            "Assets/_Project/Art/Models/Environment/DuskCourt/";

        private const string PrefabRoot =
            "Assets/_Project/Prefabs/Environment/DuskCourt";

        private struct PropEntry
        {
            public string Id;
            public float Height;
        }

        // 高度取自教程 map_data.json 中登记的米制高度
        private static readonly PropEntry[] Props =
        {
            new PropEntry { Id = "prop_sacred_tree", Height = 11.2f }
        };

        public static void Author()
        {
            EnsureFolder(PrefabRoot);

            for (int index = 0; index < Props.Length; index++)
            {
                AuthorProp(Props[index]);
            }

            AssetDatabase.SaveAssets();
            Debug.Log(
                "[DuskCourtPropBaker] 已生成 " + Props.Length +
                " 个环境道具预制体。");
        }

        private static void AuthorProp(PropEntry entry)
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
                    "环境道具模型导入失败：" + assetPath);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(
                imported);

            try
            {
                PrefabUtility.UnpackPrefabInstance(
                    instance,
                    PrefabUnpackMode.OutermostRoot,
                    InteractionMode.AutomatedAction);

                MeshRenderer renderer =
                    instance.GetComponentInChildren<MeshRenderer>();

                if (renderer == null)
                {
                    throw new InvalidOperationException(
                        "环境道具缺少网格渲染器：" + assetPath);
                }

                Bounds bounds = MeasureBounds(instance.transform, renderer);
                float scale = entry.Height / bounds.size.y;
                instance.transform.localScale = Vector3.one * scale;
                // 把包围盒底面中心搬到根节点原点，预制体摆放时直接落在脚底
                instance.transform.localPosition = new Vector3(
                    -bounds.center.x,
                    -bounds.min.y,
                    -bounds.center.z) * scale;

                GameObject root = new GameObject(entry.Id);
                instance.transform.SetParent(root.transform, false);
                string prefabPath = PrefabRoot + "/" + entry.Id + ".prefab";
                GameObject prefab =
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

                if (prefab == null)
                {
                    throw new InvalidOperationException(
                        "环境道具预制体保存失败：" + prefabPath);
                }

                UnityEngine.Object.DestroyImmediate(root);
                Debug.Log(
                    "[DuskCourtPropBaker] 已完成 " +
                    entry.Id + " → " + prefabPath);
            }
            finally
            {
                if (instance != null)
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
        }

        private static Bounds MeasureBounds(
            Transform root,
            MeshRenderer renderer)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
            {
                throw new InvalidOperationException(
                    "环境道具缺少网格：" + root.name);
            }

            Vector3[] vertices = filter.sharedMesh.vertices;
            // 实例尚未挂到场景根节点之外，localToWorldMatrix 即相对实例根节点的变换
            Matrix4x4 local = root.worldToLocalMatrix *
                renderer.transform.localToWorldMatrix;
            Bounds bounds = new Bounds(
                local.MultiplyPoint3x4(vertices[0]),
                Vector3.zero);

            for (int index = 1; index < vertices.Length; index++)
            {
                bounds.Encapsulate(local.MultiplyPoint3x4(vertices[index]));
            }

            return bounds;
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
