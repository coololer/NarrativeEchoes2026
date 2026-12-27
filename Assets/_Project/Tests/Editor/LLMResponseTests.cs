using Newtonsoft.Json;
using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests
{
    public class LLMResponseTests
    {
        [Test]
        public void Deserialize_ValidResponse_ShouldReadContent()
        {
            const string json = @"{
                ""id"": ""chatcmpl-test"",
                ""model"": ""test-model"",
                ""choices"": [
                    {
                        ""index"": 0,
                        ""message"": {
                            ""role"": ""assistant"",
                            ""content"": ""Hello, traveler.""
                        },
                        ""finish_reason"": ""stop""
                    }
                ]
            }";

            LLMResponse response =
                JsonConvert.DeserializeObject<LLMResponse>(json);

            Assert.IsNotNull(response);
            Assert.IsTrue(response.TryGetContent(out string content));
            Assert.AreEqual("Hello, traveler.", content);
        }

        [Test]
        public void Deserialize_EmptyChoices_ShouldReturnFalse()
        {
            const string json = @"{
                ""id"": ""chatcmpl-test"",
                ""choices"": []
            }";

            LLMResponse response =
                JsonConvert.DeserializeObject<LLMResponse>(json);

            Assert.IsNotNull(response);
            Assert.IsFalse(response.TryGetContent(out _));
        }

        [Test]
        public void Deserialize_MissingChoices_ShouldReturnFalse()
        {
            const string json = @"{
                ""id"": ""chatcmpl-test""
            }";

            LLMResponse response =
                JsonConvert.DeserializeObject<LLMResponse>(json);

            Assert.IsNotNull(response);
            Assert.IsFalse(response.TryGetContent(out _));
        }

        [Test]
        public void Deserialize_EmptyContent_ShouldReturnFalse()
        {
            const string json = @"{
                ""choices"": [
                    {
                        ""message"": {
                            ""role"": ""assistant"",
                            ""content"": """"
                        }
                    }
                ]
            }";

            LLMResponse response =
                JsonConvert.DeserializeObject<LLMResponse>(json);

            Assert.IsNotNull(response);
            Assert.IsFalse(response.TryGetContent(out _));
        }

        [Test]
        public void Deserialize_MultipleChoices_ShouldUseFirstChoice()
        {
            const string json = @"{
                ""choices"": [
                    {
                        ""index"": 0,
                        ""message"": {
                            ""role"": ""assistant"",
                            ""content"": ""First reply""
                        }
                    },
                    {
                        ""index"": 1,
                        ""message"": {
                            ""role"": ""assistant"",
                            ""content"": ""Second reply""
                        }
                    }
                ]
            }";

            LLMResponse response =
                JsonConvert.DeserializeObject<LLMResponse>(json);

            Assert.IsTrue(response.TryGetContent(out string content));
            Assert.AreEqual("First reply", content);
        }
    }
}
