using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EndingStagePreset = NarrativeEchoes.UI.DuskCourtEndingPalette.EndingStagePreset;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 暮色回声庭的结局舞台调度：收到 EndingReachedEvent 或经 PlayEnding 调用后，
    /// 用一段可配置的过渡把天光、雾、后处理、植物与灯火、北端核心、证词灯与镜头
    /// 混合到目标结局预设。只做表现，不改动任何玩法状态；过渡开始时停用
    /// CameraFollow，避免镜头跟随覆盖结局构图。
    /// </summary>
    public sealed class DuskCourtEndingStager : MonoBehaviour
    {
        [Header("舞台引用")]
        [SerializeField]
        private Camera _camera;

        [SerializeField]
        private Behaviour _cameraFollow;

        [SerializeField]
        private Light _sun;

        [SerializeField]
        private Volume _volume;

        [SerializeField]
        private Renderer _sunDisc;

        [SerializeField]
        private Renderer[] _roseCrowns;

        [SerializeField]
        private Renderer[] _sageCrowns;

        [SerializeField]
        private Renderer[] _amberRenderers;

        [SerializeField]
        private Renderer[] _botanyRenderers;

        [SerializeField]
        private Renderer[] _canopyRenderers;

        [SerializeField]
        private Light[] _bayLights;

        [SerializeField]
        private Renderer[] _coreRenderers;

        [SerializeField]
        private Light _coreLight;

        [SerializeField]
        private Renderer[] _testimonyRenderers;

        [SerializeField]
        private Light[] _testimonyLights;

        [Header("过渡")]
        [SerializeField]
        [Min(0.05f)]
        private float _duration = 2.6f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly Color DormantGlowColor =
            new Color(0.09f, 0.105f, 0.135f);

        private MaterialPropertyBlock _block;
        private readonly EndingStagePreset _baseState =
            new EndingStagePreset();

        private EndingStagePreset _from;
        private EndingStagePreset _to;
        private EndingStagePreset _current;
        private Color[] _fromBotany;
        private Color[] _fromCanopy;
        private Color _fromSunDiscColor;
        private VolumeProfile _runtimeProfile;
        private float _elapsed;
        private bool _baseCaptured;
        private bool _hasState;
        private bool _isPlaying;
        private bool _cameraFollowStateCaptured;
        private bool _cameraFollowWasEnabled;

        /// <summary>当前是否正在播放结局过渡。</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>最近一次开始播放的结局 ID。</summary>
        public string CurrentEndingId { get; private set; } = string.Empty;

        // 延迟创建：MonoBehaviour 构造期不允许调用 Unity 原生构造
        private MaterialPropertyBlock Block
        {
            get
            {
                if (_block == null)
                {
                    _block = new MaterialPropertyBlock();
                }

                return _block;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EndingReachedEvent>(OnEndingReached);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EndingReachedEvent>(OnEndingReached);
            // 组件停用或场景卸载时复位播放状态，且不发布正常完成事件，
            // 避免面板在销毁期间收到回调或等待状态卡死
            _isPlaying = false;
        }

        private void Update()
        {
            if (!_isPlaying)
            {
                return;
            }

            Advance(Time.unscaledDeltaTime);
        }

        /// <summary>
        /// 开始从当前舞台状态过渡到指定结局。未登记的结局 ID 只告警并返回 false。
        /// </summary>
        public bool PlayEnding(string endingId)
        {
            if (!DuskCourtEndingPalette.TryGetPreset(
                endingId,
                out EndingStagePreset target))
            {
                Debug.LogWarning(
                    "[DuskCourtEndingStager] 未登记的结局 ID：" + endingId);
                return false;
            }

            EnsureBaseCaptured();

            if (_cameraFollow != null)
            {
                // 仅在首次停用前记录原始状态；演出途中重复触发不覆盖
                if (!_cameraFollowStateCaptured)
                {
                    _cameraFollowWasEnabled = _cameraFollow.enabled;
                    _cameraFollowStateCaptured = true;
                }

                _cameraFollow.enabled = false;
            }

            _from = _hasState ? _current.Clone() : _baseState.Clone();

            if (_camera != null)
            {
                // 起始镜头取相机此刻真实位姿，避免从头硬切
                _from.CameraPosition = _camera.transform.position;
                _from.CameraEuler = _camera.transform.eulerAngles;
                _from.CameraFov = _camera.fieldOfView;
            }

            _to = target;
            _fromBotany = CaptureRendererColors(_botanyRenderers);
            _fromCanopy = CaptureRendererColors(_canopyRenderers);
            _fromSunDiscColor =
                ReadDisplayedColor(_sunDisc, _baseState.SunColor);
            _elapsed = 0f;
            _isPlaying = true;
            CurrentEndingId = target.EndingId;

            ApplyStage(_from, 0f);
            _current = _from.Clone();
            _hasState = true;

            Debug.Log(
                "[DuskCourtEndingStager] 开始结局演出：" + target.EndingId);
            return true;
        }

        private void OnEndingReached(EndingReachedEvent evt)
        {
            PlayEnding(evt.EndingId);
        }

        private void Advance(float deltaTime)
        {
            if (!_isPlaying || _to == null)
            {
                return;
            }

            _elapsed += Mathf.Max(0f, deltaTime);
            float normalized = _duration <= 0f
                ? 1f
                : Mathf.Clamp01(_elapsed / _duration);
            float eased = Mathf.SmoothStep(0f, 1f, normalized);

            EndingStagePreset frame =
                EndingStagePreset.Lerp(_from, _to, eased);
            ApplyStage(frame, eased);
            _current = frame;

            if (normalized < 1f)
            {
                return;
            }

            FinishEnding();
        }

        private void FinishEnding()
        {
            // 只有确实在播放时才收尾，保证一次演出只发布一次完成事件
            if (!_isPlaying)
            {
                return;
            }

            string endingId = _to != null ? _to.EndingId : CurrentEndingId;
            _isPlaying = false;
            _elapsed = _duration;

            if (_to != null)
            {
                _current = _to.Clone();
            }

            Debug.Log(
                "[DuskCourtEndingStager] 结局演出完成：" + endingId);
            EventBus.Raise(new EndingStageCompletedEvent(endingId));
        }

        /// <summary>
        /// 恢复结局演出开始前记录的镜头跟随启用状态：原本启用则重新启用，
        /// 原本禁用则保持禁用；相机引用为空或从未记录过状态时安全返回 false。
        /// 重复调用安全，不改变 CameraFollow 的目标与参数。
        /// </summary>
        public bool RestoreFollowCamera()
        {
            if (_cameraFollow == null || !_cameraFollowStateCaptured)
            {
                return false;
            }

            _cameraFollow.enabled = _cameraFollowWasEnabled;
            _cameraFollowStateCaptured = false;
            return true;
        }

        private void EnsureBaseCaptured()
        {
            if (_baseCaptured)
            {
                return;
            }

            _baseCaptured = true;
            _baseState.EndingId = string.Empty;
            _baseState.SunColor = _sun != null ? _sun.color : Color.white;
            _baseState.SunIntensity = _sun != null ? _sun.intensity : 0f;
            _baseState.AmbientColor = RenderSettings.ambientLight;
            _baseState.FogColor = RenderSettings.fogColor;
            _baseState.FogDensity = RenderSettings.fogDensity;
            _baseState.ColorFilter = Color.white;

            VolumeProfile profile = ResolveProfile();

            if (profile != null)
            {
                if (profile.TryGet(out Vignette vignette))
                {
                    _baseState.VignetteIntensity = vignette.intensity.value;
                }

                if (profile.TryGet(out ColorAdjustments adjustments))
                {
                    _baseState.PostExposure = adjustments.postExposure.value;
                    _baseState.Saturation = adjustments.saturation.value;
                    _baseState.Contrast = adjustments.contrast.value;
                    _baseState.ColorFilter = adjustments.colorFilter.value;
                }
            }

            _baseState.RoseCrownColor =
                ReadSharedBaseColor(_roseCrowns, Color.white);
            _baseState.SageCrownColor =
                ReadSharedBaseColor(_sageCrowns, Color.white);
            _baseState.AmberGlowColor =
                ReadSharedBaseColor(_amberRenderers, Color.white);
            _baseState.BayLightColor =
                ReadLightColor(_bayLights, Color.white);
            _baseState.BayLightIntensity =
                ReadLightIntensity(_bayLights);
            _baseState.CoreGlowColor =
                ReadSharedBaseColor(_coreRenderers, DormantGlowColor);
            _baseState.CoreLightColor =
                _coreLight != null ? _coreLight.color : Color.white;
            _baseState.CoreLightIntensity =
                _coreLight != null ? _coreLight.intensity : 0f;
            _baseState.TestimonyGlowColor =
                ReadSharedBaseColor(_testimonyRenderers, DormantGlowColor);
            _baseState.TestimonyLightColor =
                ReadLightColor(_testimonyLights, new Color(1f, 0.72f, 0.46f));
            _baseState.TestimonyLightIntensity =
                ReadLightIntensity(_testimonyLights);

            Color[] botany = CaptureRendererColors(_botanyRenderers);
            Color[] canopy = CaptureRendererColors(_canopyRenderers);
            _baseState.BotanyTint =
                botany.Length > 0 ? botany[0] : Color.white;
            _baseState.CanopyTint =
                canopy.Length > 0 ? canopy[0] : Color.white;
        }

        private void ApplyStage(EndingStagePreset preset, float eased)
        {
            if (_sun != null)
            {
                _sun.color = preset.SunColor;
                _sun.intensity = preset.SunIntensity;
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = preset.AmbientColor;
            RenderSettings.fog = true;
            RenderSettings.fogColor = preset.FogColor;
            RenderSettings.fogDensity = preset.FogDensity;

            ApplyVolume(preset);
            ApplyTint(_roseCrowns, preset.RoseCrownColor);
            ApplyTint(_sageCrowns, preset.SageCrownColor);
            ApplyTint(_amberRenderers, preset.AmberGlowColor);
            ApplyTint(_coreRenderers, preset.CoreGlowColor);
            ApplyTint(_testimonyRenderers, preset.TestimonyGlowColor);

            if (_sunDisc != null)
            {
                Color discTarget =
                    _to != null ? _to.SunColor : preset.SunColor;
                ApplyTint(
                    _sunDisc,
                    Color.LerpUnclamped(
                        _fromSunDiscColor,
                        discTarget,
                        eased));
            }

            ApplyRendererTint(
                _botanyRenderers,
                _fromBotany,
                _to != null ? _to.BotanyTint : preset.BotanyTint,
                eased);
            ApplyRendererTint(
                _canopyRenderers,
                _fromCanopy,
                _to != null ? _to.CanopyTint : preset.CanopyTint,
                eased);

            ApplyLights(
                _bayLights,
                preset.BayLightColor,
                preset.BayLightIntensity);

            if (_coreLight != null)
            {
                _coreLight.color = preset.CoreLightColor;
                _coreLight.intensity = preset.CoreLightIntensity;
            }

            ApplyLights(
                _testimonyLights,
                preset.TestimonyLightColor,
                preset.TestimonyLightIntensity);

            if (_camera != null)
            {
                _camera.transform.position = preset.CameraPosition;
                _camera.transform.rotation = Quaternion.Euler(preset.CameraEuler);
                _camera.fieldOfView = preset.CameraFov;
            }
        }

        private void ApplyVolume(EndingStagePreset preset)
        {
            VolumeProfile profile = ResolveProfile();

            if (profile == null)
            {
                return;
            }

            if (profile.TryGet(out Vignette vignette))
            {
                vignette.active = true;
                vignette.intensity.Override(preset.VignetteIntensity);
            }

            if (profile.TryGet(out ColorAdjustments adjustments))
            {
                adjustments.active = true;
                adjustments.postExposure.Override(preset.PostExposure);
                adjustments.saturation.Override(preset.Saturation);
                adjustments.contrast.Override(preset.Contrast);
                adjustments.colorFilter.Override(preset.ColorFilter);
            }
        }

        private VolumeProfile ResolveProfile()
        {
            if (_volume == null || _volume.sharedProfile == null)
            {
                return null;
            }

            if (_runtimeProfile == null)
            {
                // 访问 profile 会克隆一份运行期实例，避免污染磁盘上的资产
                _runtimeProfile = _volume.profile;
            }

            return _runtimeProfile;
        }

        private void ApplyTint(Renderer[] renderers, Color color)
        {
            if (renderers == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                ApplyTint(renderers[i], color);
            }
        }

        private void ApplyTint(Renderer renderer, Color color)
        {
            if (renderer == null)
            {
                return;
            }

            Block.Clear();
            Block.SetColor(BaseColorId, color);
            renderer.SetPropertyBlock(Block);
        }

        private void ApplyRendererTint(
            Renderer[] renderers,
            Color[] from,
            Color target,
            float eased)
        {
            if (renderers == null)
            {
                return;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                {
                    continue;
                }

                Color start = from != null && i < from.Length
                    ? from[i]
                    : target;
                Color tint = Color.LerpUnclamped(start, target, eased);
                Block.Clear();
                // 植被卡片是透明裁剪材质，基色 Alpha 固定为 1 避免改变裁剪阈值
                Block.SetColor(
                    BaseColorId,
                    new Color(tint.r, tint.g, tint.b, 1f));
                renderers[i].SetPropertyBlock(Block);
            }
        }

        private static void ApplyLights(
            Light[] lights,
            Color color,
            float intensity)
        {
            if (lights == null)
            {
                return;
            }

            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] == null)
                {
                    continue;
                }

                lights[i].color = color;
                lights[i].intensity = intensity;
                // 零强度的证词灯直接禁用，避免占用 URP 逐物体附加灯配额
                lights[i].enabled = intensity > 0.001f;
            }
        }

        private static Color[] CaptureRendererColors(Renderer[] renderers)
        {
            if (renderers == null)
            {
                return new Color[0];
            }

            Color[] colors = new Color[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                colors[i] = ReadRendererColor(renderers[i]);
            }

            return colors;
        }

        private static Color ReadRendererColor(Renderer renderer)
        {
            if (renderer == null)
            {
                return Color.white;
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            block.Clear();
            renderer.GetPropertyBlock(block);

            if (!block.isEmpty && block.HasColor(BaseColorId))
            {
                return block.GetColor(BaseColorId);
            }

            if (renderer.sharedMaterial != null &&
                renderer.sharedMaterial.HasProperty(BaseColorId))
            {
                return renderer.sharedMaterial.GetColor(BaseColorId);
            }

            return Color.white;
        }

        private Color ReadDisplayedColor(
            Renderer renderer,
            Color fallback)
        {
            if (renderer == null)
            {
                return fallback;
            }

            Block.Clear();
            renderer.GetPropertyBlock(Block);

            if (!Block.isEmpty && Block.HasColor(BaseColorId))
            {
                return Block.GetColor(BaseColorId);
            }

            if (renderer.sharedMaterial != null &&
                renderer.sharedMaterial.HasProperty(BaseColorId))
            {
                return renderer.sharedMaterial.GetColor(BaseColorId);
            }

            return fallback;
        }

        private static Color ReadSharedBaseColor(
            Renderer[] renderers,
            Color fallback)
        {
            if (renderers == null)
            {
                return fallback;
            }

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null || renderer.sharedMaterial == null)
                {
                    continue;
                }

                if (renderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    return renderer.sharedMaterial.GetColor(BaseColorId);
                }
            }

            return fallback;
        }

        private static Color ReadLightColor(
            Light[] lights,
            Color fallback)
        {
            Light light = FirstLight(lights);
            return light != null ? light.color : fallback;
        }

        private static float ReadLightIntensity(Light[] lights)
        {
            Light light = FirstLight(lights);
            return light != null ? light.intensity : 0f;
        }

        private static Light FirstLight(Light[] lights)
        {
            if (lights == null)
            {
                return null;
            }

            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null)
                {
                    return lights[i];
                }
            }

            return null;
        }
    }
}
