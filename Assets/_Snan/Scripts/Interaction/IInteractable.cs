using UnityEngine;

namespace Snan.Interaction
{
    /// <summary>
    /// Contract for any world-space object or ritual anchor the player can look at or stand inside and interact with.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>
        /// Localization key for the interaction prompt (e.g., <c>prompt.hold</c> or <c>prompt.interact</c>).
        /// </summary>
        string PromptKey { get; }

        /// <summary>
        /// Seconds required to hold interact (0 for instant tap).
        /// </summary>
        float HoldSeconds { get; }

        /// <summary>
        /// Returns <c>true</c> if <paramref name="actor"/> currently satisfies interaction preconditions.
        /// </summary>
        /// <param name="actor">The player root GameObject.</param>
        /// <returns><c>true</c> when interaction is allowed.</returns>
        bool CanInteract(GameObject actor);

        /// <summary>
        /// Executes the interaction for <paramref name="actor"/>.
        /// </summary>
        /// <param name="actor">The player root GameObject.</param>
        void Interact(GameObject actor);
    }
}
