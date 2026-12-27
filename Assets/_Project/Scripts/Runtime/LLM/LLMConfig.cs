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

        public const string ConfigFileName = "llm_config.json";

        /// <summary>
        /// 主配置路径：StreamingAssets/llm_config.json。
        /// 该文件已被 .gitignore 忽略，仓库内只保留 example 模板。
        /// </summary>
        public static string ConfigPath =>
            Path.Combine(
                Application.streamingAssetsPath,
                ConfigFileName);

        /// <summary>
        /// 本地回退配置路径：persistentDataPath/llm_config.json。
        /// 主配置缺失时读取，同时也是 TrySaveLocal 的写入位置。
        /// </summary>
        public static string LocalConfigPath =>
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
        /// 读取顺序：StreamingAssets/llm_config.json 为主，
        /// 缺失时回退 persistentDataPath/llm_config.json。
        /// 两处都不存在时返回默认配置，但不自动覆盖用户文件。
        /// </summary>
        public static bool TryLoad(
            out LLMConfig config,
            out string error)
        {
            return TryLoadFromPaths(
                ConfigPath,
                LocalConfigPath,
                out config,
                out error);
        }

        /// <summary>
        /// 按显式路径加载配置，供主/回退路径约定使用及测试注入。
        /// 主路径存在但内容无效时直接失败，不会静默改用回退路径。
        /// </summary>
        public static bool TryLoadFromPaths(
            string primaryPath,
            string fallbackPath,
            out LLMConfig config,
            out string error)
        {
            config = null;
            error = null;

            string sourcePath = null;

            if (!string.IsNullOrWhiteSpace(primaryPath) &&
                File.Exists(primaryPath))
            {
                sourcePath = primaryPath;
            }
            else if (!string.IsNullOrWhiteSpace(fallbackPath) &&
                     File.Exists(fallbackPath))
            {
                sourcePath = fallbackPath;
            }

            if (sourcePath == null)
            {
                config = CreateDefault();
                error = "未找到 LLM 配置文件，当前使用默认配置。" +
                        $"已查找：{primaryPath}；{fallbackPath}";
                return false;
            }

            try
            {
                string json = File.ReadAllText(sourcePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    error = $"LLM 配置文件为空：{sourcePath}";
                    return false;
                }

                config = JsonConvert.DeserializeObject<LLMConfig>(json);

                if (config == null)
                {
                    config = null;
                    error = $"LLM 配置解析结果为空：{sourcePath}";
                    return false;
                }

                if (!config.Validate(out string validationError))
                {
                    config = null;
                    error = $"LLM 配置无效（{sourcePath}）：{validationError}";
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = $"读取 LLM 配置失败（{sourcePath}）：{exception.Message}";
                config = null;
                return false;
            }
        }

        /// <summary>
        /// 将当前配置写入可写的本地回退路径。
        /// 若 StreamingAssets 主配置存在，读取时会优先使用主配置。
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

                string directory =
                    Path.GetDirectoryName(LocalConfigPath);

                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonConvert.SerializeObject(
                    this,
                    Formatting.Indented);

                File.WriteAllText(LocalConfigPath, json);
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