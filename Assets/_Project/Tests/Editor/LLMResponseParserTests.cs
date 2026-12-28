using System;
using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests.EditMode.LLM
{
    public class LLMResponseParserTests
    {
        [Test]
        public void TryParse_ValidJson_ShouldReturnResponse()
        {
            const string json =
                "{\"text\":\"Hello\",\"emotion\":\"Curious\",\"favorabilityDelta\":2}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success);
            Assert.IsNotNull(response);
            Assert.AreEqual("Hello", response.Text);
            Assert.AreEqual(DialogueEmotion.Curious, response.Emotion);
            Assert.AreEqual(2, response.FavorabilityDelta);
            Assert.IsEmpty(error);
        }

        [Test]
        public void TryParse_MarkdownJson_ShouldReturnResponse()
        {
            const string json =
                "```json\n{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}\n```";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual("Hello", response.Text);
            Assert.AreEqual(DialogueEmotion.Happy, response.Emotion);
        }

        [TestCase("以下是回复：\n```json\n{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}\n```\n希望有帮助。")]
        [TestCase("说明文字\n```\n{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}\n```")]
        [TestCase("```json {\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}```")]
        public void TryParse_MarkdownWithSurroundingText_ShouldExtractJson(
            string content)
        {
            bool success = LLMResponseParser.TryParse(
                content, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.IsNotNull(response);
            Assert.AreEqual("Hello", response.Text);
            Assert.AreEqual(DialogueEmotion.Happy, response.Emotion);
            Assert.AreEqual(1, response.FavorabilityDelta);
        }

        [Test]
        public void TryParse_UnclosedMarkdownFence_ShouldFail()
        {
            const string content =
                "```json\n{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}";

            AssertInvalid(content);
        }

        [Test]
        public void TryParse_CodeBlockWithTrailingProse_ShouldFailStrictJson()
        {
            const string content =
                "```json\n{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}\n说明文字\n```";

            AssertInvalid(content);
        }

        [Test]
        public void TryParse_ExtraFields_ShouldIgnoreAndReturnResponse()
        {
            const string json =
                "{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":1," +
                "\"extra\":\"ignored\",\"note\":123}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual("Hello", response.Text);
            Assert.AreEqual(DialogueEmotion.Happy, response.Emotion);
            Assert.AreEqual(1, response.FavorabilityDelta);
        }

        [Test]
        public void TryParse_MissingField_ErrorMessageShouldBeChinese()
        {
            bool success = LLMResponseParser.TryParse(
                "{\"text\":\"Hello\"}",
                out _,
                out string error);

            Assert.IsFalse(success);
            StringAssert.Contains("字段", error);
            StringAssert.Contains("emotion", error);
        }

        [Test]
        public void TryParse_InvalidJson_ErrorMessageShouldBeChinese()
        {
            bool success = LLMResponseParser.TryParse(
                "not json",
                out _,
                out string error);

            Assert.IsFalse(success);
            StringAssert.Contains("不是合法的 JSON", error);
        }

        [TestCase(-6)]
        [TestCase(6)]
        public void Constructor_OutOfRangeFavorability_ShouldThrow(int delta)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new LLMDialogueResponse(
                    "Hello",
                    DialogueEmotion.Neutral,
                    delta));
        }

        [TestCase(-5)]
        [TestCase(0)]
        [TestCase(5)]
        public void Constructor_WithinFavorabilityRange_ShouldKeepValue(
            int delta)
        {
            LLMDialogueResponse response = new LLMDialogueResponse(
                "Hello",
                DialogueEmotion.Happy,
                delta);

            Assert.AreEqual(delta, response.FavorabilityDelta);
        }

        [Test]
        public void ToHistoryJson_ShouldProduceParsableStructuredJson()
        {
            LLMDialogueResponse response = new LLMDialogueResponse(
                "你好，旅人。",
                DialogueEmotion.Curious,
                2);

            string json = response.ToHistoryJson();

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse parsed, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual("你好，旅人。", parsed.Text);
            Assert.AreEqual(DialogueEmotion.Curious, parsed.Emotion);
            Assert.AreEqual(2, parsed.FavorabilityDelta);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void TryParse_EmptyInput_ShouldFail(string json)
        {
            AssertInvalid(json);
        }

        [TestCase("not json")]
        [TestCase("{invalid}")]
        [TestCase("{\"text\":\"Hello\"")]
        public void TryParse_InvalidJson_ShouldFail(string json)
        {
            AssertInvalid(json);
        }

        [TestCase("{\"emotion\":\"Happy\",\"favorabilityDelta\":1}")]
        [TestCase("{\"text\":\"Hello\",\"favorabilityDelta\":1}")]
        [TestCase("{\"text\":\"Hello\",\"emotion\":\"Happy\"}")]
        public void TryParse_MissingField_ShouldFail(string json)
        {
            AssertInvalid(json);
        }

        [TestCase("{\"text\":\"\",\"emotion\":\"Happy\",\"favorabilityDelta\":1}")]
        [TestCase("{\"text\":\"   \",\"emotion\":\"Happy\",\"favorabilityDelta\":1}")]
        public void TryParse_EmptyText_ShouldFail(string json)
        {
            AssertInvalid(json);
        }

        [TestCase("Unknown")]
        [TestCase("Love")]
        [TestCase("")]
        public void TryParse_UnknownEmotion_ShouldFail(string emotion)
        {
            string json =
                "{\"text\":\"Hello\",\"emotion\":\"" + emotion +
                "\",\"favorabilityDelta\":1}";

            AssertInvalid(json);
        }

        [TestCase(-6)]
        [TestCase(6)]
        [TestCase(100)]
        [TestCase(-100)]
        public void TryParse_FavorabilityOutOfRange_ShouldFail(int delta)
        {
            string json =
                "{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":" +
                delta + "}";

            AssertInvalid(json);
        }

        [TestCase("\"2\"")]
        [TestCase("2.5")]
        [TestCase("null")]
        [TestCase("true")]
        public void TryParse_InvalidFavorabilityType_ShouldFail(string value)
        {
            string json =
                "{\"text\":\"Hello\",\"emotion\":\"Happy\",\"favorabilityDelta\":" +
                value + "}";

            AssertInvalid(json);
        }

        [TestCase("3")]
        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("Happy, Sad")]
        [TestCase("Happy,Sad")]
        public void TryParse_NumericOrCombinedEmotion_ShouldFail(string emotion)
        {
            string json =
                "{\"text\":\"Hello\",\"emotion\":\"" + emotion +
                "\",\"favorabilityDelta\":1}";

            AssertInvalid(json);
        }

        [Test]
        public void TryParse_TextAtMaxLength_ShouldSucceed()
        {
            string text = new string('a', LLMResponseParser.MaxTextLength);
            string json =
                "{\"text\":\"" + text +
                "\",\"emotion\":\"Happy\",\"favorabilityDelta\":0}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual(text, response.Text);
        }

        [Test]
        public void TryParse_TextExceedsMaxLength_ShouldFail()
        {
            string text = new string('a', LLMResponseParser.MaxTextLength + 1);
            string json =
                "{\"text\":\"" + text +
                "\",\"emotion\":\"Happy\",\"favorabilityDelta\":0}";

            AssertInvalid(json);
        }

        [Test]
        public void TryParse_PaddedText_ShouldTrim()
        {
            const string json =
                "{\"text\":\"  Hello  \",\"emotion\":\"Happy\",\"favorabilityDelta\":0}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual("Hello", response.Text);
        }

        [Test]
        public void TryParse_EmotionCaseInsensitive_ShouldSucceed()
        {
            const string json =
                "{\"text\":\"Hello\",\"emotion\":\"curious\",\"favorabilityDelta\":0}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual(DialogueEmotion.Curious, response.Emotion);
        }

        [TestCase(-5)]
        [TestCase(0)]
        [TestCase(5)]
        public void TryParse_FavorabilityBoundary_ShouldSucceed(int delta)
        {
            string json =
                "{\"text\":\"Hello\",\"emotion\":\"Neutral\",\"favorabilityDelta\":" +
                delta + "}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsTrue(success, error);
            Assert.AreEqual(delta, response.FavorabilityDelta);
        }

        [Test]
        public void TryParse_FailedParsing_ShouldReturnNullResponse()
        {
            const string json = "{\"text\":\"Hello\"}";

            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsFalse(success);
            Assert.IsNull(response);
            Assert.IsNotEmpty(error);
        }

        private static void AssertInvalid(string json)
        {
            bool success = LLMResponseParser.TryParse(
                json, out LLMDialogueResponse response, out string error);

            Assert.IsFalse(success);
            Assert.IsNull(response);
            Assert.IsNotEmpty(error);
        }
    }
}