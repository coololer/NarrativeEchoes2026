using System;
using System.IO;
using NarrativeEchoes.Inventory;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 为「回声档案」背包生成物品小图形，并把图标与一行用途写入物品资产。
    /// 图标是程序绘制的 96×96 透明 PNG，随构建器重复生成，不依赖外部美术。
    /// </summary>
    internal static class DuskCourtIconFactory
    {
        private const string IconRoot =
            "Assets/_Project/Art/Textures/Icons/DuskCourt";
        private const string ItemRoot = "Assets/_Project/Data/Items";
        private const int Size = 96;

        private static readonly Color Gold =
            new Color(0.839f, 0.678f, 0.384f, 1f);
        private static readonly Color Dark =
            new Color(0.145f, 0.173f, 0.227f, 1f);
        private static readonly Color Parchment =
            new Color(0.941f, 0.910f, 0.847f, 1f);
        private static readonly Color Coral =
            new Color(0.788f, 0.298f, 0.298f, 1f);
        private static readonly Color Azure =
            new Color(0.294f, 0.561f, 0.847f, 1f);

        private static readonly string[] IconNames =
        {
            "HealthPotion",
            "ManaPotion",
            "AncientKey",
            "EncryptedLog",
            "Default"
        };

        public static void PrepareAll()
        {
            EnsureFolder(IconRoot);

            for (int i = 0; i < IconNames.Length; i++)
            {
                EnsureIcon(IconNames[i]);
            }

            AssetDatabase.SaveAssets();
            AssignItemData();
        }

        public static Sprite LoadIcon(string iconName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(
                IconRoot + "/" + iconName + ".png");
        }

        private static void EnsureIcon(string name)
        {
            string assetPath = IconRoot + "/" + name + ".png";
            string fullPath = Path.GetFullPath(assetPath);
            string directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory) &&
                !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (!File.Exists(fullPath))
            {
                Texture2D texture = new Texture2D(
                    Size,
                    Size,
                    TextureFormat.RGBA32,
                    false);

                try
                {
                    texture.SetPixels(PaintIcon(name));
                    texture.Apply();
                    File.WriteAllBytes(fullPath, texture.EncodeToPNG());
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(texture);
                }

                AssetDatabase.ImportAsset(
                    assetPath,
                    ImportAssetOptions.ForceUpdate);
            }

            ConfigureImporter(assetPath);
        }

        private static void ConfigureImporter(string assetPath)
        {
            TextureImporter importer =
                AssetImporter.GetAtPath(assetPath) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException(
                    "找不到图标纹理：" + assetPath);
            }

            bool changed = false;

            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                changed = true;
            }

            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }

            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (importer.textureCompression !=
                TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression =
                    TextureImporterCompression.Uncompressed;
                changed = true;
            }

            if (importer.maxTextureSize != 128)
            {
                importer.maxTextureSize = 128;
                changed = true;
            }

            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                changed = true;
            }

            if (importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static void AssignItemData()
        {
            if (!AssetDatabase.IsValidFolder(ItemRoot))
            {
                return;
            }

            string[] guids =
                AssetDatabase.FindAssets("t:ItemData", new[] { ItemRoot });

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                ItemData item =
                    AssetDatabase.LoadAssetAtPath<ItemData>(path);

                if (item == null)
                {
                    continue;
                }

                SerializedObject serialized = new SerializedObject(item);
                string itemId = serialized
                    .FindProperty("_itemId").stringValue;
                Sprite icon = LoadIcon(IconNameFor(itemId));
                string purpose = PurposeFor(itemId);
                SerializedProperty iconProperty =
                    serialized.FindProperty("_icon");
                SerializedProperty purposeProperty =
                    serialized.FindProperty("_purpose");

                if (iconProperty.objectReferenceValue == icon &&
                    purposeProperty.stringValue == purpose)
                {
                    continue;
                }

                iconProperty.objectReferenceValue = icon;
                purposeProperty.stringValue = purpose;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(item);
            }
        }

        private static string IconNameFor(string itemId)
        {
            switch (itemId)
            {
                case "HealthPotion": return "HealthPotion";
                case "ManaPotion": return "ManaPotion";
                case "AncientKey": return "AncientKey";
                case "EncryptedLog": return "EncryptedLog";
                default: return "Default";
            }
        }

        private static string PurposeFor(string itemId)
        {
            switch (itemId)
            {
                case "HealthPotion": return "应急回复生命，撑住一回合";
                case "ManaPotion": return "补充魔力，让回声继续运转";
                case "AncientKey": return "开启园区深处封印的钥匙";
                case "EncryptedLog": return "记录被封存往事的加密日志";
                default: return string.Empty;
            }
        }

        private static Color[] PaintIcon(string name)
        {
            Color[] pixels = new Color[Size * Size];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color(0f, 0f, 0f, 0f);
            }

            switch (name)
            {
                case "HealthPotion":
                    PaintPotion(pixels, Coral);
                    break;
                case "ManaPotion":
                    PaintPotion(pixels, Azure);
                    break;
                case "AncientKey":
                    PaintKey(pixels);
                    break;
                case "EncryptedLog":
                    PaintLog(pixels);
                    break;
                default:
                    PaintDefault(pixels);
                    break;
            }

            return pixels;
        }

        private static void PaintPotion(Color[] pixels, Color liquid)
        {
            // 金边玻璃瓶
            PaintCircle(pixels, 48f, 39f, 26f, Gold);
            PaintRoundRect(pixels, 48f, 68f, 7f, 12f, 3f, Gold);
            PaintRoundRect(pixels, 48f, 83f, 10f, 5f, 2.5f, Gold);
            // 内胆
            PaintCircle(pixels, 48f, 39f, 21.5f, Dark);
            PaintRoundRect(pixels, 48f, 68f, 3.6f, 11f, 2f, Dark);
            // 药液
            PaintCircle(pixels, 48f, 35f, 17.5f, liquid);
            PaintRoundRect(pixels, 48f, 47f, 10f, 4f, 2f, liquid);
            // 高光
            PaintCircle(
                pixels,
                40f,
                46f,
                4f,
                new Color(1f, 1f, 1f, 0.35f));
        }

        private static void PaintKey(Color[] pixels)
        {
            PaintRoundRect(pixels, 48f, 38f, 5f, 26f, 2f, Gold);
            PaintRoundRect(pixels, 58f, 24f, 9f, 4.5f, 2f, Gold);
            PaintRoundRect(pixels, 60f, 38f, 11f, 4.5f, 2f, Gold);
            PaintCircle(pixels, 48f, 69f, 17f, Gold);
            EraseCircle(pixels, 48f, 69f, 9.5f);
        }

        private static void PaintLog(Color[] pixels)
        {
            PaintRoundRect(pixels, 48f, 48f, 30f, 34f, 6f, Parchment);
            PaintRoundRect(pixels, 48f, 84f, 35f, 7f, 3.5f, Gold);
            PaintRoundRect(pixels, 48f, 12f, 35f, 7f, 3.5f, Gold);
            PaintRoundRect(pixels, 48f, 68f, 19f, 2.4f, 2.4f, Dark);
            PaintRoundRect(pixels, 48f, 57f, 21f, 2.4f, 2.4f, Dark);
            PaintRoundRect(pixels, 48f, 46f, 17f, 2.4f, 2.4f, Dark);
            PaintRoundRect(pixels, 40f, 35f, 11f, 2.4f, 2.4f, Dark);
            PaintCircle(pixels, 64f, 34f, 8f, Coral);
            PaintCircle(pixels, 64f, 34f, 3.5f, Dark);
        }

        private static void PaintDefault(Color[] pixels)
        {
            PaintCircle(pixels, 48f, 48f, 26f, Gold);
            EraseCircle(pixels, 48f, 48f, 17f);
            PaintCircle(pixels, 48f, 48f, 7f, Gold);
        }

        private static void PaintCircle(
            Color[] pixels,
            float cx,
            float cy,
            float radius,
            Color color)
        {
            Blend(
                pixels,
                cx - radius - 1f,
                cx + radius + 1f,
                cy - radius - 1f,
                cy + radius + 1f,
                color,
                (x, y) => Mathf.Sqrt(
                    (x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius,
                false);
        }

        private static void EraseCircle(
            Color[] pixels,
            float cx,
            float cy,
            float radius)
        {
            Blend(
                pixels,
                cx - radius - 1f,
                cx + radius + 1f,
                cy - radius - 1f,
                cy + radius + 1f,
                Color.clear,
                (x, y) => Mathf.Sqrt(
                    (x - cx) * (x - cx) + (y - cy) * (y - cy)) - radius,
                true);
        }

        private static void PaintRoundRect(
            Color[] pixels,
            float cx,
            float cy,
            float halfWidth,
            float halfHeight,
            float radius,
            Color color)
        {
            Blend(
                pixels,
                cx - halfWidth - 1f,
                cx + halfWidth + 1f,
                cy - halfHeight - 1f,
                cy + halfHeight + 1f,
                color,
                (x, y) =>
                {
                    float qx = Mathf.Abs(x - cx) - (halfWidth - radius);
                    float qy = Mathf.Abs(y - cy) - (halfHeight - radius);
                    float ax = Mathf.Max(qx, 0f);
                    float ay = Mathf.Max(qy, 0f);
                    return Mathf.Sqrt(ax * ax + ay * ay) +
                        Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                },
                false);
        }

        private static void Blend(
            Color[] pixels,
            float minX,
            float maxX,
            float minY,
            float maxY,
            Color color,
            Func<float, float, float> signedDistance,
            bool erase)
        {
            int fromX = Mathf.Max(0, Mathf.FloorToInt(minX));
            int toX = Mathf.Min(Size - 1, Mathf.CeilToInt(maxX));
            int fromY = Mathf.Max(0, Mathf.FloorToInt(minY));
            int toY = Mathf.Min(Size - 1, Mathf.CeilToInt(maxY));

            for (int y = fromY; y <= toY; y++)
            {
                for (int x = fromX; x <= toX; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float coverage = Mathf.Clamp01(
                        0.5f - signedDistance(px, py));

                    if (coverage <= 0f)
                    {
                        continue;
                    }

                    int index = y * Size + x;
                    Color dst = pixels[index];

                    if (erase)
                    {
                        dst.a *= 1f - coverage;
                        pixels[index] = dst;
                        continue;
                    }

                    float sourceAlpha = coverage * color.a;
                    float outAlpha =
                        sourceAlpha + dst.a * (1f - sourceAlpha);

                    if (outAlpha <= 0.0001f)
                    {
                        pixels[index] = new Color(0f, 0f, 0f, 0f);
                        continue;
                    }

                    float dstFactor = dst.a * (1f - sourceAlpha);
                    pixels[index] = new Color(
                        (color.r * sourceAlpha + dst.r * dstFactor) /
                            outAlpha,
                        (color.g * sourceAlpha + dst.g * dstFactor) /
                            outAlpha,
                        (color.b * sourceAlpha + dst.b * dstFactor) /
                            outAlpha,
                        outAlpha);
                }
            }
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
