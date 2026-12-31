using System;
using NarrativeEchoes.Character;
using NarrativeEchoes.DebugTools;
using NarrativeEchoes.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把 TestPlayground 中组装完整的 Player 根对象抽取为可复用预制体 Player.prefab，
    /// 并就地转为预制体实例：外部场景引用（Main Camera）与沙盒调试组件
    /// 只留在场景实例上，预制体资产本身不夹带场景对象引用。
    /// </summary>
    public static class PlayerPrefabExtractor
    {
        public const string PrefabPath =
            "Assets/_Project/Prefabs/Characters/Player.prefab";

        private const string PrefabFolder =
            "Assets/_Project/Prefabs/Characters";
        private const string ScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";
        private const string PlayerRootName = "Player";
        private const string CameraTargetName = "CameraTarget";
        private const string LiyinVisualName = "LiyinVisual";
        private const string LiyinPrefabPath =
            "Assets/_Project/Prefabs/Characters/LiyinRodin.prefab";

        [MenuItem("NarrativeEchoes/Presentation/Extract Player Prefab")]
        public static void ExtractFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Extract();
        }

        /// <summary>
        /// 批处理入口：
        /// -executeMethod NarrativeEchoes.Editor.Presentation.PlayerPrefabExtractor.Extract
        /// </summary>
        public static void Extract()
        {
            Scene scene = SceneManager.GetActiveScene();

            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    OpenSceneMode.Single);
            }

            GameObject player = FindRoot(scene, PlayerRootName);

            if (player == null)
            {
                throw new InvalidOperationException(
                    "场景中找不到 Player 根对象：" + ScenePath);
            }

            if (player.transform.parent != null)
            {
                throw new InvalidOperationException(
                    "Player 必须是场景根对象。");
            }

            if (PrefabUtility.IsPartOfPrefabInstance(player))
            {
                string sourcePath = PrefabUtility
                    .GetPrefabAssetPathOfNearestInstanceRoot(player);

                if (sourcePath != PrefabPath)
                {
                    throw new InvalidOperationException(
                        "Player 属于其他预制体实例（" + sourcePath +
                        "），请检查后再抽取。");
                }

                // 已是目标实例：不再重复抽取，只补全场景侧相机绑定。
                DuskCourtActorBuilder.BindSceneCameraReferences(
                    player.transform);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log(
                    "[PlayerPrefabExtractor] Player 已是目标预制体实例，跳过抽取。");
                return;
            }

            // 先整体校验，任何必要组件或引用缺失都直接抛错，
            // 不进入保存流程，避免留下半成品预制体。
            Transform cameraTransform = ValidateSource(player);

            CharacterStatsTestInput testInput =
                player.GetComponent<CharacterStatsTestInput>();
            bool testInputEnabled = testInput == null || testInput.enabled;

            EnsureFolder(PrefabFolder);
            ExtractPlayer(scene, player, cameraTransform, testInputEnabled);
        }

        private static Transform ValidateSource(GameObject player)
        {
            if (player.GetComponent<CharacterController>() == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 CharacterController。");
            }

            if (player.GetComponent<CapsuleCollider>() == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 CapsuleCollider。");
            }

            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            if (movement == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 PlayerMovement。");
            }

            if (player.GetComponent<InteractionDetector>() == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 InteractionDetector。");
            }

            if (player.GetComponent<CharacterStatsController>() == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 CharacterStatsController。");
            }

            CharacterRigVisual rig =
                player.GetComponent<CharacterRigVisual>();

            if (rig == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少 CharacterRigVisual。");
            }

            if (player.transform.Find(CameraTargetName) == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少子物体 " + CameraTargetName + "。");
            }

            Transform visual = player.transform.Find(LiyinVisualName);

            if (visual == null)
            {
                throw new InvalidOperationException(
                    "Player 缺少子物体 " + LiyinVisualName + "。");
            }

            if (!PrefabUtility.IsPartOfPrefabInstance(visual.gameObject) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                    visual.gameObject) != LiyinPrefabPath)
            {
                throw new InvalidOperationException(
                    "Player/" + LiyinVisualName + " 必须是 " +
                    LiyinPrefabPath + " 的嵌套预制体实例。");
            }

            SerializedObject rigSerialized = new SerializedObject(rig);
            Animator animator = RequireProperty(
                    rigSerialized, "_animator", "CharacterRigVisual")
                .objectReferenceValue as Animator;
            Transform lanternPivot = RequireProperty(
                    rigSerialized, "_lanternPivot", "CharacterRigVisual")
                .objectReferenceValue as Transform;
            Light lanternLight = RequireProperty(
                    rigSerialized, "_lanternLight", "CharacterRigVisual")
                .objectReferenceValue as Light;

            if (animator == null ||
                !animator.transform.IsChildOf(player.transform))
            {
                throw new InvalidOperationException(
                    "CharacterRigVisual._animator 未绑定到 Player 内部的 Animator。");
            }

            if (lanternPivot == null ||
                !lanternPivot.IsChildOf(player.transform))
            {
                throw new InvalidOperationException(
                    "CharacterRigVisual._lanternPivot 未绑定到 Player 内部的 LanternPivot。");
            }

            if (lanternLight == null ||
                !lanternLight.transform.IsChildOf(player.transform))
            {
                throw new InvalidOperationException(
                    "CharacterRigVisual._lanternLight 未绑定到 Player 内部的 LanternLight。");
            }

            SerializedObject movementSerialized =
                new SerializedObject(movement);
            Transform cameraTransform = RequireProperty(
                    movementSerialized, "_cameraTransform", "PlayerMovement")
                .objectReferenceValue as Transform;

            if (cameraTransform == null)
            {
                throw new InvalidOperationException(
                    "PlayerMovement._cameraTransform 未指向 Main Camera。");
            }

            if (cameraTransform.IsChildOf(player.transform))
            {
                throw new InvalidOperationException(
                    "PlayerMovement._cameraTransform 不应指向 Player 内部对象。");
            }

            Camera mainCamera = Camera.main;

            if (mainCamera == null)
            {
                throw new InvalidOperationException(
                    "测试场景缺少 Main Camera（启用且 Tag 为 MainCamera 的相机）。");
            }

            if (cameraTransform != mainCamera.transform)
            {
                throw new InvalidOperationException(
                    "PlayerMovement._cameraTransform 未指向 Main Camera。");
            }

            CameraFollow follow = mainCamera.GetComponent<CameraFollow>();

            if (follow == null)
            {
                throw new InvalidOperationException(
                    "Main Camera 缺少 CameraFollow 组件。");
            }

            Transform followTarget = RequireProperty(
                    new SerializedObject(follow), "_target", "CameraFollow")
                .objectReferenceValue as Transform;

            if (followTarget != player.transform.Find(CameraTargetName))
            {
                throw new InvalidOperationException(
                    "CameraFollow._target 必须指向 Player/" +
                    CameraTargetName + "。");
            }

            return cameraTransform;
        }

        private static void ExtractPlayer(
            Scene scene,
            GameObject player,
            Transform cameraTransform,
            bool testInputEnabled)
        {
            Vector3 position = player.transform.position;
            Quaternion rotation = player.transform.rotation;
            Vector3 localScale = player.transform.localScale;

            try
            {
                // 1. 清空场景引用，防止预制体资产引用场景里的 Main Camera。
                SerializedObject movementSerialized =
                    new SerializedObject(player.GetComponent<PlayerMovement>());
                SerializedProperty cameraProperty = RequireProperty(
                    movementSerialized,
                    "_cameraTransform",
                    "PlayerMovement");
                cameraProperty.objectReferenceValue = null;
                movementSerialized.ApplyModifiedPropertiesWithoutUndo();

                // 2. 移除仅属于沙盒的调试输入组件，稍后在场景实例上补回。
                CharacterStatsTestInput testInput =
                    player.GetComponent<CharacterStatsTestInput>();

                if (testInput != null)
                {
                    UnityEngine.Object.DestroyImmediate(testInput);
                }

                // 3. 预制体根节点归零，场景摆放位置作为实例覆盖保存。
                player.transform.position = Vector3.zero;
                player.transform.rotation = Quaternion.identity;

                // 4. 保存并连接预制体。
                GameObject prefab =
                    PrefabUtility.SaveAsPrefabAssetAndConnect(
                        player,
                        PrefabPath,
                        InteractionMode.AutomatedAction);

                if (prefab == null)
                {
                    throw new InvalidOperationException(
                        "Player 预制体保存失败：" + PrefabPath);
                }

                // 5. 恢复场景摆放位置。
                player.transform.position = position;
                player.transform.rotation = rotation;
                player.transform.localScale = localScale;

                // 6. 在场景实例上恢复 Main Camera 引用，并记录为实例覆盖。
                PlayerMovement instanceMovement =
                    player.GetComponent<PlayerMovement>();
                SerializedObject instanceMovementSerialized =
                    new SerializedObject(instanceMovement);
                RequireProperty(
                        instanceMovementSerialized,
                        "_cameraTransform",
                        "PlayerMovement")
                    .objectReferenceValue = cameraTransform;
                instanceMovementSerialized
                    .ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(
                    instanceMovement);

                // 7. 在场景实例上补回调试输入组件并恢复属性引用。
                CharacterStatsTestInput restoredInput =
                    player.AddComponent<CharacterStatsTestInput>();
                restoredInput.enabled = testInputEnabled;
                SerializedObject restoredSerialized =
                    new SerializedObject(restoredInput);
                RequireProperty(
                        restoredSerialized,
                        "_statsController",
                        "CharacterStatsTestInput")
                    .objectReferenceValue =
                        player.GetComponent<CharacterStatsController>();
                restoredSerialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(
                    restoredInput);

                // 8. 校验后置条件：预制体不夹带场景引用，场景实例绑定完整。
                ValidatePrefabAsset();
                ValidateSceneInstance(player, cameraTransform);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(
                    "[PlayerPrefabExtractor] 已抽取预制体：Player.prefab（位置 " +
                    position + "）。");
            }
            catch
            {
                RecoverOnFailure(
                    player,
                    cameraTransform,
                    position,
                    rotation,
                    localScale,
                    testInputEnabled);
                throw;
            }
        }

        private static void ValidatePrefabAsset()
        {
            GameObject asset =
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            if (asset == null)
            {
                throw new InvalidOperationException(
                    "Player 预制体保存失败：" + PrefabPath);
            }

            if (asset.GetComponentInChildren<CharacterStatsTestInput>(true) !=
                null)
            {
                throw new InvalidOperationException(
                    "Player.prefab 不应包含 CharacterStatsTestInput。");
            }

            PlayerMovement movement = asset.GetComponent<PlayerMovement>();

            if (movement == null)
            {
                throw new InvalidOperationException(
                    "Player.prefab 缺少 PlayerMovement。");
            }

            if (RequireProperty(
                    new SerializedObject(movement),
                    "_cameraTransform",
                    "PlayerMovement").objectReferenceValue != null)
            {
                throw new InvalidOperationException(
                    "Player.prefab 的 PlayerMovement._cameraTransform 必须为空，不能引用场景对象。");
            }

            CharacterRigVisual rig = asset.GetComponent<CharacterRigVisual>();

            if (rig == null)
            {
                throw new InvalidOperationException(
                    "Player.prefab 缺少 CharacterRigVisual。");
            }

            SerializedObject rigSerialized = new SerializedObject(rig);

            if (RequireProperty(
                    rigSerialized, "_animator", "CharacterRigVisual")
                    .objectReferenceValue == null ||
                RequireProperty(
                    rigSerialized, "_lanternPivot", "CharacterRigVisual")
                    .objectReferenceValue == null ||
                RequireProperty(
                    rigSerialized, "_lanternLight", "CharacterRigVisual")
                    .objectReferenceValue == null)
            {
                throw new InvalidOperationException(
                    "Player.prefab 的 CharacterRigVisual 引用丢失（Animator / LanternPivot / LanternLight）。");
            }
        }

        private static void ValidateSceneInstance(
            GameObject player,
            Transform cameraTransform)
        {
            if (!PrefabUtility.IsPartOfPrefabInstance(player) ||
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(player) !=
                PrefabPath)
            {
                throw new InvalidOperationException(
                    "Player 预制体实例连接失败：Player。");
            }

            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            if (movement == null ||
                RequireProperty(
                    new SerializedObject(movement),
                    "_cameraTransform",
                    "PlayerMovement").objectReferenceValue !=
                cameraTransform)
            {
                throw new InvalidOperationException(
                    "场景实例的 PlayerMovement._cameraTransform 未恢复为 Main Camera。");
            }

            CharacterStatsTestInput restoredInput =
                player.GetComponent<CharacterStatsTestInput>();
            CharacterStatsController stats =
                player.GetComponent<CharacterStatsController>();

            if (restoredInput == null || stats == null ||
                RequireProperty(
                    new SerializedObject(restoredInput),
                    "_statsController",
                    "CharacterStatsTestInput").objectReferenceValue != stats)
            {
                throw new InvalidOperationException(
                    "场景实例的 CharacterStatsTestInput 未恢复。");
            }

            // CameraFollow 不在 Player 预制体内，绑定目标在实例内部：
            // 就地转换后若引用失效，重新绑到实例上的 CameraTarget。
            Transform cameraTarget = player.transform.Find(CameraTargetName);
            Camera mainCamera = cameraTransform.GetComponent<Camera>();
            CameraFollow follow = mainCamera != null
                ? mainCamera.GetComponent<CameraFollow>()
                : null;

            if (follow != null)
            {
                SerializedObject followSerialized =
                    new SerializedObject(follow);
                SerializedProperty targetProperty = RequireProperty(
                    followSerialized, "_target", "CameraFollow");

                if (targetProperty.objectReferenceValue != cameraTarget)
                {
                    targetProperty.objectReferenceValue = cameraTarget;
                    followSerialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(follow);
                    Debug.Log(
                        "[PlayerPrefabExtractor] 已重新绑定 CameraFollow._target → Player/CameraTarget。");
                }
            }
        }

        private static void RecoverOnFailure(
            GameObject player,
            Transform cameraTransform,
            Vector3 position,
            Quaternion rotation,
            Vector3 localScale,
            bool testInputEnabled)
        {
            if (player == null)
            {
                return;
            }

            try
            {
                player.transform.position = position;
                player.transform.rotation = rotation;
                player.transform.localScale = localScale;

                bool isInstance =
                    PrefabUtility.IsPartOfPrefabInstance(player);

                PlayerMovement movement =
                    player.GetComponent<PlayerMovement>();

                if (movement != null)
                {
                    SerializedObject serialized =
                        new SerializedObject(movement);
                    SerializedProperty cameraProperty = serialized.FindProperty(
                        "_cameraTransform");

                    if (cameraProperty != null)
                    {
                        cameraProperty.objectReferenceValue = cameraTransform;
                        serialized.ApplyModifiedPropertiesWithoutUndo();

                        if (isInstance)
                        {
                            PrefabUtility
                                .RecordPrefabInstancePropertyModifications(
                                    movement);
                        }
                    }
                }

                CharacterStatsController stats =
                    player.GetComponent<CharacterStatsController>();
                CharacterStatsTestInput testInput =
                    player.GetComponent<CharacterStatsTestInput>();

                if (testInput == null && stats != null)
                {
                    testInput = player.AddComponent<CharacterStatsTestInput>();
                    testInput.enabled = testInputEnabled;
                    SerializedObject serialized =
                        new SerializedObject(testInput);
                    SerializedProperty statsProperty = serialized.FindProperty(
                        "_statsController");

                    if (statsProperty != null)
                    {
                        statsProperty.objectReferenceValue = stats;
                        serialized.ApplyModifiedPropertiesWithoutUndo();

                        if (isInstance)
                        {
                            PrefabUtility
                                .RecordPrefabInstancePropertyModifications(
                                    testInput);
                        }
                    }
                }
            }
            catch (Exception recoveryError)
            {
                Debug.LogError(
                    "[PlayerPrefabExtractor] 抽取失败后的现场恢复未完成：" +
                    recoveryError.Message);
            }
        }

        private static SerializedProperty RequireProperty(
            SerializedObject serialized,
            string propertyName,
            string owner)
        {
            SerializedProperty property =
                serialized.FindProperty(propertyName);

            if (property == null)
            {
                throw new InvalidOperationException(
                    owner + " 缺少序列化字段 " + propertyName + "。");
            }

            return property;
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
