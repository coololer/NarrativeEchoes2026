using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace NarrativeEchoes.LLM
{
    [Serializable]
    public sealed class LLMConfig
    {
        [JsonProperty("provider")]
        public LLMProviderType Provider = LLMProviderType.OpenAICompatible;

        [JsonProperty("baseUrl")]
        public string BaseUrl = "https://api.openai.com/v1";

        [JsonProperty("model")]
        public string Model = "gpt-4o-mini";

        [JsonProperty("apiKey")]
        public string ApiKey = string.Empty;

        [JsonProperty("timeoutSeconds")]
        public int TimeoutSeconds = 8;

        [JsonProperty("maxTokens")]
        public int MaxTokens = 512;

        [JsonProperty("temperature")]
        public float Temperature = 0.7f;

        private const string ConfigFileName = "llm_config.json";

        /// <summary>
        /// 本地配置文件路径。
        /// 不放在 StreamingAssets，因为移动平台的 StreamingAssets 通常只读。
        /// </summary>
        public static string ConfigPath =>
            Path.Combine(
                Application.persistentDataPath,
                ConfigFileName);

        /// <summary>
        /// 创建默认配置。
        /// </summary>
        public static LLMConfig CreateDefault()
        {
            return new LLMConfig();
        }

        /// <summary>
        /// 加载本地配置。
        /// 配置不存在时返回默认配置，但不自动覆盖用户文件。
        /// </summary>
        public static bool TryLoad(
            out LLMConfig config,
            out string error)
        {
            config = null;
            error = null;

            try
            {
                if (!File.Exists(ConfigPath))
                {
                    config = CreateDefault();
                    error = "本地配置文件不存在，当前使用默认配置。";
                    return false;
                }

                string json = File.ReadAllText(ConfigPath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "LLM 配置文件为空。";
                    return false;
                }

                config = JsonConvert.DeserializeObject<LLMConfig>(json);

                if (config == null)
                {
                    error = "LLM 配置解析结果为空。";
                    return false;
                }

                if (!config.Validate(out error))
                {
                    config = null;
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = $"读取 LLM 配置失败：{exception.Message}";
                config = null;
                return false;
            }
        }

        /// <summary>
        /// 将当前配置写入本地文件。
        /// 仅用于本地开发配置，不应把真实密钥提交到 Git。
        /// </summary>
        public bool TrySaveLocal(out string error)
        {
            error = null;

            try
            {
                if (!Validate(out error))
                {
                    return false;
                }

                string directory = Path.GetDirectoryName(ConfigPath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonConvert.SerializeObject(
                    this,
                    Formatting.Indented);

                File.WriteAllText(ConfigPath, json);
                return true;
            }
            catch (Exception exception)
            {
                error = $"保存 LLM 配置失败：{exception.Message}";
                return false;
            }
        }

        /// <summary>
        /// 检查配置字段是否合法。
        /// </summary>
        public bool Validate(out string error)
        {
            error = null;

            if (!Enum.IsDefined(typeof(LLMProviderType), Provider))
            {
                error = "LLM Provider 类型无效。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                error = "LLM BaseUrl 不能为空。";
                return false;
            }

            if (!Uri.TryCreate(
                BaseUrl,
                UriKind.Absolute,
                out Uri uri))
            {
                error = "LLM BaseUrl 格式无效。";
                return false;
            }

            if (uri.Scheme != Uri.UriSchemeHttp &&
                uri.Scheme != Uri.UriSchemeHttps)
            {
                error = "LLM BaseUrl 只允许 HTTP 或 HTTPS。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(Model))
            {
                error = "LLM Model 不能为空。";
                return false;
            }

            if (TimeoutSeconds < 1 || TimeoutSeconds > 120)
            {
                error = "TimeoutSeconds 必须在 1–120 秒之间。";
                return false;
            }

            if (MaxTokens < 1 || MaxTokens > 8192)
            {
                error = "MaxTokens 必须在 1–8192 之间。";
                return false;
            }

            if (float.IsNaN(Temperature) ||
                float.IsInfinity(Temperature) ||
                Temperature < 0f ||
                Temperature > 2f)
            {
                error = "Temperature 必须在 0–2 之间。";
                return false;
            }

            if (Provider == LLMProviderType.OpenAICompatible &&
                string.IsNullOrWhiteSpace(ApiKey))
            {
                error = "OpenAI 兼容服务需要配置 API Key。";
                return false;
            }

            return true;
        }
    }
}