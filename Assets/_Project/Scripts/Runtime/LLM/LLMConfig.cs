using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace NarrativeEchoes.LLM
{
    [Serializable]
    public sealed class LLMConfig
    {
        // 默认配置与 Validate 保持一致：指向本机 Ollama，
        // 无需 API Key 即可通过校验，作为缺少配置文件时的回退配置。
        [JsonProperty("provider")]
        public LLMProviderType Provider = LLMProviderType.Ollama;

        [JsonProperty("baseUrl")]
        public string BaseUrl = "http://localhost:11434/v1";

        [JsonProperty("model")]
        public string Model = "qwen2.5:7b";

        [JsonProperty("apiKey")]
        public string ApiKey = string.Empty;

        [JsonProperty("timeoutSeconds")]
        public int TimeoutSeconds = 8;

        [JsonProperty("maxTokens")]
        public int MaxTokens = 512;

        [JsonProperty("temperature")]
        public float Temperature = 0.7f;

        // 默认开启 JSON 模式；不支持 response_format 参数的服务可关闭。
        // 旧配置缺省该字段时保持 true，行为与升级前一致。
        [JsonProperty("useJsonMode")]
        public bool UseJsonMode = true;

        public const string ConfigFileName = "llm_config.json";

        /// <summary>
        /// 主配置路径：StreamingAssets/llm_config.json。
        /// 该文件已被 .gitignore 忽略，仓库内只保留 example 模板。
        /// 注意：Android（APK 内）与 WebGL 无法用 File IO 直接读取 StreamingAssets，
        /// 跨平台适配设计见 docs/StreamingAssets_CrossPlatform_LLMConfig.md。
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
        /// 返回值应能通过 Validate，供缺少配置文件时降级使用。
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
        /// error 为面向 UI 的简短描述，不含本机绝对路径。
        /// </summary>
        public static bool TryLoad(
            out LLMConfig config,
            out string error)
        {
            return TryLoad(out config, out error, out _);
        }

        /// <summary>
        /// 加载本地配置，并返回包含完整路径的排查详情。
        /// error 面向 UI（脱敏、无本机路径），detail 仅供日志排查。
        /// </summary>
        public static bool TryLoad(
            out LLMConfig config,
            out string error,
            out string detail)
        {
            return TryLoadFromPaths(
                ConfigPath,
                LocalConfigPath,
                out config,
                out error,
                out detail);
        }

        /// <summary>
        /// 按显式路径加载配置，供主/回退路径约定使用及测试注入。
        /// 主路径存在但内容无效时直接失败，不会静默改用回退路径。
        /// error 为面向 UI 的简短描述，不含本机绝对路径。
        /// </summary>
        public static bool TryLoadFromPaths(
            string primaryPath,
            string fallbackPath,
            out LLMConfig config,
            out string error)
        {
            return TryLoadFromPaths(
                primaryPath,
                fallbackPath,
                out config,
                out error,
                out _);
        }

        /// <summary>
        /// 按显式路径加载配置，并返回包含完整路径的排查详情。
        /// error 面向 UI（脱敏、无本机路径），detail 仅供日志排查。
        /// </summary>
        public static bool TryLoadFromPaths(
            string primaryPath,
            string fallbackPath,
            out LLMConfig config,
            out string error,
            out string detail)
        {
            config = null;
            error = null;
            detail = null;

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
                error = "未找到 LLM 配置文件，当前使用默认配置。";
                detail =
                    $"未找到 LLM 配置文件。已查找：主配置={primaryPath}；回退配置={fallbackPath}";
                return false;
            }

            try
            {
                string json = File.ReadAllText(sourcePath);

                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "LLM 配置文件为空。";
                    detail = $"LLM 配置文件为空：{sourcePath}";
                    return false;
                }

                config = JsonConvert.DeserializeObject<LLMConfig>(json);

                if (config == null)
                {
                    error = "LLM 配置解析结果为空。";
                    detail = $"LLM 配置解析结果为空：{sourcePath}";
                    return false;
                }

                if (!config.Validate(out string validationError))
                {
                    config = null;
                    error = $"LLM 配置无效：{validationError}";
                    detail =
                        $"LLM 配置无效（{sourcePath}）：{validationError}";
                    return false;
                }

                return true;
            }
            catch (JsonException exception)
            {
                config = null;
                error = "LLM 配置文件格式错误，请检查 JSON 语法。";
                detail =
                    $"解析 LLM 配置文件失败（{sourcePath}）：{exception.Message}";
                return false;
            }
            catch (Exception exception)
            {
                config = null;
                error = "读取 LLM 配置文件失败，请检查文件权限。";
                detail =
                    $"读取 LLM 配置文件失败（{sourcePath}）：{exception.Message}";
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