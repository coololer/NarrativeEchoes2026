using System;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 对话节点，负责保存一段对话内容
    /// </summary>
    [Serializable]
    public sealed class DialogueNode : NarrativeNode
    {
        //对话角色名称
        public string Speaker;
        //对话正文
        public string Text;
        //对话结束 进入下一个节点ID
        public string NextNodeId;
    }
}
