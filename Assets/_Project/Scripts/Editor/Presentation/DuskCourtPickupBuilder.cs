using System;
using System.Collections.Generic;
using NarrativeEchoes.Interaction;
using NarrativeEchoes.Inventory;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 用教程里的金球与水晶零件拼装药水、古旧钥匙与加密日志的拾取物外观：
    /// 改写场景原有 7 个拾取物的表现，并补充 5 个可直接捡入背包的新拾取物。
    /// 重复执行只重建视觉件与新增根，不改动原有拾取物的物品配置与位置。
    /// </summary>
    internal static class DuskCourtPickupBuilder
    {
        private const string ModelPath =
            "Assets/_Project/Art/Models/Environment/DuskCourt/court_pickups.star3d";
        private const string HealthPotionPath =
            "Assets/_Project/Data/Items/Consumables/HealthPotion.asset";
        private const string ManaPotionPath =
            "Assets/_Project/Data/Items/Consumables/ManaPotion.asset";
        private const string AncientKeyPath =
            "Assets/_Project/Data/Items/QuestItems/AncientKey.asset";
        private const string RootName = "DuskCourtPickups";
        private const string InventoryObjectName = "InventoryManager";
        private const string InteractableLayerName = "Interactable";
        private const float PickupHeight = 0.5f;
        private const float GlowLightHeight = -0.2f;
        private const float GlowLightRange = 2.6f;
        private const float GlowLightMaxIntensity = 1.3f;
        private static readonly Color HealthGlowColor =
            new Color(1f, 0.42f, 0.34f);
        private static readonly Color ManaGlowColor =
            new Color(0.36f, 0.64f, 1f);

        // 三把古旧钥匙分别落在南庭、中庭、北庭；其余同名拾取物在重建时移除
        private const string AncientKeyItemId = "AncientKey";
        private static readonly string[] KeptKeyPickupNames =
        {
            "TestItemKey",
            "TestItemKey (1)",
            "Pickup_AncientKey_01"
        };

        private enum PickupKind
        {
            HealthPotion,
            ManaPotion,
            AncientKey,
            EncryptedLog
        }

        private sealed class Parts
        {
            public Mesh Orb;
            public Mesh Amethyst;
            public Mesh Aqua;
            public Material Gold;
            public Material AmethystCrystal;
            public Material AquaCrystal;
            public Material Coral;
            public Material Azure;
            public Material KeyGem;
            public Material LogCover;
            public Material LogPages;
        }

        /// <summary>
        /// 重建全部拾取物外观并补齐新增拾取物。
        /// </summary>
        public static void Build()
        {
            Parts parts = LoadParts();
            RemovePreviousRoot();
            PruneExtraKeyPickups();
            RebuildExistingPickups(parts);
            BuildAddedPickups(parts);
        }

        /// <summary>
        /// 只保留南庭、中庭、北庭三把钥匙，移除早期测试留在场景里的多余钥匙。
        /// </summary>
        private static void PruneExtraKeyPickups()
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = roots.Length - 1; i >= 0; i--)
            {
                ItemPickup pickup = roots[i].GetComponent<ItemPickup>();

                if (pickup == null)
                {
                    continue;
                }

                if (ReadItemId(pickup) != AncientKeyItemId)
                {
                    continue;
                }

                if (IsKeptKeyPickup(roots[i].name))
                {
                    continue;
                }

                UnityEngine.Object.DestroyImmediate(roots[i]);
            }
        }

        private static bool IsKeptKeyPickup(string pickupName)
        {
            for (int i = 0; i < KeptKeyPickupNames.Length; i++)
            {
                if (KeptKeyPickupNames[i] == pickupName)
                {
                    return true;
                }
            }

            return false;
        }

        // =====================================================
        // 一、零件加载
        // =====================================================

        private static Parts LoadParts()
        {
            GameObject model =
                AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);

            if (model == null)
            {
                throw new InvalidOperationException(
                    "缺少拾取物零件模型：" + ModelPath);
            }

            Dictionary<string, MeshRenderer> sources =
                new Dictionary<string, MeshRenderer>();
            MeshRenderer[] renderers =
                model.GetComponentsInChildren<MeshRenderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                sources[renderers[i].name] = renderers[i];
            }

            MeshRenderer orb = sources["ShrineOrb_0"];
            MeshRenderer amethyst = sources["Crystal_0_0"];
            MeshRenderer aqua = sources["Crystal_1_0"];
            Parts parts = new Parts();
            parts.Orb = orb.GetComponent<MeshFilter>().sharedMesh;
            parts.Amethyst =
                amethyst.GetComponent<MeshFilter>().sharedMesh;
            parts.Aqua = aqua.GetComponent<MeshFilter>().sharedMesh;
            parts.Gold = orb.sharedMaterial;
            parts.AmethystCrystal = amethyst.sharedMaterial;
            parts.AquaCrystal = aqua.sharedMaterial;
            parts.Coral =
                DuskCourtAssetFactory.LoadMaterial("CourtPotionCoral");
            parts.Azure =
                DuskCourtAssetFactory.LoadMaterial("CourtPotionAzure");
            parts.KeyGem =
                DuskCourtAssetFactory.LoadSharedMaterial(
                    "LocalEmissionBreath_Azure");

            if (parts.KeyGem == null)
            {
                throw new InvalidOperationException(
                    "缺少钥匙宝石材质：LocalEmissionBreath_Azure（先执行 PrepareAll 生成）");
            }

            parts.LogCover =
                DuskCourtAssetFactory.LoadMaterial("CourtLogCover");
            parts.LogPages =
                DuskCourtAssetFactory.LoadMaterial("CourtLogPages");
            return parts;
        }

        // =====================================================
        // 二、原有拾取物换外观
        // =====================================================

        private static void RebuildExistingPickups(Parts parts)
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                ItemPickup pickup = roots[i].GetComponent<ItemPickup>();

                if (pickup == null)
                {
                    continue;
                }

                PickupKind kind = KindFor(ReadItemId(pickup));
                // 根对象只保留碰撞与 ItemPickup，旧方块网格交给 Visual 子物体
                RemoveRootRendering(pickup.gameObject);
                Transform visual = EnsureVisual(pickup.transform);
                visual.localRotation = Quaternion.Euler(
                    0f,
                    YawFor(pickup.transform.position),
                    0f);
                BuildVisual(kind, visual, parts);
            }
        }

        private static string ReadItemId(ItemPickup pickup)
        {
            SerializedObject serialized = new SerializedObject(pickup);
            ItemData item = serialized.FindProperty("_itemData")
                .objectReferenceValue as ItemData;

            if (item == null)
            {
                throw new InvalidOperationException(
                    "拾取物缺少物品配置：" + pickup.name);
            }

            return item.ItemId;
        }

        private static PickupKind KindFor(string itemId)
        {
            switch (itemId)
            {
                case "HealthPotion": return PickupKind.HealthPotion;
                case "ManaPotion": return PickupKind.ManaPotion;
                case "AncientKey": return PickupKind.AncientKey;
                case "EncryptedLog": return PickupKind.EncryptedLog;
                default:
                    throw new InvalidOperationException(
                        "拾取物使用了未支持外观的物品：" + itemId);
            }
        }

        private static void RemoveRootRendering(GameObject host)
        {
            MeshRenderer renderer = host.GetComponent<MeshRenderer>();

            if (renderer != null)
            {
                UnityEngine.Object.DestroyImmediate(renderer);
            }

            MeshFilter filter = host.GetComponent<MeshFilter>();

            if (filter != null)
            {
                UnityEngine.Object.DestroyImmediate(filter);
            }
        }

        // =====================================================
        // 三、新增拾取物
        // =====================================================

        private static void BuildAddedPickups(Parts parts)
        {
            InventoryManager inventory =
                FindSceneRootComponent<InventoryManager>(
                    InventoryObjectName);
            ItemData health = LoadItem(HealthPotionPath);
            ItemData mana = LoadItem(ManaPotionPath);
            ItemData key = LoadItem(AncientKeyPath);
            int layer = LayerMask.NameToLayer(InteractableLayerName);

            if (layer < 0)
            {
                throw new InvalidOperationException(
                    "场景缺少名为 " + InteractableLayerName + " 的 Layer。");
            }

            Transform root = new GameObject(RootName).transform;
            AddPickup(
                root,
                "Pickup_HealthPotion_01",
                new Vector3(-7.45f, PickupHeight, 17.45f),
                layer,
                health,
                1,
                inventory,
                PickupKind.HealthPotion,
                parts);
            AddPickup(
                root,
                "Pickup_ManaPotion_01",
                new Vector3(7.35f, PickupHeight, 23.8f),
                layer,
                mana,
                1,
                inventory,
                PickupKind.ManaPotion,
                parts);
            AddPickup(
                root,
                "Pickup_HealthPotion_02",
                new Vector3(-2.9f, PickupHeight, 27.3f),
                layer,
                health,
                1,
                inventory,
                PickupKind.HealthPotion,
                parts);
            AddPickup(
                root,
                "Pickup_ManaPotion_02",
                new Vector3(2.5f, PickupHeight, 29.8f),
                layer,
                mana,
                1,
                inventory,
                PickupKind.ManaPotion,
                parts);
            AddPickup(
                root,
                "Pickup_AncientKey_01",
                new Vector3(-3.3f, PickupHeight, 33.7f),
                layer,
                key,
                1,
                inventory,
                PickupKind.AncientKey,
                parts);
        }

        private static void AddPickup(
            Transform parent,
            string name,
            Vector3 position,
            int layer,
            ItemData item,
            int amount,
            InventoryManager inventory,
            PickupKind kind,
            Parts parts)
        {
            GameObject target = new GameObject(name);
            target.transform.SetParent(parent, false);
            target.transform.position = position;
            target.layer = layer;

            BoxCollider collider = target.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = Vector3.one;
            collider.isTrigger = true;

            ItemPickup pickup = target.AddComponent<ItemPickup>();
            SerializedObject serialized = new SerializedObject(pickup);
            serialized.FindProperty("_itemData").objectReferenceValue = item;
            serialized.FindProperty("_amount").intValue = amount;
            serialized.FindProperty("_inventory").objectReferenceValue =
                inventory;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pickup);

            Transform visual = EnsureVisual(target.transform);
            visual.localRotation = Quaternion.Euler(
                0f,
                YawFor(position),
                0f);
            BuildVisual(kind, visual, parts);
        }

        // =====================================================
        // 四、拾取物外观
        // =====================================================

        private static Transform EnsureVisual(Transform host)
        {
            Transform visual = host.Find("Visual");

            if (visual == null)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(host, false);
            }

            // Visual 与根对象重合：根在 y = 0.5，地面位于 Visual 本地 y = -0.5，
            // 子零件全部按此基准摆位
            visual.localPosition = Vector3.zero;
            visual.localScale = Vector3.one;

            for (int i = visual.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.DestroyImmediate(
                    visual.GetChild(i).gameObject);
            }

            return visual;
        }

        private static void BuildVisual(
            PickupKind kind,
            Transform visual,
            Parts parts)
        {
            switch (kind)
            {
                case PickupKind.HealthPotion:
                    BuildPotion(
                        visual,
                        parts,
                        parts.Coral,
                        parts.Aqua,
                        parts.AquaCrystal,
                        HealthGlowColor);
                    break;
                case PickupKind.ManaPotion:
                    BuildPotion(
                        visual,
                        parts,
                        parts.Azure,
                        parts.Amethyst,
                        parts.AmethystCrystal,
                        ManaGlowColor);
                    break;
                case PickupKind.AncientKey:
                    BuildKey(visual, parts);
                    break;
                case PickupKind.EncryptedLog:
                    BuildLog(visual, parts);
                    break;
            }
        }

        private static void BuildPotion(
            Transform visual,
            Parts parts,
            Material liquid,
            Mesh stopperMesh,
            Material stopperMaterial,
            Color glowColor)
        {
            // 药液球体略沉入地面，金颈与水晶塞复刻背包里的药水图标
            AddMesh(
                visual,
                "Liquid",
                parts.Orb,
                liquid,
                new Vector3(0f, -0.2916f, 0f),
                Vector3.zero,
                new Vector3(0.88f, 0.78f, 0.88f));
            AddShape(
                visual,
                "Collar",
                PrimitiveType.Cylinder,
                parts.Gold,
                new Vector3(0f, -0.073f, 0f),
                Vector3.zero,
                new Vector3(0.17f, 0.035f, 0.17f));
            AddShape(
                visual,
                "Neck",
                PrimitiveType.Cylinder,
                parts.Gold,
                new Vector3(0f, -0.045f, 0f),
                Vector3.zero,
                new Vector3(0.11f, 0.05f, 0.11f));
            AddShape(
                visual,
                "Lip",
                PrimitiveType.Cylinder,
                parts.Gold,
                new Vector3(0f, 0.008f, 0f),
                Vector3.zero,
                new Vector3(0.16f, 0.022f, 0.16f));
            AddMesh(
                visual,
                "Stopper",
                stopperMesh,
                stopperMaterial,
                new Vector3(0f, 0.072f, 0f),
                new Vector3(0f, 35f, 0f),
                Vector3.one * 0.04f);
            BuildGlow(visual, glowColor);
        }

        private static void BuildGlow(Transform visual, Color glowColor)
        {
            GameObject host = new GameObject("GlowLight");
            host.transform.SetParent(visual, false);
            host.transform.localPosition =
                new Vector3(0f, GlowLightHeight, 0f);
            host.transform.localRotation = Quaternion.identity;
            host.transform.localScale = Vector3.one;

            Light glowLight = host.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = glowColor;
            glowLight.intensity = GlowLightMaxIntensity;
            glowLight.range = GlowLightRange;
            glowLight.shadows = LightShadows.None;

            PickupGlowPulse pulse =
                host.AddComponent<PickupGlowPulse>();
            SerializedObject serialized = new SerializedObject(pulse);
            serialized.FindProperty("_glowLight").objectReferenceValue =
                glowLight;
            // 用每个拾取物已错开的朝向生成相位，避免多瓶药水同步呼吸
            serialized.FindProperty("_phaseOffset").floatValue =
                Mathf.Repeat(
                    visual.localEulerAngles.y * 0.02f,
                    6.2831853f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pulse);
        }

        private static void BuildKey(Transform visual, Parts parts)
        {
            AddShape(
                visual,
                "Shaft",
                PrimitiveType.Cylinder,
                parts.Gold,
                new Vector3(0f, -0.25f, 0f),
                Vector3.zero,
                new Vector3(0.056f, 0.23f, 0.056f));
            AddShape(
                visual,
                "Pommel",
                PrimitiveType.Sphere,
                parts.Gold,
                new Vector3(0f, -0.465f, 0f),
                Vector3.zero,
                new Vector3(0.075f, 0.06f, 0.075f));
            AddShape(
                visual,
                "Collar",
                PrimitiveType.Cylinder,
                parts.Gold,
                new Vector3(0f, -0.24f, 0f),
                Vector3.zero,
                new Vector3(0.08f, 0.018f, 0.08f));
            AddShape(
                visual,
                "ToothA",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0.062f, -0.385f, 0f),
                Vector3.zero,
                new Vector3(0.10f, 0.045f, 0.045f));
            AddShape(
                visual,
                "ToothB",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0.05f, -0.30f, 0f),
                Vector3.zero,
                new Vector3(0.075f, 0.04f, 0.04f));
            AddMesh(
                visual,
                "Bow",
                parts.Orb,
                parts.Gold,
                new Vector3(0f, 0.075f, 0f),
                Vector3.zero,
                new Vector3(0.50f, 0.50f, 0.24f));
            // 宝石用通用呼吸发光材质，局部遮罩靠 UV 遮罩表现内部纹理，靠 Bloom 形成光晕
            AddMesh(
                visual,
                "Gem",
                parts.Orb,
                parts.KeyGem,
                new Vector3(0f, 0.075f, 0.055f),
                Vector3.zero,
                new Vector3(0.32f, 0.32f, 0.18f));
        }

        private static void BuildLog(Transform visual, Parts parts)
        {
            Transform book = new GameObject("Book").transform;
            book.SetParent(visual, false);
            book.localRotation = Quaternion.Euler(0f, 26f, 0f);

            AddShape(
                book,
                "BackCover",
                PrimitiveType.Cube,
                parts.LogCover,
                new Vector3(0f, -0.4825f, 0f),
                Vector3.zero,
                new Vector3(0.46f, 0.035f, 0.58f));
            AddShape(
                book,
                "Pages",
                PrimitiveType.Cube,
                parts.LogPages,
                new Vector3(0.02f, -0.4225f, 0f),
                Vector3.zero,
                new Vector3(0.42f, 0.085f, 0.54f));
            AddShape(
                book,
                "FrontCover",
                PrimitiveType.Cube,
                parts.LogCover,
                new Vector3(0f, -0.365f, 0f),
                Vector3.zero,
                new Vector3(0.46f, 0.03f, 0.58f));
            AddShape(
                book,
                "Spine",
                PrimitiveType.Cube,
                parts.LogCover,
                new Vector3(-0.2225f, -0.425f, 0f),
                Vector3.zero,
                new Vector3(0.055f, 0.15f, 0.58f));
            AddShape(
                book,
                "StrapFront",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0f, -0.405f, 0.17f),
                Vector3.zero,
                new Vector3(0.475f, 0.115f, 0.055f));
            AddShape(
                book,
                "StrapBack",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0f, -0.405f, -0.17f),
                Vector3.zero,
                new Vector3(0.475f, 0.115f, 0.055f));
            AddShape(
                book,
                "StudFL",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(-0.195f, -0.345f, 0.255f),
                Vector3.zero,
                new Vector3(0.06f, 0.022f, 0.06f));
            AddShape(
                book,
                "StudFR",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0.195f, -0.345f, 0.255f),
                Vector3.zero,
                new Vector3(0.06f, 0.022f, 0.06f));
            AddShape(
                book,
                "StudBL",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(-0.195f, -0.345f, -0.255f),
                Vector3.zero,
                new Vector3(0.06f, 0.022f, 0.06f));
            AddShape(
                book,
                "StudBR",
                PrimitiveType.Cube,
                parts.Gold,
                new Vector3(0.195f, -0.345f, -0.255f),
                Vector3.zero,
                new Vector3(0.06f, 0.022f, 0.06f));
            AddMesh(
                book,
                "Seal",
                parts.Orb,
                parts.Coral,
                new Vector3(0f, -0.345f, 0f),
                Vector3.zero,
                new Vector3(0.34f, 0.16f, 0.34f));
        }

        // =====================================================
        // 五、零件与工具
        // =====================================================

        private static GameObject AddMesh(
            Transform parent,
            string name,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Vector3 localEuler,
            Vector3 localScale)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(localEuler);
            part.transform.localScale = localScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        private static GameObject AddShape(
            Transform parent,
            string name,
            PrimitiveType primitiveType,
            Material material,
            Vector3 localPosition,
            Vector3 localEuler,
            Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = name;
            Collider collider = part.GetComponent<Collider>();

            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(localEuler);
            part.transform.localScale = localScale;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        private static float YawFor(Vector3 position)
        {
            return Mathf.Repeat(position.x * 53f + position.z * 31f, 360f);
        }

        private static ItemData LoadItem(string path)
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);

            if (item == null)
            {
                throw new InvalidOperationException(
                    "找不到物品配置：" + path);
            }

            return item;
        }

        private static T FindSceneRootComponent<T>(string name)
            where T : Component
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name != name)
                {
                    continue;
                }

                T component = roots[i].GetComponent<T>();

                if (component != null)
                {
                    return component;
                }
            }

            throw new InvalidOperationException(
                "场景中找不到对象：" + name);
        }

        private static void RemovePreviousRoot()
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    UnityEngine.Object.DestroyImmediate(roots[i]);
                }
            }
        }
    }
}
