using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 为暮色回声庭准备可重复生成的纹理、切片与 URP 材质。
    /// </summary>
    internal static class DuskCourtAssetFactory
    {
        private const string PortraitRoot =
            "Assets/_Project/Art/Textures/Portraits/DuskCourt/";
        private const string EnvironmentRoot =
            "Assets/_Project/Art/Textures/Environment/DuskCourt/";
        private const string SpriteRoot =
            "Assets/_Project/Art/Sprites/DuskCourt/";
        private const string MaterialRoot =
            "Assets/_Project/Art/Materials/DuskCourt/";
        private const string SharedMaterialRoot =
            "Assets/_Project/Art/Materials/Shared/";
        private const string SharedTextureRoot =
            "Assets/_Project/Art/Textures/Shared/";
        private const string BreathShaderName =
            "Shader Graphs/LocalEmissionBreath";
        private const string BreathMaskFile =
            "EmissionBreathMask_Noise.png";

        private static readonly string[] PortraitFiles =
        {
            "Yan.png",
            "Zhuo.png",
            "Lan.png",
            "Ya.png",
            "PlainGuard.png",
            "GuardianBud.png",
            "GuardianWarden.png",
            "GuardianCore.png"
        };

        [Serializable]
        private sealed class AtlasData
        {
            public AtlasRect[] plants;
        }

        [Serializable]
        private sealed class AtlasRect
        {
            public float u;
            public float v;
            public float width;
            public float height;
        }

        public static void PrepareAll()
        {
            AssetDatabase.Refresh();
            EnsureFolder(SpriteRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(SharedMaterialRoot);

            for (int i = 0; i < PortraitFiles.Length; i++)
            {
                ConfigurePortrait(PortraitRoot + PortraitFiles[i]);
            }

            CreateAtlasSprites(
                EnvironmentRoot + "MeadowBotany.png",
                EnvironmentRoot + "MeadowBotanyRects.json",
                "Botany",
                false);
            CreateAtlasSprites(
                EnvironmentRoot + "SakuraCanopy.png",
                EnvironmentRoot + "SakuraCanopyRects.json",
                "Canopy",
                true);
            ConfigureGroundTexture(
                EnvironmentRoot + "MeadowGround.png");

            // 草地贴图按世界约每 3 米平铺一次，并用暮色冷调压低饱和度
            CreateGroundMaterial(
                "CourtGround",
                EnvironmentRoot + "MeadowGround.png",
                new Color(0.58f, 0.64f, 0.56f),
                10f,
                0.08f);
            CreateLitMaterial(
                "CourtStone",
                new Color(0.16f, 0.22f, 0.25f),
                0.04f,
                0.28f);
            CreateLitMaterial(
                "CourtTreeBark",
                new Color(0.15f, 0.105f, 0.13f),
                0f,
                0.18f);
            CreateLitMaterial(
                "CourtCanopySage",
                new Color(0.24f, 0.33f, 0.26f),
                0f,
                0.12f);
            CreateLitMaterial(
                "CourtCanopyRose",
                new Color(0.48f, 0.28f, 0.34f),
                0f,
                0.12f);
            CreateLitMaterial(
                "CourtBrass",
                new Color(0.52f, 0.36f, 0.17f),
                0.55f,
                0.55f);
            CreateLitMaterial(
                "PuppetPorcelain",
                new Color(0.76f, 0.75f, 0.68f),
                0f,
                0.42f);
            CreateLitMaterial(
                "PuppetInkCloth",
                new Color(0.07f, 0.11f, 0.17f),
                0f,
                0.2f);
            CreateLitMaterial(
                "PuppetMoss",
                new Color(0.22f, 0.34f, 0.28f),
                0f,
                0.22f);
            CreateLitMaterial(
                "PuppetCoral",
                new Color(0.48f, 0.24f, 0.28f),
                0f,
                0.2f);
            CreateEmissiveMaterial(
                "LanternAmber",
                new Color(0.95f, 0.48f, 0.18f),
                new Color(1.7f, 0.68f, 0.2f));
            CreateEmissiveMaterial(
                "CoreGlow",
                new Color(0.09f, 0.105f, 0.135f),
                new Color(0.09f, 0.105f, 0.135f));
            CreateEmissiveMaterial(
                "DuskSun",
                new Color(1f, 0.74f, 0.56f),
                new Color(1f, 0.74f, 0.56f));
            // 药水液体与封面封蜡用带自发光的 Lit，暮色下仍能被一眼认出；
            // 发光强度高于 1，配合附近点光源形成醒目的药水微光
            CreateGlowMaterial(
                "CourtPotionCoral",
                new Color(0.74f, 0.26f, 0.26f),
                new Color(1.45f, 0.46f, 0.36f));
            CreateGlowMaterial(
                "CourtPotionAzure",
                new Color(0.24f, 0.50f, 0.80f),
                new Color(0.34f, 0.78f, 1.5f));
            // 通用局部表面呼吸发光：Time/Sine/Remap 呼吸波叠加噪声、双色渐变，
            // 再乘 UV 遮罩与物体空间球形局部遮罩；预设青蓝与暖金两套，
            // 钥匙宝石、柱上宝石等任意表面换材质/调参数即可复用
            CreateLocalEmissionBreathMaterials();
            CreateLitMaterial(
                "CourtLogCover",
                new Color(0.13f, 0.17f, 0.30f),
                0f,
                0.34f);
            CreateLitMaterial(
                "CourtLogPages",
                new Color(0.86f, 0.82f, 0.70f),
                0f,
                0.16f);
            CreateBackdropMaterial();
            CreateCutoutMaterial(
                "CourtBotanyCutout",
                EnvironmentRoot + "MeadowBotany.png",
                0.34f);
            CreateCutoutMaterial(
                "CourtCanopyCutout",
                EnvironmentRoot + "SakuraCanopy.png",
                0.39f);
            AssetDatabase.SaveAssets();
        }

        public static Sprite LoadPortrait(string fileName)
        {
            return LoadSprite(PortraitRoot + fileName);
        }

        public static Sprite[] LoadBotanySprites()
        {
            return LoadSprites("Botany", 16);
        }

        public static Sprite[] LoadCanopySprites()
        {
            return LoadSprites("Canopy", 4);
        }

        public static Material LoadMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(
                MaterialRoot + name + ".mat");
        }

        public static Material LoadSharedMaterial(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(
                SharedMaterialRoot + name + ".mat");
        }

        public static Material LoadPortraitMaterial(
            Sprite sprite,
            string fileName)
        {
            string stem = fileName.EndsWith(".png")
                ? fileName.Substring(0, fileName.Length - 4)
                : fileName;
            string path = MaterialRoot + "Portrait_" + stem + ".mat";
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = CreateSpriteMaterialAt(
                    path,
                    "Portrait_" + stem);
            }

            material.SetTexture("_MainTex", sprite.texture);
            material.SetColor("_Color", Color.white);
            material.renderQueue = 3100;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Sprite[] LoadSprites(string prefix, int count)
        {
            Sprite[] sprites = new Sprite[count];

            for (int i = 0; i < count; i++)
            {
                sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(
                    SpriteRoot + prefix + "_" +
                    i.ToString("00") + ".asset");
            }

            return sprites;
        }

        private static void ConfigurePortrait(string path)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到肖像纹理：" + path);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression =
                TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        private static void CreateAtlasSprites(
            string texturePath,
            string rectPath,
            string prefix,
            bool centerPivot)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(texturePath) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到图谱纹理：" + texturePath);
            }

            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.34f;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 8;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            TextAsset json =
                AssetDatabase.LoadAssetAtPath<TextAsset>(rectPath);

            if (texture == null || json == null)
            {
                throw new InvalidOperationException(
                    "图谱或切片信息缺失：" + texturePath);
            }

            AtlasData data = JsonUtility.FromJson<AtlasData>(json.text);

            for (int i = 0; i < data.plants.Length; i++)
            {
                string assetPath = SpriteRoot + prefix + "_" +
                    i.ToString("00") + ".asset";

                if (AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) != null)
                {
                    continue;
                }

                AtlasRect item = data.plants[i];
                Rect pixelRect = new Rect(
                    item.u * texture.width,
                    item.v * texture.height,
                    item.width * texture.width,
                    item.height * texture.height);
                Vector2 pivot = centerPivot
                    ? new Vector2(0.5f, 0.5f)
                    : new Vector2(0.5f, 0f);
                Sprite sprite = Sprite.Create(
                    texture,
                    pixelRect,
                    pivot,
                    128f,
                    0,
                    SpriteMeshType.FullRect);
                sprite.name = prefix + "_" + i.ToString("00");
                AssetDatabase.CreateAsset(sprite, assetPath);
            }
        }

        private static void ConfigureGroundTexture(string path)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到地面纹理：" + path);
            }

            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 8;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 1024;
            importer.textureCompression =
                TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
        }

        private static void CreateGroundMaterial(
            string name,
            string texturePath,
            Color tint,
            float tiling,
            float smoothness)
        {
            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (texture == null)
            {
                throw new InvalidOperationException(
                    "找不到地面纹理：" + texturePath);
            }

            Material material = EnsureMaterial(name);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale(
                "_BaseMap",
                new Vector2(tiling, tiling));
            material.SetTextureOffset("_BaseMap", Vector2.zero);
            material.SetColor("_BaseColor", tint);
            material.SetColor("_Color", tint);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
        }

        private static void CreateLitMaterial(
            string name,
            Color color,
            float metallic,
            float smoothness)
        {
            Material material = EnsureMaterial(name);
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
        }

        private static void CreateEmissiveMaterial(
            string name,
            Color color,
            Color emission)
        {
            Material material = EnsureMaterial(name);
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            if (unlit == null)
            {
                throw new InvalidOperationException(
                    "找不到 URP Unlit 着色器。");
            }

            material.shader = unlit;
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.DisableKeyword("_EMISSION");
            material.globalIlluminationFlags =
                MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
        }

        private static void CreateGlowMaterial(
            string name,
            Color color,
            Color emission)
        {
            Material material = EnsureMaterial(name);
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.42f);
            material.SetColor("_EmissionColor", emission);
            material.SetTexture("_EmissionMap", Texture2D.whiteTexture);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags =
                MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(material);
        }

        private static void CreateLocalEmissionBreathMaterials()
        {
            Shader shader = Shader.Find(BreathShaderName);

            if (shader == null)
            {
                throw new InvalidOperationException(
                    "找不到 Shader Graph 着色器：" + BreathShaderName +
                    "（确认 LocalEmissionBreath.shadergraph 已导入且无编译错误）");
            }

            Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(
                SharedTextureRoot + BreathMaskFile);

            if (mask == null)
            {
                throw new InvalidOperationException(
                    "缺少通用呼吸遮罩：" + SharedTextureRoot +
                    BreathMaskFile);
            }

            // 青蓝预设：钥匙宝石、冷色水晶
            CreateBreathMaterial(
                "LocalEmissionBreath_Azure",
                shader,
                mask,
                new Color(0.045f, 0.075f, 0.13f, 1f),
                new Color(0.05f, 0.16f, 0.38f, 1f),
                new Color(0.62f, 0.94f, 1f, 1f),
                2.2f,
                2.4f,
                0.35f);
            // 暖金预设：柱上宝石、灯笼等暖色发光体
            CreateBreathMaterial(
                "LocalEmissionBreath_Amber",
                shader,
                mask,
                new Color(0.09f, 0.055f, 0.02f, 1f),
                new Color(0.35f, 0.12f, 0.03f, 1f),
                new Color(1f, 0.72f, 0.32f, 1f),
                1.8f,
                2.6f,
                0.4f);
        }

        private static void CreateBreathMaterial(
            string name,
            Shader shader,
            Texture2D mask,
            Color baseColor,
            Color dimColor,
            Color brightColor,
            float pulseSpeed,
            float intensity,
            float noiseStrength)
        {
            Material material = EnsureSharedMaterial(name, shader);
            material.SetColor("_BaseColor", baseColor);
            material.SetColor("_EmissionColorDim", dimColor);
            material.SetColor("_EmissionColorBright", brightColor);
            material.SetFloat("_PulseSpeed", pulseSpeed);
            material.SetFloat("_EmissionIntensity", intensity);
            material.SetFloat("_NoiseStrength", noiseStrength);
            material.SetFloat("_NoiseScale", 6f);
            material.SetTexture("_EmissionMask", mask);
            // 默认只用 UV 遮罩；放到单个网格上时把 Strength 调 1 并设中心/半径
            material.SetVector("_LocalMaskCenter", Vector4.zero);
            material.SetFloat("_LocalMaskRadius", 1f);
            material.SetFloat("_LocalMaskStrength", 0f);
            EditorUtility.SetDirty(material);
        }

        private static Material EnsureSharedMaterial(
            string name,
            Shader shader)
        {
            string path = SharedMaterialRoot + name + ".mat";
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = new Material(shader);
                material.name = name;
                AssetDatabase.CreateAsset(material, path);
                return material;
            }

            material.shader = shader;
            return material;
        }

        private static void CreateBackdropMaterial()
        {
            string path = MaterialRoot + "PaperBackdrop.mat";
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                material = CreateSpriteMaterialAt(
                    path,
                    "PaperBackdrop");
            }

            material.renderQueue = 2900;
            EditorUtility.SetDirty(material);
        }

        private static void CreateCutoutMaterial(
            string name,
            string texturePath,
            float cutoff)
        {
            Texture2D texture =
                AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (texture == null)
            {
                throw new InvalidOperationException(
                    "找不到植被图谱纹理：" + texturePath);
            }

            Material material = EnsureMaterial(name);
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", Color.white);
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.1f);
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", cutoff);
            // 叶片卡片是单面四边形，关闭背面剔除后从任意方向都能看到
            material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(material);
        }

        private static Material CreateSpriteMaterialAt(
            string path,
            string name)
        {
            Shader shader = Shader.Find("Sprites/Default");

            if (shader == null)
            {
                throw new InvalidOperationException(
                    "找不到 Sprite 默认着色器。");
            }

            Material material = new Material(shader);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material EnsureMaterial(string name)
        {
            string path = MaterialRoot + name + ".mat";
            Material material =
                AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
            {
                return material;
            }

            Shader shader =
                Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null)
            {
                throw new InvalidOperationException(
                    "找不到 URP Lit 着色器。");
            }

            material = new Material(shader);
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = path.Substring(
                0,
                path.LastIndexOf('/'));
            EnsureFolder(parent);
            string name = path.Substring(
                path.LastIndexOf('/') + 1);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
