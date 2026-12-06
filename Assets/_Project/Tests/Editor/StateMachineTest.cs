using NarrativeEchoes.Core;
using NUnit.Framework;
using System;
namespace NarrativeEchoes.Combat.Tests
{
    public class StateMachineTest 
    {
        private enum TestState
        { 
        None,
        Runing,
        Paused,
        Completed
        }
        private StateMachine<TestState> _machine;
        [SetUp]
        public void SetUp()
        {
            _machine = new StateMachine<TestState>();
        }
        [Test]
        public void Initialize_SetsInitialState()
        {
            _machine.Initialize(TestState.None);
            Assert.IsTrue(_machine.IsInitialized);
            Assert.AreEqual(TestState.None, _machine.CurrentState);
        }
        [Test]
        public void Initialize_SecondTimeThrows()
        {
            _machine.Initialize(TestState.None);
            Assert.Throws<InvalidOperationException>(() => _machine.Initialize(TestState.Runing));
        }
        [Test]
        public void ChangeState_BeforeInitializeThrows()
        {
            Assert.Throws<InvalidOperationException>(() => _machine.ChangeState(TestState.Runing));
        }
        [Test]
        public void ChangeState_UpdateCurrentState()
        {
            _machine.Initialize(TestState.None);
            bool changed = _machine.ChangeState(TestState.Runing);
            Assert.IsTrue(changed);
            Assert.AreEqual(TestState.Runing, _machine.CurrentState);
        }
        [Test]
        public void ChangeState_SameStateReturnsFalse()
        {
            _machine.Initialize(TestState.Runing);
            bool changed = _machine.ChangeState(TestState.Runing);
            Assert.IsFalse(changed);
            Assert.AreEqual(TestState.Runing, _machine.CurrentState);
        }
        [Test]
        public void ChangeState_SameStateDoesNotNotify()
        {
            _machine.Initialize(TestState.Runing);
            int notificationCount = 0;
            _machine.StateChanged += (previous, next) =>
            {
                notificationCount++;
            };
            _machine.ChangeState(TestState.Runing);
            Assert.AreEqual(0, notificationCount);
        }
        [Test]
        public void CurrentState_BeforeInitializeThrows()
        {
            Assert.Throws<InvalidOperationException>(() =>
            {
                TestState state = _machine.CurrentState;
            });
        }
    }
}
