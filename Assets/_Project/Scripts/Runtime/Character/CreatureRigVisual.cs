using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 守护者静态待机表现：按配置相位播放循环 Idle，让多只守护者的呼吸错开。
    /// </summary>
    public sealed class CreatureRigVisual : MonoBehaviour
    {
        [SerializeField] private float _idlePhase;

        private Animator _animator;
        private int _idleHash;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _idleHash = Animator.StringToHash("Idle");
        }

        private void OnEnable()
        {
            if (_animator == null)
            {
                return;
            }

            _animator.Play(_idleHash, 0, Mathf.Repeat(_idlePhase, 1f));
            _animator.Update(0f);
        }
    }
}
