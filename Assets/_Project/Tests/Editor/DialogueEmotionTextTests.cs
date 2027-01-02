using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.LLM.Tests
{
    /// <summary>
    /// 情绪中文映射测试：6 个枚举值都有固定中文文案，避免英文枚举名混进状态栏；
    /// 未定义的值回退枚举原文，不返回空串。枚举定义与 JSON 协议不在本测试范围内改动。
    /// </summary>
    public class DialogueEmotionTextTests
    {
        [TestCase(DialogueEmotion.Neutral, "平静")]
        [TestCase(DialogueEmotion.Happy, "开心")]
        [TestCase(DialogueEmotion.Sad, "悲伤")]
        [TestCase(DialogueEmotion.Angry, "愤怒")]
        [TestCase(DialogueEmotion.Curious, "好奇")]
        [TestCase(DialogueEmotion.Afraid, "害怕")]
        public void Describe_KnownEmotion_ReturnsChineseText(
            DialogueEmotion emotion,
            string expected)
        {
            Assert.AreEqual(expected, DialogueEmotionText.Describe(emotion));
        }

        [Test]
        public void Describe_UndefinedEmotion_FallsBackToEnumName()
        {
            Assert.AreEqual("99", DialogueEmotionText.Describe((DialogueEmotion)99));
        }
    }
}
