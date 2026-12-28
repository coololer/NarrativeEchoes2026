using System;
using System.IO;
using Newtonsoft.Json;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using UnityEngine;

namespace NarrativeEchoes.Tests
{
    public class LLMConfigTests
    {
        [Test]
        public void CreateDefault_ShouldReturnExpectedDefaults()
        {
            LLMConfig config = LLMConfig.CreateDefault();

            Assert.IsNotNull(config);
            Assert.AreEqual(
                LLMProviderType.Ollama,
                config.Provider);
            Assert.AreEqual(
                "http://localhost:11434/v1",
                config.BaseUrl);
            Assert.AreEqual("qwen2.5:7b", config.Model);
            Assert.AreEqual(string.Empty, config.ApiKey);
            Assert.AreEqual(8, config.TimeoutSeconds);
            Assert.AreEqual(512, config.MaxTokens);
            Assert.AreEqual(0.7f, config.Temperature);
            Assert.IsTrue(config.UseJsonMode);
        }

        [Test]
        public void CreateDefault_ShouldPassValidate()
        {
            LLMConfig config = LLMConfig.CreateDefault();

            bool result = config.Validate(out string error);

            Assert.IsTrue(result, error);
            Assert.IsNull(error);
        }

        [Test]
        public void Deserialize_WithoutUseJsonMode_ShouldDefaultToTrue()
        {
            const string json =
                "{\"provider\":1,\"baseUrl\":\"http://localhost:11434/v1\"," +
                "\"model\":\"llama3\",\"apiKey\":\"\",\"timeoutSeconds\":8," +
                "\"maxTokens\":512,\"temperature\":0.7}";

            LLMConfig config =
                JsonConvert.DeserializeObject<LLMConfig>(json);

            Assert.IsNotNull(config);
            Assert.IsTrue(config.UseJsonMode);
        }

        [Test]
        public void Deserialize_UseJsonModeFalse_ShouldBePreserved()
        {
            const string json = "{\"useJsonMode\":false}";

            LLMConfig config =
                JsonConvert.DeserializeObject<LLMConfig>(json);

            Assert.IsNotNull(config);
            Assert.IsFalse(config.UseJsonMode);
            StringAssert.Contains(
                "\"useJsonMode\":false",
                JsonConvert.SerializeObject(config));
        }

        [Test]
        public void Validate_OllamaWithoutApiKey_ShouldSucceed()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.Provider = LLMProviderType.Ollama;
            config.BaseUrl = "http://localhost:11434/v1";
            config.Model = "llama3";
            config.ApiKey = string.Empty;

            bool result = config.Validate(out string error);

            Assert.IsTrue(result, error);
            Assert.IsNull(error);
        }

        [Test]
        public void Validate_OpenAIWithoutApiKey_ShouldFail()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.Provider = LLMProviderType.OpenAICompatible;
            config.BaseUrl = "https://api.openai.com/v1";
            config.Model = "gpt-4o-mini";
            config.ApiKey = string.Empty;

            bool result = config.Validate(out string error);

            Assert.IsFalse(result);
            StringAssert.Contains("API Key", error);
        }

        [Test]
        public void Validate_EmptyModel_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.Model = string.Empty;

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void Validate_InvalidUrl_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.BaseUrl = "not-a-url";

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void Validate_NonHttpScheme_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.BaseUrl = "ftp://example.com";

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void Validate_InvalidTimeout_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.TimeoutSeconds = 0;

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void Validate_MaxTokensOutOfRange_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.MaxTokens = 9000;

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void Validate_TemperatureOutOfRange_ShouldFail()
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.Temperature = 2.1f;

            Assert.IsFalse(config.Validate(out _));
        }

        [Test]
        public void LLMMessage_ShouldSerializeExpectedFields()
        {
            LLMMessage message = LLMMessage.User("Hello");

            string json = JsonConvert.SerializeObject(message);

            StringAssert.Contains("\"role\":\"user\"", json);
            StringAssert.Contains("\"content\":\"Hello\"", json);
        }

        [Test]
        public void ConfigPaths_ShouldUseStreamingAssetsPrimaryAndPersistentFallback()
        {
            Assert.AreEqual(
                Path.Combine(
                    Application.streamingAssetsPath,
                    "llm_config.json"),
                LLMConfig.ConfigPath);
            Assert.AreEqual(
                Path.Combine(
                    Application.persistentDataPath,
                    "llm_config.json"),
                LLMConfig.LocalConfigPath);
        }

        [Test]
        public void TryLoadFromPaths_PrimaryExists_ShouldUsePrimary()
        {
            string directory = CreateTempDirectory();

            try
            {
                string primaryPath = Path.Combine(directory, "primary.json");
                string fallbackPath = Path.Combine(directory, "fallback.json");
                WriteOllamaConfig(primaryPath, "primary-model");
                WriteOllamaConfig(fallbackPath, "fallback-model");

                bool loaded = LLMConfig.TryLoadFromPaths(
                    primaryPath,
                    fallbackPath,
                    out LLMConfig config,
                    out string error);

                Assert.IsTrue(loaded, error);
                Assert.IsNull(error);
                Assert.IsNotNull(config);
                Assert.AreEqual("primary-model", config.Model);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TryLoadFromPaths_PrimaryMissing_ShouldUseFallback()
        {
            string directory = CreateTempDirectory();

            try
            {
                string primaryPath = Path.Combine(directory, "primary.json");
                string fallbackPath = Path.Combine(directory, "fallback.json");
                WriteOllamaConfig(fallbackPath, "fallback-model");

                bool loaded = LLMConfig.TryLoadFromPaths(
                    primaryPath,
                    fallbackPath,
                    out LLMConfig config,
                    out string error);

                Assert.IsTrue(loaded, error);
                Assert.IsNull(error);
                Assert.IsNotNull(config);
                Assert.AreEqual("fallback-model", config.Model);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TryLoadFromPaths_BothMissing_ShouldReturnDefaultConfig()
        {
            string directory = CreateTempDirectory();

            try
            {
                string primaryPath = Path.Combine(directory, "primary.json");
                string fallbackPath = Path.Combine(directory, "fallback.json");

                bool loaded = LLMConfig.TryLoadFromPaths(
                    primaryPath,
                    fallbackPath,
                    out LLMConfig config,
                    out string error,
                    out string detail);

                Assert.IsFalse(loaded);
                Assert.IsNotNull(config);
                Assert.IsTrue(config.Validate(out _));
                Assert.AreEqual(8, config.TimeoutSeconds);
                StringAssert.Contains("未找到 LLM 配置文件", error);
                StringAssert.DoesNotContain(primaryPath, error);
                StringAssert.DoesNotContain(directory, error);
                StringAssert.Contains(primaryPath, detail);
                StringAssert.Contains(fallbackPath, detail);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TryLoadFromPaths_PrimaryInvalid_ShouldNotUseFallback()
        {
            string directory = CreateTempDirectory();

            try
            {
                string primaryPath = Path.Combine(directory, "primary.json");
                string fallbackPath = Path.Combine(directory, "fallback.json");
                File.WriteAllText(primaryPath, "not-json");
                WriteOllamaConfig(fallbackPath, "fallback-model");

                bool loaded = LLMConfig.TryLoadFromPaths(
                    primaryPath,
                    fallbackPath,
                    out LLMConfig config,
                    out string error,
                    out string detail);

                Assert.IsFalse(loaded);
                Assert.IsNull(config);
                StringAssert.Contains("格式错误", error);
                StringAssert.DoesNotContain(primaryPath, error);
                StringAssert.DoesNotContain(directory, error);
                StringAssert.Contains(primaryPath, detail);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void TryLoadFromPaths_InvalidConfig_ShouldSeparateUiErrorFromDetail()
        {
            string directory = CreateTempDirectory();

            try
            {
                string primaryPath = Path.Combine(directory, "primary.json");
                string fallbackPath = Path.Combine(directory, "fallback.json");
                LLMConfig invalid = LLMConfig.CreateDefault();
                invalid.Provider = LLMProviderType.OpenAICompatible;
                invalid.BaseUrl = "https://api.openai.com/v1";
                invalid.ApiKey = string.Empty;
                File.WriteAllText(
                    primaryPath,
                    JsonConvert.SerializeObject(invalid));

                bool loaded = LLMConfig.TryLoadFromPaths(
                    primaryPath,
                    fallbackPath,
                    out LLMConfig config,
                    out string error,
                    out string detail);

                Assert.IsFalse(loaded);
                Assert.IsNull(config);
                StringAssert.Contains("API Key", error);
                StringAssert.DoesNotContain(primaryPath, error);
                StringAssert.DoesNotContain(directory, error);
                StringAssert.Contains(primaryPath, detail);
                StringAssert.Contains("API Key", detail);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        private static string CreateTempDirectory()
        {
            string directory = Path.Combine(
                Path.GetTempPath(),
                "NE_LLMConfigTests_" + Guid.NewGuid().ToString("N"));

            Directory.CreateDirectory(directory);
            return directory;
        }

        private static void WriteOllamaConfig(
            string path,
            string model)
        {
            LLMConfig config = CreateValidOllamaConfig();
            config.Model = model;

            File.WriteAllText(
                path,
                JsonConvert.SerializeObject(config));
        }

        private static LLMConfig CreateValidOllamaConfig()
        {
            LLMConfig config = LLMConfig.CreateDefault();
            config.Provider = LLMProviderType.Ollama;
            config.BaseUrl = "http://localhost:11434/v1";
            config.Model = "llama3";
            config.ApiKey = string.Empty;

            return config;
        }
    }
}