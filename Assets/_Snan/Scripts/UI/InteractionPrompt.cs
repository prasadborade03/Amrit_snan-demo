using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Lightweight HUD controller showing the active interaction prompt, input glyph, and radial hold ring.
    /// Zero steady-state Update allocations.
    /// </summary>
    public sealed class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text glyphText;
        [SerializeField] private Image holdRingFill;

        private bool _hasTarget;
        private bool _canInteract;
        private string _promptKey = string.Empty;
        private float _holdSeconds;

        private void Awake()
        {
            SetVisible(false);
            if (holdRingFill != null)
            {
                holdRingFill.fillAmount = 0f;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<InteractionFocusChanged>(OnFocusChanged);
            EventBus.Subscribe<HoldProgressChanged>(OnHoldProgressChanged);
            EventBus.Subscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Subscribe<InputSchemeChanged>(OnInputSchemeChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<InteractionFocusChanged>(OnFocusChanged);
            EventBus.Unsubscribe<HoldProgressChanged>(OnHoldProgressChanged);
            EventBus.Unsubscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Unsubscribe<InputSchemeChanged>(OnInputSchemeChanged);
        }

        /// <summary>
        /// Assigns UI elements programmatically from editor setup tools.
        /// </summary>
        public void Configure(CanvasGroup group, TMP_Text prompt, TMP_Text glyph, Image ringFill)
        {
            canvasGroup = group;
            promptText = prompt;
            glyphText = glyph;
            holdRingFill = ringFill;
            SetVisible(false);
            if (holdRingFill != null)
            {
                holdRingFill.fillAmount = 0f;
            }
        }

        private void OnFocusChanged(InteractionFocusChanged evt)
        {
            _hasTarget = evt.HasTarget;
            _canInteract = evt.CanInteract;
            _promptKey = evt.PromptKey ?? string.Empty;
            _holdSeconds = evt.HoldSeconds;

            if (!_hasTarget || !_canInteract)
            {
                SetVisible(false);
                if (holdRingFill != null)
                {
                    holdRingFill.fillAmount = 0f;
                }

                return;
            }

            RefreshPromptText();
            SetVisible(true);
        }

        private void OnHoldProgressChanged(HoldProgressChanged evt)
        {
            if (holdRingFill != null)
            {
                holdRingFill.fillAmount = evt.IsHolding ? Mathf.Clamp01(evt.Progress) : 0f;
            }
        }

        private void OnLanguageChanged(LanguageChanged evt)
        {
            if (_hasTarget && _canInteract)
            {
                RefreshPromptText();
            }
        }

        private void OnInputSchemeChanged(InputSchemeChanged evt)
        {
            if (_hasTarget && _canInteract)
            {
                RefreshPromptText();
            }
        }

        private void RefreshPromptText()
        {
            string glyph = "E";
            if (Services.TryGet(out IInputRouter input))
            {
                glyph = input.GetGlyph("Interact");
            }

            if (glyphText != null)
            {
                glyphText.text = glyph;
            }

            if (promptText != null)
            {
                string key = string.IsNullOrEmpty(_promptKey)
                    ? (_holdSeconds > 0.001f ? "prompt.hold" : "prompt.interact")
                    : _promptKey;

                promptText.text = Services.TryGet(out ILocalizationService l10n)
                    ? l10n.Format(key, glyph)
                    : key;
            }

            if (holdRingFill != null)
            {
                holdRingFill.enabled = _holdSeconds > 0.001f;
            }
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }
    }
}
