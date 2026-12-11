using System.Collections.Generic;
using Snan.Core;
using Snan.Platform;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Snan.UI
{
    /// <summary>
    /// Top-level UI shell coordinator implementing <see cref="IUIService"/>.
    /// Manages a stack of <see cref="ScreenBase"/> screens, persistent HUD/Mantra/Subtitle/Fade overlays,
    /// notice toasts, back/Escape navigation, and synchronization with <see cref="ExperienceStateMachine"/>.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    [DefaultExecutionOrder(-300)]
    public sealed class UIManager : MonoBehaviour, IUIService
    {
        [Header("Theme & Canvas")]
        [SerializeField] private ThemeSO theme;
        [SerializeField] private CanvasModeSwitcher modeSwitcher;

        [Header("Screens (Stack-Managed)")]
        [SerializeField] private ClickToBeginScreen clickToBeginScreen;
        [SerializeField] private bool showBeginScreenOnDirectEntry;
        [SerializeField] private LanguageSelectScreen languageSelectScreen;
        [SerializeField] private MainMenuScreen mainMenuScreen;
        [SerializeField] private DipCountPickerScreen dipCountPickerScreen;
        [SerializeField] private PauseScreen pauseScreen;
        [SerializeField] private SettingsScreen settingsScreen;
        [SerializeField] private ControlsHelpScreen controlsHelpScreen;
        [SerializeField] private OutroScreen outroScreen;
        [SerializeField] private CreditsScreen creditsScreen;
        [SerializeField] private LoadingScreen loadingScreen;
        [SerializeField] private MobileBlockedScreen mobileBlockedScreen;

        [Header("Persistent Overlays")]
        [SerializeField] private HudController hudController;
        [SerializeField] private MantraPanel mantraPanel;
        [SerializeField] private SubtitleBar subtitleBar;
        [SerializeField] private FadeCanvas fadeCanvas;

        [Header("Notice Toast")]
        [SerializeField] private CanvasGroup noticeGroup;
        [SerializeField] private LocalizedText noticeLocalizedText;
        [SerializeField] private float noticeDurationSeconds = 2.6f;

        private readonly List<ScreenBase> _screenStack = new List<ScreenBase>(8);
        private float _noticeTimer;
        private bool _isRegistered;
        private int _lastPauseToggleFrame = -1;

        /// <summary>Gets the active <see cref="ThemeSO"/>.</summary>
        public ThemeSO Theme => theme;

        /// <summary>Gets the <see cref="CanvasModeSwitcher"/> for this UI root.</summary>
        public CanvasModeSwitcher ModeSwitcher => modeSwitcher;

        /// <summary>Gets the active screen at the top of the UI stack, or <c>null</c> when none is shown.</summary>
        public ScreenBase TopScreen => _screenStack.Count > 0 ? _screenStack[_screenStack.Count - 1] : null;

        /// <summary>Gets the stack depth (for verification and tests).</summary>
        public int StackDepth => _screenStack.Count;
        public bool KeepDesktopCursorVisible { get; set; }

        /// <summary>Gets the assigned <see cref="HudController"/>.</summary>
        public HudController Hud => hudController;

        /// <summary>Gets the assigned <see cref="MantraPanel"/>.</summary>
        public MantraPanel Mantra => mantraPanel;

        /// <summary>Gets the assigned <see cref="SubtitleBar"/>.</summary>
        public SubtitleBar Subtitles => subtitleBar;

        /// <summary>Gets the assigned <see cref="SettingsScreen"/>.</summary>
        public SettingsScreen Settings => settingsScreen;

        private void Awake()
        {
            Services.Register<IUIService>(this);
            _isRegistered = true;

            HideAllScreensInstant();
            if (noticeGroup != null)
            {
                noticeGroup.alpha = 0f;
                noticeGroup.blocksRaycasts = false;
            }

            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                SyncToState(sm.Current, sm.IsPaused);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ExperienceStateChanged>(OnExperienceStateChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
            EventBus.Subscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Subscribe<MantraChanged>(OnMantraChanged);
            EventBus.Subscribe<SubtitleChanged>(OnSubtitleChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ExperienceStateChanged>(OnExperienceStateChanged);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            EventBus.Unsubscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Unsubscribe<MantraChanged>(OnMantraChanged);
            EventBus.Unsubscribe<SubtitleChanged>(OnSubtitleChanged);
        }

        private void OnDestroy()
        {
            if (_isRegistered && Services.TryGet(out IUIService registered) && ReferenceEquals(registered, this))
            {
                Services.Unregister<IUIService>();
            }
        }

        private void Start()
        {
            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                SyncToState(sm.Current, sm.IsPaused);
            }
            else
            {
                ShowGameplayHud(false);
            }
        }

        private void Update()
        {
            if (_noticeTimer > 0f && noticeGroup != null)
            {
                _noticeTimer -= Time.unscaledDeltaTime;
                if (_noticeTimer <= 0f)
                {
                    _noticeTimer = 0f;
                    noticeGroup.alpha = 0f;
                }
            }

            if (Services.TryGet(out IInputRouter input))
            {
                if (input.ToggleMantraPressed && IsInGameplay() && !IsPaused())
                {
                    ToggleMantraPanel();
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame && TopScreen != clickToBeginScreen && TopScreen != mobileBlockedScreen)
            {
                OpenMainMenu();
                return;
            }

            bool backPressed = (kb != null && kb.escapeKey.wasPressedThisFrame);
            if (!backPressed)
            {
                Gamepad pad = Gamepad.current;
                if (pad != null && (pad.buttonEast.wasPressedThisFrame || (TopScreen == pauseScreen && pad.startButton.wasPressedThisFrame)))
                {
                    backPressed = true;
                }
            }

            if (backPressed && Time.frameCount != _lastPauseToggleFrame && TopScreen != null)
            {
                if (!TopScreen.HandleBack() && IsSubScreenOpen())
                {
                    PopTopScreen();
                }
            }
        }

        /// <summary>
        /// Wires all 14 screens and overlays programmatically from editor setup tools.
        /// </summary>
        public void Configure(
            ThemeSO uiTheme,
            CanvasModeSwitcher switcher,
            ClickToBeginScreen clickToBegin,
            LanguageSelectScreen langSelect,
            MainMenuScreen mainMenu,
            DipCountPickerScreen dipPicker,
            PauseScreen pause,
            SettingsScreen settings,
            ControlsHelpScreen controls,
            OutroScreen outro,
            CreditsScreen credits,
            LoadingScreen loading,
            MobileBlockedScreen mobileBlocked,
            HudController hud,
            MantraPanel mantra,
            SubtitleBar subtitles,
            FadeCanvas fade,
            CanvasGroup noticeCanvasGroup = null,
            LocalizedText noticeText = null)
        {
            theme = uiTheme;
            modeSwitcher = switcher;
            clickToBeginScreen = clickToBegin;
            languageSelectScreen = langSelect;
            mainMenuScreen = mainMenu;
            dipCountPickerScreen = dipPicker;
            pauseScreen = pause;
            settingsScreen = settings;
            controlsHelpScreen = controls;
            outroScreen = outro;
            creditsScreen = credits;
            loadingScreen = loading;
            mobileBlockedScreen = mobileBlocked;
            hudController = hud;
            mantraPanel = mantra;
            subtitleBar = subtitles;
            fadeCanvas = fade;
            noticeGroup = noticeCanvasGroup;
            noticeLocalizedText = noticeText;
        }

        /// <inheritdoc />
        public void ShowPause(bool show)
        {
            if (show)
            {
                if (pauseScreen != null && TopScreen != pauseScreen)
                {
                    PushScreen(pauseScreen);
                }
            }
            else
            {
                ClosePauseStack();
            }
        }

        /// <inheritdoc />
        public void ShowNotice(string localizationKey)
        {
            if (noticeGroup == null || noticeLocalizedText == null || string.IsNullOrEmpty(localizationKey))
            {
                return;
            }

            noticeLocalizedText.SetKey(localizationKey);
            noticeGroup.alpha = 1f;
            _noticeTimer = noticeDurationSeconds;
        }

        /// <inheritdoc />
        public void RefreshLocalizedUi()
        {
            LocalizedText[] all = GetComponentsInChildren<LocalizedText>(true);
            for (int i = 0; i < all.Length; i++)
            {
                all[i].Refresh();
            }
        }

        /// <inheritdoc />
        public void Fade(float targetAlpha, float duration)
        {
            if (fadeCanvas != null)
            {
                fadeCanvas.FadeTo(targetAlpha, duration);
            }
        }

        /// <inheritdoc />
        public void ToggleMantraPanel()
        {
            if (mantraPanel == null)
            {
                return;
            }

            if (mantraPanel.IsVisible)
            {
                mantraPanel.Hide();
                RestoreGameplayCursorIfNeeded();
            }
            else
            {
                mantraPanel.Show();
                ReleaseCursorForUi();
            }
        }

        /// <inheritdoc />
        public void ShowOutro(int dipsCompleted)
        {
            if (outroScreen != null)
            {
                outroScreen.SetDipCount(dipsCompleted);
            }

            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.GoTo(ExperienceState.Outro);
                sm.Resume();
            }
            else if (outroScreen != null)
            {
                ShowRootScreen(outroScreen);
            }
        }

        /// <summary>Opens the Click-to-Begin screen (or MobileBlocked screen on mobile browsers).</summary>
        public void OpenClickToBegin()
        {
            if (PlatformInfo.IsMobileBrowser && mobileBlockedScreen != null)
            {
                ShowRootScreen(mobileBlockedScreen);
                return;
            }

            if (clickToBeginScreen != null)
            {
                ShowRootScreen(clickToBeginScreen);
            }
        }

        /// <summary>Opens the Language Select screen.</summary>
        public void OpenLanguageSelect(bool pushOnStack = false)
        {
            if (languageSelectScreen == null)
            {
                return;
            }

            if (pushOnStack)
            {
                PushScreen(languageSelectScreen);
            }
            else if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.GoTo(ExperienceState.LanguageSelect);
                sm.Resume();
            }
            else
            {
                ShowRootScreen(languageSelectScreen);
            }
        }

        /// <summary>Opens the Main Menu screen and updates state machine if present.</summary>
        public void OpenMainMenu()
        {
            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                bool wasOtherState = sm.Current != ExperienceState.MainMenu;
                if (wasOtherState)
                {
                    sm.GoTo(ExperienceState.MainMenu);
                    sm.Resume();
                    return;
                }

                sm.Resume();
            }

            if (mainMenuScreen != null)
            {
                ShowRootScreen(mainMenuScreen);
            }
        }

        /// <summary>Opens the Dip Count Picker screen.</summary>
        public void OpenDipCountPicker()
        {
            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.GoTo(ExperienceState.DipCountPicker);
                sm.Resume();
            }
            else if (dipCountPickerScreen != null)
            {
                ShowRootScreen(dipCountPickerScreen);
            }
        }

        /// <summary>Pushes the Settings screen onto the UI stack.</summary>
        public void OpenSettings()
        {
            if (settingsScreen != null)
            {
                PushScreen(settingsScreen);
            }
        }

        /// <summary>Pushes the Controls Help screen onto the UI stack.</summary>
        public void OpenControls()
        {
            if (controlsHelpScreen != null)
            {
                PushScreen(controlsHelpScreen);
            }
        }

        /// <summary>Pushes the Credits screen onto the UI stack.</summary>
        public void OpenCredits()
        {
            if (creditsScreen != null)
            {
                PushScreen(creditsScreen);
            }
        }

        /// <summary>Shows or hides the Loading overlay screen.</summary>
        public void ShowLoading(bool show, float progress = 0f)
        {
            if (loadingScreen == null)
            {
                return;
            }

            if (show)
            {
                loadingScreen.SetProgress(progress);
                PushScreen(loadingScreen);
            }
            else if (TopScreen == loadingScreen)
            {
                PopTopScreen();
            }
            else
            {
                loadingScreen.Hide(true);
            }
        }

        /// <summary>Transitions from menus into active gameplay (<see cref="ExperienceState.FreeRoam"/>).</summary>
        public void BeginExperience()
        {
            ClearStackInstant();
            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.Resume();
                sm.GoTo(ExperienceState.FreeRoam);
            }

            RestoreGameplayCursorIfNeeded();
        }

        /// <summary>Pushes <paramref name="screen"/> onto the stack, hiding the previous top screen while keeping stack order.</summary>
        public void PushScreen(ScreenBase screen)
        {
            if (screen == null)
            {
                return;
            }

            if (TopScreen == screen)
            {
                return;
            }

            if (TopScreen != null)
            {
                TopScreen.Hide(instant: false);
            }

            _screenStack.Add(screen);
            screen.Show(instant: false);
            modeSwitcher?.SetLazyFollow(false);
            modeSwitcher?.SnapInFrontOfHead();
            ReleaseCursorForUi();
        }

        /// <summary>Pops the top screen and reveals the screen beneath it (if any).</summary>
        public void PopTopScreen()
        {
            if (_screenStack.Count == 0)
            {
                return;
            }

            ScreenBase top = _screenStack[_screenStack.Count - 1];
            _screenStack.RemoveAt(_screenStack.Count - 1);
            if (top != null)
            {
                top.Hide(instant: false);
            }

            if (_screenStack.Count > 0)
            {
                ScreenBase next = _screenStack[_screenStack.Count - 1];
                if (next != null)
                {
                    next.Show(instant: false);
                }
            }
            else
            {
                modeSwitcher?.SetLazyFollow(true);
                RestoreGameplayCursorIfNeeded();
            }
        }

        /// <summary>Clears the stack and shows <paramref name="screen"/> as the root menu screen.</summary>
        public void ShowRootScreen(ScreenBase screen)
        {
            ClearStackInstant();
            ShowGameplayHud(false);
            if (screen != null)
            {
                _screenStack.Add(screen);
                screen.Show(instant: false);
                modeSwitcher?.SetLazyFollow(false);
                modeSwitcher?.SnapInFrontOfHead();
                ReleaseCursorForUi();
            }
        }

        private void OnExperienceStateChanged(ExperienceStateChanged evt)
        {
            bool paused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
            SyncToState(evt.State, paused);
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _lastPauseToggleFrame = Time.frameCount;
            if (evt.Paused)
            {
                if (IsInGameplay())
                {
                    ShowGameplayHud(false);
                    ShowPause(true);
                }
            }
            else
            {
                ClosePauseStack();
                if (IsInGameplay())
                {
                    ShowGameplayHud(true);
                    RestoreGameplayCursorIfNeeded();
                }
            }
        }

        private void OnLanguageChanged(LanguageChanged evt)
        {
            RefreshLocalizedUi();
        }

        private void OnMantraChanged(MantraChanged evt)
        {
            if (mantraPanel != null)
            {
                mantraPanel.SetMantraContent(evt.Devanagari, evt.Transliteration, evt.MeaningKey);
                if (evt.Visible)
                {
                    if (!mantraPanel.IsVisible)
                    {
                        mantraPanel.Show();
                    }
                }
                else if (mantraPanel.IsVisible)
                {
                    mantraPanel.Hide();
                }
            }

            if (evt.Visible)
            {
                if (IsInGameplay() && !IsPaused())
                {
                    ReleaseCursorForUi();
                }
            }
            else if (TopScreen == null && IsInGameplay() && !IsPaused())
            {
                RestoreGameplayCursorIfNeeded();
            }
        }

        private void OnSubtitleChanged(SubtitleChanged evt)
        {
            if (subtitleBar != null)
            {
                subtitleBar.ApplySubtitleEvent(evt);
            }
        }

        private void SyncToState(ExperienceState state, bool paused)
        {
            switch (state)
            {
                case ExperienceState.Boot:
                    if (showBeginScreenOnDirectEntry)
                    {
                        ShowGameplayHud(false);
                        OpenClickToBegin();
                        break;
                    }
                    // When entering sandbox directly in Boot state, allow HUD/gameplay if no BootScreenController exists
                    ClearStackInstant();
                    ShowGameplayHud(true);
                    break;

                case ExperienceState.LanguageSelect:
                    ShowRootScreen(languageSelectScreen);
                    break;

                case ExperienceState.MainMenu:
                    ShowRootScreen(mainMenuScreen);
                    break;

                case ExperienceState.DipCountPicker:
                    ShowRootScreen(dipCountPickerScreen);
                    break;

                case ExperienceState.Intro:
                case ExperienceState.FreeRoam:
                case ExperienceState.Ritual:
                    ClearStackInstant();
                    if (paused)
                    {
                        ShowGameplayHud(false);
                        ShowPause(true);
                    }
                    else
                    {
                        ShowGameplayHud(true);
                        RestoreGameplayCursorIfNeeded();
                    }
                    break;

                case ExperienceState.Outro:
                    ShowRootScreen(outroScreen);
                    break;

                case ExperienceState.Credits:
                    ShowRootScreen(creditsScreen);
                    break;
            }
        }

        private void ShowGameplayHud(bool show)
        {
            if (hudController == null)
            {
                return;
            }

            if (show)
            {
                hudController.Show(instant: true);
                modeSwitcher?.SetLazyFollow(true);
            }
            else
            {
                hudController.Hide(instant: true);
                if (mantraPanel != null && mantraPanel.IsVisible)
                {
                    mantraPanel.Hide(instant: true);
                }
            }
        }

        private void ClosePauseStack()
        {
            if (pauseScreen == null || !_screenStack.Contains(pauseScreen))
            {
                return;
            }

            while (_screenStack.Count > 0)
            {
                ScreenBase top = _screenStack[_screenStack.Count - 1];
                _screenStack.RemoveAt(_screenStack.Count - 1);
                if (top != null)
                {
                    top.Hide(instant: false);
                }

                if (top == pauseScreen)
                {
                    break;
                }
            }
        }

        private void ClearStackInstant()
        {
            for (int i = 0; i < _screenStack.Count; i++)
            {
                if (_screenStack[i] != null)
                {
                    _screenStack[i].Hide(instant: true);
                }
            }

            _screenStack.Clear();
        }

        private void HideAllScreensInstant()
        {
            HideInstant(clickToBeginScreen);
            HideInstant(languageSelectScreen);
            HideInstant(mainMenuScreen);
            HideInstant(dipCountPickerScreen);
            HideInstant(pauseScreen);
            HideInstant(settingsScreen);
            HideInstant(controlsHelpScreen);
            HideInstant(outroScreen);
            HideInstant(creditsScreen);
            HideInstant(loadingScreen);
            HideInstant(mobileBlockedScreen);
            HideInstant(mantraPanel);
            HideInstant(hudController);
        }

        private static void HideInstant(ScreenBase screen)
        {
            if (screen != null)
            {
                screen.Hide(instant: true);
            }
        }

        private bool IsSubScreenOpen()
        {
            return TopScreen == settingsScreen || TopScreen == controlsHelpScreen || TopScreen == creditsScreen || TopScreen == languageSelectScreen;
        }

        private static bool IsInGameplay()
        {
            if (!Services.TryGet(out ExperienceStateMachine sm))
            {
                return true;
            }

            return sm.Current == ExperienceState.FreeRoam ||
                   sm.Current == ExperienceState.Ritual ||
                   sm.Current == ExperienceState.Intro ||
                   sm.Current == ExperienceState.Boot;
        }

        private static bool IsPaused()
        {
            return Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
        }

        private static void ReleaseCursorForUi()
        {
            if (Services.TryGet(out IInputRouter input))
            {
                input.SetGameplayInputEnabled(false);
                input.SetCursorLockRequested(false);
            }
            else
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private static void RestoreGameplayCursorIfNeeded()
        {
            if (!IsInGameplay() || IsPaused())
            {
                return;
            }

            if (Services.TryGet(out IInputRouter input))
            {
                input.SetGameplayInputEnabled(true);
                bool isXr = PlatformInfo.IsXRActive || (Services.TryGet(out IRigSwitcherService rig) && rig.IsXRRigActive);
                bool visible = Services.TryGet(out IUIService service) &&
                    service is UIManager manager && manager.KeepDesktopCursorVisible;
                input.SetCursorLockRequested(!isXr && !visible);
            }
        }
    }
}
