using NarrativeEchoes.Character;
using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 在保留现有交互、碰撞和数值组件的前提下，把占位模型换成人形主角与生物模型。
    /// </summary>
    internal static class DuskCourtActorBuilder
    {
        private const string PuppetRootName = "LanternPuppetVisual";
        private const string PaperRootName = "PaperPortraitVisual";
        private const string LiyinVisualName = "LiyinVisual";
        private const string GuardianVisualName = "GuardianVisual";
        private const string LiyinPrefabPath =
            "Assets/_Project/Prefabs/Characters/LiyinRodin.prefab";
        private const string PlayerPrefabPath =
            "Assets/_Project/Prefabs/Characters/Player.prefab";
        private const string GuardianPrefabRoot =
            "Assets/_Project/Prefabs/Characters/Guardians/";
        private const string InteractableLayerName = "Interactable";
        private const string DefaultEnemyDisplayName = "测试敌人";

        public static void Build()
        {
            // 敌人先摆位，视觉朝向按最终位置计算
            PlaceActor("Enemy_Slime (1)", -6.4f, 26.5f);
            PlaceActor("Enemy_Slime (2)", 3.6f, 35f);
            RemoveActor("Enemy_Slime");

            BuildPlayer();
            BuildGuardianActor("NPC_Yan", "mon_mossling");
            BuildGuardianActor("NPC_Zhuo", "mon_emberkit");
            BuildGuardianActor("NPC_Lan", "mon_dewfin");
            BuildGuardianActor("NPC_Ya", "mon_vespera_baby");
            BuildGuardianActor("NPC_Plain", "mon_vespera");
            BuildGuardianActor("NPC_Gatekeeper", "mon_vespera_ult");
            BuildGuardianActor("ManualTest_Enemy", "mon_lumina_baby");
            BuildGuardianActor("Enemy_Slime (1)", "mon_lumina");
            BuildGuardianActor("Enemy_Slime (2)", "mon_lumina_ult");

            // 三处正式敌人都是战斗入口：统一挂交互组件并把碰撞体放到 Interactable 层，
            // 否则 InteractionDetector 的 OverlapSphere 只能看到其中一个。
            EnsureEnemyBattleEntry("ManualTest_Enemy");
            EnsureEnemyBattleEntry("Enemy_Slime (1)");
            EnsureEnemyBattleEntry("Enemy_Slime (2)");
        }

        /// <summary>
        /// 为敌人补齐战斗入口：Layer 设为 Interactable、挂 BattleTriggerInteractable，
        /// 并绑定场景内唯一的 BattleInputPresenter 与显示名。
        /// </summary>
        private static void EnsureEnemyBattleEntry(string actorName)
        {
            Transform actor = Find(actorName);

            int interactableLayer = LayerMask.NameToLayer(InteractableLayerName);

            if (interactableLayer < 0)
            {
                throw new System.InvalidOperationException(
                    "场景缺少 Layer：" + InteractableLayerName);
            }

            actor.gameObject.layer = interactableLayer;

            Collider[] colliders = actor.GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].gameObject.layer = interactableLayer;
            }

            BattleTriggerInteractable trigger =
                actor.GetComponent<BattleTriggerInteractable>();

            if (trigger == null)
            {
                trigger = actor.gameObject.AddComponent<BattleTriggerInteractable>();
            }

            BattleInputPresenter presenter = FindSceneBattleInputPresenter();
            SerializedObject serialized = new SerializedObject(trigger);
            SerializedProperty presenterProperty =
                serialized.FindProperty("_battlePresenter");

            if (presenterProperty == null)
            {
                throw new System.InvalidOperationException(
                    "BattleTriggerInteractable 缺少字段：_battlePresenter");
            }

            presenterProperty.objectReferenceValue = presenter;

            SerializedProperty enemyNameProperty =
                serialized.FindProperty("_enemyName");

            if (enemyNameProperty != null &&
                string.IsNullOrWhiteSpace(enemyNameProperty.stringValue))
            {
                enemyNameProperty.stringValue = DefaultEnemyDisplayName;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(trigger);
        }

        private static BattleInputPresenter FindSceneBattleInputPresenter()
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            BattleInputPresenter found = null;

            for (int i = 0; i < roots.Length; i++)
            {
                BattleInputPresenter[] presenters =
                    roots[i].GetComponentsInChildren<BattleInputPresenter>(true);

                for (int j = 0; j < presenters.Length; j++)
                {
                    if (found != null && found != presenters[j])
                    {
                        throw new System.InvalidOperationException(
                            "场景中存在多个 BattleInputPresenter，无法确定战斗入口绑定。");
                    }

                    found = presenters[j];
                }
            }

            if (found == null)
            {
                throw new System.InvalidOperationException(
                    "场景中找不到 BattleInputPresenter，无法绑定战斗入口。");
            }

            return found;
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

            // 完整 Player 预制体已接管视觉层级与组件引用：重建场景时
            // 不再拆改预制体结构，只补全场景侧相机绑定。
            if (PrefabUtility.IsPartOfPrefabInstance(player))
            {
                string sourcePath = PrefabUtility
                    .GetPrefabAssetPathOfNearestInstanceRoot(player);

                if (sourcePath != PlayerPrefabPath)
                {
                    throw new System.InvalidOperationException(
                        "Player 属于其他预制体实例，请检查：" + sourcePath);
                }

                BindSceneCameraReferences(player);
                return;
            }

            DestroyGeneratedChild(player, PuppetRootName);
            DestroyGeneratedChild(player, LiyinVisualName);
            RemoveComponents<LanternPuppetVisual>(player);
            RemoveComponents<CharacterRigVisual>(player);
            DisableExistingRenderers(player);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                LiyinPrefabPath);

            if (prefab == null)
            {
                throw new System.InvalidOperationException(
                    "缺少主角模型预制体：" + LiyinPrefabPath);
            }

            GameObject visualInstance =
                (GameObject)PrefabUtility.InstantiatePrefab(
                    prefab,
                    player);
            visualInstance.name = LiyinVisualName;
            // 胶囊底离地有 skinWidth(0.08) 的间隙，待机动画脚尖再抬高约 0.02，
            // 视觉件按实测下移 0.061，让双脚正好落在碰撞地面上。
            visualInstance.transform.localPosition =
                new Vector3(0f, -1.061f, 0f);
            visualInstance.transform.localRotation =
                Quaternion.identity;

            Animator animator =
                visualInstance.GetComponentInChildren<Animator>();
            Transform hand =
                FindDescendant(visualInstance.transform, "RightHand");

            Transform lantern =
                new GameObject("LanternPivot").transform;
            lantern.SetParent(
                hand != null ? hand : visualInstance.transform,
                false);

            if (hand != null)
            {
                lantern.position = hand.position;
                lantern.rotation = Quaternion.identity;

                // FBX 骨骼层级带有放大倍率，按目标世界尺寸反算本地缩放。
                const float lanternWorldScale = 0.9f;
                Vector3 handScale = hand.lossyScale;
                lantern.localScale = new Vector3(
                    lanternWorldScale /
                        Mathf.Max(0.0001f, Mathf.Abs(handScale.x)),
                    lanternWorldScale /
                        Mathf.Max(0.0001f, Mathf.Abs(handScale.y)),
                    lanternWorldScale /
                        Mathf.Max(0.0001f, Mathf.Abs(handScale.z)));
            }
            else
            {
                lantern.localPosition =
                    new Vector3(0.3f, 0.95f, 0.05f);
                lantern.localRotation = Quaternion.identity;
            }

            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material amber =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");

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

            CharacterRigVisual component =
                player.gameObject.AddComponent<CharacterRigVisual>();
            SerializedObject serialized = new SerializedObject(component);
            serialized.FindProperty("_animator").objectReferenceValue =
                animator;
            serialized.FindProperty("_lanternPivot").objectReferenceValue =
                lantern;
            serialized.FindProperty("_lanternLight").objectReferenceValue =
                lanternLight;
            serialized.FindProperty("_lightIntensity").floatValue = 1.6f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Transform cameraTarget = FindDescendant(player, "CameraTarget");
            if (cameraTarget != null)
            {
                // 教程把注视点放在身高的 75%：模型高约 1.72，脚底贴地后约 1.29；
                // 玩家胶囊中心在脚底上方 1.08（含 skinWidth），故本地 y = 0.21。
                cameraTarget.localPosition = new Vector3(0f, 0.21f, 0f);
                EditorUtility.SetDirty(cameraTarget);
            }
        }

        /// <summary>
        /// 为 Player 预制体实例补全场景侧相机绑定：
        /// 只补空引用，不覆盖已有设置（PlayerMovement → Main Camera，
        /// CameraFollow → Player/CameraTarget）。
        /// </summary>
        internal static void BindSceneCameraReferences(Transform player)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera == null)
            {
                throw new System.InvalidOperationException(
                    "测试场景缺少 Main Camera。");
            }

            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            if (movement == null)
            {
                throw new System.InvalidOperationException(
                    "Player 缺少 PlayerMovement 组件。");
            }

            SerializedObject serialized = new SerializedObject(movement);
            SerializedProperty cameraProperty =
                serialized.FindProperty("_cameraTransform");

            if (cameraProperty == null)
            {
                throw new System.InvalidOperationException(
                    "PlayerMovement 缺少 _cameraTransform 字段。");
            }

            if (cameraProperty.objectReferenceValue == null)
            {
                cameraProperty.objectReferenceValue = mainCamera.transform;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(
                    movement);
                EditorUtility.SetDirty(movement);
                Debug.Log(
                    "[DuskCourtActorBuilder] 已绑定 PlayerMovement._cameraTransform → Main Camera。");
            }

            CameraFollow follow = mainCamera.GetComponent<CameraFollow>();

            if (follow == null)
            {
                return;
            }

            Transform cameraTarget = player.Find("CameraTarget");

            if (cameraTarget == null)
            {
                throw new System.InvalidOperationException(
                    "Player 缺少子物体 CameraTarget。");
            }

            SerializedObject followSerialized = new SerializedObject(follow);
            SerializedProperty targetProperty =
                followSerialized.FindProperty("_target");

            if (targetProperty != null &&
                targetProperty.objectReferenceValue == null)
            {
                targetProperty.objectReferenceValue = cameraTarget;
                followSerialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(follow);
                Debug.Log(
                    "[DuskCourtActorBuilder] 已绑定 CameraFollow._target → Player/CameraTarget。");
            }
        }

        private static Transform FindDescendant(
            Transform root,
            string name)
        {
            Transform[] transforms =
                root.GetComponentsInChildren<Transform>(true);

            for (int index = 0; index < transforms.Length; index++)
            {
                if (transforms[index].name == name)
                {
                    return transforms[index];
                }
            }

            return null;
        }

        private static void BuildGuardianActor(
            string actorName,
            string guardianId)
        {
            Transform actor = Find(actorName);

            // 正式 NPC 已抽取为共享预制体：视觉子物体随预制体维护，
            // 重建场景时不再重复生成或覆盖。
            if (PrefabUtility.IsPartOfPrefabInstance(actor))
            {
                return;
            }

            DestroyGeneratedChild(actor, PaperRootName);
            DestroyGeneratedChild(actor, GuardianVisualName);
            RemoveComponents<PaperSpiritVisual>(actor);
            DisableExistingRenderers(actor);

            string prefabPath =
                GuardianPrefabRoot + guardianId + ".prefab";
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            if (prefab == null)
            {
                throw new System.InvalidOperationException(
                    "缺少守护者预制体：" + prefabPath);
            }

            GameObject visualInstance =
                (GameObject)PrefabUtility.InstantiatePrefab(
                    prefab,
                    actor);
            visualInstance.name = GuardianVisualName;
            visualInstance.transform.localPosition =
                new Vector3(0f, -actor.position.y, 0f);

            // 只旋转视觉子物体朝向玩家出生点，NPC 根节点保持原样。
            Vector3 toSpawn =
                new Vector3(0f, actor.position.y, 0f) -
                actor.position;
            toSpawn.y = 0f;
            visualInstance.transform.localRotation =
                toSpawn.sqrMagnitude > 0.0001f
                    ? Quaternion.LookRotation(toSpawn.normalized)
                    : Quaternion.identity;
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
