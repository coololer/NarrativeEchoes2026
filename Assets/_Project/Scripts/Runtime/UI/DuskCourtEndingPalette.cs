using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 暮色回声庭三个结局的舞台预设：灯光、环境、雾、后处理、植物与灯火颜色、
    /// 北端核心与证词灯、以及结局构图镜头。所有值都是过渡完成后的绝对目标值。
    /// 只描述"长什么样"，不持有任何玩法状态。
    /// </summary>
    public static class DuskCourtEndingPalette
    {
        public const string SealEndingId = "ending_seal";
        public const string RestartEndingId = "ending_restart";
        public const string RetellEndingId = "ending_retell";

        /// <summary>
        /// 一个结局的舞台状态。既作为三个结局的目标预设，也作为过渡起点与基础状态的快照容器。
        /// </summary>
        public sealed class EndingStagePreset
        {
            public string EndingId;

            public Color SunColor;
            public float SunIntensity;

            public Color AmbientColor;
            public Color FogColor;
            public float FogDensity;

            public float VignetteIntensity;
            public float PostExposure;
            public float Saturation;
            public float Contrast;
            public Color ColorFilter;

            public Color RoseCrownColor;
            public Color SageCrownColor;
            public Color AmberGlowColor;
            public Color BotanyTint;
            public Color CanopyTint;

            public Color BayLightColor;
            public float BayLightIntensity;

            public Color CoreGlowColor;
            public Color CoreLightColor;
            public float CoreLightIntensity;
            public Color TestimonyGlowColor;
            public Color TestimonyLightColor;
            public float TestimonyLightIntensity;

            public Vector3 CameraPosition;
            public Vector3 CameraEuler;
            public float CameraFov;

            /// <summary>浅拷贝：用于过渡起点与当前状态快照。</summary>
            public EndingStagePreset Clone()
            {
                return (EndingStagePreset)MemberwiseClone();
            }

            /// <summary>按 t（0 → from，1 → to）在两组舞台状态之间插值。</summary>
            public static EndingStagePreset Lerp(
                EndingStagePreset from,
                EndingStagePreset to,
                float t)
            {
                EndingStagePreset result = from.Clone();
                result.EndingId = to.EndingId;
                result.SunColor = Color.LerpUnclamped(from.SunColor, to.SunColor, t);
                result.SunIntensity = Mathf.LerpUnclamped(from.SunIntensity, to.SunIntensity, t);
                result.AmbientColor = Color.LerpUnclamped(from.AmbientColor, to.AmbientColor, t);
                result.FogColor = Color.LerpUnclamped(from.FogColor, to.FogColor, t);
                result.FogDensity = Mathf.LerpUnclamped(from.FogDensity, to.FogDensity, t);
                result.VignetteIntensity = Mathf.LerpUnclamped(from.VignetteIntensity, to.VignetteIntensity, t);
                result.PostExposure = Mathf.LerpUnclamped(from.PostExposure, to.PostExposure, t);
                result.Saturation = Mathf.LerpUnclamped(from.Saturation, to.Saturation, t);
                result.Contrast = Mathf.LerpUnclamped(from.Contrast, to.Contrast, t);
                result.ColorFilter = Color.LerpUnclamped(from.ColorFilter, to.ColorFilter, t);
                result.RoseCrownColor = Color.LerpUnclamped(from.RoseCrownColor, to.RoseCrownColor, t);
                result.SageCrownColor = Color.LerpUnclamped(from.SageCrownColor, to.SageCrownColor, t);
                result.AmberGlowColor = Color.LerpUnclamped(from.AmberGlowColor, to.AmberGlowColor, t);
                result.BotanyTint = Color.LerpUnclamped(from.BotanyTint, to.BotanyTint, t);
                result.CanopyTint = Color.LerpUnclamped(from.CanopyTint, to.CanopyTint, t);
                result.BayLightColor = Color.LerpUnclamped(from.BayLightColor, to.BayLightColor, t);
                result.BayLightIntensity = Mathf.LerpUnclamped(from.BayLightIntensity, to.BayLightIntensity, t);
                result.CoreGlowColor = Color.LerpUnclamped(from.CoreGlowColor, to.CoreGlowColor, t);
                result.CoreLightColor = Color.LerpUnclamped(from.CoreLightColor, to.CoreLightColor, t);
                result.CoreLightIntensity = Mathf.LerpUnclamped(from.CoreLightIntensity, to.CoreLightIntensity, t);
                result.TestimonyGlowColor = Color.LerpUnclamped(from.TestimonyGlowColor, to.TestimonyGlowColor, t);
                result.TestimonyLightColor = Color.LerpUnclamped(from.TestimonyLightColor, to.TestimonyLightColor, t);
                result.TestimonyLightIntensity = Mathf.LerpUnclamped(from.TestimonyLightIntensity, to.TestimonyLightIntensity, t);
                result.CameraPosition = Vector3.LerpUnclamped(from.CameraPosition, to.CameraPosition, t);
                result.CameraEuler = Vector3.LerpUnclamped(from.CameraEuler, to.CameraEuler, t);
                result.CameraFov = Mathf.LerpUnclamped(from.CameraFov, to.CameraFov, t);
                return result;
            }
        }

        // 证词灯熄灯时的颜色，与 CoreGlow 材质默认基色一致
        private static readonly Color DormantGlowColor =
            new Color(0.09f, 0.105f, 0.135f);

        /// <summary>按结局 ID 取预设；未登记的 ID 返回 false，不提供模糊匹配。</summary>
        public static bool TryGetPreset(
            string endingId,
            out EndingStagePreset preset)
        {
            switch (endingId)
            {
                case SealEndingId:
                    preset = CreateSealPreset();
                    return true;
                case RestartEndingId:
                    preset = CreateRestartPreset();
                    return true;
                case RetellEndingId:
                    preset = CreateRetellPreset();
                    return true;
                default:
                    preset = null;
                    return false;
            }
        }

        /// <summary>封存：冷蓝、低饱和、浓雾，核心亮起冰蓝，四盏证词灯仍熄。</summary>
        private static EndingStagePreset CreateSealPreset()
        {
            return new EndingStagePreset
            {
                EndingId = SealEndingId,
                SunColor = new Color(0.62f, 0.76f, 0.94f),
                SunIntensity = 0.55f,
                AmbientColor = new Color(0.15f, 0.20f, 0.28f),
                FogColor = new Color(0.095f, 0.135f, 0.19f),
                FogDensity = 0.0185f,
                VignetteIntensity = 0.48f,
                PostExposure = -0.4f,
                Saturation = -55f,
                Contrast = 12f,
                ColorFilter = new Color(0.78f, 0.88f, 1.0f),
                RoseCrownColor = new Color(0.36f, 0.45f, 0.56f),
                SageCrownColor = new Color(0.30f, 0.41f, 0.51f),
                AmberGlowColor = new Color(0.55f, 0.72f, 0.92f),
                BotanyTint = new Color(0.62f, 0.74f, 0.88f, 0.92f),
                CanopyTint = new Color(0.64f, 0.74f, 0.88f, 0.80f),
                BayLightColor = new Color(0.60f, 0.76f, 1.0f),
                BayLightIntensity = 0.42f,
                CoreGlowColor = new Color(0.62f, 0.79f, 0.96f),
                CoreLightColor = new Color(0.55f, 0.74f, 1.0f),
                CoreLightIntensity = 2.2f,
                TestimonyGlowColor = DormantGlowColor,
                TestimonyLightColor = new Color(1.0f, 0.72f, 0.46f),
                TestimonyLightIntensity = 0f,
                CameraPosition = new Vector3(0f, 1.55f, 20.5f),
                CameraEuler = new Vector3(1.5f, 0f, 0f),
                CameraFov = 50f
            };
        }

        /// <summary>重启：暖金、明亮、雾薄，核心炽金，树冠转暖。</summary>
        private static EndingStagePreset CreateRestartPreset()
        {
            return new EndingStagePreset
            {
                EndingId = RestartEndingId,
                SunColor = new Color(1.0f, 0.83f, 0.56f),
                SunIntensity = 1.55f,
                AmbientColor = new Color(0.36f, 0.30f, 0.22f),
                FogColor = new Color(0.16f, 0.125f, 0.08f),
                FogDensity = 0.0062f,
                VignetteIntensity = 0.20f,
                PostExposure = 0.28f,
                Saturation = 16f,
                Contrast = 6f,
                ColorFilter = new Color(1.0f, 0.95f, 0.82f),
                RoseCrownColor = new Color(0.66f, 0.37f, 0.33f),
                SageCrownColor = new Color(0.42f, 0.45f, 0.25f),
                AmberGlowColor = new Color(1.0f, 0.76f, 0.38f),
                BotanyTint = new Color(0.86f, 0.80f, 0.62f, 0.95f),
                CanopyTint = new Color(0.86f, 0.75f, 0.66f, 0.86f),
                BayLightColor = new Color(1.0f, 0.78f, 0.46f),
                BayLightIntensity = 0.98f,
                CoreGlowColor = new Color(1.0f, 0.82f, 0.48f),
                CoreLightColor = new Color(1.0f, 0.84f, 0.56f),
                CoreLightIntensity = 3.4f,
                TestimonyGlowColor = DormantGlowColor,
                TestimonyLightColor = new Color(1.0f, 0.72f, 0.46f),
                TestimonyLightIntensity = 0f,
                CameraPosition = new Vector3(0f, 4.3f, 18.2f),
                CameraEuler = new Vector3(0f, 0f, 0f),
                CameraFov = 62f
            };
        }

        /// <summary>共述：紫琥珀暮色，核心柔和发亮，四面证词灯一并点亮。</summary>
        private static EndingStagePreset CreateRetellPreset()
        {
            return new EndingStagePreset
            {
                EndingId = RetellEndingId,
                SunColor = new Color(0.95f, 0.74f, 0.70f),
                SunIntensity = 0.88f,
                AmbientColor = new Color(0.27f, 0.22f, 0.30f),
                FogColor = new Color(0.09f, 0.078f, 0.12f),
                FogDensity = 0.0105f,
                VignetteIntensity = 0.30f,
                PostExposure = 0.06f,
                Saturation = 5f,
                Contrast = 8f,
                ColorFilter = new Color(0.98f, 0.93f, 0.98f),
                RoseCrownColor = new Color(0.56f, 0.34f, 0.47f),
                SageCrownColor = new Color(0.34f, 0.38f, 0.35f),
                AmberGlowColor = new Color(0.92f, 0.63f, 0.44f),
                BotanyTint = new Color(0.78f, 0.72f, 0.79f, 0.94f),
                CanopyTint = new Color(0.78f, 0.68f, 0.79f, 0.82f),
                BayLightColor = new Color(1.0f, 0.68f, 0.52f),
                BayLightIntensity = 0.72f,
                CoreGlowColor = new Color(0.88f, 0.72f, 0.58f),
                CoreLightColor = new Color(0.92f, 0.74f, 0.80f),
                CoreLightIntensity = 2.4f,
                TestimonyGlowColor = new Color(0.95f, 0.68f, 0.42f),
                TestimonyLightColor = new Color(1.0f, 0.72f, 0.46f),
                TestimonyLightIntensity = 1.35f,
                CameraPosition = new Vector3(0f, 2.6f, 23.0f),
                CameraEuler = new Vector3(2.5f, 0f, 0f),
                CameraFov = 56f
            };
        }
    }
}
