using System;
using System.IO;
using Snan.Core;
using Snan.UI;
using Snan.Water;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.Editor
{
    /// <summary>
    /// Idempotent prefab & UI shell builder (`Snan > Setup > Build UI`) creating all 14 UI screen prefabs
    /// in <c>Assets/_Snan/Prefabs/UI/</c>, <c>SnanUIRoot.prefab</c>, synced <c>CREDITS.txt</c>, and Water/VFX prefabs.
    /// </summary>
    public static class SnanUiBuilder
    {
        private const string LogPrefix = "[SnanUiBuilder] ";
        private const string UiPrefabDir = "Assets/_Snan/Prefabs/UI";
        private const string WaterPrefabDir = "Assets/_Snan/Prefabs/Water";
        private const string VfxPrefabDir = "Assets/_Snan/Prefabs/VFX";
        private const string CreditsResourcePath = "Assets/_Snan/Resources/CREDITS.txt";

        private const string MantraWavPath = "Assets/_Snan/Audio/Mantras/SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav";
        private static ThemeSO s_ActiveTheme;

        /// <summary>
        /// Builds all 14 UI screen prefabs, <c>SnanUIRoot.prefab</c>, and Water/VFX prefabs.
        /// </summary>
        [MenuItem("Snan/Setup/Build UI", priority = 135)]
        public static void BuildAllUiPrefabs()
        {
            Directory.CreateDirectory(UiPrefabDir);
            Directory.CreateDirectory(WaterPrefabDir);
            Directory.CreateDirectory(VfxPrefabDir);

            ThemeSO theme = SnanUiSpriteGenerator.GenerateUiSpritesAndTheme();
            if (theme.bodyFont == null || theme.mantraFont == null)
            {
                SnanFontAssetGenerator.GenerateTmpFontAssets();
                theme = SnanUiSpriteGenerator.EnsureThemeAsset();
            }
            SnanWaterTextureGenerator.GenerateWaterTexturesAndMaterials();
            TextAsset creditsAsset = SyncCreditsTextAsset();

            // Build SnanUIRoot in a temporary root object, save individual screen prefabs AND SnanUIRoot.prefab
            GameObject rootGo = BuildUiRootGameObject(theme, creditsAsset, saveIndividualPrefabs: true);
            string rootPrefabPath = UiPrefabDir + "/SnanUIRoot.prefab";
            PrefabUtility.SaveAsPrefabAsset(rootGo, rootPrefabPath);
            UnityEngine.Object.DestroyImmediate(rootGo);

            BuildWaterAndVfxPrefabs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Built all 14 UI screen prefabs + SnanUIRoot.prefab + Water/VFX prefabs.");
        }

        /// <summary>
        /// Instantiates a fully wired <c>SnanUIRoot</c> into the active scene from prefab or fresh build.
        /// </summary>
        public static UIManager InstantiateUiRootInScene()
        {
            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath)
                ?? SnanUiSpriteGenerator.GenerateUiSpritesAndTheme();
            TextAsset creditsAsset = SyncCreditsTextAsset();

            GameObject rootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabDir + "/SnanUIRoot.prefab");
            if (rootPrefab == null)
            {
                BuildAllUiPrefabs();
                rootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabDir + "/SnanUIRoot.prefab");
            }

            if (rootPrefab != null)
            {
                GameObject instance = PrefabUtility.InstantiatePrefab(rootPrefab) as GameObject;
                if (instance != null)
                {
                    return instance.GetComponent<UIManager>();
                }
            }

            GameObject fallback = BuildUiRootGameObject(theme, creditsAsset, saveIndividualPrefabs: false);
            return fallback.GetComponent<UIManager>();
        }

        /// <summary>
        /// Copies <c>docs/CREDITS.md</c> to <c>Assets/_Snan/Resources/CREDITS.txt</c> so <see cref="CreditsScreen"/> works in builds.
        /// </summary>
        public static TextAsset SyncCreditsTextAsset()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CreditsResourcePath) ?? "Assets/_Snan/Resources");
            string content = File.Exists("docs/CREDITS.md")
                ? File.ReadAllText("docs/CREDITS.md")
                : "# Credits\nAmrit Snan — Nashik Simhastha";
            File.WriteAllText(CreditsResourcePath, content);
            AssetDatabase.ImportAsset(CreditsResourcePath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(CreditsResourcePath);
        }

        private static GameObject BuildUiRootGameObject(ThemeSO theme, TextAsset creditsAsset, bool saveIndividualPrefabs)
        {
            s_ActiveTheme = theme;
            GameObject rootGo = new GameObject("SnanUIRoot");
            Canvas canvas = rootGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = rootGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            rootGo.AddComponent<GraphicRaycaster>();
            CanvasModeSwitcher modeSwitcher = rootGo.AddComponent<CanvasModeSwitcher>();
            UIManager uiManager = rootGo.AddComponent<UIManager>();

            // Build all 14 screens + FadeCanvas + NoticeToast
            HudController hud = BuildHudScreen(rootGo.transform, theme, uiManager);
            SubtitleBar subtitleBar = BuildSubtitleBar(rootGo.transform, theme);
            MantraPanel mantraPanel = BuildMantraPanel(rootGo.transform, theme, uiManager);
            ClickToBeginScreen clickToBegin = BuildClickToBeginScreen(rootGo.transform, theme, uiManager);
            LanguageSelectScreen langSelect = BuildLanguageSelectScreen(rootGo.transform, theme, uiManager);
            MainMenuScreen mainMenu = BuildMainMenuScreen(rootGo.transform, theme, uiManager);
            DipCountPickerScreen dipPicker = BuildDipCountPickerScreen(rootGo.transform, theme, uiManager);
            PauseScreen pause = BuildPauseScreen(rootGo.transform, theme, uiManager);
            SettingsScreen settings = BuildSettingsScreen(rootGo.transform, theme, uiManager);
            ControlsHelpScreen controls = BuildControlsHelpScreen(rootGo.transform, theme, uiManager);
            OutroScreen outro = BuildOutroScreen(rootGo.transform, theme, uiManager);
            CreditsScreen credits = BuildCreditsScreen(rootGo.transform, theme, uiManager, creditsAsset);
            LoadingScreen loading = BuildLoadingScreen(rootGo.transform, theme);
            MobileBlockedScreen mobileBlocked = BuildMobileBlockedScreen(rootGo.transform, theme);
            FadeCanvas fade = BuildFadeCanvas(rootGo.transform, theme);
            (CanvasGroup noticeGroup, LocalizedText noticeText) = BuildNoticeToast(rootGo.transform, theme);

            uiManager.Configure(
                theme,
                modeSwitcher,
                clickToBegin,
                langSelect,
                mainMenu,
                dipPicker,
                pause,
                settings,
                controls,
                outro,
                credits,
                loading,
                mobileBlocked,
                hud,
                mantraPanel,
                subtitleBar,
                fade,
                noticeGroup,
                noticeText);

            if (saveIndividualPrefabs)
            {
                SaveScreenPrefab(clickToBegin.gameObject, "ClickToBeginScreen");
                SaveScreenPrefab(langSelect.gameObject, "LanguageSelectScreen");
                SaveScreenPrefab(mainMenu.gameObject, "MainMenuScreen");
                SaveScreenPrefab(dipPicker.gameObject, "DipCountPickerScreen");
                SaveScreenPrefab(hud.gameObject, "HudController");
                SaveScreenPrefab(mantraPanel.gameObject, "MantraPanel");
                SaveScreenPrefab(subtitleBar.gameObject, "SubtitleBar");
                SaveScreenPrefab(pause.gameObject, "PauseScreen");
                SaveScreenPrefab(settings.gameObject, "SettingsScreen");
                SaveScreenPrefab(controls.gameObject, "ControlsHelpScreen");
                SaveScreenPrefab(outro.gameObject, "OutroScreen");
                SaveScreenPrefab(credits.gameObject, "CreditsScreen");
                SaveScreenPrefab(loading.gameObject, "LoadingScreen");
                SaveScreenPrefab(mobileBlocked.gameObject, "MobileBlockedScreen");
                SaveScreenPrefab(fade.gameObject, "FadeCanvas");
            }

            return rootGo;
        }

        private static void SaveScreenPrefab(GameObject go, string prefabName)
        {
            PrefabUtility.SaveAsPrefabAsset(go, UiPrefabDir + "/" + prefabName + ".prefab");
        }

        private static ClickToBeginScreen BuildClickToBeginScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("ClickToBeginScreen", parent, theme.indigoDawn);
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(880f, 480f), theme, darkCard: true);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 228f));

            CreateLocalizedTmp("Title", card.transform, "ui.title", "Amrit Snan — Nashik Simhastha", 42f, theme.sandalwood, FontStyles.Bold, new Vector2(0f, 125f), new Vector2(800f, 68f));
            (Button beginBtn, _) = CreateLocalizedButton("BeginButton", card.transform, "ui.click_to_begin", "Click to begin", theme.saffron, theme.creamText, new Vector2(0f, 10f), new Vector2(360f, 64f), 26f, theme);
            LocalizedText mobileLoc = CreateLocalizedTmp("MobileNotice", card.transform, "ui.mobile_notice", "For the best experience, please open Amrit Snan on a desktop browser.", 18f, theme.saffronLight, FontStyles.Italic, new Vector2(0f, -80f), new Vector2(780f, 44f));
            mobileLoc.gameObject.SetActive(false);
            LocalizedText disclaimerLoc = CreateLocalizedTmp("Disclaimer", card.transform, "legal.disclaimer", "Educational and cultural demo.", 18f, theme.creamText, FontStyles.Normal, new Vector2(0f, -155f), new Vector2(800f, 64f));

            ClickToBeginScreen screen = root.AddComponent<ClickToBeginScreen>();
            screen.ConfigureBase(theme, cg, beginBtn);
            screen.Configure(uiManager, beginBtn, disclaimerLoc, mobileLoc);
            return screen;
        }

        private static LanguageSelectScreen BuildLanguageSelectScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("LanguageSelectScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.94f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(720f, 520f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 248f));

            CreateLocalizedTmp("Title", card.transform, "ui.language", "Language", 36f, theme.ink, FontStyles.Bold, new Vector2(0f, 165f), new Vector2(620f, 56f));
            (Button enBtn, _) = CreateLocalizedButton("BtnEnglish", card.transform, "ui.lang.en", "English", theme.saffron, theme.creamText, new Vector2(0f, 68f), new Vector2(380f, 68f), 26f, theme);
            (Button hiBtn, _) = CreateLocalizedButton("BtnHindi", card.transform, "ui.lang.hi", "हिन्दी", theme.saffron, theme.creamText, new Vector2(0f, -16f), new Vector2(380f, 68f), 26f, theme);
            (Button mrBtn, _) = CreateLocalizedButton("BtnMarathi", card.transform, "ui.lang.mr", "मराठी", theme.saffron, theme.creamText, new Vector2(0f, -100f), new Vector2(380f, 68f), 26f, theme);
            (Button backBtn, _) = CreateLocalizedButton("BtnBack", card.transform, "ui.back", "Back", theme.sandalwood, theme.ink, new Vector2(0f, -195f), new Vector2(220f, 52f), 20f, theme);

            LanguageSelectScreen screen = root.AddComponent<LanguageSelectScreen>();
            screen.ConfigureBase(theme, cg, enBtn);
            screen.Configure(uiManager, enBtn, hiBtn, mrBtn, backBtn);
            return screen;
        }

        private static MainMenuScreen BuildMainMenuScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("MainMenuScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.90f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(780f, 740f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 358f));

            CreateLocalizedTmp("Title", card.transform, "ui.title", "Amrit Snan — Nashik Simhastha", 36f, theme.ink, FontStyles.Bold, new Vector2(0f, 276f), new Vector2(700f, 60f));

            // Play Mode Selector (Flat Mode vs VR Mode)
            (Button flatBtn, _) = CreateLocalizedButton("BtnFlatMode", card.transform, "ui.mode.flat", "Flat Mode (WASD + Mouse)", theme.saffron, theme.creamText, new Vector2(-175f, 200f), new Vector2(330f, 50f), 18f, theme);
            (Button vrBtn, _) = CreateLocalizedButton("BtnVrMode", card.transform, "ui.mode.vr", "VR Mode (6DoF XR)", theme.sandalwood, theme.ink, new Vector2(175f, 200f), new Vector2(330f, 50f), 18f, theme);
            LocalizedText modeStatus = CreateLocalizedTmp("ModeStatusText", card.transform, "ui.mode.flat_active", "Active: Flat Mode (WASD + Mouse)", 15f, theme.ink, FontStyles.Italic, new Vector2(0f, 144f), new Vector2(720f, 48f));

            (Button beginBtn, _) = CreateLocalizedButton("BtnBegin", card.transform, "ui.start", "Begin the Snan", theme.saffron, theme.creamText, new Vector2(0f, 82f), new Vector2(380f, 60f), 24f, theme);
            (Button langBtn, _) = CreateLocalizedButton("BtnLanguage", card.transform, "ui.language", "Language", theme.sandalwood, theme.ink, new Vector2(0f, 12f), new Vector2(340f, 50f), 21f, theme);
            (Button settingsBtn, _) = CreateLocalizedButton("BtnSettings", card.transform, "ui.settings", "Settings", theme.sandalwood, theme.ink, new Vector2(0f, -50f), new Vector2(340f, 50f), 21f, theme);
            (Button controlsBtn, _) = CreateLocalizedButton("BtnControls", card.transform, "ui.controls", "Controls", theme.sandalwood, theme.ink, new Vector2(0f, -112f), new Vector2(340f, 50f), 21f, theme);
            (Button creditsBtn, _) = CreateLocalizedButton("BtnCredits", card.transform, "ui.credits", "Credits", theme.sandalwood, theme.ink, new Vector2(0f, -174f), new Vector2(340f, 50f), 21f, theme);
            (Button quitBtn, _) = CreateLocalizedButton("BtnQuit", card.transform, "ui.quit", "Quit", theme.kumkum, theme.creamText, new Vector2(0f, -248f), new Vector2(260f, 50f), 20f, theme);

            MainMenuScreen screen = root.AddComponent<MainMenuScreen>();
            screen.ConfigureBase(theme, cg, beginBtn);
            screen.Configure(uiManager, beginBtn, langBtn, settingsBtn, controlsBtn, creditsBtn, quitBtn);
            screen.ConfigureModes(flatBtn, vrBtn, modeStatus);
            return screen;
        }

        private static DipCountPickerScreen BuildDipCountPickerScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("DipCountPickerScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.90f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(860f, 480f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 228f));

            CreateLocalizedTmp("Title", card.transform, "ui.dips.choose", "How many dips?", 36f, theme.ink, FontStyles.Bold, new Vector2(0f, 145f), new Vector2(720f, 56f));

            (Button b3, Image l3) = CreateDipOptionButton("Dip3", card.transform, "ui.dips.3", "3 Dips", new Vector2(-240f, 25f), theme);
            (Button b5, Image l5) = CreateDipOptionButton("Dip5", card.transform, "ui.dips.5", "5 Dips", new Vector2(0f, 25f), theme);
            (Button b7, Image l7) = CreateDipOptionButton("Dip7", card.transform, "ui.dips.7", "7 Dips", new Vector2(240f, 25f), theme);

            (Button confirmBtn, _) = CreateLocalizedButton("BtnConfirm", card.transform, "ui.confirm", "Continue", theme.saffron, theme.creamText, new Vector2(120f, -145f), new Vector2(240f, 56f), 22f, theme);
            (Button backBtn, _) = CreateLocalizedButton("BtnBack", card.transform, "ui.back", "Back", theme.sandalwood, theme.ink, new Vector2(-140f, -145f), new Vector2(200f, 56f), 20f, theme);

            DipCountPickerScreen screen = root.AddComponent<DipCountPickerScreen>();
            screen.ConfigureBase(theme, cg, b3);
            screen.Configure(uiManager, b3, b5, b7, l3, l5, l7, confirmBtn, backBtn);
            return screen;
        }

        private static (Button button, Image lotus) CreateDipOptionButton(string name, Transform parent, string key, string fallback, Vector2 pos, ThemeSO theme)
        {
            GameObject go = CreateImageObject(name, parent, theme.sandalwood, theme.brassFrame, Image.Type.Sliced);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(200f, 150f);
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            GameObject lotusGo = CreateImageObject("LotusHighlight", go.transform, theme.saffron, theme.lotusRosette, Image.Type.Simple);
            RectTransform lotusRt = lotusGo.GetComponent<RectTransform>();
            lotusRt.anchoredPosition = new Vector2(0f, 28f);
            lotusRt.sizeDelta = new Vector2(68f, 68f);
            Image lotusImg = lotusGo.GetComponent<Image>();
            lotusImg.raycastTarget = false;
            Material ornamentMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.OrnamentMatPath);
            if (ornamentMat != null)
            {
                lotusImg.material = ornamentMat;
            }

            CreateLocalizedTmp("Label", go.transform, key, fallback, 24f, theme.ink, FontStyles.Bold, new Vector2(0f, -38f), new Vector2(180f, 44f));
            return (btn, lotusImg);
        }

        private static HudController BuildHudScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateOverlayScreen("HudController", parent);

            // Top-center step title
            GameObject topBar = CreateImageObject("StepTitleBar", root.transform, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.85f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.5f, 1f);
            topRt.anchorMax = new Vector2(0.5f, 1f);
            topRt.pivot = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = new Vector2(0f, -20f);
            topRt.sizeDelta = new Vector2(620f, 60f);
            LocalizedText stepTitle = CreateLocalizedTmp("StepTitle", topBar.transform, "step.arrival.title", "Arrival at the ghat", 26f, theme.sandalwood, FontStyles.Bold, Vector2.zero, new Vector2(580f, 48f));

            // Bottom-center instruction
            GameObject instrBar = CreateImageObject("StepInstructionBar", root.transform, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.84f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform instrRt = instrBar.GetComponent<RectTransform>();
            instrRt.anchorMin = new Vector2(0.5f, 0f);
            instrRt.anchorMax = new Vector2(0.5f, 0f);
            instrRt.pivot = new Vector2(0.5f, 0f);
            instrRt.anchoredPosition = new Vector2(0f, 185f);
            instrRt.sizeDelta = new Vector2(760f, 52f);
            LocalizedText stepInstr = CreateLocalizedTmp("StepInstr", instrBar.transform, "step.arrival.instr", "Walk toward the river steps as dawn breaks.", 20f, theme.creamText, FontStyles.Normal, Vector2.zero, new Vector2(720f, 44f));

            // Top-right dip counter (up to 7 diyas)
            GameObject dipPanel = CreateImageObject("DipCounterPanel", root.transform, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.88f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform dipRt = dipPanel.GetComponent<RectTransform>();
            dipRt.anchorMin = new Vector2(1f, 1f);
            dipRt.anchorMax = new Vector2(1f, 1f);
            dipRt.pivot = new Vector2(1f, 1f);
            dipRt.anchoredPosition = new Vector2(-24f, -24f);
            dipRt.sizeDelta = new Vector2(360f, 72f);

            Image[] diyas = new Image[7];
            for (int i = 0; i < 7; i++)
            {
                GameObject diyaGo = CreateImageObject("Diya_" + i, dipPanel.transform, Color.white, theme.diyaUnlit, Image.Type.Simple);
                RectTransform dRt = diyaGo.GetComponent<RectTransform>();
                dRt.anchoredPosition = new Vector2(-132f + i * 34f, 0f);
                dRt.sizeDelta = new Vector2(30f, 30f);
                diyas[i] = diyaGo.GetComponent<Image>();
                diyas[i].raycastTarget = false;
            }

            TMP_Text dipNum = CreateTmp("DipNumeric", dipPanel.transform, "0 / 3", 22f, theme.sandalwood, FontStyles.Bold, new Vector2(128f, 0f), new Vector2(88f, 44f));

            // Top-right secondary Menu & Mantra quick buttons (below dip counter)
            (Button menuBtn, _) = CreateLocalizedButton("MenuButton", root.transform, "ui.menu_open", "Menu (F1)", theme.sandalwood, theme.ink, Vector2.zero, new Vector2(150f, 48f), 18f, theme);
            RectTransform menuRt = menuBtn.GetComponent<RectTransform>();
            menuRt.anchorMin = new Vector2(1f, 1f);
            menuRt.anchorMax = new Vector2(1f, 1f);
            menuRt.pivot = new Vector2(1f, 1f);
            menuRt.anchoredPosition = new Vector2(-24f, -108f);

            (Button mantraBtn, _) = CreateLocalizedButton("MantraButton", root.transform, "ui.mantra_open", "Mantra (M)", theme.saffron, theme.creamText, Vector2.zero, new Vector2(150f, 48f), 18f, theme);
            RectTransform mantraRt = mantraBtn.GetComponent<RectTransform>();
            mantraRt.anchorMin = new Vector2(1f, 1f);
            mantraRt.anchorMax = new Vector2(1f, 1f);
            mantraRt.pivot = new Vector2(1f, 1f);
            mantraRt.anchoredPosition = new Vector2(-186f, -108f);

            // InteractionPrompt (bottom-center)
            GameObject promptPanel = CreateImageObject("InteractionPromptPanel", root.transform, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.90f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform promptRt = promptPanel.GetComponent<RectTransform>();
            promptRt.anchorMin = new Vector2(0.5f, 0f);
            promptRt.anchorMax = new Vector2(0.5f, 0f);
            promptRt.pivot = new Vector2(0.5f, 0f);
            promptRt.anchoredPosition = new Vector2(0f, 92f);
            promptRt.sizeDelta = new Vector2(480f, 80f);
            CanvasGroup promptGroup = promptPanel.AddComponent<CanvasGroup>();

            GameObject ringBgGo = CreateImageObject("HoldRingTrack", promptPanel.transform, new Color(1f, 1f, 1f, 0.2f), theme.holdRing, Image.Type.Simple);
            RectTransform ringBgRt = ringBgGo.GetComponent<RectTransform>();
            ringBgRt.anchorMin = new Vector2(0f, 0.5f);
            ringBgRt.anchorMax = new Vector2(0f, 0.5f);
            ringBgRt.anchoredPosition = new Vector2(46f, 0f);
            ringBgRt.sizeDelta = new Vector2(54f, 54f);

            GameObject ringFillGo = CreateImageObject("HoldRingFill", ringBgGo.transform, theme.saffronLight, theme.holdRing, Image.Type.Filled);
            StretchFull(ringFillGo.GetComponent<RectTransform>());
            Image ringFillImg = ringFillGo.GetComponent<Image>();
            ringFillImg.fillMethod = Image.FillMethod.Radial360;
            ringFillImg.fillOrigin = (int)Image.Origin360.Top;
            ringFillImg.fillAmount = 0f;

            TMP_Text glyphTmp = CreateTmp("GlyphText", ringBgGo.transform, "E", 20f, theme.creamText, FontStyles.Bold, Vector2.zero, new Vector2(40f, 40f));
            TMP_Text promptTmp = CreateTmp("PromptText", promptPanel.transform, "Hold E", 21f, theme.creamText, FontStyles.Normal, new Vector2(30f, 0f), new Vector2(360f, 56f));

            InteractionPrompt prompt = promptPanel.AddComponent<InteractionPrompt>();
            prompt.Configure(promptGroup, promptTmp, glyphTmp, ringFillImg);

            // Center crosshair dot
            GameObject crosshairGo = CreateImageObject("Crosshair", root.transform, new Color(1f, 1f, 1f, 0.72f), null, Image.Type.Simple);
            crosshairGo.GetComponent<RectTransform>().sizeDelta = new Vector2(6f, 6f);
            crosshairGo.GetComponent<Image>().raycastTarget = false;

            HudController hud = root.AddComponent<HudController>();
            hud.ConfigureBase(theme, cg, null);
            hud.Configure(uiManager, stepTitle, stepInstr, dipNum, diyas, theme.diyaLit, theme.diyaUnlit, prompt, menuBtn, mantraBtn);
            return hud;
        }

        private static MantraPanel BuildMantraPanel(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateOverlayScreen("MantraPanel", parent);
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(960f, 460f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 218f));

            CreateLocalizedTmp("Header", card.transform, "step.mantra.title", "Snan mantra", 28f, theme.kumkum, FontStyles.Bold, new Vector2(0f, 160f), new Vector2(840f, 44f));
            TMP_Text devanagari = CreateTmp("DevanagariText", card.transform, MantraPanel.DefaultDevanagari, 32f, theme.ink, FontStyles.Bold, new Vector2(0f, 82f), new Vector2(860f, 88f));
            if (theme.mantraFont != null) devanagari.font = theme.mantraFont;
            TMP_Text translit = CreateTmp("TransliterationText", card.transform, MantraPanel.DefaultTransliteration, 22f, theme.saffron, FontStyles.Italic, new Vector2(0f, -8f), new Vector2(860f, 68f));
            LocalizedText meaning = CreateLocalizedTmp("MeaningText", card.transform, "mantra.snan.meaning", "O Ganga, Yamuna, Godavari...", 20f, theme.ink, FontStyles.Normal, new Vector2(0f, -80f), new Vector2(860f, 68f));

            (Button reciteBtn, _) = CreateLocalizedButton("BtnRecite", card.transform, "mantra.play", "Recite", theme.saffron, theme.creamText, new Vector2(-270f, -170f), new Vector2(210f, 52f), 19f, theme);
            (Button musicBtn, LocalizedText musicLoc) = CreateLocalizedButton("BtnMantraMusic", card.transform, "mantra.music_play", "Mantra Music: Play", theme.saffronLight, theme.ink, new Vector2(0f, -170f), new Vector2(280f, 52f), 18f, theme);
            (Button skipBtn, _) = CreateLocalizedButton("BtnSkip", card.transform, "ui.skip", "Skip", theme.sandalwood, theme.ink, new Vector2(270f, -170f), new Vector2(210f, 52f), 19f, theme);

            AudioClip mantraClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MantraWavPath);
            MantraPanel panel = root.AddComponent<MantraPanel>();
            panel.ConfigureBase(theme, cg, reciteBtn);
            panel.Configure(uiManager, devanagari, translit, meaning, reciteBtn, skipBtn, musicBtn, musicLoc, mantraClip);
            return panel;
        }

        private static SubtitleBar BuildSubtitleBar(Transform parent, ThemeSO theme)
        {
            (GameObject root, CanvasGroup cg) = CreateOverlayScreen("SubtitleBar", parent);
            GameObject bar = CreateImageObject("Panel", root.transform, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.86f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 88f);
            rt.sizeDelta = new Vector2(1180f, 76f);

            LocalizedText loc = CreateLocalizedTmp("SubtitleText", bar.transform, "vo.river_welcome", "Listen to the dawn flow of the sacred Godavari.", 26f, theme.creamText, FontStyles.Normal, Vector2.zero, new Vector2(1120f, 68f));
            TMP_Text tmp = loc.GetComponent<TMP_Text>();

            SubtitleBar sb = root.AddComponent<SubtitleBar>();
            sb.Configure(theme, cg, loc, tmp);
            return sb;
        }

        private static PauseScreen BuildPauseScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("PauseScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.82f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(600f, 520f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 248f));

            CreateLocalizedTmp("Title", card.transform, "ui.pause", "Paused", 36f, theme.ink, FontStyles.Bold, new Vector2(0f, 175f), new Vector2(520f, 56f));
            LocalizedText hint = CreateLocalizedTmp("ClickToResumeHint", card.transform, "ui.click_to_resume", "Click to resume", 18f, theme.kumkum, FontStyles.Italic, new Vector2(0f, 120f), new Vector2(520f, 36f));

            (Button resumeBtn, _) = CreateLocalizedButton("BtnResume", card.transform, "ui.resume", "Resume", theme.saffron, theme.creamText, new Vector2(0f, 45f), new Vector2(320f, 56f), 22f, theme);
            (Button settingsBtn, _) = CreateLocalizedButton("BtnSettings", card.transform, "ui.settings", "Settings", theme.sandalwood, theme.ink, new Vector2(0f, -25f), new Vector2(320f, 52f), 20f, theme);
            (Button controlsBtn, _) = CreateLocalizedButton("BtnControls", card.transform, "ui.controls", "Controls", theme.sandalwood, theme.ink, new Vector2(0f, -95f), new Vector2(320f, 52f), 20f, theme);
            (Button mainMenuBtn, _) = CreateLocalizedButton("BtnMainMenu", card.transform, "ui.main_menu", "Main Menu", theme.kumkum, theme.creamText, new Vector2(0f, -170f), new Vector2(320f, 52f), 20f, theme);

            PauseScreen screen = root.AddComponent<PauseScreen>();
            screen.ConfigureBase(theme, cg, resumeBtn);
            screen.Configure(uiManager, resumeBtn, settingsBtn, controlsBtn, mainMenuBtn, hint);
            return screen;
        }

        private static SettingsScreen BuildSettingsScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("SettingsScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.88f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(1120f, 760f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 368f));

            CreateLocalizedTmp("Title", card.transform, "ui.settings", "Settings", 34f, theme.ink, FontStyles.Bold, new Vector2(0f, 315f), new Vector2(600f, 50f));

            // 6 Tab Buttons
            string[] tabKeys = { "ui.tab.audio", "ui.tab.language", "ui.tab.graphics", "ui.tab.controls", "ui.tab.comfort", "ui.tab.accessibility" };
            string[] tabFallbacks = { "Audio", "Language", "Graphics", "Controls", "Comfort / VR", "Accessibility" };
            Button[] tabBtns = new Button[6];
            GameObject[] tabPages = new GameObject[6];
            for (int i = 0; i < 6; i++)
            {
                float x = -435f + i * 174f;
                (Button tb, _) = CreateLocalizedButton("Tab_" + i, card.transform, tabKeys[i], tabFallbacks[i], theme.brass, theme.ink, new Vector2(x, 245f), new Vector2(166f, 48f), 16f, theme);
                tabBtns[i] = tb;

                GameObject page = new GameObject("Page_" + tabFallbacks[i]);
                page.transform.SetParent(card.transform, false);
                RectTransform pRt = page.AddComponent<RectTransform>();
                pRt.anchoredPosition = new Vector2(0f, -15f);
                pRt.sizeDelta = new Vector2(1020f, 440f);
                tabPages[i] = page;
            }

            SettingsScreen screen = root.AddComponent<SettingsScreen>();

            // 1. Audio Tab
            (Slider sMaster, TMP_Text vMaster) = CreateSettingSlider("Master", tabPages[0].transform, "ui.volume.master", "Master volume", 160f, 0f, 1f, theme);
            (Slider sMusic, TMP_Text vMusic) = CreateSettingSlider("Music", tabPages[0].transform, "ui.volume.music", "Music", 96f, 0f, 1f, theme);
            (Slider sAmb, TMP_Text vAmb) = CreateSettingSlider("Ambience", tabPages[0].transform, "ui.volume.ambient", "Ambience", 32f, 0f, 1f, theme);
            (Slider sVoice, TMP_Text vVoice) = CreateSettingSlider("Voice", tabPages[0].transform, "ui.volume.voice", "Narration", -32f, 0f, 1f, theme);
            (Slider sSfx, TMP_Text vSfx) = CreateSettingSlider("SFX", tabPages[0].transform, "ui.volume.sfx", "Effects", -96f, 0f, 1f, theme);
            Toggle tMuteUnfocused = CreateSettingToggle("MuteUnfocused", tabPages[0].transform, "ui.mute_unfocused", "Mute when unfocused", -160f, theme);
            screen.ConfigureAudioTab(sMaster, sMusic, sAmb, sVoice, sSfx, tMuteUnfocused, vMaster, vMusic, vAmb, vVoice, vSfx);

            // 2. Language Tab
            (Button bEn, _) = CreateLocalizedButton("LangEN", tabPages[1].transform, "ui.lang.en", "English", theme.saffron, theme.creamText, new Vector2(-220f, 80f), new Vector2(200f, 56f), 22f, theme);
            (Button bHi, _) = CreateLocalizedButton("LangHI", tabPages[1].transform, "ui.lang.hi", "हिन्दी", theme.saffron, theme.creamText, new Vector2(0f, 80f), new Vector2(200f, 56f), 22f, theme);
            (Button bMr, _) = CreateLocalizedButton("LangMR", tabPages[1].transform, "ui.lang.mr", "मराठी", theme.saffron, theme.creamText, new Vector2(220f, 80f), new Vector2(200f, 56f), 22f, theme);
            Toggle tPrebaked = CreateSettingToggle("PrebakedToggle", tabPages[1].transform, "ui.text_backend.prebaked", "Renderer: Prebaked Sprites", -40f, theme);
            screen.ConfigureLanguageTab(bEn, bHi, bMr, tPrebaked);

            // 3. Graphics Tab
            (Button qLow, _) = CreateLocalizedButton("QLow", tabPages[2].transform, "ui.quality.low", "Low", theme.sandalwood, theme.ink, new Vector2(-210f, 150f), new Vector2(140f, 48f), 18f, theme);
            (Button qMed, _) = CreateLocalizedButton("QMed", tabPages[2].transform, "ui.quality.medium", "Medium", theme.sandalwood, theme.ink, new Vector2(-50f, 150f), new Vector2(140f, 48f), 18f, theme);
            (Button qHigh, _) = CreateLocalizedButton("QHigh", tabPages[2].transform, "ui.quality.high", "High", theme.sandalwood, theme.ink, new Vector2(110f, 150f), new Vector2(140f, 48f), 18f, theme);
            TMP_Text qCurrent = CreateTmp("QCurrent", tabPages[2].transform, "Medium", 20f, theme.kumkum, FontStyles.Bold, new Vector2(280f, 150f), new Vector2(160f, 48f));
            (Slider sScale, TMP_Text vScale) = CreateSettingSlider("RenderScale", tabPages[2].transform, "ui.render_scale", "Render scale", 70f, 0.6f, 1.0f, theme);
            (Slider sFov, TMP_Text vFov) = CreateSettingSlider("FOV", tabPages[2].transform, "ui.fov", "Field of view", 0f, 60f, 100f, theme);
            Toggle tFps = CreateSettingToggle("ShowFPS", tabPages[2].transform, "ui.show_fps", "Show FPS", -75f, theme);
            (Button bFull, _) = CreateLocalizedButton("FullscreenBtn", tabPages[2].transform, "ui.fullscreen", "Fullscreen", theme.saffron, theme.creamText, new Vector2(0f, -150f), new Vector2(240f, 50f), 20f, theme);
            screen.ConfigureGraphicsTab(qLow, qMed, qHigh, qCurrent, sScale, vScale, sFov, vFov, tFps, bFull);

            // 4. Controls Tab
            (Slider sSens, TMP_Text vSens) = CreateSettingSlider("Sensitivity", tabPages[3].transform, "ui.sensitivity", "Look sensitivity", 90f, 0.2f, 3.0f, theme);
            Toggle tInvY = CreateSettingToggle("InvertY", tabPages[3].transform, "ui.invert_y", "Invert Y axis", 10f, theme);
            Toggle tRumble = CreateSettingToggle("Rumble", tabPages[3].transform, "ui.rumble", "Gamepad rumble", -70f, theme);
            screen.ConfigureControlsTab(sSens, vSens, tInvY, tRumble);

            // 5. Comfort / VR Tab
            Toggle tBob = CreateSettingToggle("HeadBob", tabPages[4].transform, "ui.head_bob", "Head bob", 175f, theme);
            Toggle tReduce = CreateSettingToggle("ReduceMotion", tabPages[4].transform, "ui.reduce_motion", "Reduce motion", 125f, theme);
            Toggle tSnap = CreateSettingToggle("SnapTurn", tabPages[4].transform, "ui.turn_style", "VR turn style", 75f, theme);
            Toggle tTeleport = CreateSettingToggle("Teleport", tabPages[4].transform, "ui.locomotion", "VR locomotion", 25f, theme);
            Toggle tVig = CreateSettingToggle("Vignette", tabPages[4].transform, "ui.move_vignette", "Move vignette", -25f, theme);
            Toggle tLeft = CreateSettingToggle("LeftHanded", tabPages[4].transform, "ui.dominant_hand", "Dominant hand", -75f, theme);
            Toggle tSeated = CreateSettingToggle("Seated", tabPages[4].transform, "ui.seated_mode", "Seated mode", -125f, theme);
            (Slider sHap, TMP_Text vHap) = CreateSettingSlider("Haptics", tabPages[4].transform, "ui.haptics_intensity", "Haptics intensity", -185f, 0f, 1f, theme);
            screen.ConfigureComfortTab(tBob, tReduce, tSnap, tTeleport, tVig, tLeft, tSeated, sHap, vHap);

            // 6. Accessibility Tab
            Toggle tSubs = CreateSettingToggle("Subtitles", tabPages[5].transform, "ui.subtitles", "Subtitles", 165f, theme);
            (Button subS, _) = CreateLocalizedButton("SubS", tabPages[5].transform, "ui.size.small", "Small", theme.brass, theme.ink, new Vector2(-180f, 95f), new Vector2(130f, 48f), 18f, theme);
            (Button subM, _) = CreateLocalizedButton("SubM", tabPages[5].transform, "ui.size.medium", "Medium", theme.brass, theme.ink, new Vector2(-35f, 95f), new Vector2(130f, 48f), 18f, theme);
            (Button subL, _) = CreateLocalizedButton("SubL", tabPages[5].transform, "ui.size.large", "Large", theme.brass, theme.ink, new Vector2(110f, 95f), new Vector2(130f, 48f), 18f, theme);
            TMP_Text subVal = CreateTmp("SubSizeVal", tabPages[5].transform, "Medium", 18f, theme.kumkum, FontStyles.Bold, new Vector2(260f, 95f), new Vector2(130f, 48f));
            Toggle tMDev = CreateSettingToggle("MantraDev", tabPages[5].transform, "ui.mantra.devanagari", "Show Devanagari", 30f, theme);
            Toggle tMTrans = CreateSettingToggle("MantraTrans", tabPages[5].transform, "ui.mantra.translit", "Show transliteration", -22f, theme);
            Toggle tMMean = CreateSettingToggle("MantraMean", tabPages[5].transform, "ui.mantra.meaning", "Show meaning", -74f, theme);
            (Button d3, _) = CreateLocalizedButton("DefDip3", tabPages[5].transform, "ui.dips.3", "3 Dips", theme.brass, theme.ink, new Vector2(-180f, -150f), new Vector2(130f, 48f), 18f, theme);
            (Button d5, _) = CreateLocalizedButton("DefDip5", tabPages[5].transform, "ui.dips.5", "5 Dips", theme.brass, theme.ink, new Vector2(-35f, -150f), new Vector2(130f, 48f), 18f, theme);
            (Button d7, _) = CreateLocalizedButton("DefDip7", tabPages[5].transform, "ui.dips.7", "7 Dips", theme.brass, theme.ink, new Vector2(110f, -150f), new Vector2(130f, 48f), 18f, theme);
            TMP_Text dipVal = CreateTmp("DefDipVal", tabPages[5].transform, "3", 20f, theme.kumkum, FontStyles.Bold, new Vector2(260f, -150f), new Vector2(100f, 48f));
            screen.ConfigureAccessibilityTab(tSubs, subS, subM, subL, subVal, tMDev, tMTrans, tMMean, d3, d5, d7, dipVal);

            // Footer buttons
            (Button resetBtn, _) = CreateLocalizedButton("BtnReset", card.transform, "ui.reset_defaults", "Reset to Defaults", theme.kumkum, theme.creamText, new Vector2(-200f, -310f), new Vector2(260f, 52f), 19f, theme);
            (Button backBtn, _) = CreateLocalizedButton("BtnBack", card.transform, "ui.back", "Back", theme.saffron, theme.creamText, new Vector2(200f, -310f), new Vector2(220f, 52f), 20f, theme);

            screen.ConfigureBase(theme, cg, backBtn);
            screen.ConfigureNavigation(uiManager, tabBtns, tabPages, resetBtn, backBtn);
            screen.SelectTab(0);
            return screen;
        }

        private static ControlsHelpScreen BuildControlsHelpScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("ControlsHelpScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.88f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(900f, 580f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 278f));

            CreateLocalizedTmp("Title", card.transform, "ui.controls", "Controls", 34f, theme.ink, FontStyles.Bold, new Vector2(0f, 222f), new Vector2(600f, 48f));
            (Button kbmBtn, _) = CreateLocalizedButton("TabKBM", card.transform, "controls.scheme.kbm", "Keyboard & Mouse", theme.sandalwood, theme.ink, new Vector2(-240f, 152f), new Vector2(220f, 48f), 17f, theme);
            (Button padBtn, _) = CreateLocalizedButton("TabGamepad", card.transform, "controls.scheme.gamepad", "Gamepad", theme.sandalwood, theme.ink, new Vector2(0f, 152f), new Vector2(220f, 48f), 17f, theme);
            (Button xrBtn, _) = CreateLocalizedButton("TabXR", card.transform, "controls.scheme.xr", "Quest 2 Controller", theme.sandalwood, theme.ink, new Vector2(240f, 152f), new Vector2(220f, 48f), 17f, theme);

            LocalizedText schemeTitle = CreateLocalizedTmp("SchemeTitle", card.transform, "controls.scheme.kbm", "Keyboard & Mouse", 26f, theme.kumkum, FontStyles.Bold, new Vector2(0f, 82f), new Vector2(780f, 42f));
            LocalizedText schemeBody = CreateLocalizedTmp("SchemeBody", card.transform, "controls.body.kbm", "Move: W A S D...", 22f, theme.ink, FontStyles.Normal, new Vector2(0f, -45f), new Vector2(820f, 190f));
            (Button backBtn, _) = CreateLocalizedButton("BtnBack", card.transform, "ui.back", "Back", theme.saffron, theme.creamText, new Vector2(0f, -215f), new Vector2(220f, 52f), 20f, theme);

            ControlsHelpScreen screen = root.AddComponent<ControlsHelpScreen>();
            screen.ConfigureBase(theme, cg, backBtn);
            screen.Configure(uiManager, kbmBtn, padBtn, xrBtn, schemeTitle, schemeBody, backBtn);
            return screen;
        }

        private static OutroScreen BuildOutroScreen(Transform parent, ThemeSO theme, UIManager uiManager)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("OutroScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.90f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(940f, 660f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 318f));

            CreateLocalizedTmp("Title", card.transform, "outro.title", "May your snan bring peace.", 34f, theme.kumkum, FontStyles.Bold, new Vector2(0f, 250f), new Vector2(840f, 50f));
            LocalizedText summaryLoc = CreateLocalizedTmp("DipSummary", card.transform, "outro.dips", "You took {0} dips.", 24f, theme.ink, FontStyles.Bold, new Vector2(0f, 195f), new Vector2(780f, 40f));

            GameObject infoCard = CreateImageObject("CulturalInfoCard", card.transform, Color.white, theme.brassFrame, Image.Type.Sliced);
            infoCard.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 30f);
            infoCard.GetComponent<RectTransform>().sizeDelta = new Vector2(780f, 210f);

            LocalizedText cardTitle = CreateLocalizedTmp("CardTitle", infoCard.transform, "outro.card1.title", "Ramkund, Panchavati", 26f, theme.saffron, FontStyles.Bold, new Vector2(0f, 58f), new Vector2(720f, 42f));
            LocalizedText cardBody = CreateLocalizedTmp("CardBody", infoCard.transform, "outro.card1.body", "Ramkund...", 20f, theme.ink, FontStyles.Normal, new Vector2(0f, -18f), new Vector2(720f, 110f));
            TMP_Text cardIdx = CreateTmp("CardIndex", infoCard.transform, "1 / 3", 18f, theme.saffron, FontStyles.Bold, new Vector2(0f, -82f), new Vector2(140f, 30f));

            (Button prevBtn, _) = CreateLocalizedButton("BtnPrev", card.transform, "outro.prev", "Prev", theme.sandalwood, theme.ink, new Vector2(-180f, -110f), new Vector2(150f, 48f), 18f, theme);
            (Button nextBtn, _) = CreateLocalizedButton("BtnNext", card.transform, "outro.next", "Next", theme.sandalwood, theme.ink, new Vector2(180f, -110f), new Vector2(150f, 48f), 18f, theme);

            (Button replayBtn, _) = CreateLocalizedButton("BtnReplay", card.transform, "ui.replay", "Replay", theme.saffron, theme.creamText, new Vector2(-240f, -190f), new Vector2(200f, 52f), 20f, theme);
            (Button creditsBtn, _) = CreateLocalizedButton("BtnCredits", card.transform, "ui.credits", "Credits", theme.sandalwood, theme.ink, new Vector2(0f, -190f), new Vector2(200f, 52f), 20f, theme);
            (Button menuBtn, _) = CreateLocalizedButton("BtnMainMenu", card.transform, "ui.main_menu", "Main Menu", theme.sandalwood, theme.ink, new Vector2(240f, -190f), new Vector2(200f, 52f), 20f, theme);

            CreateLocalizedTmp("Disclaimer", card.transform, "legal.disclaimer", "Educational demo.", 16f, theme.ink, FontStyles.Italic, new Vector2(0f, -268f), new Vector2(840f, 44f));

            OutroScreen screen = root.AddComponent<OutroScreen>();
            screen.ConfigureBase(theme, cg, replayBtn);
            screen.Configure(uiManager, summaryLoc, cardTitle, cardBody, cardIdx, prevBtn, nextBtn, replayBtn, creditsBtn, menuBtn);
            return screen;
        }

        private static CreditsScreen BuildCreditsScreen(Transform parent, ThemeSO theme, UIManager uiManager, TextAsset creditsAsset)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("CreditsScreen", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.90f));
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(960f, 700f), theme, darkCard: false);
            CreateToranaHeader(card.transform, theme, new Vector2(0f, 338f));

            CreateLocalizedTmp("Title", card.transform, "ui.credits", "Credits", 34f, theme.ink, FontStyles.Bold, new Vector2(0f, 282f), new Vector2(600f, 48f));

            // ScrollRect for CREDITS.txt
            GameObject scrollGo = new GameObject("CreditsScroll");
            scrollGo.transform.SetParent(card.transform, false);
            RectTransform scrollRt = scrollGo.AddComponent<RectTransform>();
            scrollRt.anchoredPosition = new Vector2(0f, 25f);
            scrollRt.sizeDelta = new Vector2(860f, 390f);
            Image scrollBg = scrollGo.AddComponent<Image>();
            scrollBg.color = new Color(theme.creamText.r, theme.creamText.g, theme.creamText.b, 0.92f);
            scrollGo.AddComponent<RectMask2D>();
            ScrollRect scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;

            GameObject contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollGo.transform, false);
            RectTransform contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.sizeDelta = new Vector2(0f, 900f);
            TMP_Text bodyTmp = CreateTmp("CreditsBody", contentGo.transform, "Credits...", 18f, theme.ink, FontStyles.Normal, Vector2.zero, new Vector2(0f, 880f));
            RectTransform bodyRt = bodyTmp.rectTransform;
            bodyRt.anchorMin = new Vector2(0f, 1f);
            bodyRt.anchorMax = new Vector2(1f, 1f);
            bodyRt.pivot = new Vector2(0.5f, 1f);
            bodyRt.anchoredPosition = new Vector2(0f, -12f);
            bodyRt.sizeDelta = new Vector2(-36f, 880f);
            bodyTmp.alignment = TextAlignmentOptions.TopLeft;
            scroll.content = contentRt;

            LocalizedText disclaimer = CreateLocalizedTmp("Disclaimer", card.transform, "legal.disclaimer", "Educational demo.", 17f, theme.kumkum, FontStyles.Bold, new Vector2(0f, -210f), new Vector2(860f, 44f));
            (Button backBtn, _) = CreateLocalizedButton("BtnBack", card.transform, "ui.back", "Back", theme.saffron, theme.creamText, new Vector2(0f, -280f), new Vector2(220f, 52f), 20f, theme);

            CreditsScreen screen = root.AddComponent<CreditsScreen>();
            screen.ConfigureBase(theme, cg, backBtn);
            screen.Configure(uiManager, creditsAsset, bodyTmp, disclaimer, backBtn);
            return screen;
        }

        private static LoadingScreen BuildLoadingScreen(Transform parent, ThemeSO theme)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("LoadingScreen", parent, theme.indigoDawn);
            GameObject lotusGo = CreateImageObject("LotusSpinner", root.transform, theme.saffronLight, theme.lotusRosette, Image.Type.Simple);
            RectTransform lotusRt = lotusGo.GetComponent<RectTransform>();
            lotusRt.anchoredPosition = new Vector2(0f, 65f);
            lotusRt.sizeDelta = new Vector2(128f, 128f);

            CreateLocalizedTmp("LoadingLabel", root.transform, "ui.loading", "Loading...", 28f, theme.creamText, FontStyles.Bold, new Vector2(0f, -45f), new Vector2(480f, 48f));
            GameObject barBg = CreateImageObject("ProgressBg", root.transform, new Color(1f, 1f, 1f, 0.2f), null, Image.Type.Simple);
            barBg.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -105f);
            barBg.GetComponent<RectTransform>().sizeDelta = new Vector2(420f, 14f);

            GameObject barFill = CreateImageObject("ProgressFill", barBg.transform, theme.saffronLight, null, Image.Type.Filled);
            StretchFull(barFill.GetComponent<RectTransform>());
            Image fillImg = barFill.GetComponent<Image>();
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;

            TMP_Text pctTmp = CreateTmp("ProgressText", root.transform, "0%", 20f, theme.sandalwood, FontStyles.Bold, new Vector2(0f, -145f), new Vector2(160f, 36f));

            LoadingScreen screen = root.AddComponent<LoadingScreen>();
            screen.ConfigureBase(theme, cg, null);
            screen.Configure(lotusRt, fillImg, pctTmp);
            return screen;
        }

        private static MobileBlockedScreen BuildMobileBlockedScreen(Transform parent, ThemeSO theme)
        {
            (GameObject root, CanvasGroup cg) = CreateFullscreenScreen("MobileBlockedScreen", parent, theme.indigoDawn);
            GameObject card = CreateThemedCard("Card", root.transform, new Vector2(820f, 420f), theme, darkCard: true);
            LocalizedText title = CreateLocalizedTmp("Title", card.transform, "ui.title", "Amrit Snan — Nashik Simhastha", 34f, theme.sandalwood, FontStyles.Bold, new Vector2(0f, 110f), new Vector2(740f, 56f));
            LocalizedText notice = CreateLocalizedTmp("MobileNotice", card.transform, "ui.mobile_notice", "Please open on desktop browser.", 24f, theme.creamText, FontStyles.Normal, new Vector2(0f, 0f), new Vector2(740f, 90f));
            LocalizedText disclaimer = CreateLocalizedTmp("Disclaimer", card.transform, "legal.disclaimer", "Educational demo.", 17f, theme.saffronLight, FontStyles.Italic, new Vector2(0f, -125f), new Vector2(740f, 56f));

            MobileBlockedScreen screen = root.AddComponent<MobileBlockedScreen>();
            screen.ConfigureBase(theme, cg, null);
            screen.Configure(title, notice, disclaimer);
            return screen;
        }

        private static FadeCanvas BuildFadeCanvas(Transform parent, ThemeSO theme)
        {
            GameObject go = new GameObject("FadeCanvas");
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchFull(rt);

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            Image img = go.AddComponent<Image>();
            img.color = theme.indigoDawn;
            img.raycastTarget = false;

            FadeCanvas fade = go.AddComponent<FadeCanvas>();
            fade.Configure(cg, img);
            return fade;
        }

        private static (CanvasGroup group, LocalizedText text) BuildNoticeToast(Transform parent, ThemeSO theme)
        {
            GameObject go = CreateImageObject("NoticeToast", parent, new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.92f), theme.parchmentPanel, Image.Type.Sliced);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -100f);
            rt.sizeDelta = new Vector2(640f, 56f);

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;

            LocalizedText loc = CreateLocalizedTmp("NoticeText", go.transform, "ui.click_to_resume", "Click to resume", 20f, theme.saffronLight, FontStyles.Bold, Vector2.zero, new Vector2(600f, 44f));
            return (cg, loc);
        }

        private static void BuildWaterAndVfxPrefabs()
        {
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.WaterMatPath);
            Material rippleMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.RippleMatPath);
            Material dropletMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.DropletsMatPath);

            int waterLayer = LayerMask.NameToLayer("Water");

            // WaterZone.prefab
            GameObject zoneGo = new GameObject("WaterZone");
            if (waterLayer >= 0) zoneGo.layer = waterLayer;
            BoxCollider box = zoneGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(20f, 2f, 20f);
            zoneGo.AddComponent<WaterZone>();
            PrefabUtility.SaveAsPrefabAsset(zoneGo, WaterPrefabDir + "/WaterZone.prefab");
            UnityEngine.Object.DestroyImmediate(zoneGo);

            // WaterSurface.prefab (subdivided mesh with vertex color R=depth, G=shore foam)
            Mesh waterMesh = EnsureWaterSurfaceMesh();
            GameObject surfGo = new GameObject("WaterSurface");
            if (waterLayer >= 0) surfGo.layer = waterLayer;
            MeshFilter surfMf = surfGo.AddComponent<MeshFilter>();
            surfMf.sharedMesh = waterMesh;
            MeshRenderer surfMr = surfGo.AddComponent<MeshRenderer>();
            if (waterMat != null) surfMr.sharedMaterial = waterMat;
            surfMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surfGo.AddComponent<WaterSurfaceBinder>();
            PrefabUtility.SaveAsPrefabAsset(surfGo, WaterPrefabDir + "/WaterSurface.prefab");
            UnityEngine.Object.DestroyImmediate(surfGo);

            // RipplePool.prefab
            GameObject rippleGo = new GameObject("RipplePool");
            RipplePool rp = rippleGo.AddComponent<RipplePool>();
            rp.Configure(rippleMat);
            PrefabUtility.SaveAsPrefabAsset(rippleGo, VfxPrefabDir + "/RipplePool.prefab");
            UnityEngine.Object.DestroyImmediate(rippleGo);

            // Splash prefabs
            SaveParticlePrefab(VfxPrefabDir + "/Splash_Small.prefab", "Splash_Small", 18, 1.4f, 0.045f);
            SaveParticlePrefab(VfxPrefabDir + "/Splash_Large.prefab", "Splash_Large", 38, 2.6f, 0.08f);
            SaveParticlePrefab(VfxPrefabDir + "/Droplets_Head.prefab", "Droplets_Head", 14, 0.8f, 0.025f);
            SaveParticlePrefab(VfxPrefabDir + "/UnderwaterBubbles.prefab", "UnderwaterBubbles", 28, 0.45f, 0.03f, looping: true);

            // LensDropletsQuad.prefab
            GameObject lensGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lensGo.name = "LensDroplets";
            UnityEngine.Object.DestroyImmediate(lensGo.GetComponent<Collider>());
            if (dropletMat != null) lensGo.GetComponent<MeshRenderer>().sharedMaterial = dropletMat;
            lensGo.AddComponent<LensDroplets>();
            PrefabUtility.SaveAsPrefabAsset(lensGo, VfxPrefabDir + "/LensDroplets.prefab");
            UnityEngine.Object.DestroyImmediate(lensGo);
        }

        /// <summary>
        /// Loads or creates the subdivided 10x10 m <c>WaterSurfaceMesh.asset</c> with vertex color R=depth and G=shoreline foam.
        /// </summary>
        public static Mesh EnsureWaterSurfaceMesh()
        {
            const string meshPath = WaterPrefabDir + "/WaterSurfaceMesh.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                return existing;
            }

            Directory.CreateDirectory(WaterPrefabDir);
            const int divs = 16;
            const float size = 10f;
            int vertsPerSide = divs + 1;
            Vector3[] verts = new Vector3[vertsPerSide * vertsPerSide];
            Vector3[] normals = new Vector3[verts.Length];
            Vector2[] uvs = new Vector2[verts.Length];
            Color[] colors = new Color[verts.Length];
            int[] tris = new int[divs * divs * 6];

            for (int z = 0; z < vertsPerSide; z++)
            {
                float nz = (float)z / divs; // 0 = -Z shore edge .. 1 = +Z deep end
                float posZ = (nz - 0.5f) * size;
                float depth = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nz * 2.2f));
                float foam = Mathf.Clamp01(1f - nz * 7.5f) * 0.7f;

                for (int x = 0; x < vertsPerSide; x++)
                {
                    float nx = (float)x / divs;
                    float posX = (nx - 0.5f) * size;
                    int idx = z * vertsPerSide + x;
                    verts[idx] = new Vector3(posX, 0f, posZ);
                    normals[idx] = Vector3.up;
                    uvs[idx] = new Vector2(nx, nz);
                    colors[idx] = new Color(depth, foam, 0f, 1f);
                }
            }

            int t = 0;
            for (int z = 0; z < divs; z++)
            {
                for (int x = 0; x < divs; x++)
                {
                    int bl = z * vertsPerSide + x;
                    int br = bl + 1;
                    int tl = bl + vertsPerSide;
                    int tr = tl + 1;
                    tris[t++] = bl;
                    tris[t++] = tl;
                    tris[t++] = tr;
                    tris[t++] = bl;
                    tris[t++] = tr;
                    tris[t++] = br;
                }
            }

            Mesh mesh = new Mesh { name = "WaterSurfaceMesh" };
            mesh.vertices = verts;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, meshPath);
            return mesh;
        }

        private static void SaveParticlePrefab(string path, string goName, int burstCount, float speed, float size, bool looping = false)
        {
            GameObject go = new GameObject(goName);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = looping;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = size;
            main.gravityModifier = looping ? -0.18f : 0.85f;
            main.startColor = new Color(0.88f, 0.96f, 1.0f, 0.75f);
            main.maxParticles = burstCount + 12;

            ParticleSystem.EmissionModule emission = ps.emission;
            if (looping)
            {
                emission.rateOverTime = burstCount;
            }
            else
            {
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });
            }

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = looping ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Cone;
            shape.radius = looping ? 1.1f : 0.18f;
            shape.angle = 36f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
            Shader urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            if (urpParticles != null)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Snan/Shaders/Materials/Snan_Particle.mat");
                if (mat == null)
                {
                    mat = new Material(urpParticles);
                    mat.color = new Color(0.90f, 0.97f, 1.0f, 0.75f);
                    AssetDatabase.CreateAsset(mat, "Assets/_Snan/Shaders/Materials/Snan_Particle.mat");
                }
                rend.sharedMaterial = mat;
            }

            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        private static (GameObject root, CanvasGroup group) CreateFullscreenScreen(string name, Transform parent, Color backdropColor)
        {
            GameObject go = CreateImageObject(name, parent, backdropColor, null, Image.Type.Simple);
            StretchFull(go.GetComponent<RectTransform>());
            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            return (go, cg);
        }

        private static (GameObject root, CanvasGroup group) CreateOverlayScreen(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            StretchFull(rt);
            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            return (go, cg);
        }

        private static GameObject CreateThemedCard(string name, Transform parent, Vector2 size, ThemeSO theme, bool darkCard)
        {
            Color bg = darkCard
                ? new Color(theme.indigoDawn.r, theme.indigoDawn.g, theme.indigoDawn.b, 0.96f)
                : theme.creamText;
            GameObject card = CreateImageObject(name, parent, bg, theme.parchmentPanel, Image.Type.Sliced);
            card.GetComponent<RectTransform>().sizeDelta = size;

            GameObject frame = CreateImageObject("BrassFrame", card.transform, Color.white, theme.brassFrame, Image.Type.Sliced);
            StretchFull(frame.GetComponent<RectTransform>());
            frame.GetComponent<Image>().raycastTarget = false;
            return card;
        }

        private static void CreateToranaHeader(Transform parent, ThemeSO theme, Vector2 pos)
        {
            if (theme.toranaArch == null) return;
            GameObject go = CreateImageObject("ToranaArch", parent, Color.white, theme.toranaArch, Image.Type.Simple);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(440f, 80f);
            go.GetComponent<Image>().raycastTarget = false;
        }

        private static GameObject CreateImageObject(string name, Transform parent, Color color, Sprite sprite, Image.Type type)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.type = type;
            return go;
        }

        private static TMP_Text CreateTmp(string name, Transform parent, string text, float fontSize, Color color, FontStyles style, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (s_ActiveTheme != null && s_ActiveTheme.bodyFont != null)
            {
                tmp.font = s_ActiveTheme.bodyFont;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static LocalizedText CreateLocalizedTmp(string name, Transform parent, string key, string fallback, float fontSize, Color color, FontStyles style, Vector2 pos, Vector2 size)
        {
            TMP_Text tmp = CreateTmp(name, parent, fallback, fontSize, color, style, pos, size);
            TmpTextRenderer tmpRenderer = tmp.gameObject.AddComponent<TmpTextRenderer>();
            tmpRenderer.SetTarget(tmp);
            if (s_ActiveTheme != null)
            {
                TMP_FontAsset latin = s_ActiveTheme.bodyFont != null ? s_ActiveTheme.bodyFont : s_ActiveTheme.displayFont;
                TMP_FontAsset deva = s_ActiveTheme.mantraFont != null ? s_ActiveTheme.mantraFont : latin;
                tmpRenderer.SetFonts(latin, deva);
            }

            GameObject prebakedGo = new GameObject("PrebakedImage");
            prebakedGo.transform.SetParent(tmp.transform, false);
            StretchFull(prebakedGo.AddComponent<RectTransform>());
            Image spriteImg = prebakedGo.AddComponent<Image>();
            spriteImg.color = color;
            spriteImg.enabled = false;
            spriteImg.raycastTarget = false;

            PrebakedTextRenderer prebaked = tmp.gameObject.AddComponent<PrebakedTextRenderer>();
            prebaked.SetTargets(spriteImg, tmp);

            LocalizedText loc = tmp.gameObject.AddComponent<LocalizedText>();
            loc.Configure(key, tmpRenderer, prebaked);
            return loc;
        }

        private static (Button button, LocalizedText label) CreateLocalizedButton(string name, Transform parent, string key, string fallback, Color bgColor, Color textColor, Vector2 pos, Vector2 size, float fontSize, ThemeSO theme)
        {
            float safeH = Mathf.Max(theme != null ? theme.minTargetSize : 48f, size.y);
            Vector2 finalSize = new Vector2(size.x, safeH);

            GameObject go = CreateImageObject(name, parent, bgColor, theme != null ? theme.parchmentPanel : null, Image.Type.Sliced);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = finalSize;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();

            LocalizedText loc = CreateLocalizedTmp("Label", go.transform, key, fallback, fontSize, textColor, FontStyles.Bold, Vector2.zero, finalSize - new Vector2(16f, 8f));
            StretchFull(loc.GetComponent<RectTransform>());
            return (btn, loc);
        }

        private static (Slider slider, TMP_Text valueText) CreateSettingSlider(string name, Transform parent, string labelKey, string fallbackLabel, float yPos, float minVal, float maxVal, ThemeSO theme)
        {
            GameObject row = new GameObject("Row_" + name);
            row.transform.SetParent(parent, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0f, yPos);
            rowRt.sizeDelta = new Vector2(880f, 48f);

            LocalizedText label = CreateLocalizedTmp("Label", row.transform, labelKey, fallbackLabel, 20f, theme.ink, FontStyles.Bold, new Vector2(-240f, 0f), new Vector2(360f, 44f));
            label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;

            GameObject sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            RectTransform sRt = sliderGo.AddComponent<RectTransform>();
            sRt.anchoredPosition = new Vector2(110f, 0f);
            sRt.sizeDelta = new Vector2(320f, 36f);

            GameObject bgGo = CreateImageObject("Background", sliderGo.transform, new Color(theme.ink.r, theme.ink.g, theme.ink.b, 0.22f), null, Image.Type.Simple);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.35f);
            bgRt.anchorMax = new Vector2(1f, 0.65f);
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            GameObject fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.35f);
            faRt.anchorMax = new Vector2(1f, 0.65f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fillGo = CreateImageObject("Fill", fillArea.transform, theme.saffron, null, Image.Type.Simple);
            StretchFull(fillGo.GetComponent<RectTransform>());

            GameObject handleArea = new GameObject("HandleSlideArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            StretchFull(handleArea.AddComponent<RectTransform>());

            GameObject handleGo = CreateImageObject("Handle", handleArea.transform, theme.kumkum, theme.lotusRosette, Image.Type.Simple);
            handleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = minVal;
            slider.maxValue = maxVal;
            slider.fillRect = fillGo.GetComponent<RectTransform>();
            slider.handleRect = handleGo.GetComponent<RectTransform>();
            slider.targetGraphic = handleGo.GetComponent<Image>();

            TMP_Text valTmp = CreateTmp("Value", row.transform, "100%", 19f, theme.kumkum, FontStyles.Bold, new Vector2(340f, 0f), new Vector2(110f, 40f));
            return (slider, valTmp);
        }

        private static Toggle CreateSettingToggle(string name, Transform parent, string labelKey, string fallbackLabel, float yPos, ThemeSO theme)
        {
            GameObject row = new GameObject("Toggle_" + name);
            row.transform.SetParent(parent, false);
            RectTransform rowRt = row.AddComponent<RectTransform>();
            rowRt.anchoredPosition = new Vector2(0f, yPos);
            rowRt.sizeDelta = new Vector2(680f, 48f);

            LocalizedText label = CreateLocalizedTmp("Label", row.transform, labelKey, fallbackLabel, 20f, theme.ink, FontStyles.Bold, new Vector2(-80f, 0f), new Vector2(460f, 44f));
            label.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;

            GameObject boxGo = CreateImageObject("Background", row.transform, Color.white, theme.brassFrame, Image.Type.Sliced);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.anchoredPosition = new Vector2(220f, 0f);
            boxRt.sizeDelta = new Vector2(48f, 48f);

            GameObject checkGo = CreateImageObject("Checkmark", boxGo.transform, theme.saffron, theme.lotusRosette, Image.Type.Simple);
            checkGo.GetComponent<RectTransform>().sizeDelta = new Vector2(30f, 30f);

            Toggle toggle = row.AddComponent<Toggle>();
            toggle.targetGraphic = boxGo.GetComponent<Image>();
            toggle.graphic = checkGo.GetComponent<Image>();
            return toggle;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
