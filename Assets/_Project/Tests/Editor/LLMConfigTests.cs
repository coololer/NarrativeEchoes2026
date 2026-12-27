using Newtonsoft.Json;
using NUnit.Framework;
using NarrativeEchoes.LLM;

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
                LLMProviderType.OpenAICompatible,
                config.Provider);
            Assert.AreEqual(
                "https://api.openai.com/v1",
                config.BaseUrl);
            Assert.AreEqual("gpt-4o-mini", config.Model);
            Assert.AreEqual(8, config.TimeoutSeconds);
            Assert.AreEqual(512, config.MaxTokens);
            Assert.AreEqual(0.7f, config.Temperature);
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