using System;
using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 搭建暮色回声庭的结局舞台：全局后处理 Volume、北端核心与四盏证词灯、
    /// 落日圆盘、三处遭遇点光环，并把灯光与材质引用接到结局调度组件。
    /// </summary>
    internal static class DuskCourtStageBuilder
    {
        private const string RootName = "DuskCourtStage";
        private const string VisualRootName = "EchoCourtVisuals";
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string ProfilePath =
            SettingsFolder + "/DuskCourtStageProfile.asset";

        private const float CoreX = 4.2f;
        private const float CoreZ = 40.8f;

        private const float FollowFieldOfView = 49f;
        private const float FollowCameraPitch = 17f;
        // 与教程取景一致：注视点 (0, 1.21, 0)、距离 4.8、俯仰 17° 时的眼位
        private static readonly Vector3 FollowCameraPosition =
            new Vector3(0f, 2.613f, -4.591f);

        private static readonly Vector3[] EncounterPositions =
        {
            new Vector3(-10.87f, 0f, 11.46f),
            new Vector3(-6.4f, 0f, 26.5f),
            new Vector3(3.6f, 0f, 35f)
        };

        public static void Build()
        {
            RemovePreviousRoot();

            Camera camera = Camera.main;

            if (camera == null)
            {
                throw new InvalidOperationException(
                    "测试场景缺少 Main Camera。");
            }

            ConfigureCameraPostProcessing(camera);
            ConfigureFollowCamera(camera);
            VolumeProfile profile = EnsureVolumeProfile();
            Transform root = new GameObject(RootName).transform;

            Volume volume = CreateVolume(root, profile);
            Renderer sunDisc = BuildSunDisc(root);
            BuildCoreSanctum(
                root,
                out Renderer[] coreRenderers,
                out Light coreLight,
                out Renderer[] testimonyRenderers,
                out Light[] testimonyLights);
            BuildEncounterSites(root);
            WireStager(
                root,
                camera,
                volume,
                sunDisc,
                coreRenderers,
                coreLight,
                testimonyRenderers,
                testimonyLights);
        }

        private static void ConfigureCameraPostProcessing(Camera camera)
        {
            UniversalAdditionalCameraData data =
                camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            EditorUtility.SetDirty(camera.gameObject);
        }

        private static void ConfigureFollowCamera(Camera camera)
        {
            CameraFollow follow = camera.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = camera.gameObject.AddComponent<CameraFollow>();
            }

            GameObject targetObject = GameObject.Find("CameraTarget");
            SerializedObject serialized = new SerializedObject(follow);
            if (targetObject != null)
            {
                serialized.FindProperty("_target").objectReferenceValue =
                    targetObject.transform;
            }
            serialized.FindProperty("_collisionMask").intValue = 1;
            serialized.FindProperty("_fieldOfView").floatValue =
                FollowFieldOfView;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(follow);

            camera.fieldOfView = FollowFieldOfView;
            camera.transform.SetPositionAndRotation(
                FollowCameraPosition,
                Quaternion.Euler(FollowCameraPitch, 0f, 0f));
            EditorUtility.SetDirty(camera);
        }

        private static VolumeProfile EnsureVolumeProfile()
        {
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
            {
                AssetDatabase.CreateFolder(
                    "Assets/_Project",
                    "Settings");
            }

            VolumeProfile profile =
                AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);

            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            EnsureOverride<Vignette>(profile, vignette =>
            {
                vignette.active = true;
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.4f);
            });
            EnsureOverride<ColorAdjustments>(profile, adjustments =>
            {
                adjustments.active = true;
                adjustments.postExposure.Override(0f);
                adjustments.saturation.Override(0f);
                adjustments.contrast.Override(0f);
                adjustments.colorFilter.Override(Color.white);
            });
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void EnsureOverride<T>(
            VolumeProfile profile,
            Action<T> configure)
            where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(false);
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            configure(component);
            EditorUtility.SetDirty(component);
        }

        private static Volume CreateVolume(
            Transform root,
            VolumeProfile profile)
        {
            GameObject volumeObject = new GameObject("StageVolume");
            volumeObject.transform.SetParent(root, false);
            Volume volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.weight = 1f;
            volume.sharedProfile = profile;
            return volume;
        }

        private static Renderer BuildSunDisc(Transform root)
        {
            Material sun = DuskCourtAssetFactory.LoadMaterial("DuskSun");
            GameObject disc = AddShape(
                root,
                "DuskSunDisc",
                PrimitiveType.Sphere,
                new Vector3(0f, 8.8f, 54f),
                new Vector3(16f, 16f, 0.4f),
                Quaternion.identity,
                sun,
                true);
            return disc.GetComponent<Renderer>();
        }

        private static void BuildCoreSanctum(
            Transform root,
            out Renderer[] coreRenderers,
            out Light coreLight,
            out Renderer[] testimonyRenderers,
            out Light[] testimonyLights)
        {
            Material stone =
                DuskCourtAssetFactory.LoadMaterial("CourtStone");
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");
            Material glow =
                DuskCourtAssetFactory.LoadMaterial("CoreGlow");

            Transform sanctum = new GameObject("CoreSanctum").transform;
            sanctum.SetParent(root, false);
            sanctum.localPosition = new Vector3(CoreX, 0f, CoreZ);

            AddShape(
                sanctum,
                "PedestalFoot",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.12f, 0f),
                new Vector3(2.6f, 0.12f, 2.6f),
                Quaternion.identity,
                stone);
            AddShape(
                sanctum,
                "Pedestal",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.42f, 0f),
                new Vector3(1.5f, 0.3f, 1.5f),
                Quaternion.identity,
                stone);
            AddShape(
                sanctum,
                "PedestalRim",
                PrimitiveType.Cylinder,
                new Vector3(0f, 0.74f, 0f),
                new Vector3(1.05f, 0.04f, 1.05f),
                Quaternion.identity,
                brass,
                true);

            GameObject core = AddShape(
                sanctum,
                "Core",
                PrimitiveType.Sphere,
                new Vector3(0f, 2.1f, 0f),
                new Vector3(1.15f, 1.15f, 1.15f),
                Quaternion.identity,
                glow,
                true);
            coreRenderers = new[] { core.GetComponent<Renderer>() };

            GameObject coreLightObject = new GameObject("CoreLight");
            coreLightObject.transform.SetParent(sanctum, false);
            coreLightObject.transform.localPosition =
                new Vector3(0f, 2.2f, -0.3f);
            coreLight = coreLightObject.AddComponent<Light>();
            coreLight.type = LightType.Point;
            coreLight.color = new Color(0.62f, 0.79f, 0.96f);
            coreLight.intensity = 0.35f;
            coreLight.range = 10f;
            coreLight.shadows = LightShadows.None;

            Vector3[] lampPositions =
            {
                new Vector3(-2.6f, 0f, -0.6f),
                new Vector3(-1f, 0f, -1.6f),
                new Vector3(1f, 0f, -1.6f),
                new Vector3(2.6f, 0f, -0.6f)
            };
            Renderer[] glows = new Renderer[lampPositions.Length];
            Light[] lights = new Light[lampPositions.Length];

            for (int i = 0; i < lampPositions.Length; i++)
            {
                string suffix = i.ToString("00");
                Transform lamp =
                    new GameObject("TestimonyLamp_" + suffix).transform;
                lamp.SetParent(sanctum, false);
                lamp.localPosition = lampPositions[i];
                AddShape(
                    lamp,
                    "Pedestal",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 0.55f, 0f),
                    new Vector3(0.34f, 0.55f, 0.34f),
                    Quaternion.identity,
                    stone);
                AddShape(
                    lamp,
                    "Tray",
                    PrimitiveType.Cylinder,
                    new Vector3(0f, 1.14f, 0f),
                    new Vector3(0.38f, 0.04f, 0.38f),
                    Quaternion.identity,
                    brass);
                GameObject lampGlow = AddShape(
                    lamp,
                    "Glow",
                    PrimitiveType.Sphere,
                    new Vector3(0f, 1.4f, 0f),
                    new Vector3(0.36f, 0.36f, 0.36f),
                    Quaternion.identity,
                    glow,
                    true);
                glows[i] = lampGlow.GetComponent<Renderer>();

                GameObject lightObject = new GameObject("Light");
                lightObject.transform.SetParent(lamp, false);
                lightObject.transform.localPosition =
                    new Vector3(0f, 1.45f, 0f);
                Light light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.72f, 0.46f);
                light.intensity = 0f;
                light.enabled = false;
                light.range = 5f;
                light.shadows = LightShadows.None;
                lights[i] = light;
            }

            testimonyRenderers = glows;
            testimonyLights = lights;
        }

        private static void BuildEncounterSites(Transform root)
        {
            Material brass =
                DuskCourtAssetFactory.LoadMaterial("CourtBrass");

            for (int i = 0; i < EncounterPositions.Length; i++)
            {
                AddShape(
                    root,
                    "EncounterSite_" + i.ToString("00"),
                    PrimitiveType.Cylinder,
                    EncounterPositions[i] + new Vector3(0f, 0.006f, 0f),
                    new Vector3(1.12f, 0.008f, 1.12f),
                    Quaternion.identity,
                    brass,
                    true);
            }
        }

        private static void WireStager(
            Transform root,
            Camera camera,
            Volume volume,
            Renderer sunDisc,
            Renderer[] coreRenderers,
            Light coreLight,
            Renderer[] testimonyRenderers,
            Light[] testimonyLights)
        {
            Transform visuals = FindRoot(VisualRootName).transform;
            Material roseMaterial =
                DuskCourtAssetFactory.LoadMaterial("CourtCanopyRose");
            Material sageMaterial =
                DuskCourtAssetFactory.LoadMaterial("CourtCanopySage");
            Material amberMaterial =
                DuskCourtAssetFactory.LoadMaterial("LanternAmber");

            List<Renderer> roseCrowns = new List<Renderer>();
            List<Renderer> sageCrowns = new List<Renderer>();
            List<Renderer> amberRenderers = new List<Renderer>();
            List<Renderer> botany = new List<Renderer>();
            List<Renderer> canopy = new List<Renderer>();
            MeshRenderer[] meshes =
                visuals.GetComponentsInChildren<MeshRenderer>(true);

            for (int i = 0; i < meshes.Length; i++)
            {
                Material material = meshes[i].sharedMaterial;

                if (material == roseMaterial)
                {
                    roseCrowns.Add(meshes[i]);
                }
                else if (material == sageMaterial)
                {
                    sageCrowns.Add(meshes[i]);
                }
                else if (material == amberMaterial)
                {
                    amberRenderers.Add(meshes[i]);
                }

                if (meshes[i].name == "Botany")
                {
                    botany.Add(meshes[i]);
                }
                else if (meshes[i].name == "Canopy")
                {
                    canopy.Add(meshes[i]);
                }
            }

            List<Light> bayLights = new List<Light>();
            Light[] lights = visuals.GetComponentsInChildren<Light>(true);

            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].name == "BayLight")
                {
                    bayLights.Add(lights[i]);
                }
            }

            Light sun = FindRoot("Directional Light").GetComponent<Light>();
            CameraFollow follow = camera.GetComponent<CameraFollow>();

            DuskCourtEndingStager stager =
                root.gameObject.AddComponent<DuskCourtEndingStager>();
            SerializedObject serialized = new SerializedObject(stager);
            serialized.FindProperty("_camera").objectReferenceValue = camera;
            serialized.FindProperty("_cameraFollow").objectReferenceValue =
                follow;
            serialized.FindProperty("_sun").objectReferenceValue = sun;
            serialized.FindProperty("_volume").objectReferenceValue = volume;
            serialized.FindProperty("_sunDisc").objectReferenceValue = sunDisc;
            SetObjectArray(
                serialized.FindProperty("_roseCrowns"),
                roseCrowns);
            SetObjectArray(
                serialized.FindProperty("_sageCrowns"),
                sageCrowns);
            SetObjectArray(
                serialized.FindProperty("_amberRenderers"),
                amberRenderers);
            SetObjectArray(
                serialized.FindProperty("_botanyRenderers"),
                botany);
            SetObjectArray(
                serialized.FindProperty("_canopyRenderers"),
                canopy);
            SetObjectArray(
                serialized.FindProperty("_bayLights"),
                bayLights);
            SetObjectArray(
                serialized.FindProperty("_coreRenderers"),
                coreRenderers);
            serialized.FindProperty("_coreLight").objectReferenceValue =
                coreLight;
            SetObjectArray(
                serialized.FindProperty("_testimonyRenderers"),
                testimonyRenderers);
            SetObjectArray(
                serialized.FindProperty("_testimonyLights"),
                testimonyLights);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(stager);
        }

        private static void SetObjectArray<T>(
            SerializedProperty property,
            T[] items)
            where T : UnityEngine.Object
        {
            property.arraySize = items.Length;

            for (int i = 0; i < items.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue =
                    items[i];
            }
        }

        private static void SetObjectArray<T>(
            SerializedProperty property,
            List<T> items)
            where T : UnityEngine.Object
        {
            property.arraySize = items.Count;

            for (int i = 0; i < items.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue =
                    items[i];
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
                UnityEngine.Object.DestroyImmediate(collider);
            }

            MeshRenderer renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;

            if (noShadow)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            return part;
        }

        private static void RemovePreviousRoot()
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == RootName)
                {
                    UnityEngine.Object.DestroyImmediate(roots[i]);
                }
            }
        }

        private static GameObject FindRoot(string name)
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name)
                {
                    return roots[i];
                }
            }

            throw new InvalidOperationException(
                "场景中找不到根对象：" + name);
        }
    }
}
