using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace NarrativeEchoes.EditorTools
{
    /// <summary>
    /// 生成中文字体回退资产。解决「编辑器里中文正常、打包后全部显示为方块」的问题：
    /// Unity 6 的 uGUI 2.0 在编辑器内会对缺失字形做系统字体兜底，打包后没有这层兜底，
    /// 因此必须把中文字体资产注册进 TMP 的全局回退列表。
    /// 首次打开工程时自动执行一次，也可从 Tools 菜单手动重跑。
    /// </summary>
    public static class ChineseFontFallbackSetup
    {
        private const string FontDir = "Assets/_Project/Art/Fonts";
        private const string SourceFontPath = FontDir + "/NotoSansSC-VF.ttf";
        private const string FontAssetPath = FontDir + "/NotoSansSC SDF.asset";
        private const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        private const string SessionKey = "NE.ChineseFontSetup.Attempted";

        private const int SamplingPointSize = 90;
        private const int AtlasPadding = 9;
        private const int AtlasWidth = 1024;
        private const int AtlasHeight = 1024;

        /// <summary>
        /// 域重载后检查字体资产是否存在，缺失则自动补建一次。
        /// </summary>
        [InitializeOnLoadMethod]
        private static void AutoRunOnce()
        {
            if (System.IO.File.Exists(FontAssetPath))
            {
                return;
            }

            if (SessionState.GetBool(SessionKey, false))
            {
                return;
            }

            SessionState.SetBool(SessionKey, true);
            EditorApplication.delayCall += () => Build(false);
        }

        [MenuItem("Tools/叙事回响/生成中文字体回退")]
        private static void BuildFromMenu()
        {
            Build(true);
        }

        private static void Build(bool verbose)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!EnsureSourceFontImported())
            {
                return;
            }

            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (source == null)
            {
                Debug.LogError("[FontSetup] 未找到源字体：" + SourceFontPath + "，请确认字体文件已导入工程");
                return;
            }

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                source,
                SamplingPointSize,
                AtlasPadding,
                GlyphRenderMode.SDFAA,
                AtlasWidth,
                AtlasHeight,
                AtlasPopulationMode.Dynamic,
                true);

            if (fontAsset == null)
            {
                Debug.LogError("[FontSetup] 字体资产生成失败，源字体可能不受支持：" + SourceFontPath);
                return;
            }

            // 实测能否栅格化汉字。变量字体若不被支持，这里会返回缺失字符，此时不应注册回退
            string probe = "叙事回响宝箱卫士按与交谈拾取古旧钥匙认识世界选择";
            if (!fontAsset.TryAddCharacters(probe, out string missing) || !string.IsNullOrEmpty(missing))
            {
                Debug.LogError("[FontSetup] 该字体无法生成汉字字形，缺失：" + missing
                    + "。请改用静态 TTF（如 Noto Sans SC Regular / 思源黑体）替换 " + SourceFontPath);
                Object.DestroyImmediate(fontAsset);
                return;
            }

            fontAsset.name = "NotoSansSC SDF";
            AssetDatabase.CreateAsset(fontAsset, FontAssetPath);

            // 材质与图集是字体资产的子资源，必须一并写入，否则重新打开工程会丢
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                fontAsset.atlasTextures[i].name = fontAsset.name + " Atlas " + i;
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
            }

            bool registered = RegisterFallback(fontAsset);

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (verbose || registered)
            {
                Debug.Log("[FontSetup] 已生成 " + FontAssetPath
                    + "（图集 " + fontAsset.atlasTextures.Length + " 张），回退注册：" + (registered ? "成功" : "已存在"));
            }
        }

        /// <summary>
        /// 确保源字体的导入设置支持运行时烘焙字形：
        /// includeFontData 必须为 true（否则字体数据不随包发布），字符集必须为 Dynamic。
        /// </summary>
        private static bool EnsureSourceFontImported()
        {
            if (!System.IO.File.Exists(SourceFontPath))
            {
                Debug.LogError("[FontSetup] 字体文件不存在：" + SourceFontPath);
                return false;
            }

            AssetDatabase.ImportAsset(SourceFontPath, ImportAssetOptions.ForceUpdate);

            TrueTypeFontImporter importer = AssetImporter.GetAtPath(SourceFontPath) as TrueTypeFontImporter;
            if (importer == null)
            {
                Debug.LogError("[FontSetup] 无法获取字体导入器，请确认该文件为可识别的字体格式：" + SourceFontPath);
                return false;
            }

            bool changed = false;

            if (!importer.includeFontData)
            {
                importer.includeFontData = true;
                changed = true;
            }

            if (importer.fontTextureCase != FontTextureCase.Dynamic)
            {
                importer.fontTextureCase = FontTextureCase.Dynamic;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return true;
        }

        /// <summary>
        /// 把字体资产加入 TMP 全局回退列表，已存在则跳过。
        /// </summary>
        private static bool RegisterFallback(TMP_FontAsset fontAsset)
        {
            ScriptableObject settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SettingsPath);
            if (settings == null)
            {
                Debug.LogWarning("[FontSetup] 未找到 TMP Settings：" + SettingsPath);
                return false;
            }

            SerializedObject so = new SerializedObject(settings);
            SerializedProperty list = so.FindProperty("m_fallbackFontAssets");
            if (list == null)
            {
                Debug.LogWarning("[FontSetup] TMP Settings 中不存在 m_fallbackFontAssets 字段");
                return false;
            }

            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == fontAsset)
                {
                    return false;
                }
            }

            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = fontAsset;
            so.ApplyModifiedProperties();

            return true;
        }
    }
}
