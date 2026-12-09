using UnityEngine;

namespace Snan.Player
{
    /// <summary>
    /// Computes gentle sinusoidal camera-root head-bob offsets while walking.
    /// Automatically yields zero offset when disabled or when <c>ReduceMotion</c> is active.
    /// </summary>
    public sealed class HeadBob : MonoBehaviour
    {
        [SerializeField] private float bobFrequency = 9.0f;
        [SerializeField] private float verticalAmplitude = 0.032f;
        [SerializeField] private float horizontalAmplitude = 0.016f;
        [SerializeField] private float blendSpeed = 10.0f;

        private float _phase;
        private float _currentWeight;

        /// <summary>
        /// Updates and returns the current local-space head-bob offset.
        /// </summary>
        /// <param name="normalizedSpeed">Horizontal speed normalized to [0, 1+].</param>
        /// <param name="isGrounded"><c>true</c> if the character controller is grounded.</param>
        /// <param name="bobAllowed"><c>true</c> if head bob is enabled and <c>ReduceMotion</c> is off.</param>
        /// <param name="deltaTime">Frame delta time.</param>
        /// <returns>Local-space offset to add to the camera root.</returns>
        public Vector3 EvaluateOffset(float normalizedSpeed, bool isGrounded, bool bobAllowed, float deltaTime)
        {
            bool active = bobAllowed && isGrounded && normalizedSpeed > 0.05f;
            float targetWeight = active ? Mathf.Clamp01(normalizedSpeed) : 0f;
            if (!bobAllowed)
            {
                ResetBob();
                return Vector3.zero;
            }
            _currentWeight = Mathf.Lerp(_currentWeight, targetWeight, 1f - Mathf.Exp(-blendSpeed * deltaTime));

            if (_currentWeight <= 0.001f)
            {
                return Vector3.zero;
            }

            if (active)
                _phase += deltaTime * bobFrequency * 0.65f * Mathf.Min(1.4f, normalizedSpeed);
            if (_phase > Mathf.PI * 2f)
            {
                _phase -= Mathf.PI * 2f;
            }

            float y = Mathf.Sin(_phase * 2f) * verticalAmplitude * 0.58f * _currentWeight;
            float x = Mathf.Sin(_phase) * horizontalAmplitude * 0.52f * _currentWeight;
            return new Vector3(x, y, 0f);
        }

        /// <summary>
        /// Resets bob phase and blend weight to rest.
        /// </summary>
        public void ResetBob()
        {
            _phase = 0f;
            _currentWeight = 0f;
        }
    }
}
