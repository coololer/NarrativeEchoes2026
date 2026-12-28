using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 负责解析和校验 LLM 返回的结构化对话 JSON。
    /// 不执行任何游戏状态修改。
    ///
    /// 契约说明：
    /// 1. 输入必须是合法 JSON 对象；Markdown 代码块包裹（含前后带简短说明）会被剥离，
    ///    但代码块内部必须是严格合法的 JSON，不做宽松补全。
    /// 2. 仅读取 text / emotion / favorabilityDelta 三个字段，
    ///    额外的未知字段会被忽略（与提示词说明一致，不视为错误）。
    /// 3. favorabilityDelta 超出 [-5, 5] 直接判定失败，与 LLMDialogueResponse 的严格构造契约一致。
    /// 4. 所有失败原因均为中文文案。
    /// </summary>
    public static class LLMResponseParser
    {
        public const int MaxTextLength = 500;

        private static readonly char[] JsonStartChars = { '{', '[' };

        // 静态缓存枚举名称映射：避免每次解析都调用 Enum.GetNames 产生分配。
        private static readonly Dictionary<string, DialogueEmotion> EmotionByName =
            BuildEmotionByName();

        public static bool TryParse(
            string json,
            out LLMDialogueResponse response,
            out string error)
        {
            response = null;
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "响应内容为空。";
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
                    error = "字段 'text' 缺失或不是字符串。";
                    return false;
                }

                string text = (textToken.Value<string>() ?? string.Empty)
                    .Trim();

                if (text.Length == 0)
                {
                    error = "字段 'text' 不能为空。";
                    return false;
                }

                if (text.Length > MaxTextLength)
                {
                    error =
                        $"字段 'text' 超过最大长度 {MaxTextLength} 个字符。";
                    return false;
                }

                if (emotionToken == null ||
                    emotionToken.Type != JTokenType.String)
                {
                    error = "字段 'emotion' 缺失或不是字符串。";
                    return false;
                }

                if (!TryParseEmotion(
                    emotionToken.Value<string>(),
                    out DialogueEmotion emotion))
                {
                    error = "字段 'emotion' 的取值无法识别。";
                    return false;
                }

                if (favorabilityToken == null ||
                    favorabilityToken.Type != JTokenType.Integer)
                {
                    error = "字段 'favorabilityDelta' 缺失或不是整数。";
                    return false;
                }

                int favorabilityDelta;

                try
                {
                    favorabilityDelta = favorabilityToken.Value<int>();
                }
                catch (Exception)
                {
                    error = "字段 'favorabilityDelta' 超出整数范围。";
                    return false;
                }

                if (favorabilityDelta < LLMDialogueResponse.MinFavorabilityDelta ||
                    favorabilityDelta > LLMDialogueResponse.MaxFavorabilityDelta)
                {
                    error =
                        $"字段 'favorabilityDelta' 必须在 " +
                        $"{LLMDialogueResponse.MinFavorabilityDelta} 到 " +
                        $"{LLMDialogueResponse.MaxFavorabilityDelta} 之间。";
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
                error = "响应不是合法的 JSON。";
                return false;
            }
            catch (Exception)
            {
                error = "解析 LLM 响应时发生未预期的错误。";
                return false;
            }
        }

        private static Dictionary<string, DialogueEmotion> BuildEmotionByName()
        {
            Dictionary<string, DialogueEmotion> map =
                new Dictionary<string, DialogueEmotion>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (DialogueEmotion emotion in (DialogueEmotion[])
                Enum.GetValues(typeof(DialogueEmotion)))
            {
                map[emotion.ToString()] = emotion;
            }

            return map;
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

            if (!EmotionByName.TryGetValue(
                value.Trim(),
                out DialogueEmotion parsed))
            {
                return false;
            }

            emotion = parsed;
            return true;
        }

        /// <summary>
        /// 剥离 Markdown 代码块包裹，支持：
        /// 1. 整段以 ``` 开头；
        /// 2. 前后带简短说明文字的代码块；
        /// 3. 单行形式 ```json {...}```。
        /// 未成对闭合的代码块保持原样，交由后续 JSON 解析判定失败。
        /// </summary>
        private static string RemoveMarkdownCodeBlock(string input)
        {
            string result = input.Trim();

            int openingFence = result.IndexOf(
                "```",
                StringComparison.Ordinal);

            if (openingFence < 0)
            {
                return result;
            }

            int firstNewLine = result.IndexOf(
                '\n',
                openingFence + 3);

            int closingAfterNewLine = firstNewLine >= 0
                ? result.IndexOf(
                    "```",
                    firstNewLine + 1,
                    StringComparison.Ordinal)
                : -1;

            string inner;

            if (closingAfterNewLine >= 0)
            {
                inner = result.Substring(
                    firstNewLine + 1,
                    closingAfterNewLine - firstNewLine - 1);
            }
            else
            {
                int closingSameLine = result.IndexOf(
                    "```",
                    openingFence + 3,
                    StringComparison.Ordinal);

                if (closingSameLine < 0)
                {
                    return result;
                }

                inner = result.Substring(
                    openingFence + 3,
                    closingSameLine - openingFence - 3);

                inner = StripLanguageTag(inner);
            }

            inner = inner.Trim();

            return inner.Length > 0 ? inner : result;
        }

        private static string StripLanguageTag(string content)
        {
            string trimmed = content.Trim();

            if (trimmed.Length == 0 ||
                trimmed[0] == '{' ||
                trimmed[0] == '[')
            {
                return trimmed;
            }

            int braceIndex = trimmed.IndexOfAny(JsonStartChars);

            return braceIndex >= 0
                ? trimmed.Substring(braceIndex)
                : trimmed;
        }
    }
}
