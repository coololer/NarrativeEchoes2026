using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 负责解析和校验 LLM 返回的结构化对话 JSON。
    /// 不执行任何游戏状态修改。
    /// </summary>
    public static class LLMResponseParser
    {
        public const int MaxTextLength = 500;

        public static bool TryParse(
            string json,
            out LLMDialogueResponse response,
            out string error)
        {
            response = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Response JSON is empty.";
                return false;
            }

            try
            {
                string normalizedJson = RemoveMarkdownCodeBlock(json);

                JObject root = JObject.Parse(normalizedJson);

                JToken textToken = root["text"];
                JToken emotionToken = root["emotion"];
                JToken favorabilityToken = root["favorabilityDelta"];

                if (textToken == null ||
                    textToken.Type != JTokenType.String)
                {
                    error = "Field 'text' is missing or invalid.";
                    return false;
                }

                string text = (textToken.Value<string>() ?? string.Empty)
                    .Trim();

                if (text.Length == 0)
                {
                    error = "Field 'text' cannot be empty.";
                    return false;
                }

                if (text.Length > MaxTextLength)
                {
                    error =
                        $"Field 'text' exceeds maximum length of {MaxTextLength}.";
                    return false;
                }

                if (emotionToken == null ||
                    emotionToken.Type != JTokenType.String)
                {
                    error = "Field 'emotion' is missing or invalid.";
                    return false;
                }

                if (!TryParseEmotion(
                    emotionToken.Value<string>(),
                    out DialogueEmotion emotion))
                {
                    error = "Field 'emotion' contains an unknown value.";
                    return false;
                }

                if (favorabilityToken == null ||
                    favorabilityToken.Type != JTokenType.Integer)
                {
                    error = "Field 'favorabilityDelta' is missing or invalid.";
                    return false;
                }

                int favorabilityDelta;

                try
                {
                    favorabilityDelta = favorabilityToken.Value<int>();
                }
                catch (Exception)
                {
                    error = "Field 'favorabilityDelta' is outside integer range.";
                    return false;
                }

                if (favorabilityDelta < -5 || favorabilityDelta > 5)
                {
                    error = "Field 'favorabilityDelta' must be between -5 and 5.";
                    return false;
                }

                response = new LLMDialogueResponse(
                    text,
                    emotion,
                    favorabilityDelta);

                return true;
            }
            catch (JsonException)
            {
                error = "Response is not valid JSON.";
                return false;
            }
            catch (Exception)
            {
                error = "Unexpected error while parsing LLM response.";
                return false;
            }
        }

        private static bool TryParseEmotion(
            string value,
            out DialogueEmotion emotion)
        {
            emotion = DialogueEmotion.Neutral;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string name = value.Trim();

            foreach (string definedName in Enum.GetNames(
                typeof(DialogueEmotion)))
            {
                if (string.Equals(
                    definedName,
                    name,
                    StringComparison.OrdinalIgnoreCase))
                {
                    emotion = (DialogueEmotion)Enum.Parse(
                        typeof(DialogueEmotion),
                        definedName);
                    return true;
                }
            }

            return false;
        }

        private static string RemoveMarkdownCodeBlock(string input)
        {
            string result = input.Trim();

            if (!result.StartsWith("```"))
            {
                return result;
            }

            int firstNewLine = result.IndexOf('\n');

            if (firstNewLine < 0)
            {
                return result;
            }

            int lastCodeBlock = result.LastIndexOf("```");

            if (lastCodeBlock <= firstNewLine)
            {
                return result;
            }

            return result.Substring(
                firstNewLine + 1,
                lastCodeBlock - firstNewLine - 1).Trim();
        }
    }
}