using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 为暮色回声庭重建音频宿主，并统一音频资源的导入方式。
    /// </summary>
    internal static class DuskCourtAudioBuilder
    {
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string HostName = "DuskCourtAudioHost";

        private const string ExplorationMusicPath =
            AudioRoot + "/Music/Flower Valley.ogg";
        private const string BattleMusicPath =
            AudioRoot + "/Music/Petalguard Clash.ogg";
        private const string AmbiencePath =
            AudioRoot + "/Ambience/Meadow Canopy.ogg";
        private const string EndingSealPath =
            AudioRoot + "/Ambience/Open Valley Wind.ogg";
        private const string EndingRestartPath =
            AudioRoot + "/Ambience/Canopy Call 1.ogg";
        private const string EndingRetellPath =
            AudioRoot + "/Ambience/Crystal Chime 1.wav";

        private const string WindowOpenPath =
            AudioRoot + "/SFX/Ui/window_open.mp3";
        private const string WindowClosePath =
            AudioRoot + "/SFX/Ui/Petal Button Back.wav";
        private const string PickupPath =
            AudioRoot + "/SFX/Ui/Petal Button Confirm.wav";
        private const string BattleStartPath =
            AudioRoot + "/SFX/Combat/flag_wave.mp3";
        private const string VictoryPath =
            AudioRoot + "/SFX/Combat/holy_short.mp3";
        private const string DefeatPath =
            AudioRoot + "/SFX/Combat/rock_shatter.mp3";

        private const float ExplorationVolume = 0.45f;
        private const float BattleVolume = 0.5f;
        private const float AmbienceVolume = 0.35f;
        private const float EndingLayerVolume = 0.5f;

        public static void Build()
        {
            ApplyImportSettings();
            RemovePreviousHost();

            GameObject host = new GameObject(HostName);
            AudioSource exploration = CreateSource(
                host.transform,
                "ExplorationMusic",
                LoadClip(ExplorationMusicPath),
                true,
                ExplorationVolume);
            AudioSource battle = CreateSource(
                host.transform,
                "BattleMusic",
                LoadClip(BattleMusicPath),
                true,
                BattleVolume);
            AudioSource ambience = CreateSource(
                host.transform,
                "Ambience",
                LoadClip(AmbiencePath),
                true,
                AmbienceVolume);
            AudioSource sfx = CreateSource(
                host.transform,
                "Sfx",
                null,
                false,
                1f);
            AudioSource endingLayer = CreateSource(
                host.transform,
                "EndingLayer",
                null,
                true,
                EndingLayerVolume);

            DuskCourtAudioPresenter presenter =
                host.AddComponent<DuskCourtAudioPresenter>();
            SerializedObject serialized = new SerializedObject(presenter);
            serialized.FindProperty("_explorationMusic")
                .objectReferenceValue = exploration;
            serialized.FindProperty("_battleMusic")
                .objectReferenceValue = battle;
            serialized.FindProperty("_ambience")
                .objectReferenceValue = ambience;
            serialized.FindProperty("_sfx")
                .objectReferenceValue = sfx;
            serialized.FindProperty("_windowOpenClip")
                .objectReferenceValue = LoadClip(WindowOpenPath);
            serialized.FindProperty("_windowCloseClip")
                .objectReferenceValue = LoadClip(WindowClosePath);
            serialized.FindProperty("_pickupClip")
                .objectReferenceValue = LoadClip(PickupPath);
            serialized.FindProperty("_battleStartClip")
                .objectReferenceValue = LoadClip(BattleStartPath);
            serialized.FindProperty("_victoryClip")
                .objectReferenceValue = LoadClip(VictoryPath);
            serialized.FindProperty("_defeatClip")
                .objectReferenceValue = LoadClip(DefeatPath);
            serialized.FindProperty("_endingLayer")
                .objectReferenceValue = endingLayer;
            serialized.FindProperty("_endingSealClip")
                .objectReferenceValue = LoadClip(EndingSealPath);
            serialized.FindProperty("_endingRestartClip")
                .objectReferenceValue = LoadClip(EndingRestartPath);
            serialized.FindProperty("_endingRetellClip")
                .objectReferenceValue = LoadClip(EndingRetellPath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(host);
        }

        /// <summary>
        /// 长音乐与环境音用压缩内存、短音效即时解压；只在设置不符时重导。
        /// </summary>
        public static void ApplyImportSettings()
        {
            string[] guids = AssetDatabase.FindAssets(
                "t:AudioClip",
                new[] { AudioRoot });
            int reimported = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AudioImporter importer =
                    AssetImporter.GetAtPath(path) as AudioImporter;

                if (importer == null)
                {
                    continue;
                }

                bool isMusic = path.Contains("/Music/");
                bool isLongAmbience = path.Contains("/Ambience/") &&
                    IsLongClip(path);
                bool useCompressed = isMusic || isLongAmbience;
                AudioClipLoadType loadType = useCompressed
                    ? AudioClipLoadType.CompressedInMemory
                    : AudioClipLoadType.DecompressOnLoad;
                float quality = isMusic
                    ? 0.85f
                    : (isLongAmbience ? 0.8f : 0.7f);

                AudioImporterSampleSettings settings =
                    importer.defaultSampleSettings;
                bool changed =
                    settings.loadType != loadType ||
                    settings.compressionFormat !=
                        AudioCompressionFormat.Vorbis ||
                    !settings.preloadAudioData ||
                    Mathf.Abs(settings.quality - quality) > 0.01f ||
                    importer.loadInBackground != isMusic;

                if (!changed)
                {
                    continue;
                }

                settings.loadType = loadType;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = quality;
                settings.preloadAudioData = true;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = isMusic;
                importer.SaveAndReimport();
                reimported++;
            }

            if (reimported > 0)
            {
                Debug.Log(
                    "[DuskCourtAudioBuilder] 已更新音频导入设置：" +
                    reimported + " 个。");
            }
        }

        private static bool IsLongClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            return clip != null && clip.length >= 10f;
        }

        private static AudioSource CreateSource(
            Transform parent,
            string name,
            AudioClip clip,
            bool loop,
            float volume)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.clip = clip;
            return source;
        }

        private static AudioClip LoadClip(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);

            if (clip == null)
            {
                throw new System.InvalidOperationException(
                    "找不到音频资源：" + path);
            }

            return clip;
        }

        private static void RemovePreviousHost()
        {
            GameObject[] roots =
                UnityEngine.SceneManagement.SceneManager
                    .GetActiveScene()
                    .GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == HostName)
                {
                    Object.DestroyImmediate(roots[i]);
                    return;
                }
            }
        }
    }
}
