using NUnit.Framework;
using NarrativeEchoes.LLM;

namespace NarrativeEchoes.Tests
{
    public class DialogueRequestGenerationTests
    {
        private DialogueRequestGeneration _generation;

        [SetUp]
        public void SetUp()
        {
            _generation = new DialogueRequestGeneration();
        }

        [Test]
        public void BeginRequest_ShouldReturnCurrentGeneration()
        {
            int requestId = _generation.BeginRequest();

            Assert.IsTrue(_generation.IsCurrent(requestId));
        }

        [Test]
        public void BeginNewRequest_ShouldInvalidatePreviousRequest()
        {
            int oldRequestId = _generation.BeginRequest();

            int newRequestId = _generation.BeginRequest();

            Assert.IsFalse(_generation.IsCurrent(oldRequestId));
            Assert.IsTrue(_generation.IsCurrent(newRequestId));
        }

        [Test]
        public void Invalidate_ShouldMakeCurrentRequestStale()
        {
            int requestId = _generation.BeginRequest();

            _generation.Invalidate();

            Assert.IsFalse(_generation.IsCurrent(requestId));
        }

        [Test]
        public void OldRequest_ShouldRemainStaleAfterNewRequestStarts()
        {
            int requestA = _generation.BeginRequest();

            _generation.Invalidate();

            int requestB = _generation.BeginRequest();

            Assert.IsFalse(_generation.IsCurrent(requestA));
            Assert.IsTrue(_generation.IsCurrent(requestB));
        }

        [Test]
        public void RepeatedInvalidation_ShouldNotRestoreOldRequest()
        {
            int requestA = _generation.BeginRequest();

            _generation.Invalidate();
            _generation.Invalidate();

            int requestB = _generation.BeginRequest();

            Assert.IsFalse(_generation.IsCurrent(requestA));
            Assert.IsTrue(_generation.IsCurrent(requestB));
        }

        [Test]
        public void IsCurrent_UnassignedGenerationZero_ShouldReturnFalse()
        {
            Assert.IsFalse(_generation.IsCurrent(0));

            int requestId = _generation.BeginRequest();

            Assert.IsFalse(_generation.IsCurrent(0));
            Assert.IsTrue(_generation.IsCurrent(requestId));
        }

        [Test]
        public void SameNpcRequests_ShouldStillHaveDifferentGenerations()
        {
            // 即使两个请求属于同一个 NPC，
            // 也必须通过请求代次区分。
            int requestA = _generation.BeginRequest();
            int requestB = _generation.BeginRequest();

            Assert.AreNotEqual(requestA, requestB);
            Assert.IsFalse(_generation.IsCurrent(requestA));
            Assert.IsTrue(_generation.IsCurrent(requestB));
        }
    }
}