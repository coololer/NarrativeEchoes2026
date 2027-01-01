using System;
using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Interaction;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 一键重建暮色回声庭纵切片。正式场景与开发沙盒各有独立菜单入口，
    /// 每个入口只操作自己写死的场景路径；打开目标场景并确认骨架对象齐全后，
    /// 才执行资产烘焙与原有子构建器链。
    /// </summary>
    public static class DuskCourtSceneBuilder
    {
        internal const string FormalScenePath =
            "Assets/_Project/Scenes/DuskCourt.unity";
        internal const string SandboxScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";
        private const string InteractableLayerName = "Interactable";

        // DuskCourtPickupBuilder.KindFor 仅支持这四类既有根级拾取物
        private static readonly string[] SupportedPickupItemIds =
        {
            "HealthPotion",
            "ManaPotion",
            "AncientKey",
            "EncryptedLog"
        };

        /// <summary>
        /// 重建正式场景 DuskCourt.unity。
        /// </summary>
        [MenuItem("NarrativeEchoes/Presentation/Build Formal Dusk Court")]
        public static void BuildFormalDuskCourt()
        {
            BuildScene(FormalScenePath, "正式场景");
        }

        /// <summary>
        /// 重建开发沙盒场景 TestPlayground.unity。
        /// </summary>
        [MenuItem("NarrativeEchoes/Presentation/Build Sandbox Dusk Court")]
        public static void BuildSandboxDuskCourt()
        {
            BuildScene(SandboxScenePath, "沙盒场景");
        }

        private static void BuildScene(string targetScenePath, string sceneLabel)
        {
            // 入口只传入上面两个常量之一；路径缺失或写错时直接失败，绝不回退到另一场景。
            if (string.IsNullOrEmpty(targetScenePath) ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(targetScenePath) == null)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 目标场景文件不存在：" +
                    targetScenePath + "，已停止构建。");
            }

            // 不静默丢弃当前场景修改：交给 Unity 标准「保存 / 不保存 / 取消」流程。
            if (!EnsureCurrentScenesSaved())
            {
                Debug.LogWarning(
                    "[DuskCourtSceneBuilder] 已取消构建：当前场景存在未保存修改。");
                return;
            }

            Scene scene;

            try
            {
                scene = EditorSceneManager.OpenScene(
                    targetScenePath,
                    OpenSceneMode.Single);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 打开目标场景失败：" +
                    targetScenePath,
                    exception);
            }

            if (!scene.IsValid() ||
                !scene.isLoaded ||
                scene.path != targetScenePath ||
                SceneManager.GetActiveScene().path != targetScenePath)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 打开后的场景与目标不一致：期望 " +
                    targetScenePath + "，实际 " + DescribeScene(scene) +
                    "，已停止构建。");
            }

            // Day 68 命名迁移：旧场景若仍是测试命名，先统一为正式名再校验骨架；
            // 命名已统一时为空操作，不改变原有对象与组件。
            DuskCourtActorBuilder.ApplyFormalEnemyNamingToScene(scene, sceneLabel);
            DuskCourtPickupBuilder.ApplyFormalPickupNamingToScene(
                scene,
                sceneLabel,
                targetScenePath == FormalScenePath);

            // 前置检查先于资产烘焙与任何破坏性构建步骤：缺失骨架对象时整条链不执行。
            ValidateSceneSkeleton(scene, sceneLabel);

            // 以下保持原有流程与依赖顺序：先烘焙资产，再依次调用子构建器。
            DuskCourtAssetFactory.PrepareAll();
            LiyinRigBaker.Author();
            GuardianRigBaker.Author();
            DuskCourtPropBaker.Author();
            DuskCourtFoliageAuthor.Author();

            // 烘焙过程可能临时切换活动场景；进入构建链前确认目标场景仍是活动场景。
            if (!scene.isLoaded)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 目标场景在资产烘焙后不再是已加载状态：" +
                    targetScenePath);
            }

            if (SceneManager.GetActiveScene() != scene &&
                !SceneManager.SetActiveScene(scene))
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 无法将目标场景设为活动场景：" +
                    targetScenePath);
            }

            // 资产烘焙后重新只在目标场景内取相机，要求恰好存在一个候选主相机。
            Camera stageCamera = FindSceneMainCamera(scene);

            if (stageCamera == null)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 资产烘焙后无法确定目标场景的唯一主相机：" +
                    DescribeSceneMainCameraProblem(scene) +
                    "，已停止构建：" + targetScenePath);
            }

            // 子 Builder 内部仍使用全局 Camera.main（按约束不改动它们），
            // 因此进入任何子 Builder 之前必须确认全局结果就是刚取到的目标场景相机。
            Camera globalMainCamera = Camera.main;

            if (globalMainCamera != stageCamera)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] 全局 Camera.main 与目标场景主相机不一致：" +
                    "Camera.main=" + DescribeCamera(globalMainCamera) +
                    "，目标场景主相机=" + DescribeCamera(stageCamera) +
                    "，已停止构建：" + targetScenePath);
            }

            DuskCourtEnvironmentBuilder.Build(stageCamera);
            DuskCourtActorBuilder.Build();
            DuskCourtStageBuilder.Build();
            DuskCourtNarrativeBuilder.Build();
            DuskCourtPickupBuilder.Build();
            DuskCourtUiBuilder.Build();
            DuskCourtArchiveUiBuilder.Build();
            DuskCourtAudioBuilder.Build();

            // 结局摘要面板只在正式场景创建与接线；沙盒场景不生成该面板
            if (scene.path == FormalScenePath)
            {
                DuskCourtEndingUiBuilder.Build();
            }

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[DuskCourtSceneBuilder] " + sceneLabel + "纵切片已保存：" +
                targetScenePath);
        }

        /// <summary>
        /// 检查所有已打开场景是否有未保存修改；有则弹出 Unity 标准保存询问。
        /// 返回 false 表示用户取消，构建应中止。
        /// </summary>
        private static bool EnsureCurrentScenesSaved()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene openScene = SceneManager.GetSceneAt(i);

                if (openScene.isDirty)
                {
                    return EditorSceneManager
                        .SaveCurrentModifiedScenesIfUserWantsTo();
                }
            }

            return true;
        }

        private static string DescribeScene(Scene scene)
        {
            if (!scene.IsValid())
            {
                return "<无效场景>";
            }

            return scene.isLoaded
                ? scene.path
                : scene.path + "（未加载）";
        }

        /// <summary>
        /// 按各子构建器实际使用的查找方式检查场景骨架对象；
        /// 缺失项一次性汇总并中止，不执行任何资产烘焙或场景写入。
        /// </summary>
        private static void ValidateSceneSkeleton(Scene scene, string sceneLabel)
        {
            List<string> missing = new List<string>();

            // 环境与灯光：DuskCourtEnvironmentBuilder / DuskCourtStageBuilder
            if (FindSceneMainCamera(scene) == null)
            {
                missing.Add(
                    "目标场景唯一主相机（已启用、激活且标记 MainCamera 的 Camera）：" +
                    DescribeSceneMainCameraProblem(scene));
            }

            RequireTransform(scene, "Ground", missing);
            RequireTransform(scene, "Ground (1)", missing);

            GameObject directionalLight = FindRootObject(scene, "Directional Light");

            if (directionalLight == null)
            {
                missing.Add("根对象 Directional Light");
            }
            else if (directionalLight.GetComponent<Light>() == null)
            {
                missing.Add("Directional Light 上的 Light 组件");
            }

            // 角色：DuskCourtActorBuilder
            Transform player = FindTransform(scene, "Player");

            if (player == null)
            {
                missing.Add("Player");
            }
            else
            {
                if (player.GetComponent<PlayerMovement>() == null)
                {
                    missing.Add("Player 上的 PlayerMovement 组件");
                }

                Transform cameraTarget = player.Find("CameraTarget");

                if (cameraTarget == null)
                {
                    missing.Add("Player/CameraTarget");
                }
                else if (!cameraTarget.gameObject.activeInHierarchy)
                {
                    missing.Add("激活状态的 Player/CameraTarget");
                }
            }

            RequireTransform(scene, "NPC_Yan", missing);
            RequireTransform(scene, "NPC_Zhuo", missing);
            RequireTransform(scene, "NPC_Lan", missing);
            RequireTransform(scene, "NPC_Ya", missing);
            RequireTransform(scene, "NPC_Plain", missing);
            RequireTransform(scene, DuskCourtActorBuilder.EncounterEnemyName, missing);
            RequireTransform(scene, DuskCourtActorBuilder.LuminaEnemyName, missing);
            RequireTransform(scene, DuskCourtActorBuilder.LuminaUltEnemyName, missing);

            // 叙事：DuskCourtNarrativeBuilder
            GameObject gatekeeper = FindRootObject(scene, "NPC_Gatekeeper");

            if (gatekeeper == null)
            {
                missing.Add("根对象 NPC_Gatekeeper");
            }
            else if (gatekeeper.GetComponent<NPCInteractable>() == null)
            {
                missing.Add("NPC_Gatekeeper 上的 NPCInteractable 组件");
            }

            if (FindSceneNarrativePresenter(scene) == null)
            {
                missing.Add("目标场景中激活的 NarrativePresenter");
            }

            // 交互层：NarrativeBuilder / PickupBuilder
            if (LayerMask.NameToLayer(InteractableLayerName) < 0)
            {
                missing.Add("Layer：" + InteractableLayerName);
            }

            // 拾取物：DuskCourtPickupBuilder
            GameObject inventoryManager = FindRootObject(scene, "InventoryManager");

            if (inventoryManager == null)
            {
                missing.Add("根对象 InventoryManager");
            }
            else if (inventoryManager.GetComponent<InventoryManager>() == null)
            {
                missing.Add("InventoryManager 上的 InventoryManager 组件");
            }

            ValidateRootPickups(scene, missing);
            ValidateNarrativePickups(
                scene,
                missing,
                scene.path == FormalScenePath);

            // 对话框与 AI 面板：DuskCourtUiBuilder
            RequireTransform(scene, "DialoguePanel", missing);
            RequireTransform(scene, "AIDialoguePanel", missing);
            RequireRectTransform(scene, "NPCNameText", missing);
            RequireRectTransform(scene, "DialogueText", missing);
            RequireRectTransform(scene, "ReplyText", missing);
            RequireTransform(scene, "AI Dialogue Manager", missing);

            // 背包 / 委托 / 选项 / 存档槽：DuskCourtArchiveUiBuilder
            Transform inventoryPanel = RequireTransform(
                scene,
                "InventoryPanel",
                missing);

            if (inventoryPanel != null)
            {
                RequireChild(
                    inventoryPanel,
                    "InventoryDetailPanel",
                    "InventoryPanel/InventoryDetailPanel",
                    missing);
            }

            Transform backpackGrid = FindTransform(scene, "BackpackGrid");

            if (backpackGrid == null)
            {
                missing.Add("BackpackGrid");
            }
            else
            {
                RequireChild(
                    backpackGrid,
                    "SlotTemplate",
                    "BackpackGrid/SlotTemplate",
                    missing);
            }

            RequireTransform(scene, "QuestPanel", missing);
            RequireTransform(scene, "ButtonContainer", missing);

            for (int i = 1; i <= 3; i++)
            {
                string slotName = "SaveSlot_" + i;
                Transform slot = RequireTransform(scene, slotName, missing);

                if (slot == null)
                {
                    continue;
                }

                // SlotTitle / Status 会被强转 RectTransform 并访问 TMP_Text；
                // SaveTime 节点必须存在，但其 TMP_Text 允许为空（Builder 有空值判断）。
                Transform titleNode = RequireChild(
                    slot,
                    "SlotTitle",
                    slotName + "/SlotTitle",
                    missing);
                RequireComponent<RectTransform>(
                    titleNode,
                    slotName + "/SlotTitle",
                    missing);
                RequireComponent<TMP_Text>(
                    titleNode,
                    slotName + "/SlotTitle",
                    missing);

                Transform statusNode = RequireChild(
                    slot,
                    "Status",
                    slotName + "/Status",
                    missing);
                RequireComponent<RectTransform>(
                    statusNode,
                    slotName + "/Status",
                    missing);
                RequireComponent<TMP_Text>(
                    statusNode,
                    slotName + "/Status",
                    missing);

                RequireChild(slot, "SaveTime", slotName + "/SaveTime", missing);
            }

            // 音频：DuskCourtAudioBuilder 自带宿主，不依赖场景骨架对象。

            if (missing.Count > 0)
            {
                throw new InvalidOperationException(
                    "[DuskCourtSceneBuilder] " + sceneLabel + "前置检查失败，缺少 " +
                    missing.Count + " 项骨架对象，已停止构建（未执行资产烘焙与场景写入）：\n  - " +
                    string.Join("\n  - ", missing) +
                    "\n目标场景：" + scene.path);
            }

            Debug.Log(
                "[DuskCourtSceneBuilder] " + sceneLabel + "前置检查通过：" +
                scene.path);
        }

        private static Transform RequireTransform(
            Scene scene,
            string name,
            List<string> missing)
        {
            Transform found = FindTransform(scene, name);

            if (found == null)
            {
                missing.Add(name);
            }

            return found;
        }

        private static Transform RequireRectTransform(
            Scene scene,
            string name,
            List<string> missing)
        {
            Transform found = RequireTransform(scene, name, missing);

            RequireComponent<RectTransform>(found, name, missing);
            return found;
        }

        private static void RequireComponent<T>(
            Transform target,
            string displayPath,
            List<string> missing)
            where T : Component
        {
            if (target != null && target.GetComponent<T>() == null)
            {
                missing.Add(displayPath + " 上的 " + typeof(T).Name + " 组件");
            }
        }

        private static Transform RequireChild(
            Transform parent,
            string childName,
            string displayPath,
            List<string> missing)
        {
            if (parent == null)
            {
                return null;
            }

            Transform child = parent.Find(childName);

            if (child == null)
            {
                missing.Add(displayPath);
            }

            return child;
        }

        /// <summary>
        /// 与 DuskCourtPickupBuilder 一致：只检查根对象上的 ItemPickup，
        /// 要求 _itemData 存在且 ItemId 在支持外观列表内。
        /// </summary>
        private static void ValidateRootPickups(
            Scene scene,
            List<string> missing)
        {
            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                ItemPickup pickup = roots[i].GetComponent<ItemPickup>();

                if (pickup == null)
                {
                    continue;
                }

                SerializedObject serialized = new SerializedObject(pickup);
                SerializedProperty itemProperty =
                    serialized.FindProperty("_itemData");

                if (itemProperty == null)
                {
                    missing.Add(
                        "拾取物 " + roots[i].name + " 的 ItemPickup 缺少 _itemData 字段");
                    continue;
                }

                ItemData item =
                    itemProperty.objectReferenceValue as ItemData;

                if (item == null)
                {
                    missing.Add(
                        "拾取物 " + roots[i].name + " 的 ItemPickup 缺少 ItemData 配置");
                    continue;
                }

                if (!IsSupportedPickupItemId(item.ItemId))
                {
                    missing.Add(
                        "拾取物 " + roots[i].name +
                        " 使用了未支持外观的物品：" + item.ItemId);
                }
            }
        }

        private static bool IsSupportedPickupItemId(string itemId)
        {
            for (int i = 0; i < SupportedPickupItemIds.Length; i++)
            {
                if (SupportedPickupItemIds[i] == itemId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 检查四个正式剧情拾取物：南庭钥匙、中庭钥匙、加密日志为根对象，
        /// 北庭钥匙为 DuskCourtPickups 子物体；ItemId 必须分别为
        /// AncientKey / AncientKey / EncryptedLog / AncientKey。
        /// 沙盒瘦身后没有 DuskCourtPickups 根，北庭钥匙由拾取物构建器重建，
        /// 因此仅正式场景强制要求北庭钥匙已存在。
        /// </summary>
        private static void ValidateNarrativePickups(
            Scene scene,
            List<string> missing,
            bool requireNorthKey)
        {
            ValidateRootPickupItemId(
                scene,
                DuskCourtPickupBuilder.AncientKeySouthName,
                DuskCourtPickupBuilder.AncientKeyItemId,
                missing);
            ValidateRootPickupItemId(
                scene,
                DuskCourtPickupBuilder.AncientKeyMiddleName,
                DuskCourtPickupBuilder.AncientKeyItemId,
                missing);
            ValidateRootPickupItemId(
                scene,
                DuskCourtPickupBuilder.EncryptedLogName,
                DuskCourtPickupBuilder.EncryptedLogItemId,
                missing);

            GameObject pickupsRoot =
                FindRootObject(scene, DuskCourtPickupBuilder.RootName);

            if (pickupsRoot == null)
            {
                if (requireNorthKey)
                {
                    missing.Add(
                        "根对象 " + DuskCourtPickupBuilder.RootName + "（北庭钥匙所在）");
                }

                return;
            }

            string northPath =
                DuskCourtPickupBuilder.RootName + "/" +
                DuskCourtPickupBuilder.AncientKeyNorthName;
            Transform north =
                pickupsRoot.transform.Find(DuskCourtPickupBuilder.AncientKeyNorthName);

            if (north == null)
            {
                if (requireNorthKey)
                {
                    missing.Add(northPath);
                }

                return;
            }

            ValidatePickupItemId(
                north.gameObject,
                northPath,
                DuskCourtPickupBuilder.AncientKeyItemId,
                missing);
        }

        private static void ValidateRootPickupItemId(
            Scene scene,
            string objectName,
            string expectedItemId,
            List<string> missing)
        {
            GameObject root = FindRootObject(scene, objectName);

            if (root == null)
            {
                missing.Add("根对象拾取物 " + objectName);
                return;
            }

            ValidatePickupItemId(root, objectName, expectedItemId, missing);
        }

        private static void ValidatePickupItemId(
            GameObject pickupObject,
            string displayPath,
            string expectedItemId,
            List<string> missing)
        {
            ItemPickup pickup = pickupObject.GetComponent<ItemPickup>();

            if (pickup == null)
            {
                missing.Add("拾取物 " + displayPath + " 上的 ItemPickup 组件");
                return;
            }

            SerializedObject serialized = new SerializedObject(pickup);
            SerializedProperty itemProperty =
                serialized.FindProperty("_itemData");

            if (itemProperty == null)
            {
                missing.Add(
                    "拾取物 " + displayPath + " 的 ItemPickup 缺少 _itemData 字段");
                return;
            }

            ItemData item = itemProperty.objectReferenceValue as ItemData;

            if (item == null)
            {
                missing.Add(
                    "拾取物 " + displayPath + " 的 ItemPickup 缺少 ItemData 配置");
                return;
            }

            if (item.ItemId != expectedItemId)
            {
                missing.Add(
                    "拾取物 " + displayPath + " 的 ItemId 应为 " +
                    expectedItemId + "，实际为 " + item.ItemId);
            }
        }

        /// <summary>
        /// 只在目标场景内查找激活的 NarrativePresenter；
        /// GetComponentsInChildren(false) 与 FindFirstObjectByType 一致排除非激活对象，
        /// 同时避免命中其他已打开场景或预览对象中的组件。
        /// </summary>
        private static NarrativePresenter FindSceneNarrativePresenter(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                NarrativePresenter[] presenters =
                    roots[i].GetComponentsInChildren<NarrativePresenter>(false);

                for (int j = 0; j < presenters.Length; j++)
                {
                    NarrativePresenter presenter = presenters[j];

                    if (presenter != null &&
                        presenter.gameObject.scene == scene)
                    {
                        return presenter;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 只在目标场景内查找唯一的主相机：要求 Camera 组件启用、所在对象激活
        /// 且标记 MainCamera；不读取全局 Camera.main，避免命中其他场景或预览对象。
        /// 恰好找到一个才返回，零个或多个均返回 null。
        /// </summary>
        private static Camera FindSceneMainCamera(Scene scene)
        {
            List<Camera> candidates = new List<Camera>();
            CollectSceneMainCameras(scene, candidates);

            return candidates.Count == 1 ? candidates[0] : null;
        }

        /// <summary>
        /// 汇总目标场景内符合条件（Camera 组件存在、启用、对象激活、带 MainCamera 标记、
        /// 且属于目标场景）的全部相机；用于主相机唯一性判定与错误诊断。
        /// </summary>
        private static void CollectSceneMainCameras(
            Scene scene,
            List<Camera> candidates)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return;
            }

            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                Camera[] cameras =
                    roots[i].GetComponentsInChildren<Camera>(true);

                for (int j = 0; j < cameras.Length; j++)
                {
                    Camera camera = cameras[j];

                    if (camera == null ||
                        camera.gameObject.scene != scene)
                    {
                        continue;
                    }

                    if (camera.enabled &&
                        camera.gameObject.activeInHierarchy &&
                        camera.CompareTag("MainCamera"))
                    {
                        candidates.Add(camera);
                    }
                }
            }
        }

        private static string DescribeSceneMainCameraProblem(Scene scene)
        {
            List<Camera> candidates = new List<Camera>();
            CollectSceneMainCameras(scene, candidates);

            if (candidates.Count == 0)
            {
                return "未找到已启用、激活且标记 MainCamera 的 Camera 组件";
            }

            List<string> names = new List<string>();

            for (int i = 0; i < candidates.Count; i++)
            {
                names.Add(DescribeCamera(candidates[i]));
            }

            return "目标场景内存在 " + candidates.Count +
                " 个候选主相机，无法确定唯一主相机：" +
                string.Join("、", names);
        }

        private static string DescribeCamera(Camera camera)
        {
            if (camera == null)
            {
                return "<无>";
            }

            return camera.name + "（" + camera.gameObject.scene.path + "）";
        }

        /// <summary>
        /// 与子构建器相同的全场景递归查找（含非激活对象）。
        /// </summary>
        private static Transform FindTransform(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            GameObject[] roots = scene.GetRootGameObjects();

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

        /// <summary>
        /// 与子构建器 FindRoot 相同的根对象精确查找。
        /// </summary>
        private static GameObject FindRootObject(Scene scene, string name)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return null;
            }

            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    return roots[i];
                }
            }

            return null;
        }
    }
}
