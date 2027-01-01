using System;
using System.Collections.Generic;
using NUnit.Framework;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.UI;

namespace NarrativeEchoes.Tests
{
    public class EndingSummaryCatalogTests
    {
        [Test]
        public void TryGet_KnownEndings_ShouldReturnTrue()
        {
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.SealEndingId,
                out _,
                out _));
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RestartEndingId,
                out _,
                out _));
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RetellEndingId,
                out _,
                out _));
        }

        [Test]
        public void TryGet_KnownEndings_ShouldReturnExpectedChineseTitles()
        {
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.SealEndingId,
                out string sealTitle,
                out _));
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RestartEndingId,
                out string restartTitle,
                out _));
            Assert.IsTrue(EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RetellEndingId,
                out string retellTitle,
                out _));

            Assert.AreEqual("封存核心", sealTitle);
            Assert.AreEqual("重启回声", restartTitle);
            Assert.AreEqual("共述回声", retellTitle);
        }

        [Test]
        public void TryGet_KnownEndings_ShouldReturnNonEmptyDescriptionsWithoutInternalIds()
        {
            string[] endingIds =
            {
                DuskCourtEndingPalette.SealEndingId,
                DuskCourtEndingPalette.RestartEndingId,
                DuskCourtEndingPalette.RetellEndingId
            };

            for (int i = 0; i < endingIds.Length; i++)
            {
                Assert.IsTrue(EndingSummaryCatalog.TryGet(
                    endingIds[i],
                    out string title,
                    out string description));

                Assert.IsFalse(string.IsNullOrWhiteSpace(title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(description));
                StringAssert.DoesNotContain(endingIds[i], title);
                StringAssert.DoesNotContain(endingIds[i], description);
                StringAssert.DoesNotContain("ending_", title);
                StringAssert.DoesNotContain("ending_", description);
            }
        }

        [Test]
        public void TryGet_Descriptions_ShouldMatchEndingGraphClosingDialogue()
        {
            EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.SealEndingId,
                out _,
                out string sealDescription);
            EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RestartEndingId,
                out _,
                out string restartDescription);
            EndingSummaryCatalog.TryGet(
                DuskCourtEndingPalette.RetellEndingId,
                out _,
                out string retellDescription);

            // 封存：记忆冻结、留声灯噤声。
            StringAssert.Contains("锁链", sealDescription);
            StringAssert.Contains("冻结", sealDescription);
            StringAssert.Contains("记忆", sealDescription);
            StringAssert.Contains("留声灯", sealDescription);

            // 重启：回响树重新运转、真实记录流通、芽睁开眼。
            StringAssert.Contains("回响树", restartDescription);
            StringAssert.Contains("真实记录", restartDescription);
            StringAssert.Contains("疼痛", restartDescription);
            StringAssert.Contains("芽", restartDescription);

            // 共述：四份证词并排、小回声成为守护者。
            StringAssert.Contains("证词", retellDescription);
            StringAssert.Contains("完整", retellDescription);
            StringAssert.Contains("小回声", retellDescription);
            StringAssert.Contains("守护者", retellDescription);

            Assert.AreNotEqual(sealDescription, restartDescription);
            Assert.AreNotEqual(restartDescription, retellDescription);
            Assert.AreNotEqual(sealDescription, retellDescription);
        }

        [Test]
        public void TryGet_UnknownEndingId_ShouldReturnFalseWithoutEchoingInput()
        {
            bool found = EndingSummaryCatalog.TryGet(
                "ending_unknown_xyz",
                out string title,
                out string description);

            Assert.IsFalse(found);
            Assert.AreEqual(string.Empty, title);
            Assert.AreEqual(string.Empty, description);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void TryGet_EmptyEndingId_ShouldReturnFalse(string endingId)
        {
            bool found = EndingSummaryCatalog.TryGet(
                endingId,
                out string title,
                out string description);

            Assert.IsFalse(found);
            Assert.AreEqual(string.Empty, title);
            Assert.AreEqual(string.Empty, description);
        }

        [Test]
        public void NullGameContext_ShouldReturnSafeEmptyResult()
        {
            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingCount(null));

            IReadOnlyList<string> names =
                EndingSummaryCatalog.GetReachedEndingNames(null);

            Assert.IsNotNull(names);
            Assert.AreEqual(0, names.Count);
        }

        [Test]
        public void GetReachedEndingCount_NoEndingVariables_ShouldReturnZero()
        {
            GameContext context = new GameContext(null, null, null);

            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingNames(context).Count);
        }

        [Test]
        public void GetReachedEndingCount_OnlySealReached_ShouldReturnOne()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);

            Assert.AreEqual(1, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(
                "封存核心",
                string.Join(",", EndingSummaryCatalog.GetReachedEndingNames(context)));
        }

        [Test]
        public void GetReachedEndingCount_OnlyRestartReached_ShouldReturnOne()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_restart_reached", 1);

            Assert.AreEqual(1, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(
                "重启回声",
                string.Join(",", EndingSummaryCatalog.GetReachedEndingNames(context)));
        }

        [Test]
        public void GetReachedEndingCount_OnlyRetellReached_ShouldReturnOne()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_retell_reached", 1);

            Assert.AreEqual(1, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(
                "共述回声",
                string.Join(",", EndingSummaryCatalog.GetReachedEndingNames(context)));
        }

        [Test]
        public void GetReachedEndingCount_AllThreeReached_ShouldReturnThreeInFixedOrder()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_retell_reached", 1);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 1);

            Assert.AreEqual(3, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(
                "封存核心,重启回声,共述回声",
                string.Join(",", EndingSummaryCatalog.GetReachedEndingNames(context)));
        }

        [Test]
        public void GetReachedEndingCount_ZeroValues_ShouldNotCount()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 0);
            context.SetStoryVariable("ending_restart_reached", 0);
            context.SetStoryVariable("ending_retell_reached", 0);

            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingNames(context).Count);
        }

        [Test]
        public void GetReachedEndingCount_NegativeValue_ShouldFollowNonZeroRule()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", -1);

            // 与 GameContextFormatter 的结局语义一致：值非零即视为已达成。
            Assert.AreEqual(1, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(
                "封存核心",
                string.Join(",", EndingSummaryCatalog.GetReachedEndingNames(context)));
        }

        [Test]
        public void GetReachedEndingCount_OtherStoryVariables_ShouldNotAffectCount()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("testimony_zhuo", 1);
            context.SetStoryVariable("testimony_lan", 1);
            context.SetStoryVariable("testimony_ya", 1);
            context.SetStoryVariable("public_trust", 2);
            context.SetStoryVariable("unrelated_flag", 5);

            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingCount(context));
            Assert.AreEqual(0, EndingSummaryCatalog.GetReachedEndingNames(context).Count);
        }

        [Test]
        public void GetReachedEndingNames_OnlyIncludesReachedInFixedOrder()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_retell_reached", 1);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 0);

            IReadOnlyList<string> names =
                EndingSummaryCatalog.GetReachedEndingNames(context);

            Assert.AreEqual(2, names.Count);
            Assert.AreEqual("封存核心", names[0]);
            Assert.AreEqual("共述回声", names[1]);
        }

        [Test]
        public void EndingQueries_ShouldNotModifyGameContext()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_restart_reached", 0);
            context.SetStoryVariable("ending_retell_reached", -2);
            context.SetStoryVariable("testimony_yan", 1);
            context.SetStoryVariable("public_trust", 2);

            Dictionary<string, int> before =
                new Dictionary<string, int>(context.StoryVariables);

            EndingSummaryCatalog.GetReachedEndingCount(context);
            EndingSummaryCatalog.GetReachedEndingNames(context);

            Assert.AreEqual(before.Count, context.StoryVariables.Count);
            foreach (KeyValuePair<string, int> pair in before)
            {
                Assert.IsTrue(context.StoryVariables.ContainsKey(pair.Key));
                Assert.AreEqual(pair.Value, context.StoryVariables[pair.Key]);
            }
        }

        [Test]
        public void GetReachedEndingNames_ReturnedCollection_ShouldBeReadOnlyAndIsolated()
        {
            GameContext context = new GameContext(null, null, null);
            context.SetStoryVariable("ending_seal_reached", 1);
            context.SetStoryVariable("ending_retell_reached", 1);

            IReadOnlyList<string> names =
                EndingSummaryCatalog.GetReachedEndingNames(context);

            IList<string> mutable = names as IList<string>;
            Assert.IsNotNull(mutable);
            Assert.Throws<NotSupportedException>(() => mutable.Add("篡改结局"));
            Assert.Throws<NotSupportedException>(() => mutable.Clear());

            IReadOnlyList<string> again =
                EndingSummaryCatalog.GetReachedEndingNames(context);
            Assert.AreEqual(2, again.Count);
            Assert.AreEqual("封存核心", again[0]);
            Assert.AreEqual("共述回声", again[1]);
        }
    }
}
