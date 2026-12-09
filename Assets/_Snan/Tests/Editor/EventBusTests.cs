using System;
using NUnit.Framework;
using Snan.Core;

namespace Snan.Tests.Editor
{
    public sealed class EventBusTests
    {
        private sealed class SpyState : IExperienceState
        {
            public ExperienceState State { get; }
            public int EnterCount { get; private set; }
            public int ExitCount { get; private set; }

            public SpyState(ExperienceState state)
            {
                State = state;
            }

            public void OnEnter() => EnterCount++;
            public void OnExit() => ExitCount++;
        }

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            Services.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            Services.ClearAll();
        }

        [Test]
        public void SubscribePublishUnsubscribe_WorksAndIgnoresDuplicates()
        {
            int calls = 0;
            int lastCount = -1;
            Action<DipCompleted> handler = evt =>
            {
                calls++;
                lastCount = evt.Count;
            };

            EventBus.Subscribe(handler);
            EventBus.Subscribe(handler);
            EventBus.Publish(new DipCompleted(2, 3));

            Assert.AreEqual(1, calls);
            Assert.AreEqual(2, lastCount);

            EventBus.Unsubscribe(handler);
            EventBus.Publish(new DipCompleted(3, 3));
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void ReentrantUnsubscribeDuringPublish_IsSafe()
        {
            int firstCalls = 0;
            int secondCalls = 0;
            Action<PauseChanged> first = null;
            Action<PauseChanged> second = _ => secondCalls++;
            first = _ =>
            {
                firstCalls++;
                EventBus.Unsubscribe(first);
                EventBus.Subscribe(second);
            };

            EventBus.Subscribe(first);
            EventBus.Publish(new PauseChanged(true));
            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(0, secondCalls);

            EventBus.Publish(new PauseChanged(false));
            Assert.AreEqual(1, firstCalls);
            Assert.AreEqual(1, secondCalls);
        }

        [Test]
        public void ClearAll_RemovesAllSubscriptions()
        {
            int hits = 0;
            EventBus.Subscribe<LanguageChanged>(_ => hits++);
            EventBus.ClearAll();
            EventBus.Publish(new LanguageChanged(LanguageId.Hindi));
            Assert.AreEqual(0, hits);
        }

        [Test]
        public void Services_RegisterTryGetUnregister_Works()
        {
            ExperienceStateMachine sm = new ExperienceStateMachine();
            Services.Register(sm);

            Assert.IsTrue(Services.TryGet(out ExperienceStateMachine resolved));
            Assert.AreSame(sm, resolved);

            Services.Unregister<ExperienceStateMachine>();
            Assert.IsFalse(Services.TryGet(out ExperienceStateMachine _));
            Assert.Throws<InvalidOperationException>(() => Services.Get<ExperienceStateMachine>());
        }

        [Test]
        public void ExperienceStateMachine_TransitionsAndPause_PublishEvents()
        {
            ExperienceStateMachine sm = new ExperienceStateMachine();
            SpyState boot = new SpyState(ExperienceState.Boot);
            SpyState menu = new SpyState(ExperienceState.MainMenu);
            sm.RegisterState(boot);
            sm.RegisterState(menu);

            ExperienceState lastState = ExperienceState.Credits;
            bool lastPause = false;
            EventBus.Subscribe<ExperienceStateChanged>(e => lastState = e.State);
            EventBus.Subscribe<PauseChanged>(e => lastPause = e.Paused);

            sm.GoTo(ExperienceState.Boot);
            sm.GoTo(ExperienceState.MainMenu);
            Assert.AreEqual(1, boot.EnterCount);
            Assert.AreEqual(1, boot.ExitCount);
            Assert.AreEqual(1, menu.EnterCount);
            Assert.AreEqual(ExperienceState.MainMenu, lastState);

            sm.Pause();
            Assert.IsTrue(sm.IsPaused);
            Assert.IsTrue(lastPause);

            sm.Resume();
            Assert.IsFalse(sm.IsPaused);
            Assert.IsFalse(lastPause);
        }
    }
}
