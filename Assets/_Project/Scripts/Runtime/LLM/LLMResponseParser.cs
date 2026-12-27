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

                string text = textToken.Value<string>();

                if (string.IsNullOrWhiteSpace(text))
                {
                    error = "Field 'text' cannot be empty.";
                    return false;
                }

                if (emotionToken == null ||
                    emotionToken.Type != JTokenType.String)
                {
                    error = "Field 'emotion' is missing or invalid.";
                    return false;
                }

                if (!Enum.TryParse(
                    emotionToken.Value<string>(),
                    true,
                    out DialogueEmotion emotion))
                {
                    error = "Field 'emotion' contains an unknown value.";
                    return false;
                }

                if (!Enum.IsDefined(typeof(DialogueEmotion), emotion))
                {
                    error = "Field 'emotion' contains an unsupported value.";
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