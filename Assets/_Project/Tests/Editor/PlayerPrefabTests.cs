using NarrativeEchoes.Character;
using NarrativeEchoes.DebugTools;
using NarrativeEchoes.Editor.Presentation;
using NarrativeEchoes.Interaction;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Tests
{
    /// <summary>
    /// Player 预制体检查：Player.prefab 的组件与视觉层级完整、资产不夹带场景引用，
    /// 以及 TestPlayground 实例上的相机绑定与沙盒调试组件。
    /// </summary>
    public sealed class PlayerPrefabTests
    {
        private const string PrefabPath = PlayerPrefabExtractor.PrefabPath;
        private const string LiyinPrefabPath =
            "Assets/_Project/Prefabs/Characters/LiyinRodin.prefab";
        private const string ScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";

        [Test]
        public void Prefab_HasExpectedComponentsAndColliders()
        {
            GameObject prefab = LoadPrefab();

            Assert.AreEqual("Player", prefab.name);
            AssertVector(
                Vector3.zero,
                prefab.transform.localPosition,
                "Player.prefab 根节点位置应归零。");
            Assert.AreEqual(Quaternion.identity, prefab.transform.localRotation);
            AssertVector(
                Vector3.one,
                prefab.transform.localScale,
                "Player.prefab 根节点缩放应为 1。");

            CharacterController controller =
                prefab.GetComponent<CharacterController>();
            Assert.IsNotNull(
                controller,
                "Player.prefab 缺少 CharacterController。");
            Assert.AreEqual(2f, controller.height, 0.0001f);
            Assert.AreEqual(0.5f, controller.radius, 0.0001f);
            AssertVector(
                new Vector3(0f, 0.15f, 0f),
                controller.center,
                "CharacterController.center 不符。");

            CapsuleCollider collider =
                prefab.GetComponent<CapsuleCollider>();
            Assert.IsNotNull(
                collider,
                "Player.prefab 缺少 CapsuleCollider。");
            Assert.IsFalse(
                collider.isTrigger,
                "CapsuleCollider 应为实体碰撞。");
            Assert.AreEqual(2f, collider.height, 0.0001f);
            Assert.AreEqual(0.5f, collider.radius, 0.0001f);
            AssertVector(
                new Vector3(0f, 0.15f, 0f),
                collider.center,
                "CapsuleCollider.center 不符。");

            Assert.IsNotNull(
                prefab.GetComponent<PlayerMovement>(),
                "Player.prefab 缺少 PlayerMovement。");
            Assert.IsNotNull(
                prefab.GetComponent<InteractionDetector>(),
                "Player.prefab 缺少 InteractionDetector。");
            Assert.IsNotNull(
                prefab.GetComponent<CharacterStatsController>(),
                "Player.prefab 缺少 CharacterStatsController。");
            Assert.IsNotNull(
                prefab.GetComponent<CharacterRigVisual>(),
                "Player.prefab 缺少 CharacterRigVisual。");

            Assert.IsNull(
                prefab.GetComponent<CharacterStatsTestInput>(),
                "Player.prefab 根节点不应包含 CharacterStatsTestInput。");
            Assert.IsNull(
                prefab.GetComponentInChildren<CharacterStatsTestInput>(true),
                "Player.prefab 子物体不应包含 CharacterStatsTestInput。");
        }

        [Test]
        public void Prefab_DoesNotReferenceSceneObjects()
        {
            GameObject prefab = LoadPrefab();
            PlayerMovement movement = prefab.GetComponent<PlayerMovement>();

            Assert.IsNotNull(movement, "Player.prefab 缺少 PlayerMovement。");
            SerializedObject serialized = new SerializedObject(movement);
            Assert.IsNull(
                serialized.FindProperty("_cameraTransform")
                    .objectReferenceValue,
                "Player.prefab 的 PlayerMovement._cameraTransform 不应引用场景对象。");
        }

        [Test]
        public void Prefab_VisualHierarchyAndRigReferencesAreComplete()
        {
            GameObject prefab = LoadPrefab();

            Transform cameraTarget = prefab.transform.Find("CameraTarget");
            Assert.IsNotNull(
                cameraTarget,
                "Player.prefab 缺少子物体 CameraTarget。");
            AssertVector(
                new Vector3(0f, 0.21f, 0f),
                cameraTarget.localPosition,
                "CameraTarget 本地位置不符。");

            Transform visual = prefab.transform.Find("LiyinVisual");
            Assert.IsNotNull(
                visual,
                "Player.prefab 缺少子物体 LiyinVisual。");
            Assert.IsTrue(
                PrefabUtility.IsPartOfPrefabInstance(visual.gameObject),
                "LiyinVisual 应为嵌套预制体实例。");
            Assert.AreEqual(
                LiyinPrefabPath,
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                    visual.gameObject),
                "LiyinVisual 的来源预制体不符。");
            AssertVector(
                new Vector3(0f, -1.061f, 0f),
                visual.localPosition,
                "LiyinVisual 本地位置不符。");

            CharacterRigVisual rig = prefab.GetComponent<CharacterRigVisual>();
            Assert.IsNotNull(rig, "Player.prefab 缺少 CharacterRigVisual。");
            SerializedObject serialized = new SerializedObject(rig);
            Animator animator = serialized.FindProperty("_animator")
                .objectReferenceValue as Animator;
            Transform lanternPivot = serialized.FindProperty("_lanternPivot")
                .objectReferenceValue as Transform;
            Light lanternLight = serialized.FindProperty("_lanternLight")
                .objectReferenceValue as Light;

            Assert.IsNotNull(
                animator,
                "CharacterRigVisual._animator 未绑定。");
            Assert.IsTrue(
                animator.transform.IsChildOf(prefab.transform),
                "_animator 应位于 Player.prefab 内部。");
            Assert.IsNotNull(
                lanternPivot,
                "CharacterRigVisual._lanternPivot 未绑定。");
            Assert.IsTrue(
                lanternPivot.IsChildOf(prefab.transform),
                "_lanternPivot 应位于 Player.prefab 内部。");
            Assert.IsNotNull(
                lanternLight,
                "CharacterRigVisual._lanternLight 未绑定。");
            Assert.IsTrue(
                lanternLight.transform.IsChildOf(lanternPivot),
                "LanternLight 应挂在 LanternPivot 下。");

            Assert.IsNotNull(
                lanternPivot.Find("LanternCord"),
                "LanternPivot 缺少 LanternCord。");
            Assert.IsNotNull(
                lanternPivot.Find("LanternCapTop"),
                "LanternPivot 缺少 LanternCapTop。");
            Assert.IsNotNull(
                lanternPivot.Find("LanternFlame"),
                "LanternPivot 缺少 LanternFlame。");
            Assert.IsNotNull(
                lanternPivot.Find("LanternCapBottom"),
                "LanternPivot 缺少 LanternCapBottom。");
            Assert.IsNotNull(
                lanternPivot.Find("LanternLight"),
                "LanternPivot 缺少 LanternLight。");
        }

        [Test]
        public void TestPlayground_PlayerInstanceKeepsCameraAndSandboxReferences()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;

            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath,
                    OpenSceneMode.Additive);
            }

            try
            {
                GameObject player = FindRoot(scene, "Player");
                Assert.IsNotNull(player, "场景缺少 Player。");
                Assert.IsTrue(
                    PrefabUtility.IsPartOfPrefabInstance(player),
                    "场景 Player 不是预制体实例。");
                Assert.AreEqual(
                    PrefabPath,
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(
                        player),
                    "场景 Player 引用的预制体不符。");
                AssertVector(
                    new Vector3(0f, 1f, 0f),
                    player.transform.position,
                    "场景 Player 实例位置不符。");
                Assert.AreEqual(
                    Quaternion.identity,
                    player.transform.rotation);
                AssertVector(
                    Vector3.one,
                    player.transform.localScale,
                    "场景 Player 实例缩放不符。");

                GameObject mainCameraObject = FindRoot(scene, "Main Camera");
                Assert.IsNotNull(mainCameraObject, "场景缺少 Main Camera。");

                PlayerMovement movement =
                    player.GetComponent<PlayerMovement>();
                Assert.IsNotNull(
                    movement,
                    "场景 Player 实例缺少 PlayerMovement。");
                Assert.AreEqual(
                    mainCameraObject.transform,
                    new SerializedObject(movement)
                        .FindProperty("_cameraTransform")
                        .objectReferenceValue,
                    "PlayerMovement._cameraTransform 未引用 Main Camera。");

                CameraFollow follow =
                    mainCameraObject.GetComponent<CameraFollow>();
                Assert.IsNotNull(
                    follow,
                    "Main Camera 缺少 CameraFollow。");
                Transform cameraTarget = player.transform.Find("CameraTarget");
                Assert.IsNotNull(
                    cameraTarget,
                    "场景 Player 实例缺少 CameraTarget。");
                Assert.AreEqual(
                    cameraTarget,
                    new SerializedObject(follow)
                        .FindProperty("_target")
                        .objectReferenceValue,
                    "CameraFollow._target 未指向 Player/CameraTarget。");

                CharacterStatsTestInput testInput =
                    player.GetComponent<CharacterStatsTestInput>();
                Assert.IsNotNull(
                    testInput,
                    "沙盒 Player 实例缺少 CharacterStatsTestInput。");
                CharacterStatsController stats =
                    player.GetComponent<CharacterStatsController>();
                Assert.IsNotNull(
                    stats,
                    "沙盒 Player 实例缺少 CharacterStatsController。");
                Assert.AreEqual(
                    stats,
                    new SerializedObject(testInput)
                        .FindProperty("_statsController")
                        .objectReferenceValue,
                    "CharacterStatsTestInput 未绑定 CharacterStatsController。");

                CharacterRigVisual rig =
                    player.GetComponent<CharacterRigVisual>();
                Assert.IsNotNull(
                    rig,
                    "场景 Player 实例缺少 CharacterRigVisual。");
                SerializedObject rigSerialized = new SerializedObject(rig);
                Assert.IsNotNull(
                    rigSerialized.FindProperty("_animator")
                        .objectReferenceValue,
                    "场景实例的 CharacterRigVisual._animator 失效。");
                Assert.IsNotNull(
                    rigSerialized.FindProperty("_lanternPivot")
                        .objectReferenceValue,
                    "场景实例的 CharacterRigVisual._lanternPivot 失效。");
                Assert.IsNotNull(
                    rigSerialized.FindProperty("_lanternLight")
                        .objectReferenceValue,
                    "场景实例的 CharacterRigVisual._lanternLight 失效。");
            }
            finally
            {
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static GameObject LoadPrefab()
        {
            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "缺少 Player 预制体：" + PrefabPath);
            return prefab;
        }

        private static void AssertVector(
            Vector3 expected,
            Vector3 actual,
            string message)
        {
            Assert.AreEqual(expected.x, actual.x, 0.0001f, message);
            Assert.AreEqual(expected.y, actual.y, 0.0001f, message);
            Assert.AreEqual(expected.z, actual.z, 0.0001f, message);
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
    }
}
