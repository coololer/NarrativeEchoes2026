using System.Collections.Generic;
using NUnit.Framework;
using NarrativeEchoes.LLM;
using UnityEngine;

namespace NarrativeEchoes.Tests
{
    public class AIInputSessionTests
    {
        private readonly List<NPCDialogueData> _createdNpcs =
            new List<NPCDialogueData>();

        private AIInputSession _session;
        private NPCDialogueData _yan;
        private NPCDialogueData _zhuo;

        [SetUp]
        public void SetUp()
        {
            _session = new AIInputSession();
            _yan = CreateNpc();
            _zhuo = CreateNpc();
        }

        [TearDown]
        public void TearDown()
        {
            _session.Dispose();

            foreach (NPCDialogueData npc in _createdNpcs)
            {
                if (npc != null)
                {
                    ScriptableObject.DestroyImmediate(npc);
                }
            }

            _createdNpcs.Clear();
        }

        [Test]
        public void Open_ValidNpc_ShouldSetCurrentNpcAndOpen()
        {
            Assert.IsFalse(_session.IsOpen);
            Assert.IsNull(_session.CurrentNpc);

            bool opened = _session.Open(_yan);

            Assert.IsTrue(opened);
            Assert.IsTrue(_session.IsOpen);
            Assert.AreSame(_yan, _session.CurrentNpc);
            Assert.IsFalse(_session.IsRequesting);
        }

        [Test]
        public void Open_NullNpc_ShouldReturnFalseAndStayClosed()
        {
            Assert.IsFalse(_session.Open(null));
            Assert.IsFalse(_session.IsOpen);
            Assert.IsNull(_session.CurrentNpc);
        }

        [Test]
        public void Open_WhileAlreadyOpen_ShouldReturnFalseButStayOpen()
        {
            Assert.IsTrue(_session.Open(_yan));

            Assert.IsFalse(_session.Open(_zhuo));

            Assert.IsTrue(_session.IsOpen);
            Assert.AreSame(_zhuo, _session.CurrentNpc);
        }

        [Test]
        public void TryBeginRequest_WithoutOpen_ShouldBeRejected()
        {
            Assert.IsFalse(_session.TryBeginRequest(out AIRequestLease lease));
            Assert.IsNull(lease);
            Assert.IsFalse(_session.IsRequesting);
        }

        [Test]
        public void TryBeginRequest_WhileRequesting_ShouldRejectConcurrentRequest()
        {
            _session.Open(_yan);
            AIRequestLease first = BeginRequest(_session);

            bool secondStarted =
                _session.TryBeginRequest(out AIRequestLease second);

            Assert.IsFalse(secondStarted);
            Assert.IsNull(second);
            Assert.IsTrue(_session.IsRequesting);
            Assert.IsTrue(_session.IsCurrent(first));
            Assert.IsFalse(first.Token.IsCancellationRequested);

            first.Dispose();
        }

        [Test]
        public void BeginRequest_AfterCancel_ShouldGiveNewGeneration()
        {
            _session.Open(_yan);
            AIRequestLease first = BeginRequest(_session);

            Assert.IsTrue(_session.CancelRequest());

            AIRequestLease second = BeginRequest(_session);

            Assert.AreNotEqual(first.Generation, second.Generation);
            Assert.IsFalse(_session.IsCurrent(first));
            Assert.IsTrue(_session.IsCurrent(second));
            Assert.IsTrue(first.Token.IsCancellationRequested);
            Assert.IsFalse(second.Token.IsCancellationRequested);

            first.Dispose();
            second.Dispose();
        }

        [Test]
        public void CancelRequest_ShouldCancelTokenAndSuppressFallback()
        {
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            bool canceled = _session.CancelRequest();

            Assert.IsTrue(canceled);
            Assert.IsTrue(lease.Token.IsCancellationRequested);

            // 表现层只对 IsCurrent 为 true 的请求展示回复或触发本地降级；
            // 取消后租约立即失效，因此取消分支不会误走降级。
            Assert.IsFalse(_session.IsCurrent(lease));
            Assert.IsFalse(_session.IsRequesting);

            lease.Dispose();
        }

        [Test]
        public void CancelRequest_WithoutActiveRequest_ShouldReturnFalse()
        {
            Assert.IsFalse(_session.CancelRequest());

            _session.Open(_yan);

            Assert.IsFalse(_session.CancelRequest());
        }

        [Test]
        public void CancelRequest_ShouldNotClosePanelOrClearNpc()
        {
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            _session.CancelRequest();

            Assert.IsTrue(_session.IsOpen);
            Assert.AreSame(_yan, _session.CurrentNpc);

            lease.Dispose();
        }

        [Test]
        public void Open_AnotherNpc_ShouldIsolateOldRequest()
        {
            _session.Open(_yan);
            AIRequestLease oldLease = BeginRequest(_session);

            // 面板已打开时再次 Open 返回 false，但仍会切换 NPC 并取消旧请求。
            Assert.IsFalse(_session.Open(_zhuo));

            Assert.IsTrue(_session.IsOpen);
            Assert.AreSame(_zhuo, _session.CurrentNpc);
            Assert.IsFalse(_session.IsRequesting);
            Assert.IsTrue(oldLease.Token.IsCancellationRequested);
            Assert.IsFalse(_session.IsCurrent(oldLease));

            AIRequestLease newLease = BeginRequest(_session);

            Assert.AreSame(_zhuo, newLease.Npc);
            Assert.IsTrue(_session.IsCurrent(newLease));
            Assert.IsFalse(_session.IsCurrent(oldLease));

            oldLease.Dispose();
            newLease.Dispose();
        }

        [Test]
        public void EndRequest_StaleLease_ShouldNotUnlockNewRequest()
        {
            _session.Open(_yan);
            AIRequestLease oldLease = BeginRequest(_session);
            _session.CancelRequest();

            AIRequestLease newLease = BeginRequest(_session);
            Assert.IsTrue(_session.IsRequesting);

            // 旧请求迟到的 finally 不允许解锁新请求的界面与输入框。
            Assert.IsFalse(_session.EndRequest(oldLease));
            Assert.IsTrue(_session.IsRequesting);
            Assert.IsTrue(_session.IsCurrent(newLease));

            Assert.IsTrue(_session.EndRequest(newLease));
            Assert.IsFalse(_session.IsRequesting);

            oldLease.Dispose();
            newLease.Dispose();
        }

        [Test]
        public void EndRequest_ActiveLease_ShouldReleaseRequestingState()
        {
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            bool released = _session.EndRequest(lease);

            Assert.IsTrue(released);
            Assert.IsFalse(_session.IsRequesting);
            Assert.IsTrue(_session.IsOpen);
            Assert.AreSame(_yan, _session.CurrentNpc);

            lease.Dispose();
        }

        [Test]
        public void EndRequest_AfterLeaseDisposed_ShouldStillReleaseState()
        {
            // 表现层 finally 的顺序是先 lease.Dispose() 再 EndRequest()。
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            lease.Dispose();

            Assert.IsTrue(_session.EndRequest(lease));
            Assert.IsFalse(_session.IsRequesting);
        }

        [Test]
        public void Close_ShouldCancelActiveRequestAndReportOpenState()
        {
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            bool wasOpen = _session.Close();

            Assert.IsTrue(wasOpen);
            Assert.IsFalse(_session.IsOpen);
            Assert.IsNull(_session.CurrentNpc);
            Assert.IsFalse(_session.IsRequesting);
            Assert.IsTrue(lease.Token.IsCancellationRequested);
            Assert.IsFalse(_session.IsCurrent(lease));

            // 已关闭时再次 Close 返回 false，不会重复发布中止事件。
            Assert.IsFalse(_session.Close());

            lease.Dispose();
        }

        [Test]
        public void TryBeginRequest_AfterClose_ShouldBeRejected()
        {
            _session.Open(_yan);
            _session.Close();

            Assert.IsFalse(_session.TryBeginRequest(out AIRequestLease lease));
            Assert.IsNull(lease);
        }

        [Test]
        public void Dispose_ShouldRejectFurtherOperationsAndCancelRequest()
        {
            _session.Open(_yan);
            AIRequestLease lease = BeginRequest(_session);

            _session.Dispose();
            _session.Dispose();

            Assert.IsTrue(_session.IsDisposed);
            Assert.IsFalse(_session.IsOpen);
            Assert.IsNull(_session.CurrentNpc);
            Assert.IsFalse(_session.IsRequesting);
            Assert.IsTrue(lease.Token.IsCancellationRequested);
            Assert.IsFalse(_session.IsCurrent(lease));
            Assert.IsFalse(_session.Open(_zhuo));
            Assert.IsFalse(_session.TryBeginRequest(out AIRequestLease leaseAfter));
            Assert.IsNull(leaseAfter);
            Assert.IsFalse(_session.EndRequest(lease));

            lease.Dispose();
        }

        [Test]
        public void IsCurrent_NullLease_ShouldReturnFalse()
        {
            _session.Open(_yan);

            Assert.IsFalse(_session.IsCurrent(null));
        }

        private NPCDialogueData CreateNpc()
        {
            NPCDialogueData npc =
                ScriptableObject.CreateInstance<NPCDialogueData>();
            _createdNpcs.Add(npc);
            return npc;
        }

        private static AIRequestLease BeginRequest(AIInputSession session)
        {
            bool started = session.TryBeginRequest(out AIRequestLease lease);

            Assert.IsTrue(started);
            Assert.IsNotNull(lease);
            return lease;
        }
    }
}
