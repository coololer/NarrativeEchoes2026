using UnityEngine;
using NarrativeEchoes.Narrative;
using UnityEditor;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 负责保存叙事图资产
    /// </summary>
    public static class GraphSaveUtility
    {
        //保存指定的叙事图资产
        public static void Save(NarrativeGraphData graphData)
        {
            if (graphData == null)
            {
                Debug.LogWarning("保存失败 当前没有选中的叙事图");
                return;
            }
            //标记资产已修改
            EditorUtility.SetDirty(graphData);
            //保存指定资产
            AssetDatabase.SaveAssetIfDirty(graphData);
            Debug.Log($"叙事图保存成功：{graphData.name}");
        }
    }
}