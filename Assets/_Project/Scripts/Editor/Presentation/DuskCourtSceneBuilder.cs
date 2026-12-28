using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NarrativeEchoes.Editor.Presentation
{
    /// <summary>
    /// 一键重建暮色回声庭的第一阶段可运行纵切片。
    /// </summary>
    public static class DuskCourtSceneBuilder
    {
        private const string ScenePath =
            "Assets/_Project/Scenes/TestPlayground.unity";

        [MenuItem("NarrativeEchoes/Presentation/Build Dusk Court Slice")]
        public static void Build()
        {
            DuskCourtAssetFactory.PrepareAll();
            LiyinRigBaker.Author();
            GuardianRigBaker.Author();
            DuskCourtPropBaker.Author();
            DuskCourtFoliageAuthor.Author();
            EditorSceneManager.OpenScene(ScenePath);
            Camera stageCamera = Camera.main;

            if (stageCamera == null)
            {
                throw new System.InvalidOperationException(
                    "测试场景缺少 Main Camera。");
            }

            DuskCourtEnvironmentBuilder.Build(stageCamera);
            DuskCourtActorBuilder.Build();
            DuskCourtStageBuilder.Build();
            DuskCourtNarrativeBuilder.Build();
            DuskCourtPickupBuilder.Build();
            DuskCourtUiBuilder.Build();
            DuskCourtArchiveUiBuilder.Build();
            DuskCourtAudioBuilder.Build();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[DuskCourtSceneBuilder] 暮色回声庭纵切片已保存。");
        }
    }
}
