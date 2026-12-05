using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Core.Tests
{
    /// <summary>
    /// 事件总线异常隔离测试：
    /// 验证某个订阅者抛异常时，异常被捕获记录、不穿透 Raise、且后续订阅者仍收到事件。
    /// </summary>
    public class EventBusTests
    {
        private class TestListener
        {
            public int ReceivedCount { get; private set; }

            public void OnEvent(TestEvt evt)
            {
                ReceivedCount++;
            }
        }
        /// <summary>测试专用事件（EventBus 约束事件必须为 struct）</summary>
        public struct TestEvt { public int Payload; }

        //每个测试前重置状态。Unity Test Framework 会跨测试复用 fixture 实例（本仓库实测），
        private bool _firstCalled;
        private bool _secondCalled;

        private void ThrowingHandler(TestEvt e)
        {
            _firstCalled = true;
            throw new InvalidOperationException("第一个订阅者故意抛出");
        }

        private void NormalHandler(TestEvt e)
        {
            _secondCalled = true;
            Debug.Log($"[EventBusTests] 第二个订阅者已执行 —— 不受前一个异常的影响 (payload={e.Payload})");
        }

        // ── 订阅/退订生命周期测试 ──
        private int _receivedCount;
        private void CountingHandler(TestEvt e) => _receivedCount++;

        /// <summary>
        /// 每个测试前重置状态。Unity Test Framework 会跨测试复用 fixture 实例（本仓库实测），
        /// 字段不会自动归零 —— 测试绝不能依赖"每测试新实例"的假设。
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();     // 静态订阅清零（防上一个测试异常中断、TearDown 未执行的残留）
            _firstCalled = false;
            _secondCalled = false;
            _receivedCount = 0;
        }

        [OneTimeSetUp]
        public void OneTimeSetUp() => EventBus.ClearAll();

        /// <summary>EventBus 是静态的，必须清理订阅，防止污染其他测试（对应 ClearAll 的存在意义）</summary>
        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<TestEvt>(ThrowingHandler);
            EventBus.Unsubscribe<TestEvt>(NormalHandler);
            EventBus.Unsubscribe<TestEvt>(CountingHandler);
        }

        [Test]
        public void Raise_FirstSubscriberThrows_SecondStillExecutes()
        {
            EventBus.Subscribe<TestEvt>(ThrowingHandler);
            EventBus.Subscribe<TestEvt>(NormalHandler);

            // 预期日志声明：必须在实际产生之前声明，且顺序与产生顺序一致
            LogAssert.Expect(LogType.Exception, new Regex("故意抛出"));        // ① 第一个订阅者的异常（Raise 中）
            LogAssert.Expect(LogType.Log, new Regex("第二个订阅者已执行"));     // ② 第二个订阅者的确认日志（Raise 中）
            LogAssert.Expect(LogType.Log, new Regex("异常隔离验证通过"));       // ③ 测试末尾的总结日志

            Assert.DoesNotThrow(() => EventBus.Raise(new TestEvt { Payload = 1 }));
            Assert.IsTrue(_firstCalled, "第一个订阅者应已执行（并在其中抛出异常）");
            Assert.IsTrue(_secondCalled, "第二个订阅者不应受前一个异常的影响");

            Debug.Log("[EventBusTests] ✅ 异常隔离验证通过：Raise 未被穿透，两个订阅者均已执行");
            LogAssert.NoUnexpectedReceived();
        }


        [Test]
        public void Raise_NoSubscriber_ReturnsSafely()
        {
            // 边界：无订阅者时 TryGetValue 失败直接返回，不抛错不产生日志
            Assert.DoesNotThrow(() => EventBus.Raise(new TestEvt { Payload = 2 }));
            LogAssert.NoUnexpectedReceived();
        }

        /// <summary>订阅后 Raise，应恰好收到一次通知</summary>
        [Test]
        public void Subscribe_Raise_ReceivesEvent()
        {
            EventBus.Subscribe<TestEvt>(CountingHandler);

            EventBus.Raise(new TestEvt { Payload = 1 });

            Assert.AreEqual(1, _receivedCount);
        }

        /// <summary>
        /// 退订后不再收到通知：
        /// Subscribe → Raise（收到1次）→ Unsubscribe → Raise（计数保持1）
        /// </summary>
        [Test]
        public void Unsubscribe_Raise_DoesNotReceiveEvent()
        {
            // 阶段1：订阅生效
            EventBus.Subscribe<TestEvt>(CountingHandler);
            EventBus.Raise(new TestEvt { Payload = 1 });
            Assert.AreEqual(1, _receivedCount, "订阅后第一次 Raise 应收到一次通知");   // 检查点：确认订阅确实生效过

            // 阶段2：退订后不再接收
            EventBus.Unsubscribe<TestEvt>(CountingHandler);
            EventBus.Raise(new TestEvt { Payload = 2 });

            Assert.AreEqual(1, _receivedCount, "退订后再次 Raise，计数不应增加");
        }

        [Test]
        public void Subscribe_DuplicateHandler_OnlyInvokeOnce()
        {
            EventBus.Subscribe<TestEvt>(CountingHandler);
            EventBus.Subscribe<TestEvt>(CountingHandler);   // 重复订阅
            LogAssert.Expect(LogType.Warning, new Regex("重复订阅"));

            EventBus.Raise(new TestEvt { Payload = 1 });
            Assert.AreEqual(1, _receivedCount, "重复订阅同一处理器，应只执行一次");
        }

        [Test]
        public void Subscribe_DifferentHandlers_BothReceiveEvent()
        {
            var listener1 = new TestListener();
            var listener2 = new TestListener();
            EventBus.Subscribe<TestEvt>(listener1.OnEvent);
            EventBus.Subscribe<TestEvt>(listener2.OnEvent);
            EventBus.Raise(new TestEvt { Payload = 1 });
            Assert.AreEqual(1, listener1.ReceivedCount, "第一个订阅者应收到事件");
            Assert.AreEqual(1, listener2.ReceivedCount, "第二个订阅者应收到事件");
            EventBus.Unsubscribe<TestEvt>(listener1.OnEvent);
            EventBus.Unsubscribe<TestEvt>(listener2.OnEvent);
        }

        [Test]
        public void Raise_UnsubscribeDuringRaise_UsesSnapshot()
        {
            int receivedCount1 = 0;
            Action<TestEvt> listenerB = evt =>
            {
                receivedCount1++;
            };
            Action<TestEvt> listenerA = evt =>
            {
                EventBus.Unsubscribe<TestEvt>(listenerB);
            };
            EventBus.Subscribe<TestEvt>(listenerA);
            EventBus.Subscribe<TestEvt>(listenerB);
            //第一次发布
            EventBus.Raise(new TestEvt { Payload = 1 });

            Assert.AreEqual(1, receivedCount1, "B订阅者应收到事件");

            //第二次发布，B订阅者已被退订，不应收到事件
            EventBus.Raise(new TestEvt { Payload = 2 });
            Assert.AreEqual(1, receivedCount1, "B已经退订，不应再收到事件");

            EventBus.Unsubscribe<TestEvt>(listenerA);
            EventBus.Unsubscribe<TestEvt>(listenerB);
        }
        [Test]
        public void Subscribe_NullHandler_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => EventBus.Subscribe<TestEvt>(null));
        }
        [Test]
        public void Unsubscribe_NullHandler_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => EventBus.Unsubscribe<TestEvt>(null));
        }
    }
}
