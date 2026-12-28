using NarrativeEchoes.Core;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 暮色回声庭的音频表现层：按事件切换探索/战斗音乐，并播放界面、拾取与战斗短音效。
    /// 只订阅事件并驱动音源，不改动战斗、任务或叙事状态。
    /// </summary>
    public sealed class DuskCourtAudioPresenter : MonoBehaviour
    {
        [Header("循环音源")]
        [SerializeField]
        private AudioSource _explorationMusic;

        [SerializeField]
        private AudioSource _battleMusic;

        [SerializeField]
        private AudioSource _ambience;

        [Header("短音效")]
        [SerializeField]
        private AudioSource _sfx;

        [SerializeField]
        private AudioClip _windowOpenClip;

        [SerializeField]
        private AudioClip _windowCloseClip;

        [SerializeField]
        private AudioClip _pickupClip;

        [SerializeField]
        private AudioClip _battleStartClip;

        [SerializeField]
        private AudioClip _victoryClip;

        [SerializeField]
        private AudioClip _defeatClip;

        [Header("切换")]
        [SerializeField]
        [Min(0.05f)]
        private float _fadeDuration = 0.8f;

        private float _explorationBaseVolume;
        private float _battleBaseVolume;
        private float _explorationTargetVolume;
        private float _battleTargetVolume;
        private bool _windowOpen;

        private void Awake()
        {
            _explorationBaseVolume = _explorationMusic != null
                ? _explorationMusic.volume
                : 0f;
            _battleBaseVolume = _battleMusic != null
                ? _battleMusic.volume
                : 0f;

            if (_battleMusic != null)
            {
                // 战斗音乐只在开战后淡入，初始保持静音
                _battleMusic.volume = 0f;
            }

            _explorationTargetVolume = _explorationBaseVolume;
            _battleTargetVolume = 0f;
        }

        private void OnEnable()
        {
            EnsureLoopingSourcesPlaying();
            EventBus.Subscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Subscribe<BattleEndedEvent>(OnBattleEnded);
            EventBus.Subscribe<UIWindowStateChangedEvent>(
                OnWindowStateChanged);
            EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Unsubscribe<BattleEndedEvent>(OnBattleEnded);
            EventBus.Unsubscribe<UIWindowStateChangedEvent>(
                OnWindowStateChanged);
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime / _fadeDuration;

            if (_explorationMusic != null)
            {
                _explorationMusic.volume = Mathf.MoveTowards(
                    _explorationMusic.volume,
                    _explorationTargetVolume,
                    step * _explorationBaseVolume);
            }

            if (_battleMusic != null)
            {
                _battleMusic.volume = Mathf.MoveTowards(
                    _battleMusic.volume,
                    _battleTargetVolume,
                    step * _battleBaseVolume);

                if (_battleTargetVolume <= 0f &&
                    _battleMusic.volume <= 0.0001f &&
                    _battleMusic.isPlaying)
                {
                    // 淡出结束后停掉战斗音乐，避免静音循环继续解码
                    _battleMusic.Stop();
                }
            }
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            _explorationTargetVolume = 0f;
            _battleTargetVolume = _battleBaseVolume;

            if (_battleMusic != null && _battleMusic.clip != null)
            {
                _battleMusic.volume = 0f;
                _battleMusic.Play();
            }

            PlaySfx(_battleStartClip);
        }

        private void OnBattleEnded(BattleEndedEvent evt)
        {
            _battleTargetVolume = 0f;
            _explorationTargetVolume = _explorationBaseVolume;
            PlaySfx(evt.IsVictory ? _victoryClip : _defeatClip);
        }

        private void OnWindowStateChanged(UIWindowStateChangedEvent evt)
        {
            if (evt.IsAnyOpen == _windowOpen)
            {
                return;
            }

            _windowOpen = evt.IsAnyOpen;
            PlaySfx(evt.IsAnyOpen ? _windowOpenClip : _windowCloseClip);
        }

        private void OnItemPickedUp(ItemPickedUpEvent evt)
        {
            PlaySfx(_pickupClip);
        }

        private void EnsureLoopingSourcesPlaying()
        {
            StartLoopingSource(_explorationMusic);
            StartLoopingSource(_ambience);
        }

        private static void StartLoopingSource(AudioSource source)
        {
            if (source != null && source.clip != null && !source.isPlaying)
            {
                source.Play();
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (_sfx == null || clip == null)
            {
                return;
            }

            _sfx.PlayOneShot(clip);
        }
    }
}
