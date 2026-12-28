using NarrativeEchoes.Character;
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

        public static void Build(
            Camera stageCamera,
            Transform gameplayCamera)
        {
            RemovePreviousRoot();
            RecolorGameplayObjects();
            ConfigureLighting(stageCamera);

            Transform root = new GameObject(VisualRootName).transform;
            BuildArcade(root);
            BuildPlazas(root);
            BuildEchoTree(root);
            BuildBotany(root, gameplayCamera);
            BuildMotes(root);
        }

        private static void RecolorGameplayObjects()
        {
            Material ground =
                DuskCourtAssetFactory.LoadMaterial("CourtGround");
            Material stone =
                DuskCourtAssetFactory.LoadMaterial("CourtStone");
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material coral =
                DuskCourtAssetFactory.LoadMaterial("CourtCanopyRose");

            AssignMaterial("Ground", ground);
            AssignMaterial("Ground (1)", ground);
            AssignMaterial("Wall", stone);
            AssignMaterial("TestItemKey", brass);
            AssignMaterial("TestItemKey (1)", brass);
            AssignMaterial("TestItemKey (2)", brass);
            AssignMaterial("TestItemKey (3)", brass);
            AssignMaterial("TestItemEncryptedLog", coral);

            Renderer wall = Find("Wall").GetComponent<Renderer>();

            if (wall != null)
            {
                wall.enabled = false;
            }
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
            Material bark =
                DuskCourtAssetFactory.LoadMaterial("CourtTreeBark");
            Material sage =
                DuskCourtAssetFactory.LoadMaterial("CourtCanopySage");
            Material rose =
                DuskCourtAssetFactory.LoadMaterial("CourtCanopyRose");
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");
            Transform tree = new GameObject("EchoTree").transform;
            tree.SetParent(root, false);
            tree.localPosition = new Vector3(0f, 0f, 37f);
            AddShape(
                tree,
                "Trunk",
                PrimitiveType.Cylinder,
                new Vector3(0f, 2.55f, 0f),
                new Vector3(1.18f, 2.55f, 1.18f),
                Quaternion.identity,
                bark);
            AddShape(
                tree,
                "BranchWest",
                PrimitiveType.Cylinder,
                new Vector3(-1.35f, 4.25f, 0f),
                new Vector3(0.42f, 1.65f, 0.42f),
                Quaternion.Euler(0f, 0f, -48f),
                bark);
            AddShape(
                tree,
                "BranchEast",
                PrimitiveType.Cylinder,
                new Vector3(1.35f, 4.35f, 0f),
                new Vector3(0.42f, 1.65f, 0.42f),
                Quaternion.Euler(0f, 0f, 48f),
                bark);

            Vector3[] crowns =
            {
                new Vector3(0f, 6.45f, 0f),
                new Vector3(-2.2f, 5.7f, 0.05f),
                new Vector3(2.2f, 5.8f, 0.05f),
                new Vector3(-0.8f, 5.15f, -0.1f),
                new Vector3(1f, 5.25f, 0.1f)
            };
            Vector3[] crownScales =
            {
                new Vector3(3.7f, 2.15f, 2.5f),
                new Vector3(2.65f, 1.7f, 2f),
                new Vector3(2.75f, 1.8f, 2f),
                new Vector3(2.2f, 1.4f, 1.8f),
                new Vector3(2.2f, 1.45f, 1.8f)
            };

            for (int i = 0; i < crowns.Length; i++)
            {
                AddShape(
                    tree,
                    "Crown_" + i,
                    PrimitiveType.Sphere,
                    crowns[i],
                    crownScales[i],
                    Quaternion.identity,
                    i % 2 == 0 ? rose : sage);
            }

            Vector3[] fruitPositions =
            {
                new Vector3(-2.2f, 4.6f, -0.5f),
                new Vector3(-0.6f, 4.95f, -0.5f),
                new Vector3(1.35f, 4.7f, -0.45f)
            };

            for (int i = 0; i < fruitPositions.Length; i++)
            {
                AddShape(
                    tree,
                    "MemoryFruit_" + i,
                    PrimitiveType.Sphere,
                    fruitPositions[i],
                    new Vector3(0.24f, 0.24f, 0.24f),
                    Quaternion.identity,
                    amber,
                    true);
            }
        }

        private static void BuildBotany(
            Transform root,
            Transform gameplayCamera)
        {
            Sprite[] botany =
                DuskCourtAssetFactory.LoadBotanySprites();
            Sprite[] canopy =
                DuskCourtAssetFactory.LoadCanopySprites();
            float[] positions =
            {
                1f, 4f, 7f, 10f, 13f, 16f, 19f, 22f, 25f, 28f, 31f
            };

            for (int i = 0; i < positions.Length; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int index = Mathf.Abs(i * 3 + (side > 0 ? 5 : 0)) %
                        botany.Length;
                    float x = side * (9.45f + i % 3 * 0.42f);
                    float scale = 0.62f + (i + (side > 0 ? 2 : 0)) % 4 *
                        0.11f;
                    AddPaperSprite(
                        root,
                        "Botany_" + i + "_" + side,
                        botany[index],
                        new Vector3(x, 0.02f, positions[i]),
                        Vector3.one * scale,
                        new Color(0.7f, 0.75f, 0.69f, 0.94f),
                        5,
                        gameplayCamera,
                        0.018f,
                        1.15f,
                        i * 0.7f,
                        0.01f);
                }
            }

            Vector3[] canopyPositions =
            {
                new Vector3(-6.9f, 4f, 4f),
                new Vector3(6.9f, 4.15f, 8f),
                new Vector3(-6.8f, 4.2f, 17f),
                new Vector3(6.8f, 4.05f, 21f),
                new Vector3(-6.9f, 4.25f, 29f),
                new Vector3(6.9f, 4.1f, 33f)
            };
            Color[] canopyColors =
            {
                new Color(0.67f, 0.53f, 0.58f, 0.82f),
                new Color(0.64f, 0.6f, 0.69f, 0.78f),
                new Color(0.63f, 0.7f, 0.62f, 0.8f)
            };
            float[] canopyScales = { 1.65f, 1.8f, 1.72f, 1.9f, 1.78f, 1.62f };

            for (int i = 0; i < canopyPositions.Length; i++)
            {
                AddPaperSprite(
                    root,
                    "Canopy_" + i,
                    canopy[i % canopy.Length],
                    canopyPositions[i],
                    Vector3.one * canopyScales[i],
                    canopyColors[i % canopyColors.Length],
                    4,
                    gameplayCamera,
                    0.035f,
                    0.95f,
                    i * 0.9f,
                    0.01f);
            }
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

        private static void AddPaperSprite(
            Transform parent,
            string name,
            Sprite sprite,
            Vector3 position,
            Vector3 scale,
            Color color,
            int sortingOrder,
            Transform cameraTransform,
            float bobHeight,
            float bobSpeed,
            float phase,
            float breathAmount)
        {
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.transform.localScale = scale;
            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial =
                DuskCourtAssetFactory.LoadMaterial("PaperBackdrop");
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            PaperSpiritVisual motion =
                item.AddComponent<PaperSpiritVisual>();
            SerializedObject serialized = new SerializedObject(motion);
            serialized.FindProperty("_cameraTransform").objectReferenceValue =
                cameraTransform;
            serialized.FindProperty("_visualRoot").objectReferenceValue =
                item.transform;
            serialized.FindProperty("_bobHeight").floatValue = bobHeight;
            serialized.FindProperty("_bobSpeed").floatValue = bobSpeed;
            serialized.FindProperty("_phaseOffset").floatValue = phase;
            serialized.FindProperty("_breathAmount").floatValue =
                breathAmount;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

            throw new System.InvalidOperationException(
                "场景中找不到对象：" + name);
        }
    }
}
