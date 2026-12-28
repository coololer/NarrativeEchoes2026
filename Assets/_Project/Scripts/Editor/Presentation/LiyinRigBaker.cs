using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 把《花间旅伴》的 Liyin 原始 FBX 作为 Humanoid 重新导入，
    /// 并在本工程生成主角材质、动画控制器与独立预制体。
    /// </summary>
    internal static class LiyinRigBaker
    {
        private const string SourceRoot =
            "Assets/_Project/Art/Models/Characters/Liyin/";
        private const string FbxPath = SourceRoot + "Liyin.fbx";
        private const string AlbedoPath = SourceRoot + "Liyin-Albedo.png";
        private const string GeneratedRoot = SourceRoot + "Generated/";
        private const string ControllerPath =
            GeneratedRoot + "LiyinRodin.controller";
        private const string MaterialPath =
            "Assets/_Project/Art/Materials/DuskCourt/LiyinMatte.mat";
        private const string PrefabPath =
            "Assets/_Project/Prefabs/Characters/LiyinRodin.prefab";

        private const float TargetHeight = 1.70f;

        private static readonly string[] ClipSuffixes =
        {
            "000093",
            "000089",
            "000029",
            "000064"
        };

        private static readonly string[] ClipNames =
        {
            "Idle",
            "Walk",
            "Run",
            "Throw"
        };

        private static readonly bool[] ClipLoops =
        {
            true,
            true,
            true,
            false
        };

        public static void Author()
        {
            EnsureFolder(GeneratedRoot.TrimEnd('/'));
            EnsureFolder(
                "Assets/_Project/Prefabs/Characters");
            EnsureFolder(
                "Assets/_Project/Art/Materials/DuskCourt");

            ConfigureTexture();
            ConfigureModel();
            Material material = ConfigureMaterial();
            AnimatorController controller = ConfigureController();
            BuildPrefab(material, controller);
            AssetDatabase.SaveAssets();
            Debug.Log(
                "[LiyinRigBaker] 已生成主角材质、动画控制器与预制体。");
        }

        private static void ConfigureTexture()
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(AlbedoPath) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到主角贴图：" + AlbedoPath);
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 2048;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void ConfigureModel()
        {
            ModelImporter importer =
                AssetImporter.GetAtPath(FbxPath) as ModelImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到主角模型：" + FbxPath);
            }

            bool skinDirty = false;

            if (importer.animationType !=
                ModelImporterAnimationType.Human)
            {
                importer.animationType =
                    ModelImporterAnimationType.Human;
                skinDirty = true;
            }

            if (importer.avatarSetup !=
                ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup =
                    ModelImporterAvatarSetup.CreateFromThisModel;
                skinDirty = true;
            }

            if (!importer.importAnimation)
            {
                importer.importAnimation = true;
                skinDirty = true;
            }

            if (!importer.bakeAxisConversion)
            {
                importer.bakeAxisConversion = true;
                skinDirty = true;
            }

            if (importer.materialImportMode !=
                ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode =
                    ModelImporterMaterialImportMode.None;
                skinDirty = true;
            }

            if (importer.animationCompression !=
                ModelImporterAnimationCompression.Optimal)
            {
                importer.animationCompression =
                    ModelImporterAnimationCompression.Optimal;
                skinDirty = true;
            }

            if (skinDirty)
            {
                importer.SaveAndReimport();
            }

            ModelImporterClipAnimation[] sources =
                importer.defaultClipAnimations;

            if (sources == null || sources.Length == 0)
            {
                throw new InvalidOperationException(
                    "Liyin.fbx 没有可用的动画片段。");
            }

            ModelImporterClipAnimation[] mapped =
                new ModelImporterClipAnimation[ClipSuffixes.Length];
            int matched = 0;

            for (int index = 0; index < sources.Length; index++)
            {
                ModelImporterClipAnimation source = sources[index];

                for (int slot = 0; slot < ClipSuffixes.Length; slot++)
                {
                    if (source.name == null ||
                        !source.name.EndsWith(
                            ClipSuffixes[slot],
                            StringComparison.Ordinal))
                    {
                        continue;
                    }

                    source.name = ClipNames[slot];
                    ApplyLoopSettings(source, ClipLoops[slot]);
                    mapped[slot] = source;
                    matched++;
                    break;
                }
            }

            if (matched != ClipSuffixes.Length)
            {
                throw new InvalidOperationException(
                    "Liyin.fbx 动画片段不完整，匹配到 " +
                    matched + " / " + ClipSuffixes.Length + "。");
            }

            importer.clipAnimations = mapped;
            importer.SaveAndReimport();

            UnityEngine.Object[] records =
                AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            Avatar avatar = records.OfType<Avatar>().FirstOrDefault();

            if (avatar == null || !avatar.isHuman || !avatar.isValid)
            {
                throw new InvalidOperationException(
                    "Liyin.fbx 未能生成有效的 Humanoid Avatar。");
            }

            for (int index = 0; index < ClipNames.Length; index++)
            {
                string clipName = ClipNames[index];
                AnimationClip clip = records.OfType<AnimationClip>()
                    .FirstOrDefault(item =>
                        item.name == clipName);

                if (clip == null)
                {
                    throw new InvalidOperationException(
                        "Liyin.fbx 缺少动画片段：" + clipName);
                }
            }
        }

        private static void ApplyLoopSettings(
            ModelImporterClipAnimation clip,
            bool loop)
        {
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = false;
        }

        private static Material ConfigureMaterial()
        {
            Texture2D albedo =
                AssetDatabase.LoadAssetAtPath<Texture2D>(AlbedoPath);
            Shader shader =
                Shader.Find("Universal Render Pipeline/Lit");

            if (albedo == null)
            {
                throw new InvalidOperationException(
                    "找不到主角贴图：" + AlbedoPath);
            }

            if (shader == null)
            {
                throw new InvalidOperationException(
                    "找不到 URP Lit 着色器。");
            }

            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            if (material == null)
            {
                material = new Material(shader);
                material.name = "LiyinMatte";
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.26f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static AnimatorController ConfigureController()
        {
            UnityEngine.Object[] records =
                AssetDatabase.LoadAllAssetsAtPath(FbxPath);
            AnimationClip[] clips = new AnimationClip[ClipNames.Length];

            for (int index = 0; index < ClipNames.Length; index++)
            {
                string clipName = ClipNames[index];
                clips[index] = records.OfType<AnimationClip>()
                    .FirstOrDefault(item =>
                        item.name == clipName);

                if (clips[index] == null)
                {
                    throw new InvalidOperationException(
                        "找不到动画片段：" + clipName);
                }
            }

            AnimatorController controller =
                AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    ControllerPath);

            if (controller == null)
            {
                controller =
                    AnimatorController.CreateAnimatorControllerAtPath(
                        ControllerPath);
            }

            AnimatorStateMachine machine =
                controller.layers[0].stateMachine;
            AnimatorState idleState = null;

            for (int index = 0; index < ClipNames.Length; index++)
            {
                string stateName = ClipNames[index];
                AnimatorState state = machine.states
                    .Select(slot => slot.state)
                    .FirstOrDefault(item =>
                        item != null && item.name == stateName);

                if (state == null)
                {
                    state = machine.AddState(stateName);
                }

                state.motion = clips[index];
                state.speed = 1f;
                state.iKOnFeet = ClipLoops[index];

                if (stateName == "Idle")
                {
                    idleState = state;
                }

                EditorUtility.SetDirty(state);
            }

            machine.defaultState = idleState;
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void BuildPrefab(
            Material material,
            AnimatorController controller)
        {
            GameObject fbx =
                AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            Avatar avatar = AssetDatabase
                .LoadAllAssetsAtPath(FbxPath)
                .OfType<Avatar>()
                .FirstOrDefault();

            if (fbx == null || avatar == null)
            {
                throw new InvalidOperationException(
                    "主角模型或 Avatar 缺失。");
            }

            Scene preview = EditorSceneManager.NewPreviewScene();

            try
            {
                GameObject model =
                    (GameObject)PrefabUtility.InstantiatePrefab(
                        fbx,
                        preview);
                model.name = "Model";

                Animator animator =
                    model.GetComponentInChildren<Animator>(true);

                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode =
                    AnimatorCullingMode.AlwaysAnimate;

                SkinnedMeshRenderer renderer = model
                    .GetComponentInChildren<SkinnedMeshRenderer>(true);

                if (renderer == null)
                {
                    throw new InvalidOperationException(
                        "Liyin.fbx 缺少蒙皮渲染器。");
                }

                Material[] materials = renderer.sharedMaterials;

                for (int index = 0;
                    index < materials.Length;
                    index++)
                {
                    materials[index] = material;
                }

                renderer.sharedMaterials = materials;
                renderer.updateWhenOffscreen = true;

                Bounds bounds = renderer.bounds;
                bool flip = DetectFacing(model.transform);

                GameObject root = new GameObject("LiyinRodin");
                SceneManager.MoveGameObjectToScene(root, preview);
                model.transform.SetParent(root.transform, false);

                if (flip)
                {
                    model.transform.localRotation =
                        Quaternion.Euler(0f, 180f, 0f);
                }

                Vector3 center = bounds.center;

                if (flip)
                {
                    center = new Vector3(
                        -center.x,
                        center.y,
                        -center.z);
                }

                model.transform.localPosition = new Vector3(
                    -center.x,
                    -bounds.min.y,
                    -center.z);

                float scale = TargetHeight / bounds.size.y;
                root.transform.localScale =
                    Vector3.one * scale;

                GameObject saved =
                    PrefabUtility.SaveAsPrefabAsset(
                        root,
                        PrefabPath);

                if (saved == null)
                {
                    throw new InvalidOperationException(
                        "主角预制体保存失败：" + PrefabPath);
                }

                Debug.Log(
                    "[LiyinRigBaker] 主角预制体高 " +
                    (bounds.size.y * scale).ToString("F2") +
                    "m，翻转=" + flip +
                    "，缩放=" + scale.ToString("F3"));
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static bool DetectFacing(Transform root)
        {
            Transform leftToe = FindDescendant(root, "LeftToeBase");
            Transform rightToe = FindDescendant(root, "RightToeBase");

            if (leftToe == null || rightToe == null)
            {
                return false;
            }

            return leftToe.position.x > rightToe.position.x;
        }

        private static Transform FindDescendant(
            Transform root,
            string name)
        {
            Transform[] transforms =
                root.GetComponentsInChildren<Transform>(true);

            for (int index = 0;
                index < transforms.Length;
                index++)
            {
                if (transforms[index].name == name)
                {
                    return transforms[index];
                }
            }

            return null;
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
