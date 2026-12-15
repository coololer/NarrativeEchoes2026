using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 保存一份完整的叙事图的静态配置
    /// </summary>
    [CreateAssetMenu(
        fileName = "NarrativeGraph",
        menuName = "NarrativeEchoes/NEData/Narrative Graph")]
    public class NarrativeGraphData : ScriptableObject
    {
        //叙事图的稳定ID
        public string NarrativeId;
        //叙事图的入口节点ID
        public string StartNodeId;
        //保存整个图的全部节点
        [SerializeReference]
        public List<NarrativeNode> Nodes = new List<NarrativeNode>();
    }
}
