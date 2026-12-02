using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 交互检测器。
    /// </summary>
    public class InteractionDetector : MonoBehaviour
    {
        [SerializeField]
        private float interactRange = 2.5f;
        [SerializeField]
        private LayerMask interactableLayer;
        private IInteractable currentTarget;

        // Update is called once per frame
        void Update()
        {
            DetectTarget();

            if (Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryInteract();
            }   
        }

        private void DetectTarget()
        {
            currentTarget = null;
            Collider[] hits = Physics.OverlapSphere(transform.position, interactRange, interactableLayer);

            float nearestSqr = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                IInteractable candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null)
                {
                    continue;   // 该碰撞体没有实现接口，跳过而不是放弃整轮检测
                }

                float sqr = (hits[i].transform.position - transform.position).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearestSqr = sqr;
                    currentTarget = candidate;
                }
            }
        }


        private void TryInteract()
        {
            if (currentTarget == null)
            {
                return;
            }
            currentTarget.Interact();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, interactRange);
        }
    }
}
