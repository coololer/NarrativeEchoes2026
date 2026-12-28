using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把测试长廊改造成低饱和的暮色回声庭，所有新增陈设都不带碰撞体。
    /// </summary>
    internal static class DuskCourtEnvironmentBuilder
    {
        private const string VisualRootName = "EchoCourtVisuals";
        private const string EchoTreePrefabPath =
            "Assets/_Project/Prefabs/Environment/DuskCourt/prop_sacred_tree.prefab";
        private const string BotanyMeshPath =
            "Assets/_Project/Art/Models/Environment/DuskCourt/Generated/CourtBotany.asset";
        private const string CanopyMeshPath =
            "Assets/_Project/Art/Models/Environment/DuskCourt/Generated/CourtCanopy.asset";
        private const string GroundPropsModelPath =
            "Assets/_Project/Art/Models/Environment/DuskCourt/court_ground_props.star3d";

        // 神圣树预制体按 11.2 米原始高度烘焙，庭院里压到约 7.6 米以保留落日光环
        private const float EchoTreeScale = 0.68f;

        public static void Build(Camera stageCamera)
        {
            RemovePreviousRoot();
            RecolorGameplayObjects();
            ConfigureLighting(stageCamera);

            Transform root = new GameObject(VisualRootName).transform;
            BuildArcade(root);
            BuildPlazas(root);
            BuildGroundDressing(root);
            BuildEchoTree(root);
            BuildBotany(root);
            BuildMotes(root);
        }

        private static void RecolorGameplayObjects()
        {
            Material ground =
                DuskCourtAssetFactory.LoadMaterial("CourtGround");
            Material stone =
                DuskCourtAssetFactory.LoadMaterial("CourtStone");

            AssignMaterial("Ground", ground);
            AssignMaterial("Ground (1)", ground);
            // 拾取物外观由 DuskCourtPickupBuilder 统一重建，这里不再给旧方块上材质

            // 占位墙可能已在场景中被手动移除，存在时才压材质并关闭渲染
            Transform wallTransform = TryFind("Wall");

            if (wallTransform != null)
            {
                Renderer wall = wallTransform.GetComponent<Renderer>();

                if (wall != null)
                {
                    wall.sharedMaterial = stone;
                    wall.enabled = false;
                }
            }

            // 两块地面原本重叠 1.44 米；铺贴图后重叠带会闪面，改为在 z = 15 处首尾相接
            Transform northGround = Find("Ground (1)");
            northGround.position = new Vector3(
                northGround.position.x,
                northGround.position.y,
                30f);
        }

        /// <summary>
        /// 复用教程地面陈设：中央踏石小径、两侧巨石与蘑菇簇，全部无碰撞体。
        /// </summary>
        private static void BuildGroundDressing(Transform root)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(
                GroundPropsModelPath);

            if (model == null)
            {
                throw new System.InvalidOperationException(
                    "缺少地面陈设模型：" + GroundPropsModelPath);
            }

            Dictionary<string, MeshRenderer> sources =
                new Dictionary<string, MeshRenderer>();
            MeshRenderer[] renderers =
                model.GetComponentsInChildren<MeshRenderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                sources[renderers[i].name] = renderers[i];
            }

            BuildFlagstonePath(root, sources);
            BuildCourtRocks(root, sources);
            BuildFairyMushrooms(root, sources);
        }

        private static void BuildFlagstonePath(
            Transform root,
            Dictionary<string, MeshRenderer> sources)
        {
            int[] order =
            {
                1, 3, 7, 9, 2, 18, 11, 15, 4, 33,
                23, 48, 17, 57, 25, 36, 44, 54, 41, 42
            };
            Transform path = new GameObject("FlagstonePath").transform;
            path.SetParent(root, false);

            for (int i = 0; i < order.Length; i++)
            {
                float z = 2.5f + i * 1.7f;
                float phase = (z - 2.2f) * 0.22f;
                float x = Mathf.Sin(phase) * 1.5f;
                float slope = 0.33f * Mathf.Cos(phase);
                float yaw = Mathf.Atan2(slope, 1f) * Mathf.Rad2Deg +
                    (Variance(i * 5 + 11) - 0.5f) * 24f;
                float scale = 0.98f + Variance(i * 7 + 3) * 0.08f;
                AddGroundProp(
                    path,
                    "PathStone_" + i.ToString("00"),
                    sources["Flagstone_" + order[i]],
                    x,
                    z,
                    yaw,
                    scale,
                    -0.018f);
            }
        }

        private static void BuildCourtRocks(
            Transform root,
            Dictionary<string, MeshRenderer> sources)
        {
            Transform rocks = new GameObject("CourtBoulders").transform;
            rocks.SetParent(root, false);
            AddRock(rocks, "CourtBoulder_00", sources["Boulder_4"], -12.2f, 3.2f, 25f, 1.15f);
            AddRock(rocks, "CourtBoulder_01", sources["Boulder_9"], 11.9f, 1.6f, 60f, 1f);
            AddRock(rocks, "CourtBoulder_02", sources["Boulder_0"], 12.5f, 5.9f, 70f, 1.15f);
            AddRock(rocks, "CourtBoulder_03", sources["Boulder_7"], -13f, 8.6f, 170f, 0.92f);
            AddRock(rocks, "CourtBoulder_04", sources["Boulder_5"], 12.3f, 11.8f, 35f, 1.05f);
            AddRock(rocks, "CourtBoulder_05", sources["Boulder_10"], 13f, 17.5f, 120f, 0.95f);
            AddRock(rocks, "CourtBoulder_06", sources["Boulder_1"], -12.6f, 20.1f, 200f, 1.1f);
            AddRock(rocks, "CourtBoulder_07", sources["Boulder_8"], -12.9f, 25.6f, 60f, 1f);
            AddRock(rocks, "CourtBoulder_08", sources["Boulder_13"], 13.1f, 27.6f, 240f, 0.88f);
            AddRock(rocks, "CourtBoulder_09", sources["Boulder_14"], -12.5f, 32.4f, 100f, 0.88f);
            AddRock(rocks, "CourtBoulder_10", sources["Boulder_17"], 12.6f, 34.2f, 10f, 1.05f);
            AddRock(rocks, "CourtBoulder_11", sources["Boulder_21"], -12.1f, 36.8f, 300f, 0.82f);
        }

        private static void BuildFairyMushrooms(
            Transform root,
            Dictionary<string, MeshRenderer> sources)
        {
            Transform mushrooms = new GameObject("FairyMushrooms").transform;
            mushrooms.SetParent(root, false);
            MeshRenderer mushroom = sources["MushroomCluster_0"];
            AddGroundProp(mushrooms, "FairyMushroom_00", mushroom, 10.85f, 3.9f, 15f, 0.62f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_01", mushroom, -11.05f, 6.7f, 140f, 0.56f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_02", mushroom, 10.9f, 14.3f, 250f, 0.7f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_03", mushroom, -10.95f, 16.9f, 75f, 0.5f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_04", mushroom, 11.1f, 22.5f, 320f, 0.58f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_05", mushroom, -11f, 23.9f, 190f, 0.64f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_06", mushroom, 10.9f, 29.7f, 40f, 0.54f, -0.05f);
            AddGroundProp(mushrooms, "FairyMushroom_07", mushroom, -10.85f, 30.3f, 230f, 0.6f, -0.05f);
        }

        private static void AddRock(
            Transform parent,
            string name,
            MeshRenderer source,
            float x,
            float z,
            float yaw,
            float scale)
        {
            float height = source.GetComponent<MeshFilter>()
                .sharedMesh.bounds.size.y * scale;
            // 让岩石底部约 20% 埋入地面，避免看起来像摆在平面上的整块球体
            AddGroundProp(
                parent,
                name,
                source,
                x,
                z,
                yaw,
                scale,
                -height * 0.2f);
        }

        private static void AddGroundProp(
            Transform parent,
            string name,
            MeshRenderer source,
            float x,
            float z,
            float yaw,
            float scale,
            float bottomY)
        {
            Mesh mesh = source.GetComponent<MeshFilter>().sharedMesh;
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            item.transform.localScale = Vector3.one * scale;
            item.transform.localPosition = new Vector3(
                x,
                bottomY - mesh.bounds.min.y * scale,
                z);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.AddComponent<MeshRenderer>().sharedMaterials =
                source.sharedMaterials;
        }

        private static float Variance(int seed)
        {
            float value =
                Mathf.Sin(seed * 12.9898f + 78.233f) * 43758.5453f;
            return value - Mathf.Floor(value);
        }

        private static void ConfigureLighting(Camera stageCamera)
        {
            Light sun = Find("Directional Light").GetComponent<Light>();

            if (sun != null)
            {
                // 逆光：光源从北端斜照回南侧，与远景落日同向
                sun.transform.rotation = Quaternion.Euler(18f, 196f, 0f);
                sun.color = new Color(1f, 0.74f, 0.56f);
                sun.intensity = 1.05f;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight =
                new Color(0.2f, 0.24f, 0.29f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.055f, 0.085f, 0.11f);
            RenderSettings.fogDensity = 0.0118f;

            if (stageCamera != null)
            {
                stageCamera.clearFlags = CameraClearFlags.SolidColor;
                stageCamera.backgroundColor =
                    new Color(0.035f, 0.055f, 0.075f);
            }
        }

        private static void BuildArcade(Transform root)
        {
            Material stone =
                DuskCourtAssetFactory.LoadMaterial("CourtStone");
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");
            float[] positions = { 2.5f, 9.5f, 16.5f, 23.5f, 30.5f };

            for (int i = 0; i < positions.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    string prefix = side < 0 ? "West" : "East";
                    Transform bay = new GameObject(
                        prefix + "Bay_" + i.ToString("00")).transform;
                    bay.SetParent(root, false);
                    bay.localPosition = new Vector3(
                        side * 8.4f,
                        0f,
                        positions[i]);
                    AddShape(
                        bay,
                        "Foot",
                        PrimitiveType.Cube,
                        new Vector3(0f, 0.16f, 0f),
                        new Vector3(1.15f, 0.32f, 1.15f),
                        Quaternion.identity,
                        stone);
                    AddShape(
                        bay,
                        "Shaft",
                        PrimitiveType.Cylinder,
                        new Vector3(0f, 1.72f, 0f),
                        new Vector3(0.54f, 1.56f, 0.54f),
                        Quaternion.identity,
                        stone);
                    AddShape(
                        bay,
                        "Capital",
                        PrimitiveType.Cube,
                        new Vector3(0f, 3.38f, 0f),
                        new Vector3(1f, 0.24f, 1f),
                        Quaternion.identity,
                        stone);
                    AddShape(
                        bay,
                        "LampSeat",
                        PrimitiveType.Cylinder,
                        new Vector3(0f, 3.62f, 0f),
                        new Vector3(0.42f, 0.06f, 0.42f),
                        Quaternion.identity,
                        brass);
                    AddShape(
                        bay,
                        "Lamp",
                        PrimitiveType.Sphere,
                        new Vector3(0f, 3.86f, 0f),
                        new Vector3(0.31f, 0.31f, 0.31f),
                        Quaternion.identity,
                        amber,
                        true);

                    if (i == 0 || i == 2 || i == 4)
                    {
                        GameObject lightObject =
                            new GameObject("BayLight");
                        lightObject.transform.SetParent(bay, false);
                        lightObject.transform.localPosition =
                            new Vector3(
                                -side * 0.45f,
                                3.75f,
                                -0.1f);
                        Light light = lightObject.AddComponent<Light>();
                        light.type = LightType.Point;
                        light.color = new Color(1f, 0.58f, 0.3f);
                        light.intensity = 0.78f;
                        light.range = 7.5f;
                        light.shadows = LightShadows.None;
                    }
                }
            }
        }

        private static void BuildPlazas(Transform root)
        {
            Material stone =
                DuskCourtAssetFactory.LoadMaterial("CourtStone");
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Vector3[] positions =
            {
                new Vector3(-3f, 0f, 4.5f),
                new Vector3(3f, 0f, 4.5f),
                new Vector3(-6f, 0f, 9f),
                new Vector3(6f, 0f, 9f),
                new Vector3(5f, 0f, -1f),
                new Vector3(-10.87f, 0f, 11.46f),
                new Vector3(-6.4f, 0f, 26.5f),
                new Vector3(3.6f, 0f, 35f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                Transform plaza = new GameObject(
                    "MemoryDais_" + i.ToString("00")).transform;
                plaza.SetParent(root, false);
                plaza.localPosition = positions[i];
                AddShape(
                    plaza,
                    "Stone",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 0.035f, 0f),
                    new Vector3(0.82f, 0.035f, 0.82f),
                    Quaternion.identity,
                    stone);
                AddShape(
                    plaza,
                    "Rim",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 0.078f, 0f),
                    new Vector3(0.68f, 0.018f, 0.68f),
                    Quaternion.identity,
                    brass,
                    true);
            }
        }

        private static void BuildEchoTree(Transform root)
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(EchoTreePrefabPath);

            if (prefab == null)
            {
                throw new System.InvalidOperationException(
                    "缺少回声树预制体：" + EchoTreePrefabPath);
            }

            Transform tree = new GameObject("EchoTree").transform;
            tree.SetParent(root, false);
            tree.localPosition = new Vector3(0f, 0f, 37f);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab,
                tree);
            model.name = "SacredTree";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one * EchoTreeScale;
        }

        private static void BuildBotany(Transform root)
        {
            AddFoliage(
                root,
                "Botany",
                BotanyMeshPath,
                DuskCourtAssetFactory.LoadMaterial("CourtBotanyCutout"));
            AddFoliage(
                root,
                "Canopy",
                CanopyMeshPath,
                DuskCourtAssetFactory.LoadMaterial("CourtCanopyCutout"));
        }

        private static void AddFoliage(
            Transform root,
            string name,
            string meshPath,
            Material material)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);

            if (mesh == null)
            {
                throw new System.InvalidOperationException(
                    "缺少植被网格：" + meshPath);
            }

            GameObject item = new GameObject(name);
            item.transform.SetParent(root, false);
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }

        private static void BuildMotes(Transform root)
        {
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");
            Vector3[] positions =
            {
                new Vector3(-4.8f, 1.6f, 3f),
                new Vector3(4.5f, 2.2f, 6f),
                new Vector3(-6.2f, 2.7f, 11f),
                new Vector3(6.6f, 1.8f, 15f),
                new Vector3(-5.3f, 2.3f, 20f),
                new Vector3(5.7f, 2.8f, 24f),
                new Vector3(-5.6f, 1.9f, 29f),
                new Vector3(5.4f, 2.5f, 32f)
            };

            for (int i = 0; i < positions.Length; i++)
            {
                float size = i % 2 == 0 ? 0.09f : 0.12f;
                AddShape(
                    root,
                    "MemoryMote_" + i,
                    PrimitiveType.Sphere,
                    positions[i],
                    Vector3.one * size,
                    Quaternion.identity,
                    amber,
                    true);
            }
        }

        private static GameObject AddShape(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material,
            bool noShadow = false)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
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

        private static void AssignMaterial(
            string objectName,
            Material material)
        {
            Renderer renderer = Find(objectName).GetComponent<Renderer>();

            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void RemovePreviousRoot()
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == VisualRootName)
                {
                    Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static Transform Find(string name)
        {
            Transform found = TryFind(name);

            if (found == null)
            {
                throw new System.InvalidOperationException(
                    "场景中找不到对象：" + name);
            }

            return found;
        }

        private static Transform TryFind(string name)
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms =
                    roots[i].GetComponentsInChildren<Transform>(true);

                for (int j = 0; j < transforms.Length; j++)
                {
                    if (transforms[j].name == name)
                    {
                        return transforms[j];
                    }
                }
            }

            return null;
        }
    }
}
