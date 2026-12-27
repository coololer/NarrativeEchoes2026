using System.Collections.Generic;
using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests
{
    public class FallbackDialogueProviderTests
    {
        private FallbackDialogueProvider _provider;

        [SetUp]
        public void SetUp()
        {
            _provider = new FallbackDialogueProvider();
        }

        [Test]
        public void GetFallbackReply_ShouldStartFromFirstReply()
        {
            string reply = _provider.GetFallbackReply(
                "yan",
                new List<string> { "备用一", "备用二", "备用三" });

            Assert.AreEqual("备用一", reply);
        }

        [Test]
        public void GetFallbackReply_ShouldRotateAndWrapAround()
        {
            List<string> replies =
                new List<string> { "备用一", "备用二" };

            Assert.AreEqual(
                "备用一",
                _provider.GetFallbackReply("yan", replies));
            Assert.AreEqual(
                "备用二",
                _provider.GetFallbackReply("yan", replies));
            Assert.AreEqual(
                "备用一",
                _provider.GetFallbackReply("yan", replies));
        }

        [Test]
        public void GetFallbackReply_ShouldKeepNpcCursorsIndependent()
        {
            List<string> yanReplies =
                new List<string> { "砚一", "砚二" };
            List<string> lanReplies =
                new List<string> { "澜一", "澜二" };

            Assert.AreEqual(
                "砚一",
                _provider.GetFallbackReply("yan", yanReplies));
            Assert.AreEqual(
                "澜一",
                _provider.GetFallbackReply("lan", lanReplies));
            Assert.AreEqual(
                "砚二",
                _provider.GetFallbackReply("yan", yanReplies));
            Assert.AreEqual(
                "澜二",
                _provider.GetFallbackReply("lan", lanReplies));
        }

        [Test]
        public void GetFallbackReply_ShouldSkipBlankEntries()
        {
            List<string> replies =
                new List<string> { "", "   ", "有效回复" };

            Assert.AreEqual(
                "有效回复",
                _provider.GetFallbackReply("yan", replies));
            Assert.AreEqual(
                "有效回复",
                _provider.GetFallbackReply("yan", replies));
        }

        [Test]
        public void GetFallbackReply_ShouldTrimWhitespace()
        {
            string reply = _provider.GetFallbackReply(
                " yan ",
                new List<string> { "  备用回复  " });

            Assert.AreEqual("备用回复", reply);
        }

        [Test]
        public void GetFallbackReply_WithEmptyOrNullReplies_ShouldReturnEmpty()
        {
            Assert.AreEqual(
                string.Empty,
                _provider.GetFallbackReply("yan", null));
            Assert.AreEqual(
                string.Empty,
                _provider.GetFallbackReply(
                    "yan",
                    new List<string>()));
            Assert.AreEqual(
                string.Empty,
                _provider.GetFallbackReply(
                    "yan",
                    new List<string> { "", "  " }));
        }

        [Test]
        public void GetFallbackReply_NullNpcId_ShouldStillWork()
        {
            Assert.AreEqual(
                "备用",
                _provider.GetFallbackReply(
                    null,
                    new List<string> { "备用" }));
        }
    }
}
