using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 所有叙事节点的基础类型 提供稳定的节点身份标识
    /// </summary>
    [Serializable]
    public abstract class NarrativeNode
    {
        //节点唯一稳定 ID ，用于节点查找与连接
        public string NodeId;
    }
}