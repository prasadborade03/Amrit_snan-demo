using Snan.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Base class for all UI screens and overlays providing calm <see cref="CanvasGroup"/> ease-out fading (150-250 ms),
    /// <c>ReduceMotion</c> compliance, focus management, and back/cancel handling.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class ScreenBase : MonoBehaviour
    {
        [Header("Screen Base")]
        [SerializeField] private ThemeSO theme;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Selectable defaultSelected;

        private bool _isVisible;
        private bool _isFading;
        private float _fadeElapsed;
        private float _fadeDuration;
        private float _fadeStartAlpha;
        private float _fadeTargetAlpha;
        private bool _deactivateOnFadeComplete;

        /// <summary>Gets whether the screen is currently intended to be visible.</summary>
        public bool IsVisible => _isVisible;

        /// <summary>Gets the assigned <see cref="ThemeSO"/>.</summary>
        public ThemeSO Theme => theme;

        /// <summary>Gets whether showing this screen blocks gameplay input.</summary>
        public virtual bool BlocksGameplay => true;

        /// <summary>
        /// Assigns shared <see cref="ThemeSO"/>, <see cref="CanvasGroup"/>, and initial focus target from builder scripts.
        /// </summary>
        public void ConfigureBase(ThemeSO uiTheme, CanvasGroup group, Selectable initialFocus = null)
        {
            theme = uiTheme;
            canvasGroup = group;
            defaultSelected = initialFocus;
        }

        /// <summary>
        /// Shows the screen with a calm ease-out fade (or instantaneously if <paramref name="instant"/> or <c>ReduceMotion</c> is active).
        /// </summary>
        /// <param name="instant"><c>true</c> to skip animation.</param>
        public void Show(bool instant = false)
        {
            EnsureCanvasGroup();
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }

            _isVisible = true;
            _deactivateOnFadeComplete = false;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            float duration = ResolveFadeDuration(instant);
            if (duration <= 0.001f)
            {
                _isFading = false;
                canvasGroup.alpha = 1f;
            }
            else
            {
                _isFading = true;
                _fadeElapsed = 0f;
                _fadeDuration = duration;
                _fadeStartAlpha = canvasGroup.alpha;
                _fadeTargetAlpha = 1f;
            }

            OnShown();
            SelectDefaultTarget();
        }

        /// <summary>
        /// Hides the screen with a calm ease-out fade (or instantaneously if <paramref name="instant"/> or <c>ReduceMotion</c> is active).
        /// </summary>
        /// <param name="instant"><c>true</c> to skip animation.</param>
        public void Hide(bool instant = false)
        {
            EnsureCanvasGroup();
            _isVisible = false;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null &&
                events.currentSelectedGameObject.transform.IsChildOf(transform))
            {
                events.SetSelectedGameObject(null);
            }

            float duration = ResolveFadeDuration(instant);
            if (duration <= 0.001f || !gameObject.activeInHierarchy)
            {
                _isFading = false;
                canvasGroup.alpha = 0f;
                gameObject.SetActive(false);
            }
            else
            {
                _isFading = true;
                _fadeElapsed = 0f;
                _fadeDuration = duration;
                _fadeStartAlpha = canvasGroup.alpha;
                _fadeTargetAlpha = 0f;
                _deactivateOnFadeComplete = true;
            }

            OnHidden();
        }

        /// <summary>
        /// Handles back/cancel input when this screen is on top of the UI stack.
        /// </summary>
        /// <returns><c>true</c> if the screen handled the back action.</returns>
        public virtual bool HandleBack()
        {
            return false;
        }

        /// <summary>Called immediately after the screen becomes visible.</summary>
        protected virtual void OnShown()
        {
        }

        /// <summary>Called immediately when the screen begins hiding.</summary>
        protected virtual void OnHidden()
        {
        }

        /// <summary>Plays standard UI confirmation click via <see cref="IAudioService"/>.</summary>
        protected static void PlayUiClick()
        {
            if (Services.TryGet(out IAudioService audio))
            {
                audio.PlayUiClick();
            }
        }

        /// <summary>Updates fade interpolation without allocating.</summary>
        protected virtual void Update()
        {
            if (!_isFading || canvasGroup == null)
            {
                return;
            }

            _fadeElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_fadeElapsed / Mathf.Max(0.001f, _fadeDuration));
            float inv = 1f - t;
            float easeOut = 1f - inv * inv * inv;
            canvasGroup.alpha = Mathf.Lerp(_fadeStartAlpha, _fadeTargetAlpha, easeOut);

            if (t >= 1f)
            {
                _isFading = false;
                canvasGroup.alpha = _fadeTargetAlpha;
                if (_deactivateOnFadeComplete)
                {
                    _deactivateOnFadeComplete = false;
                    gameObject.SetActive(false);
                }
            }
        }

        private float ResolveFadeDuration(bool instant)
        {
            if (instant)
            {
                return 0f;
            }

            bool reduceMotion = Services.TryGet(out ISettingsService settings) && settings.ReduceMotion;
            if (reduceMotion)
            {
                return 0f;
            }

            return theme != null ? theme.GetFadeDuration(false) : 0.20f;
        }

        private void EnsureCanvasGroup()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private void SelectDefaultTarget()
        {
            if (defaultSelected == null || EventSystem.current == null)
            {
                return;
            }

            if (defaultSelected.gameObject.activeInHierarchy && defaultSelected.interactable)
            {
                EventSystem.current.SetSelectedGameObject(defaultSelected.gameObject);
            }
        }
    }
}
