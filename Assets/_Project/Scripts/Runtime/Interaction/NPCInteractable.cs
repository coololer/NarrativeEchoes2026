using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// NPC 可交互对象。
    /// </summary>
    public class NPCInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField]
        private string npcName = "宝箱卫士";
        public void Interact()
        {
            Debug.Log(npcName + "此门非你所能开启", this);
        }
    }
}