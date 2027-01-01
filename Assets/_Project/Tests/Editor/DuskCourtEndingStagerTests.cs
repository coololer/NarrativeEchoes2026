using System.Reflection;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EndingStagePreset =
    NarrativeEchoes.UI.DuskCourtEndingPalette.EndingStagePreset;

namespace NarrativeEchoes.Tests
{
    public class DuskCourtEndingStagerTests
    {
        private DuskCourtEndingStager _stager;
        private GameObject _hostObject;
        private GameObject _cameraObject;
        private GameObject _followObject;
        private GameObject _sunObject;
        private GameObject _volumeObject;
        private GameObject _coreLightObject;
        private GameObject _testimonyObject;

        private Camera _camera;
        private CameraFollow _cameraFollow;
        private Light _sun;
        private Volume _volume;
        private Light _coreLight;
        private Light _testimonyLight;
        private VolumeProfile _profile;

        private AmbientMode _originAmbientMode;
        private Color _originAmbient;
        private bool _originFog;
        private Color _originFogColor;
        private float _originFogDensity;
        private int _completedCount;
        private string _completedEndingId;

        [SetUp]
        public void SetUp()
        {
            _originAmbientMode = RenderSettings.ambientMode;
            _originAmbient = RenderSettings.ambientLight;
            _originFog = RenderSettings.fog;
            _originFogColor = RenderSettings.fogColor;
            _originFogDensity = RenderSettings.fogDensity;
            EventBus.ClearAll();

            _cameraObject = new GameObject("TestCamera");
            _cameraObject.transform.position = new Vector3(1f, 2f, 3f);
            _camera = _cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 60f;
            _followObject = new GameObject("TestFollow");
            _cameraFollow = _followObject.AddComponent<CameraFollow>();

            _sunObject = new GameObject("TestSun");
            _sun = _sunObject.AddComponent<Light>();
            _sun.type = LightType.Directional;
            _sun.color = new Color(1f, 0.74f, 0.56f);
            _sun.intensity = 1.05f;

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            Vignette vignette = _profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            ColorAdjustments adjustments =
                _profile.Add<ColorAdjustments>(true);
            adjustments.postExposure.Override(0f);
            adjustments.saturation.Override(0f);
            adjustments.contrast.Override(0f);
            adjustments.colorFilter.Override(Color.white);

            _volumeObject = new GameObject("TestVolume");
            _volume = _volumeObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.sharedProfile = _profile;

            _coreLightObject = new GameObject("TestCoreLight");
            _coreLight = _coreLightObject.AddComponent<Light>();
            _coreLight.type = LightType.Point;
            _coreLight.color = new Color(0.62f, 0.79f, 0.96f);
            _coreLight.intensity = 0.35f;

            _testimonyObject = new GameObject("TestTestimonyLight");
            _testimonyLight = _testimonyObject.AddComponent<Light>();
            _testimonyLight.type = LightType.Point;
            _testimonyLight.color = new Color(1f, 0.72f, 0.46f);
            _testimonyLight.intensity = 0f;
            _testimonyLight.enabled = false;

            _hostObject = new GameObject("TestStager");
            _stager = _hostObject.AddComponent<DuskCourtEndingStager>();
            SetField("_camera", _camera);
            SetField("_cameraFollow", _cameraFollow);
            SetField("_sun", _sun);
            SetField("_volume", _volume);
            SetField("_coreLight", _coreLight);
            SetField("_testimonyLights", new[] { _testimonyLight });
            SetField("_duration", 1f);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            RenderSettings.ambientMode = _originAmbientMode;
            RenderSettings.ambientLight = _originAmbient;
            RenderSettings.fog = _originFog;
            RenderSettings.fogColor = _originFogColor;
            RenderSettings.fogDensity = _originFogDensity;

            if (_hostObject != null) Object.DestroyImmediate(_hostObject);
            if (_cameraObject != null) Object.DestroyImmediate(_cameraObject);
            if (_followObject != null) Object.DestroyImmediate(_followObject);
            if (_sunObject != null) Object.DestroyImmediate(_sunObject);
            if (_volumeObject != null) Object.DestroyImmediate(_volumeObject);
            if (_coreLightObject != null) Object.DestroyImmediate(_coreLightObject);
            if (_testimonyObject != null) Object.DestroyImmediate(_testimonyObject);
            if (_profile != null) Object.DestroyImmediate(_profile);
        }

        [Test]
        public void Palette_UnknownEnding_ReturnsFalse()
        {
            bool found = DuskCourtEndingPalette.TryGetPreset(
                "ending_unknown",
                out EndingStagePreset preset);

            Assert.IsFalse(found);
            Assert.IsNull(preset);
        }

        [Test]
        public void Palette_KnownEndings_AreDistinct()
        {
            Assert.IsTrue(DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.SealEndingId,
                out EndingStagePreset seal));
            Assert.IsTrue(DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RestartEndingId,
                out EndingStagePreset restart));
            Assert.IsTrue(DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RetellEndingId,
                out EndingStagePreset retell));

            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, seal.EndingId);
            Assert.AreEqual(
                DuskCourtEndingPalette.RestartEndingId,
                restart.EndingId);
            Assert.AreEqual(DuskCourtEndingPalette.RetellEndingId, retell.EndingId);
            Assert.That(
                seal.SunIntensity,
                Is.LessThan(restart.SunIntensity));
            Assert.That(
                retell.TestimonyLightIntensity,
                Is.GreaterThan(seal.TestimonyLightIntensity));
            Assert.AreNotEqual(seal.CameraPosition, restart.CameraPosition);
            Assert.AreNotEqual(seal.FogDensity, restart.FogDensity);
        }

        [Test]
        public void Lerp_Endpoints_MatchFromAndTo()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.SealEndingId,
                out EndingStagePreset from);
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RestartEndingId,
                out EndingStagePreset to);

            EndingStagePreset start = EndingStagePreset.Lerp(from, to, 0f);
            EndingStagePreset end = EndingStagePreset.Lerp(from, to, 1f);

            AssertColorsEqual(from.SunColor, start.SunColor);
            Assert.AreEqual(from.SunIntensity, start.SunIntensity, 1e-4f);
            Assert.AreEqual(from.CameraPosition, start.CameraPosition);
            Assert.AreEqual(from.FogDensity, start.FogDensity, 1e-4f);

            AssertColorsEqual(to.SunColor, end.SunColor);
            Assert.AreEqual(to.SunIntensity, end.SunIntensity, 1e-4f);
            Assert.AreEqual(to.CameraPosition, end.CameraPosition);
            Assert.AreEqual(to.FogDensity, end.FogDensity, 1e-4f);
            Assert.AreEqual(to.EndingId, end.EndingId);
        }

        [Test]
        public void Lerp_Midpoint_IsHalfway()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.SealEndingId,
                out EndingStagePreset from);
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RestartEndingId,
                out EndingStagePreset to);

            EndingStagePreset mid = EndingStagePreset.Lerp(from, to, 0.5f);

            Assert.AreEqual(
                (from.SunIntensity + to.SunIntensity) * 0.5f,
                mid.SunIntensity,
                1e-4f);
            Assert.AreEqual(
                (from.FogDensity + to.FogDensity) * 0.5f,
                mid.FogDensity,
                1e-4f);
            Assert.AreEqual(
                Vector3.LerpUnclamped(from.CameraPosition, to.CameraPosition, 0.5f),
                mid.CameraPosition);
        }

        [Test]
        public void Clone_MutatingCopy_DoesNotAffectSource()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.SealEndingId,
                out EndingStagePreset source);
            EndingStagePreset copy = source.Clone();

            copy.SunIntensity = 99f;
            copy.CameraPosition = Vector3.zero;

            Assert.AreEqual(0.55f, source.SunIntensity, 1e-4f);
            Assert.AreNotEqual(Vector3.zero, source.CameraPosition);
        }

        [Test]
        public void PlayEnding_UnknownId_ReturnsFalseAndDoesNothing()
        {
            Vector3 beforePosition = _camera.transform.position;

            bool played = _stager.PlayEnding("ending_unknown");

            Assert.IsFalse(played);
            Assert.IsFalse(_stager.IsPlaying);
            Assert.IsTrue(_cameraFollow.enabled);
            Assert.AreEqual(beforePosition, _camera.transform.position);
        }

        [Test]
        public void PlayEnding_Seal_AppliesPresetAfterDuration()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.SealEndingId,
                out EndingStagePreset seal);

            bool played = _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);

            Assert.IsTrue(played);
            Assert.IsTrue(_stager.IsPlaying);
            Assert.IsFalse(_cameraFollow.enabled);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, _stager.CurrentEndingId);

            Advance(1f);

            Assert.IsFalse(_stager.IsPlaying);
            AssertColorsEqual(seal.SunColor, _sun.color);
            Assert.AreEqual(seal.SunIntensity, _sun.intensity, 1e-3f);
            AssertColorsEqual(seal.AmbientColor, RenderSettings.ambientLight);
            AssertColorsEqual(seal.FogColor, RenderSettings.fogColor);
            Assert.AreEqual(seal.FogDensity, RenderSettings.fogDensity, 1e-5f);
            Assert.AreEqual(seal.CameraPosition, _camera.transform.position);
            Assert.AreEqual(seal.CameraFov, _camera.fieldOfView, 1e-3f);
            Assert.AreEqual(
                seal.CameraEuler.x,
                _camera.transform.eulerAngles.x,
                1e-2f);
            Assert.AreEqual(
                seal.CoreLightIntensity,
                _coreLight.intensity,
                1e-3f);
            AssertColorsEqual(seal.CoreLightColor, _coreLight.color);
            Assert.IsFalse(_testimonyLight.enabled);
            Assert.AreEqual(0f, _testimonyLight.intensity, 1e-4f);

            VolumeProfile runtimeProfile = _volume.profile;
            Assert.IsTrue(runtimeProfile.TryGet(out Vignette vignette));
            Assert.IsTrue(runtimeProfile.TryGet(out ColorAdjustments adjustments));
            Assert.AreEqual(seal.VignetteIntensity, vignette.intensity.value, 1e-3f);
            Assert.AreEqual(seal.PostExposure, adjustments.postExposure.value, 1e-3f);
            Assert.AreEqual(seal.Saturation, adjustments.saturation.value, 1e-3f);
            Assert.AreEqual(seal.Contrast, adjustments.contrast.value, 1e-3f);
            AssertColorsEqual(seal.ColorFilter, adjustments.colorFilter.value);
        }

        [Test]
        public void PlayEnding_Retell_EnablesTestimonyLights()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RetellEndingId,
                out EndingStagePreset retell);

            _stager.PlayEnding(DuskCourtEndingPalette.RetellEndingId);
            Advance(1f);

            Assert.IsTrue(_testimonyLight.enabled);
            Assert.AreEqual(
                retell.TestimonyLightIntensity,
                _testimonyLight.intensity,
                1e-3f);
            AssertColorsEqual(
                retell.TestimonyLightColor,
                _testimonyLight.color);
        }

        [Test]
        public void PlayEnding_MidTransition_IsInterpolated()
        {
            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Advance(0.5f);

            Assert.IsTrue(_stager.IsPlaying);
            Assert.AreEqual(0.8f, _sun.intensity, 1e-3f);
            Assert.AreEqual(55f, _camera.fieldOfView, 1e-3f);
        }

        [Test]
        public void PlayEnding_SecondEnding_TransitionsFromCurrentStage()
        {
            DuskCourtEndingPalette.TryGetPreset(
                DuskCourtEndingPalette.RestartEndingId,
                out EndingStagePreset restart);

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Advance(1f);
            _stager.PlayEnding(DuskCourtEndingPalette.RestartEndingId);
            Advance(1f);

            Assert.AreEqual(restart.SunIntensity, _sun.intensity, 1e-3f);
            Assert.AreEqual(restart.CameraPosition, _camera.transform.position);
            Assert.AreEqual(restart.CameraFov, _camera.fieldOfView, 1e-3f);
            Assert.AreEqual(
                restart.CoreLightIntensity,
                _coreLight.intensity,
                1e-3f);
            Assert.IsFalse(_testimonyLight.enabled);
        }

        [Test]
        public void EndingReachedEvent_TriggersAndUnsubscribes()
        {
            InvokeLifecycle("OnEnable");

            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.RestartEndingId));

            Assert.IsTrue(_stager.IsPlaying);
            Assert.AreEqual(
                DuskCourtEndingPalette.RestartEndingId,
                _stager.CurrentEndingId);

            InvokeLifecycle("OnDisable");
            EventBus.Raise(new EndingReachedEvent(
                DuskCourtEndingPalette.SealEndingId));

            Assert.AreEqual(
                DuskCourtEndingPalette.RestartEndingId,
                _stager.CurrentEndingId);
        }

        [Test]
        public void FinishEnding_PublishesCompletedEventOnce()
        {
            _completedCount = 0;
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Advance(1f);
            Advance(1f);
            InvokePrivate("FinishEnding");

            Assert.AreEqual(1, _completedCount);
            Assert.IsFalse(_stager.IsPlaying);
        }

        [Test]
        public void FinishEnding_CompletedEventCarriesEndingId()
        {
            _completedCount = 0;
            _completedEndingId = null;
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            _stager.PlayEnding(DuskCourtEndingPalette.RetellEndingId);
            Advance(1f);

            Assert.AreEqual(1, _completedCount);
            Assert.AreEqual(
                DuskCourtEndingPalette.RetellEndingId,
                _completedEndingId);
            Assert.IsFalse(_stager.IsPlaying);
        }

        [Test]
        public void Advance_BeforeFinish_DoesNotPublishCompletedEvent()
        {
            _completedCount = 0;
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Advance(0.5f);

            Assert.IsTrue(_stager.IsPlaying);
            Assert.AreEqual(0, _completedCount);
            Assert.IsNull(_completedEndingId);
        }

        [Test]
        public void PlayEnding_UnknownId_DoesNotPublishCompletedEvent()
        {
            _completedCount = 0;
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            bool played = _stager.PlayEnding("ending_unknown");
            Advance(2f);

            Assert.IsFalse(played);
            Assert.AreEqual(0, _completedCount);
        }

        [Test]
        public void OnDisable_ResetsIsPlaying_AndDoesNotPublishCompletedEvent()
        {
            _completedCount = 0;
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Assert.IsTrue(_stager.IsPlaying);

            InvokeLifecycle("OnDisable");

            Assert.IsFalse(_stager.IsPlaying);
            Assert.AreEqual(0, _completedCount);

            Advance(1f);
            Assert.AreEqual(0, _completedCount);
        }

        [Test]
        public void RestoreFollowCamera_RestoresOriginallyEnabledState()
        {
            _cameraFollow.enabled = true;

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Assert.IsFalse(_cameraFollow.enabled);

            Assert.IsTrue(_stager.RestoreFollowCamera());
            Assert.IsTrue(_cameraFollow.enabled);

            // 重复调用安全：不会再次改动状态
            Assert.IsFalse(_stager.RestoreFollowCamera());
            Assert.IsTrue(_cameraFollow.enabled);
        }

        [Test]
        public void RestoreFollowCamera_OriginallyDisabled_StaysDisabled()
        {
            _cameraFollow.enabled = false;

            _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);
            Assert.IsFalse(_cameraFollow.enabled);

            Assert.IsTrue(_stager.RestoreFollowCamera());
            Assert.IsFalse(_cameraFollow.enabled);
        }

        [Test]
        public void RestoreFollowCamera_NullCameraFollow_IsSafe()
        {
            Assert.IsFalse(_stager.RestoreFollowCamera());

            SetField("_cameraFollow", null);
            bool played = _stager.PlayEnding(DuskCourtEndingPalette.SealEndingId);

            Assert.IsTrue(played);
            Assert.IsTrue(_stager.IsPlaying);
            Assert.IsFalse(_stager.RestoreFollowCamera());
        }

        private void OnStageCompleted(EndingStageCompletedEvent evt)
        {
            _completedCount++;
            _completedEndingId = evt.EndingId;
        }

        private void InvokePrivate(string methodName)
        {
            MethodInfo method = typeof(DuskCourtEndingStager).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "找不到方法：" + methodName);
            method.Invoke(_stager, null);
        }

        private void Advance(float deltaTime)
        {
            MethodInfo method = typeof(DuskCourtEndingStager).GetMethod(
                "Advance",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "找不到 Advance 方法");
            method.Invoke(_stager, new object[] { deltaTime });
        }

        private void InvokeLifecycle(string methodName)
        {
            MethodInfo method = typeof(DuskCourtEndingStager).GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "找不到方法：" + methodName);
            method.Invoke(_stager, null);
        }

        private void SetField(string fieldName, object value)
        {
            FieldInfo field = typeof(DuskCourtEndingStager).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "找不到字段：" + fieldName);
            field.SetValue(_stager, value);
        }

        private static void AssertColorsEqual(Color expected, Color actual)
        {
            Assert.AreEqual(expected.r, actual.r, 1e-3f);
            Assert.AreEqual(expected.g, actual.g, 1e-3f);
            Assert.AreEqual(expected.b, actual.b, 1e-3f);
            Assert.AreEqual(expected.a, actual.a, 1e-3f);
        }
    }
}
