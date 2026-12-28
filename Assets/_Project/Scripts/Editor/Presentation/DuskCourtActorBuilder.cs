using NarrativeEchoes.Character;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 在保留现有交互、碰撞和数值组件的前提下，把占位模型换成提灯偶与记忆纸偶。
    /// </summary>
    internal static class DuskCourtActorBuilder
    {
        private const string PuppetRootName = "LanternPuppetVisual";
        private const string PaperRootName = "PaperPortraitVisual";

        public static void Build(Transform cameraTransform)
        {
            BuildPlayer();
            BuildPaperActor(
                "NPC_Yan",
                "Yan.png",
                1.5f,
                -1f,
                0.1f,
                24,
                cameraTransform);
            BuildPaperActor(
                "NPC_Zhuo",
                "Zhuo.png",
                1.42f,
                -1f,
                1.4f,
                25,
                cameraTransform);
            BuildPaperActor(
                "NPC_Lan",
                "Lan.png",
                1.36f,
                -1f,
                2.8f,
                23,
                cameraTransform);
            BuildPaperActor(
                "NPC_Ya",
                "Ya.png",
                1.05f,
                -1f,
                4f,
                26,
                cameraTransform);
            BuildPaperActor(
                "NPC_Plain",
                "PlainGuard.png",
                1.46f,
                -1f,
                5.1f,
                22,
                cameraTransform);
            BuildPaperActor(
                "TestNPC",
                "PlainGuard.png",
                1.62f,
                -1f,
                3.4f,
                22,
                cameraTransform);
            BuildPaperActor(
                "ManualTest_Enemy",
                "GuardianBud.png",
                1.18f,
                0f,
                1.8f,
                27,
                cameraTransform);
            BuildPaperActor(
                "Enemy_Slime (1)",
                "GuardianWarden.png",
                1.52f,
                0f,
                2.2f,
                28,
                cameraTransform);
            BuildPaperActor(
                "Enemy_Slime (2)",
                "GuardianCore.png",
                1.82f,
                0f,
                3.7f,
                29,
                cameraTransform);

            // 三处遭遇点：入口西侧（ManualTest_Enemy）、中段、北端核心前
            PlaceActor("Enemy_Slime (1)", -6.4f, 26.5f);
            PlaceActor("Enemy_Slime (2)", 3.6f, 35f);
            RemoveActor("Enemy_Slime");
        }

        private static void PlaceActor(string actorName, float x, float z)
        {
            Transform actor = Find(actorName);
            actor.position = new Vector3(x, 0f, z);
        }

        private static void RemoveActor(string actorName)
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
                    if (transforms[j].name == actorName)
                    {
                        Object.DestroyImmediate(transforms[j].gameObject);
                        return;
                    }
                }
            }
        }

        private static void BuildPlayer()
        {
            Transform player = Find("Player");
            DestroyGeneratedChild(player, PuppetRootName);
            RemoveComponents<LanternPuppetVisual>(player);
            DisableExistingRenderers(player);

            Transform visual = new GameObject(PuppetRootName).transform;
            visual.SetParent(player, false);
            visual.localPosition = new Vector3(0f, -1f, 0f);

            Transform body = new GameObject("BodyPivot").transform;
            body.SetParent(visual, false);

            Material porcelain =
                DuskCourtAssetFactory.LoadMaterial("PuppetPorcelain");
            Material ink =
                DuskCourtAssetFactory.LoadMaterial("PuppetInkCloth");
            Material moss =
                DuskCourtAssetFactory.LoadMaterial("PuppetMoss");
            Material coral =
                DuskCourtAssetFactory.LoadMaterial("PuppetCoral");
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");

            AddPart(
                body,
                "Robe",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.43f, 0f),
                new Vector3(0.31f, 0.37f, 0.27f),
                Quaternion.identity,
                moss);
            AddPart(
                body,
                "Torso",
                PrimitiveType.Capsule,
                new Vector3(0f, 0.86f, 0f),
                new Vector3(0.27f, 0.32f, 0.23f),
                Quaternion.identity,
                ink);
            AddPart(
                body,
                "Mantle",
                PrimitiveType.Sphere,
                new Vector3(0f, 0.9f, -0.13f),
                new Vector3(0.52f, 0.58f, 0.17f),
                Quaternion.identity,
                coral);
            AddPart(
                body,
                "Hood",
                PrimitiveType.Sphere,
                new Vector3(0f, 1.46f, -0.03f),
                new Vector3(0.38f, 0.38f, 0.33f),
                Quaternion.identity,
                ink);
            AddPart(
                body,
                "Face",
                PrimitiveType.Sphere,
                new Vector3(0f, 1.45f, 0.15f),
                new Vector3(0.26f, 0.29f, 0.13f),
                Quaternion.identity,
                porcelain);
            AddPart(
                body,
                "EyeLeft",
                PrimitiveType.Sphere,
                new Vector3(-0.052f, 1.47f, 0.218f),
                new Vector3(0.032f, 0.045f, 0.022f),
                Quaternion.identity,
                ink);
            AddPart(
                body,
                "EyeRight",
                PrimitiveType.Sphere,
                new Vector3(0.052f, 1.47f, 0.218f),
                new Vector3(0.032f, 0.045f, 0.022f),
                Quaternion.identity,
                ink);
            AddPart(
                body,
                "Scarf",
                PrimitiveType.Cylinder,
                new Vector3(0f, 1.2f, 0f),
                new Vector3(0.32f, 0.06f, 0.27f),
                Quaternion.identity,
                coral);
            AddPart(
                body,
                "ArmLeft",
                PrimitiveType.Capsule,
                new Vector3(-0.285f, 0.91f, 0f),
                new Vector3(0.085f, 0.26f, 0.085f),
                Quaternion.Euler(0f, 0f, 12f),
                ink);
            AddPart(
                body,
                "ArmRight",
                PrimitiveType.Capsule,
                new Vector3(0.285f, 0.91f, 0f),
                new Vector3(0.085f, 0.26f, 0.085f),
                Quaternion.Euler(0f, 0f, -12f),
                ink);
            AddPart(
                body,
                "HandLeft",
                PrimitiveType.Sphere,
                new Vector3(-0.345f, 0.7f, 0f),
                new Vector3(0.11f, 0.11f, 0.11f),
                Quaternion.identity,
                porcelain);
            AddPart(
                body,
                "HandRight",
                PrimitiveType.Sphere,
                new Vector3(0.345f, 0.7f, 0.02f),
                new Vector3(0.11f, 0.11f, 0.11f),
                Quaternion.identity,
                porcelain);
            AddPart(
                body,
                "FootLeft",
                PrimitiveType.Sphere,
                new Vector3(-0.13f, 0.1f, 0.07f),
                new Vector3(0.16f, 0.12f, 0.24f),
                Quaternion.identity,
                moss);
            AddPart(
                body,
                "FootRight",
                PrimitiveType.Sphere,
                new Vector3(0.13f, 0.1f, 0.07f),
                new Vector3(0.16f, 0.12f, 0.24f),
                Quaternion.identity,
                moss);

            Transform lantern =
                new GameObject("LanternPivot").transform;
            lantern.SetParent(body, false);
            lantern.localPosition = new Vector3(0.39f, 0.9f, 0.08f);
            AddPart(
                lantern,
                "LanternCord",
                PrimitiveType.Cylinder,
                new Vector3(0f, -0.13f, 0f),
                new Vector3(0.025f, 0.13f, 0.025f),
                Quaternion.identity,
                brass);
            AddPart(
                lantern,
                "LanternCapTop",
                PrimitiveType.Cylinder,
                new Vector3(0f, -0.29f, 0f),
                new Vector3(0.16f, 0.035f, 0.16f),
                Quaternion.identity,
                brass);
            AddPart(
                lantern,
                "LanternFlame",
                PrimitiveType.Sphere,
                new Vector3(0f, -0.44f, 0f),
                new Vector3(0.26f, 0.3f, 0.26f),
                Quaternion.identity,
                amber);
            AddPart(
                lantern,
                "LanternCapBottom",
                PrimitiveType.Cylinder,
                new Vector3(0f, -0.59f, 0f),
                new Vector3(0.16f, 0.035f, 0.16f),
                Quaternion.identity,
                brass);

            GameObject lightObject = new GameObject("LanternLight");
            lightObject.transform.SetParent(lantern, false);
            lightObject.transform.localPosition =
                new Vector3(0f, -0.44f, 0f);
            Light lanternLight = lightObject.AddComponent<Light>();
            lanternLight.type = LightType.Point;
            lanternLight.color = new Color(1f, 0.58f, 0.25f);
            lanternLight.intensity = 1.6f;
            lanternLight.range = 4.2f;
            lanternLight.shadows = LightShadows.None;

            LanternPuppetVisual component =
                player.gameObject.AddComponent<LanternPuppetVisual>();
            SerializedObject serialized = new SerializedObject(component);
            serialized.FindProperty("_bodyRoot").objectReferenceValue = body;
            serialized.FindProperty("_lanternPivot").objectReferenceValue =
                lantern;
            serialized.FindProperty("_lanternLight").objectReferenceValue =
                lanternLight;
            serialized.FindProperty("_lightIntensity").floatValue = 1.6f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildPaperActor(
            string actorName,
            string portraitFile,
            float visibleHeight,
            float baseLocalY,
            float phase,
            int sortingOrder,
            Transform cameraTransform)
        {
            Transform actor = Find(actorName);
            DestroyGeneratedChild(actor, PaperRootName);
            RemoveComponents<PaperSpiritVisual>(actor);
            DisableExistingRenderers(actor);

            float scale = visibleHeight / (4f * 0.7f);
            Transform visual = new GameObject(PaperRootName).transform;
            visual.SetParent(actor, false);
            visual.localPosition = new Vector3(
                0f,
                baseLocalY + visibleHeight * 0.5f,
                0f);
            visual.localScale = Vector3.one * scale;

            SpriteRenderer spriteRenderer =
                visual.gameObject.AddComponent<SpriteRenderer>();
            Sprite portrait =
                DuskCourtAssetFactory.LoadPortrait(portraitFile);
            spriteRenderer.sprite = portrait;
            spriteRenderer.sharedMaterial =
                DuskCourtAssetFactory.LoadPortraitMaterial(
                    portrait,
                    portraitFile);
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.color = new Color(1f, 0.94f, 0.91f, 1f);

            PaperSpiritVisual component =
                actor.gameObject.AddComponent<PaperSpiritVisual>();
            SerializedObject serialized = new SerializedObject(component);
            serialized.FindProperty("_cameraTransform").objectReferenceValue =
                cameraTransform;
            serialized.FindProperty("_visualRoot").objectReferenceValue =
                visual;
            serialized.FindProperty("_bobHeight").floatValue = 0.04f;
            serialized.FindProperty("_bobSpeed").floatValue =
                1.35f + phase * 0.08f;
            serialized.FindProperty("_phaseOffset").floatValue = phase;
            serialized.FindProperty("_breathAmount").floatValue = 0.012f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject AddPart(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Vector3 localPosition,
            Vector3 localScale,
            Quaternion localRotation,
            Material material)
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
            return part;
        }

        private static void DisableExistingRenderers(Transform root)
        {
            Renderer[] renderers =
                root.GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = false;
            }
        }

        private static void DestroyGeneratedChild(
            Transform parent,
            string childName)
        {
            Transform child = parent.Find(childName);

            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void RemoveComponents<T>(Transform root)
            where T : Component
        {
            T[] components = root.GetComponents<T>();

            for (int i = 0; i < components.Length; i++)
            {
                Object.DestroyImmediate(components[i]);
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
