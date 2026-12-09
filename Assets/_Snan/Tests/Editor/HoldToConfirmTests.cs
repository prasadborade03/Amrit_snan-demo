using NUnit.Framework;
using Snan.Interaction;
using UnityEngine;

namespace Snan.Tests.Editor
{
    public sealed class HoldToConfirmTests
    {
        private sealed class FakeInteractable : IInteractable
        {
            public string PromptKey => "prompt.hold";
            public float HoldSeconds { get; set; }
            public bool Allow { get; set; } = true;
            public bool CanInteract(GameObject actor) => Allow;
            public void Interact(GameObject actor) { }
        }

        [Test]
        public void TapInteractable_CompletesImmediatelyOnPress()
        {
            HoldToConfirm tracker = new HoldToConfirm();
            FakeInteractable target = new FakeInteractable { HoldSeconds = 0f };

            Assert.IsFalse(tracker.Step(target, true, pressed: false, held: false, released: false, 0.016f));
            Assert.IsTrue(tracker.Step(target, true, pressed: true, held: true, released: false, 0.016f));
            Assert.IsFalse(tracker.IsHolding);
        }

        [Test]
        public void HoldInteractable_TracksProgressAndRequiresReleaseBeforeRetrigger()
        {
            HoldToConfirm tracker = new HoldToConfirm();
            FakeInteractable target = new FakeInteractable { HoldSeconds = 1.0f };

            Assert.IsFalse(tracker.Step(target, true, pressed: true, held: true, released: false, 0.5f));
            Assert.IsTrue(tracker.IsHolding);
            Assert.AreEqual(0.5f, tracker.Progress, 0.001f);

            // Completes at 1.0s
            Assert.IsTrue(tracker.Step(target, true, pressed: false, held: true, released: false, 0.5f));
            Assert.IsFalse(tracker.IsHolding);

            // Staying held does not immediately retrigger
            Assert.IsFalse(tracker.Step(target, true, pressed: false, held: true, released: false, 1.5f));

            // Release resets awaitingRelease
            Assert.IsFalse(tracker.Step(target, true, pressed: false, held: false, released: true, 0.016f));
            Assert.IsTrue(tracker.Step(target, true, pressed: true, held: true, released: false, 1.0f));
        }
    }
}
