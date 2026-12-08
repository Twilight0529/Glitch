using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Controla todas las pantallas del menú principal y su fondo vivo.
// Los datos persistentes vienen de los Storage; acá solamente se presentan y se traducen en acciones del jugador.
public partial class MainMenuController : MonoBehaviour
{
    // Menu principal: muestra opciones, ranking, fondo animado y transicion hacia el juego.
    [System.Serializable]
    private class CreditLink
    {
        public string section;
        public string title;
        public string url;

        public CreditLink(string section, string title, string url)
        {
            this.section = section;
            this.title = title;
            this.url = url;
        }
    }

    private enum MenuTransitionState
    {
        IntroHold,
        IntroFadeOut,
        Idle,
        ExitFadeIn
    }

    private enum MenuView
    {
        Main,
        Play,
        SimulatorOffer,
        Archive,
        Guide,
        Accessibility,
        Telemetry,
        Operations,
        Options,
        Stats,
        Unlocks,
        Credits,
        Developer,
        PlayerName
    }

    private const float BandOverlayAlpha = 0.26f;

    [Header("Main Menu")]
    [SerializeField] private string gameTitle = "GLITCH";
    [SerializeField] private string gameplaySceneName = "Game";

    [Header("Options (Generic)")]
    [SerializeField] private float masterVolume = 0.8f;
    [SerializeField] private float musicVolume = 0.85f;
    [SerializeField] private float sfxVolume = 0.9f;
    [SerializeField] private float uiScale = 1f;
    [SerializeField] private float hudScale = 1.1f;
    [SerializeField] private bool fullscreen;
    [SerializeField] private bool vSyncEnabled = true;
    [SerializeField] private bool showContextTutorial = true;

    [Header("Scene Fade")]
    [SerializeField] private float introBlackHoldDuration = 0.20f;
    [SerializeField] private float introFadeOutDuration = 1.30f;
    [SerializeField] private float exitFadeInDuration = 1.05f;
    [SerializeField] private Color transitionBlack = Color.black;
    [Header("Menu Visuals")]
    [SerializeField] private float menuMotionIntensity = 1f;
    [SerializeField] private float menuPageTransitionDuration = 0.30f;

    [Header("Credits")]
    [SerializeField] private CreditLink[] creditLinks =
    {
        new CreditLink("Herramientas", "Unity", "https://unity.com/"),
        new CreditLink("Tipografia", "Pixelmax", "https://www.dafont.com/"),
        new CreditLink("Musica", "Glitch Stairs — Fupi", "https://opengameart.org/content/glitch-stairs"),
        new CreditLink("Musica", "A Flawless Getaway — Vitalezzz", "https://opengameart.org/content/a-flawless-getaway"),
        new CreditLink("Musica", "Empacotatron — Fupi", "https://opengameart.org/content/empacotatron"),
        new CreditLink("Musica", "Singularity — Vitalezzz", "https://opengameart.org/content/singularity-0")
    };

    private bool showOptions;
    private bool showSimulatorOffer;
    private Vector2 playHubScroll;
    private Vector2 simulatorOfferScroll;
    private bool showUnlocks;
    private bool showStats;
    private bool showOperations;
    private bool showCredits;
    private bool showDeveloperMenu;
    private bool showPlayHub;
    private bool showArchiveHub;
    private bool queuedGameplayLoad;
    private int selectedUnlockIndex;
    private int selectedAchievementIndex;
    private int selectedOperationIndex;
    private Vector2 developerScroll;
    private Vector2 achievementScroll;
    private Vector2 unlockScroll;
    private Vector2 creditsScroll;
    private string selectedUnlockSection = MetaProgressionStorage.SectionRunUpgrades;
    private Font titleFont;
    private Font uiFont;
    private GUIStyle titleStyle;
    private GUIStyle bandLabelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle panelTitleStyle;
    private GUIStyle paragraphStyle;
    private GUIStyle rankingTitleStyle;
    private GUIStyle rankingRowStyle;
    private GUIStyle rankingScoreStyle;
    private GUIStyle menuButtonLabelStyle;
    private GUIStyle creditLinkStyle;
    private int cachedScreenWidth;
    private int cachedScreenHeight;
    private float menuCanvasScale = 1f;
    private float MenuCanvasWidth => Screen.width / menuCanvasScale;
    private float MenuCanvasHeight => Screen.height / menuCanvasScale;
    private Vector2 menuScaleDragRange;
    private float blackOverlayAlpha = 1f;
    private float transitionTimer;
    private MenuTransitionState transitionState;
    private bool introReady;
    private readonly Dictionary<string, float> buttonHoverStates = new Dictionary<string, float>();
    private bool clearRankingConfirmArmed;
    private float clearRankingConfirmExpireAt;
    private string rankingActionMessage = string.Empty;
    private float rankingActionMessageExpireAt;
    private string unlockActionMessage = string.Empty;
    private float unlockActionMessageExpireAt;
    private string optionsActionMessage = string.Empty;
    private float optionsActionMessageExpireAt;
    private bool clearProgressConfirmArmed;
    private float clearProgressConfirmExpireAt;
    private string developerActionMessage = string.Empty;
    private float developerActionMessageExpireAt;
    private readonly Dictionary<string, bool> buttonHoverFlags = new Dictionary<string, bool>();
    private bool showPlayerNameSetup;
    private bool playerNameFieldFocused;
    private string playerNameDraft = string.Empty;
    private MenuView activeMenuView;
    private float menuPageTransitionProgress = 1f;
    private float menuPageTransitionDirection = 1f;
    private float menuSelectionPulseStartedAt = -10f;
    private Vector2 menuSelectionPulseCenter;
    private Color menuSelectionPulseColor = Color.white;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        LoadSettings();
        GlitchAudioManager.Ensure();
        GlitchAudioManager.EnterMainMenu();
        ResolveFonts();
        NormalizeTransitionDurations();
        BeginIntroImmediateBlack();
        showPlayerNameSetup = !RankingStorage.HasSavedPlayerName();
        activeMenuView = GetCurrentMenuView();
    }

    private void Start()
    {
        // Espera un frame para que la escena termine de inicializarse antes de revelarla.
        introReady = false;
    }

    private void Update()
    {
        // Las transiciones y mensajes usan tiempo no escalado porque el menú no depende del reloj de gameplay.
        if (!introReady)
        {
            introReady = true;
            transitionTimer = 0f;
            transitionState = MenuTransitionState.IntroHold;
        }

        UpdateTransition();
        if (!showPlayerNameSetup && WasDeveloperTogglePressed())
        {
            showDeveloperMenu = !showDeveloperMenu;
            showOptions = false;
            showSimulatorOffer = false;
            showUnlocks = false;
            showStats = false;
            showOperations = false;
            showCredits = false;
            showPlayHub = false;
            showArchiveHub = false;
            showMechanicsReference = false;
            showAccessibility = false;
            showTelemetry = false;
            GlitchAudioManager.PlayMenuToggle();
        }

        UpdateMenuPageTransition();
    }

    private void OnGUI()
    {
        EnsureStyles();
        DrawThematicBackground();

        if (showPlayerNameSetup)
        {
            bool setupPreviousEnabled = GUI.enabled;
            GUI.enabled = false;
            DrawMainMenu();
            GUI.enabled = setupPreviousEnabled;
            DrawScaledMenuView(MenuView.PlayerName);
            DrawTransitionBlackOverlay();
            return;
        }

        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;
        bool previousEnabled = GUI.enabled;
        ApplyMenuPageTransition(previousMatrix, previousColor);

        DrawScaledMenuView(GetCurrentMenuView());

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
        GUI.enabled = previousEnabled;
        DrawMenuPageTransitionFx();
        DrawMenuSelectionPulse();
        DrawMenuSectionFrame();
        DrawCursorSignalFx();

        DrawTransitionBlackOverlay();
    }

    private MenuView GetCurrentMenuView()
    {
        if (showPlayerNameSetup) return MenuView.PlayerName;
        if (showMechanicsReference) return MenuView.Guide;
        if (showTelemetry) return MenuView.Telemetry;
        if (showAccessibility) return MenuView.Accessibility;
        if (showOptions) return MenuView.Options;
        if (showStats) return MenuView.Stats;
        if (showOperations) return MenuView.Operations;
        if (showDeveloperMenu) return MenuView.Developer;
        if (showUnlocks) return MenuView.Unlocks;
        if (showCredits) return MenuView.Credits;
        if (showSimulatorOffer && showPlayHub) return MenuView.SimulatorOffer;
        if (showPlayHub) return MenuView.Play;
        if (showArchiveHub) return MenuView.Archive;
        return MenuView.Main;
    }

    private void UpdateMenuPageTransition()
    {
        MenuView current = GetCurrentMenuView();
        if (current != activeMenuView)
        {
            int previousDepth = GetMenuViewDepth(activeMenuView);
            int currentDepth = GetMenuViewDepth(current);
            menuPageTransitionDirection = currentDepth >= previousDepth ? 1f : -1f;
            activeMenuView = current;
            menuPageTransitionProgress = 0f;
        }

        float duration = Mathf.Max(0.08f, menuPageTransitionDuration);
        menuPageTransitionProgress = Mathf.MoveTowards(
            menuPageTransitionProgress,
            1f,
            Time.unscaledDeltaTime / duration);
    }

    private static int GetMenuViewDepth(MenuView view)
    {
        switch (view)
        {
            case MenuView.Operations:
            case MenuView.SimulatorOffer:
            case MenuView.Stats:
            case MenuView.Unlocks:
                return 2;
            case MenuView.PlayerName:
                return 3;
            case MenuView.Main:
                return 0;
            default:
                return 1;
        }
    }

    private void ApplyMenuPageTransition(Matrix4x4 previousMatrix, Color previousColor)
    {
        if (menuPageTransitionProgress >= 0.999f)
        {
            return;
        }

        float t = Mathf.Clamp01(menuPageTransitionProgress);
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        float motion = Mathf.InverseLerp(UserSettings.MinMenuMotion, UserSettings.MaxMenuMotion, menuMotionIntensity);
        float offset = menuPageTransitionDirection * (1f - eased) * Mathf.Lerp(18f, 52f, motion);
        float scale = Mathf.Lerp(Mathf.Lerp(0.992f, 0.974f, motion), 1f, eased);
        Vector3 center = new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f);
        Matrix4x4 transitionMatrix = Matrix4x4.TRS(
            center + Vector3.right * offset,
            Quaternion.identity,
            new Vector3(scale, scale, 1f)) * Matrix4x4.Translate(-center);
        GUI.matrix = transitionMatrix * previousMatrix;
        GUI.color = previousColor * new Color(1f, 1f, 1f, Mathf.SmoothStep(0.08f, 1f, eased));
        GUI.enabled = false;
    }

    private void DrawMenuPageTransitionFx()
    {
        if (menuPageTransitionProgress >= 0.999f)
        {
            return;
        }

        float t = Mathf.Clamp01(menuPageTransitionProgress);
        float envelope = Mathf.Sin(t * Mathf.PI);
        Color accent = GetMenuViewAccent(activeMenuView);
        float scanX = menuPageTransitionDirection > 0f
            ? Mathf.Lerp(-20f, Screen.width + 20f, t)
            : Mathf.Lerp(Screen.width + 20f, -20f, t);
        DrawSolidRect(new Rect(scanX - 1f, 0f, 2f, Screen.height), new Color(accent.r, accent.g, accent.b, envelope * 0.68f));
        DrawSolidRect(new Rect(scanX - 14f * menuPageTransitionDirection, 0f, 14f, Screen.height), new Color(accent.r, accent.g, accent.b, envelope * 0.035f));

        for (int i = 0; i < 3; i++)
        {
            float y = Mathf.Repeat(Screen.height * (0.21f + i * 0.29f) + t * (37f + i * 13f), Screen.height);
            float width = Mathf.Lerp(70f, 190f, i / 2f);
            DrawSolidRect(
                new Rect(scanX - width * 0.5f, y, width, 2f),
                new Color(accent.r, accent.g, accent.b, envelope * (0.10f - i * 0.018f)));
        }
    }

    private static Color GetMenuViewAccent(MenuView view)
    {
        switch (view)
        {
            case MenuView.Archive:
            case MenuView.Unlocks:
            case MenuView.Stats:
            case MenuView.Credits:
                return GlitchUiPalette.Special;
            case MenuView.Operations:
            case MenuView.Play:
                return GlitchUiPalette.Success;
            case MenuView.Developer:
                return GlitchUiPalette.Danger;
            default:
                return GlitchUiPalette.Information;
        }
    }

    private void DrawCursorSignalFx()
    {
        if (Event.current == null || transitionState != MenuTransitionState.Idle)
        {
            return;
        }

        Vector2 pointer = Event.current.mousePosition;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.4f);
        Color accent = GetMenuViewAccent(activeMenuView);
        float alpha = 0.16f + pulse * 0.12f;
        float radius = 11f + pulse * 2f;
        DrawSolidRect(new Rect(pointer.x - radius, pointer.y - radius, 6f, 1f), new Color(accent.r, accent.g, accent.b, alpha));
        DrawSolidRect(new Rect(pointer.x - radius, pointer.y - radius, 1f, 6f), new Color(accent.r, accent.g, accent.b, alpha));
        DrawSolidRect(new Rect(pointer.x + radius - 6f, pointer.y + radius, 6f, 1f), new Color(accent.r, accent.g, accent.b, alpha));
        DrawSolidRect(new Rect(pointer.x + radius, pointer.y + radius - 5f, 1f, 6f), new Color(accent.r, accent.g, accent.b, alpha));
    }

    private void RegisterMenuSelection(Rect source, Color accent)
    {
        menuSelectionPulseStartedAt = Time.unscaledTime;
        menuSelectionPulseCenter = GUIUtility.GUIToScreenPoint(source.center);
        menuSelectionPulseColor = accent;
    }

    private void DrawMenuSelectionPulse()
    {
        float progress = (Time.unscaledTime - menuSelectionPulseStartedAt) / 0.34f;
        if (progress < 0f || progress >= 1f)
        {
            return;
        }

        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        float radius = Mathf.Lerp(7f, 62f, eased);
        float alpha = (1f - progress) * (1f - progress) * 0.72f;
        Color color = new Color(menuSelectionPulseColor.r, menuSelectionPulseColor.g, menuSelectionPulseColor.b, alpha);
        Vector2 center = GUIUtility.ScreenToGUIPoint(menuSelectionPulseCenter);
        const float segment = 13f;
        DrawSolidRect(new Rect(center.x - radius, center.y - radius, segment, 2f), color);
        DrawSolidRect(new Rect(center.x - radius, center.y - radius, 2f, segment), color);
        DrawSolidRect(new Rect(center.x + radius - segment, center.y - radius, segment, 2f), color);
        DrawSolidRect(new Rect(center.x + radius - 2f, center.y - radius, 2f, segment), color);
        DrawSolidRect(new Rect(center.x - radius, center.y + radius - 2f, segment, 2f), color);
        DrawSolidRect(new Rect(center.x - radius, center.y + radius - segment, 2f, segment), color);
        DrawSolidRect(new Rect(center.x + radius - segment, center.y + radius - 2f, segment, 2f), color);
        DrawSolidRect(new Rect(center.x + radius - 2f, center.y + radius - segment, 2f, segment), color);
    }

    private void DrawMenuSectionFrame()
    {
        Color accent = GetMenuViewAccent(activeMenuView);
        float motion = Mathf.InverseLerp(UserSettings.MinMenuMotion, UserSettings.MaxMenuMotion, menuMotionIntensity);
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.8f);
        float alpha = 0.11f + pulse * 0.07f;
        Color frame = new Color(accent.r, accent.g, accent.b, alpha);
        const float margin = 10f;
        const float corner = 30f;

        DrawSolidRect(new Rect(margin, margin, corner, 2f), frame);
        DrawSolidRect(new Rect(margin, margin, 2f, corner), frame);
        DrawSolidRect(new Rect(Screen.width - margin - corner, margin, corner, 2f), frame);
        DrawSolidRect(new Rect(Screen.width - margin - 2f, margin, 2f, corner), frame);
        DrawSolidRect(new Rect(margin, Screen.height - margin - 2f, corner, 2f), frame);
        DrawSolidRect(new Rect(margin, Screen.height - margin - corner, 2f, corner), frame);
        DrawSolidRect(new Rect(Screen.width - margin - corner, Screen.height - margin - 2f, corner, 2f), frame);
        DrawSolidRect(new Rect(Screen.width - margin - 2f, Screen.height - margin - corner, 2f, corner), frame);

        float travelX = margin + Mathf.Repeat(Time.unscaledTime * Mathf.Lerp(34f, 76f, motion), Mathf.Max(1f, Screen.width - margin * 2f - 18f));
        float travelY = margin + Mathf.Repeat(Time.unscaledTime * Mathf.Lerp(26f, 58f, motion) + Screen.height * 0.37f, Mathf.Max(1f, Screen.height - margin * 2f - 18f));
        DrawSolidRect(new Rect(travelX, margin, 18f, 2f), new Color(accent.r, accent.g, accent.b, alpha * 1.65f));
        DrawSolidRect(new Rect(Screen.width - margin - 2f, travelY, 2f, 18f), new Color(accent.r, accent.g, accent.b, alpha * 1.35f));
    }

    private void DrawPlayerNameSetup()
    {
        DrawScreenFade(0.72f);
        Rect panel = CenterRect(480f, 230f);
        DrawPanel(panel, new Color(0.018f, 0.030f, 0.060f, 0.98f), GlitchUiPalette.Information);
        Rect area = new Rect(panel.x + 28f, panel.y + 22f, panel.width - 56f, panel.height - 44f);
        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "TU NOMBRE", panelTitleStyle);
        GUI.Label(new Rect(area.x, area.y + 48f, area.width, 26f), "Aparecerá en el ranking global.", paragraphStyle);

        GUI.SetNextControlName("PlayerNameField");
        GUIStyle fieldStyle = new GUIStyle(GUI.skin.textField)
        {
            font = uiFont,
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter
        };
        playerNameDraft = GUI.TextField(new Rect(area.x, area.y + 82f, area.width, 42f), playerNameDraft, 16, fieldStyle);
        if (!playerNameFieldFocused)
        {
            GUI.FocusControl("PlayerNameField");
            playerNameFieldFocused = true;
        }

        string sanitized = RankingStorage.SanitizePlayerName(playerNameDraft);
        bool valid = !RankingStorage.IsGenericPlayerName(sanitized);
        bool confirm = GUI.Button(new Rect(area.x, area.y + 138f, area.width, 38f), "CONFIRMAR", buttonStyle);
        Event current = Event.current;
        if (valid && (confirm || (current.type == EventType.KeyDown && (current.keyCode == KeyCode.Return || current.keyCode == KeyCode.KeypadEnter))))
        {
            RankingStorage.RegisterPlayerName(sanitized);
            showPlayerNameSetup = false;
            GlitchAudioManager.PlayMenuConfirm();
            current.Use();
        }
    }

    private float PreferredMenuScale => Mathf.Clamp(Screen.height / 800f, 1f, 2.2f) * uiScale;

    private void DrawScaledMenuView(MenuView view)
    {
        if (view == MenuView.Main) { DrawMainMenu(); return; }

        // Fit the entire panel; stretching only the text would clip labels and controls.
        Vector2 size = view switch
        {
            MenuView.Options => new Vector2(640f, 540f),
            MenuView.Operations => new Vector2(900f, 560f),
            MenuView.Stats => new Vector2(720f, 520f),
            MenuView.Unlocks => new Vector2(700f, 520f),
            MenuView.Credits => new Vector2(760f, 540f),
            MenuView.Developer => new Vector2(720f, 620f),
            MenuView.PlayerName => new Vector2(480f, 230f),
            MenuView.Play or MenuView.Archive => new Vector2(620f, 460f),
            MenuView.SimulatorOffer => new Vector2(620f, 390f),
            MenuView.Accessibility or MenuView.Telemetry => new Vector2(620f, 490f),
            _ => new Vector2(620f, 560f)
        };
        Matrix4x4 previous = GUI.matrix;
        float previousScale = menuCanvasScale;
        try
        {
            menuCanvasScale = Mathf.Min(PreferredMenuScale, Screen.width / (size.x + 48f), Screen.height / (size.y + 48f));
            GUI.matrix = previous * Matrix4x4.Scale(new Vector3(menuCanvasScale, menuCanvasScale, 1f));
            switch (view)
            {
                case MenuView.PlayerName: DrawPlayerNameSetup(); break;
                case MenuView.Guide: DrawMechanicsReference(); break;
                case MenuView.Telemetry: DrawTelemetryMenu(); break;
                case MenuView.Accessibility: DrawAccessibilityMenu(); break;
                case MenuView.Options: DrawOptionsMenu(); break;
                case MenuView.Stats: DrawStatsMenu(); break;
                case MenuView.Operations: DrawOperationsMenu(); break;
                case MenuView.Developer: DrawDeveloperMenu(); break;
                case MenuView.Unlocks: DrawUnlocksMenu(); break;
                case MenuView.Credits: DrawCreditsMenu(); break;
                case MenuView.Play:
                case MenuView.SimulatorOffer: DrawPlayHub(); break;
                case MenuView.Archive: DrawArchiveHub(); break;
            }
        }
        finally { GUI.matrix = previous; menuCanvasScale = previousScale; }
    }

    private Rect CenterRect(float width, float height)
    {
        return new Rect((MenuCanvasWidth - width) * 0.5f, (MenuCanvasHeight - height) * 0.5f, width, height);
    }

    private static bool WasDeveloperTogglePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            return ctrl && shift && keyboard.dKey.wasPressedThisFrame;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        return (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
               (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) &&
               Input.GetKeyDown(KeyCode.D);
#else
        return false;
#endif
    }

    // --- Navegación principal ------------------------------------------------
    private void DrawMainMenu()
    {
        DrawScreenFade(0.38f);
        float scale = GetMainMenuLayout(out Rect panel, out Rect rankingRect, out bool sideBySide);
        Matrix4x4 previous = GUI.matrix;
        try
        {
            GUI.matrix = previous * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            DrawMainMenuPanels(panel, rankingRect, sideBySide);
        }
        finally { GUI.matrix = previous; }
    }

    private void DrawMainMenuPanels(Rect panel, Rect rankingRect, bool sideBySide)
    {
        DrawMenuAtmosphere(panel, rankingRect, sideBySide);

        DrawPanel(panel, new Color(0.025f, 0.045f, 0.08f, 0.91f), new Color(0.47f, 0.72f, 0.92f, 0.52f));
        DrawPanelFx(panel, new Color(0.62f, 0.76f, 1f, 1f), 0.14f);

        Rect titleRect = new Rect(panel.x + 22f, panel.y + 10f, panel.width - 44f, 62f);
        DrawGlitchTitle(titleRect, gameTitle, titleStyle, 1f);
        DrawSolidRect(new Rect(panel.x + 24f, panel.y + 78f, panel.width - 48f, 1f),
            new Color(0.80f, 0.90f, 1f, 0.18f));
        float markerX = panel.x + 28f;
        DrawSolidRect(new Rect(markerX, panel.y + 77f, 30f, 3f),
            new Color(0.50f, 0.94f, 1f, 0.42f));

        Color navigationAccent = GlitchUiPalette.Information;
        float commandsY = panel.y + 92f;
        Rect playRect = new Rect(panel.x + 24f, commandsY, panel.width - 48f, 76f);
        Rect archiveRect = new Rect(panel.x + 24f, commandsY + 88f, panel.width - 48f, 68f);
        Rect optionsRect = new Rect(panel.x + 24f, commandsY + 168f, panel.width - 48f, 62f);
        Rect exitRect = new Rect(panel.x + 24f, commandsY + 242f, panel.width - 48f, 50f);

        if (DrawMainCommandButton(playRect, "play", "JUGAR", navigationAccent, true))
        {
            showPlayHub = true;
            showSimulatorOffer = ContainmentSimulator.TrainingRequired;
            GlitchAudioManager.PlayMenuConfirm();
        }
        if (DrawMainCommandButton(archiveRect, "unlocks", "ARCHIVO", GlitchUiPalette.Special))
        {
            showArchiveHub = true;
        }
        if (DrawMainCommandButton(optionsRect, "options", "OPCIONES", GlitchUiPalette.Information))
        {
            showOptions = true;
        }
        if (DrawMainCommandButton(exitRect, "exit", "SALIR", GlitchUiPalette.Neutral))
        {
            ExitGame();
        }

        Rect creditsRect = new Rect(panel.xMax - 150f, panel.yMax - 38f, 126f, 25f);
        if (DrawTextLink(creditsRect, "CRÉDITOS", GlitchUiPalette.Special))
        {
            showCredits = true;
        }

        DrawRankingPanel(rankingRect, sideBySide);
    }

    private void DrawPlayHub()
    {
        if (showSimulatorOffer) { DrawSimulatorOffer(); return; }
        Rect panel = DrawHubShell("JUGAR", GlitchUiPalette.Information);
        Rect viewport = new Rect(panel.x + 26f, panel.y + 112f, panel.width - 52f, Mathf.Max(40f,panel.height - 164f));
        const float rowHeight = 68f, rowGap = 12f, fullHeight = 228f;
        float contentWidth = viewport.width - (viewport.height < fullHeight ? 20f : 0f);
        playHubScroll = GUI.BeginScrollView(viewport, playHubScroll, new Rect(0,0,contentWidth,fullHeight));
        Rect singleRect = new Rect(0,0,contentWidth,rowHeight);
        Rect simulatorRect = new Rect(0,singleRect.yMax+rowGap,contentWidth,rowHeight);
        Rect versusRect = new Rect(0,simulatorRect.yMax+rowGap,contentWidth,rowHeight);

        if (DrawMainCommandButton(singleRect, "play", "CONTENCION", GlitchUiPalette.Information, true,
                MetaProgressionStorage.CurrentData.ToString()))
        {
            GlitchAudioManager.PlayMenuConfirm();
            if (!RequireSimulatorIfPending()) OpenContainmentSelection();
        }
        if (DrawMainCommandButton(simulatorRect, "play", "SIMULADOR", GlitchUiPalette.Special, true,
            !ContainmentSimulator.TrainingRequired ? "LISTO" : null))
        {
            OpenSimulator();
        }
        if (DrawMainCommandButton(versusRect, "duel", "DUELO LOCAL", GlitchUiPalette.Danger, true))
        {
            if (!RequireSimulatorIfPending())
            {
                LocalVersusModeStorage.SelectLocalVersus();
                GlitchAudioManager.PlayMenuConfirm();
                StartGameplay();
            }
        }

        GUI.EndScrollView();
        DrawHubBackButton(panel, () => showPlayHub = false);
    }

    private void OpenContainmentSelection()
    {
        LocalVersusModeStorage.SelectSinglePlayer();
        selectedOperationIndex = ContainmentOperationStorage.GetDefinitionIndex(ContainmentOperationStorage.SelectedOperationId);
        showOperations = true;
    }

    private bool RequireSimulatorIfPending()
    {
        if (!ContainmentSimulator.TrainingRequired) return false;
        showOperations = false;
        showDeveloperMenu = false;
        showPlayHub = true;
        showSimulatorOffer = true;
        return true;
    }

    private void OpenSimulator()
    {
        if (transitionState != MenuTransitionState.Idle || SceneTransitionController.IsFading) return;
        if (!Application.CanStreamedLevelBeLoaded(ContainmentSimulator.SceneName))
        {
            Debug.LogError("La escena del simulador no está incluida en la build.");
            return;
        }
        GlitchAudioManager.PlayMenuConfirm();
        ContainmentSimulator.Open();
    }

    private void DrawSimulatorOffer()
    {
        Rect panel = DrawHubShell("SIMULADOR", GlitchUiPalette.Special, 390f);
        Rect viewport = new Rect(panel.x+26f,panel.y+112f,panel.width-52f,Mathf.Max(40f,panel.height-168f));
        var wrapped = new GUIStyle(paragraphStyle) { wordWrap = true, alignment = TextAnchor.UpperLeft };
        const string description = "Completá el entrenamiento de controles, powerups y Breach para desbloquear Contención y Duelo local.";
        float width = viewport.width - 20f;
        float bodyHeight = Mathf.Max(52f,wrapped.CalcHeight(new GUIContent(description),width)+6f);
        simulatorOfferScroll = GUI.BeginScrollView(viewport,simulatorOfferScroll,new Rect(0,0,width,bodyHeight+54f));
        GUI.Label(new Rect(0,0,width,bodyHeight),description,wrapped);
        if (DrawAnimatedMenuButton(new Rect(0,bodyHeight+8f,width,38f),"Entrenar",true))
            OpenSimulator();
        GUI.EndScrollView();
        DrawHubBackButton(panel, () => { showSimulatorOffer = false; showPlayHub = false; });
    }

    private void DrawArchiveHub()
    {
        Rect panel = DrawHubShell("ARCHIVO", GlitchUiPalette.Special);
        Rect viewport = new Rect(panel.x + 26f, panel.y + 112f, panel.width - 52f, Mathf.Max(40f, panel.height - 164f));
        float contentWidth = viewport.width - (viewport.height < 256f ? 22f : 0f);
        archiveHubScroll = GUI.BeginScrollView(viewport, archiveHubScroll, new Rect(0f, 0f, contentWidth, 256f));
        Rect content = new Rect(0f, 0f, contentWidth, 256f);
        Rect unlocksRect = new Rect(content.x, content.y, content.width, 82f);
        Rect statsRect = new Rect(content.x, unlocksRect.yMax + 14f, content.width, 82f);
        Rect guideRect = new Rect(content.x, statsRect.yMax + 14f, content.width, 64f);

        if (DrawMainCommandButton(unlocksRect, "unlocks", "DESBLOQUEOS", new Color(0.48f, 0.94f, 1f, 1f)))
        {
            showUnlocks = true;
        }
        if (DrawMainCommandButton(statsRect, "stats", "ESTADISTICAS", new Color(0.76f, 0.66f, 1f, 1f)))
        {
            showStats = true;
        }
        if (DrawMainCommandButton(guideRect, "stats", "GUIA DE MECANICAS", GlitchUiPalette.Information))
        {
            showMechanicsReference = true;
            mechanicsReferenceScroll = Vector2.zero;
        }
        GUI.EndScrollView();

        DrawHubBackButton(panel, () => showArchiveHub = false);
    }

    private Rect DrawHubShell(string title, Color accent, float preferredHeight = 460f)
    {
        DrawScreenFade(0.48f);
        float bob = 0f;
        Rect panel = CenterRect(620f, preferredHeight);
        panel.y += bob;
        DrawPanel(panel, new Color(0.025f, 0.045f, 0.08f, 0.94f), new Color(accent.r, accent.g, accent.b, 0.58f));
        DrawPanelFx(panel, accent, 0.12f);
        DrawGlitchTitle(new Rect(panel.x + 24f, panel.y + 24f, panel.width - 48f, 58f), title, panelTitleStyle, 0.55f);
        DrawSolidRect(new Rect(panel.x + 26f, panel.y + 98f, panel.width - 52f, 1f), new Color(accent.r, accent.g, accent.b, 0.28f));
        return panel;
    }

    private void DrawHubBackButton(Rect panel, System.Action onBack)
    {
        Rect backRect = new Rect(panel.x + 26f, panel.yMax - 46f, 138f, 32f);
        if (DrawAnimatedMenuButton(backRect, "VOLVER"))
        {
            onBack?.Invoke();
        }
    }

    // --- Operaciones de contención ------------------------------------------
    // Muestra reglas previas a la run; seleccionar una no inicia nada hasta confirmar con el botón final.
    private void DrawOperationsMenu()
    {
        DrawScreenFade(0.48f);
        float bob = 0f;
        Rect panel = CenterRect(900f, 560f);
        panel.y += bob;
        DrawPanel(panel, new Color(0.025f, 0.04f, 0.08f, 0.94f), new Color(0.48f, 0.90f, 1f, 0.58f));
        DrawPanelFx(panel, new Color(0.50f, 0.95f, 1f, 1f), 0.11f);

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "CLASE", panelTitleStyle);
        DrawSolidRect(new Rect(area.x, area.y + 50f, area.width, 1f), new Color(0.70f, 0.90f, 1f, 0.24f));

        IReadOnlyList<ContainmentOperationStorage.OperationDefinition> operations = ContainmentOperationStorage.Definitions;
        selectedOperationIndex = Mathf.Clamp(selectedOperationIndex, 0, Mathf.Max(0, operations.Count - 1));
        ContainmentOperationStorage.OperationDefinition selected = operations[selectedOperationIndex];

        Rect list = new Rect(area.x, area.y + 70f, Mathf.Min(286f, area.width * 0.35f), area.height - 128f);
        Rect detail = new Rect(list.xMax + 18f, list.y, area.xMax - list.xMax - 18f, list.height);
        DrawSolidRect(list, new Color(0.02f, 0.035f, 0.07f, 0.64f));
        DrawSolidRect(new Rect(list.x, list.y, list.width, 2f), new Color(0.48f, 0.86f, 1f, 0.38f));

        float rowH = Mathf.Min(66f, (list.height - 16f) / Mathf.Max(1, operations.Count));
        for (int i = 0; i < operations.Count; i++)
        {
            ContainmentOperationStorage.OperationDefinition operation = operations[i];
            Rect row = new Rect(list.x + 10f, list.y + 10f + i * rowH, list.width - 20f, rowH - 8f);
            bool selectedRow = i == selectedOperationIndex;
            bool stored = ContainmentOperationStorage.IsSelected(operation.id);
            Color fill = selectedRow
                ? new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.20f)
                : new Color(0.04f, 0.06f, 0.11f, 0.76f);
            DrawSolidRect(row, fill);
            DrawSolidRect(new Rect(row.x, row.y, 4f, row.height), new Color(operation.accent.r, operation.accent.g, operation.accent.b, selectedRow ? 0.92f : 0.44f));
            GUI.Label(new Rect(row.x + 12f, row.y + 4f, row.width - 24f, 23f), operation.title, BuildFittedSingleLineStyle(rankingRowStyle, operation.title, row.width - 24f, 23f, 10));
            string state = stored ? "EQUIPADA" : operation.subtitle;
            GUI.Label(new Rect(row.x + 12f, row.y + 29f, row.width - 24f, 20f), state, BuildFittedSingleLineStyle(paragraphStyle, state, row.width - 24f, 20f, 9));
            if (GUI.Button(row, GUIContent.none, GUIStyle.none))
            {
                selectedOperationIndex = i;
                selected = operation;
                GlitchAudioManager.PlayMenuHover();
            }
        }

        DrawOperationDetails(detail, selected);

        Rect backRect = new Rect(area.x, area.yMax - 42f, 136f, 34f);
        if (DrawAnimatedMenuButton(backRect, "Volver"))
        {
            showOperations = false;
        }

        Rect startRect = new Rect(area.xMax - 230f, area.yMax - 42f, 230f, 34f);
        if (DrawAnimatedMenuButton(startRect, "ELEGIR E INICIAR", true))
        {
            LocalVersusModeStorage.SelectSinglePlayer();
            ContainmentOperationStorage.SelectOperation(selected.id);
            StartGameplay();
        }
    }

    private void DrawOperationDetails(Rect detail, ContainmentOperationStorage.OperationDefinition operation)
    {
        DrawSolidRect(detail, new Color(0.02f, 0.035f, 0.07f, 0.72f));
        DrawSolidRect(new Rect(detail.x, detail.y, detail.width, 2f), new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.70f));
        DrawSolidRect(new Rect(detail.x, detail.yMax - 2f, detail.width, 2f), new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.32f));

        Rect icon = new Rect(detail.x + 18f, detail.y + 20f, 66f, 66f);
        DrawOperationIcon(icon, operation);
        GUI.Label(new Rect(icon.xMax + 18f, detail.y + 18f, detail.width - icon.width - 54f, 34f), operation.title, BuildFittedSingleLineStyle(panelTitleStyle, operation.title, detail.width - icon.width - 54f, 34f, 16));
        GUI.Label(new Rect(icon.xMax + 18f, detail.y + 54f, detail.width - icon.width - 54f, 22f), operation.subtitle, rankingScoreStyle);

        float y = detail.y + 118f;
        DrawOperationInfoRow(new Rect(detail.x + 18f, y, detail.width - 36f, 82f), "PRO", operation.reward, GlitchUiPalette.Success);
        y += 94f;
        DrawOperationInfoRow(new Rect(detail.x + 18f, y, detail.width - 36f, 82f), "CONTRA", operation.pressure, GlitchUiPalette.Danger);
    }

    private void DrawOperationInfoRow(Rect rect, string label, string value, Color accent)
    {
        DrawSolidRect(rect, new Color(0.05f, 0.07f, 0.12f, 0.72f));
        DrawSolidRect(new Rect(rect.x, rect.y, 4f, rect.height), new Color(accent.r, accent.g, accent.b, 0.70f));
        Rect labelRect = new Rect(rect.x + 12f, rect.y + 2f, rect.width - 24f, 22f);
        GUI.Label(labelRect, label, BuildFittedSingleLineStyle(rankingScoreStyle, label, labelRect.width, labelRect.height, 11));
        Rect valueRect = new Rect(rect.x + 12f, rect.y + 24f, rect.width - 24f, rect.height - 28f);
        GUI.Label(
            valueRect,
            value,
            BuildFittedWrappedStyle(paragraphStyle, value, valueRect.width, valueRect.height, 9));
    }

    private void DrawOperationIcon(Rect rect, ContainmentOperationStorage.OperationDefinition operation)
    {
        DrawSolidRect(rect, new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.18f));
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, 2f), new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.72f));
        DrawSolidRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), new Color(operation.accent.r, operation.accent.g, operation.accent.b, 0.32f));

        if (operation.id == ContainmentOperationStorage.FirewallId)
        {
            DrawSolidRect(new Rect(rect.center.x - 15f, rect.center.y - 15f, 30f, 30f), new Color(0.32f, 0.88f, 1f, 0.90f));
            DrawSolidRect(new Rect(rect.x + 10f, rect.center.y - 2f, rect.width - 20f, 4f), new Color(1f, 0.82f, 0.44f, 0.88f));
        }
        else if (operation.id == ContainmentOperationStorage.ExtractionId)
        {
            for (int i = 0; i < 5; i++)
            {
                DrawSolidRect(new Rect(rect.x + 12f + i * 9f, rect.y + 18f + (i % 2) * 12f, 8f, 8f), Color.white);
            }
            DrawSolidRect(new Rect(rect.x + 26f, rect.yMax - 22f, 22f, 10f), new Color(0.54f, 1f, 0.72f, 0.95f));
            DrawSolidRect(new Rect(rect.x + 10f, rect.center.y - 2f, rect.width - 20f, 4f), new Color(1f, 0.34f, 0.48f, 0.94f));
        }
        else if (operation.id == ContainmentOperationStorage.ContractId)
        {
            DrawSolidRect(new Rect(rect.x + 14f, rect.y + 15f, rect.width - 28f, 8f), operation.accent);
            DrawSolidRect(new Rect(rect.x + 14f, rect.y + 30f, rect.width - 28f, 8f), operation.accent);
            DrawSolidRect(new Rect(rect.x + 14f, rect.y + 45f, rect.width - 28f, 8f), new Color(1f, 0.82f, 0.46f, 1f));
        }
        else if (operation.id == ContainmentOperationStorage.BreachId)
        {
            DrawSolidRect(new Rect(rect.x + 12f, rect.center.y - 3f, rect.width - 24f, 6f), operation.accent);
            DrawSolidRect(new Rect(rect.xMax - 25f, rect.center.y - 12f, 13f, 24f), operation.accent);
            DrawSolidRect(new Rect(rect.x + 14f, rect.center.y + 10f, rect.width - 38f, 2f), new Color(1f, 0.74f, 0.88f, 0.62f));
        }
        else if (operation.id == ContainmentOperationStorage.AmbientOverdriveId)
        {
            DrawSolidRect(new Rect(rect.x + 12f, rect.y + 14f, 16f, 16f), new Color(0.48f, 0.90f, 1f, 0.92f));
            DrawSolidRect(new Rect(rect.center.x - 8f, rect.center.y - 8f, 16f, 16f), new Color(1f, 0.70f, 0.36f, 0.92f));
            DrawSolidRect(new Rect(rect.xMax - 28f, rect.yMax - 30f, 16f, 16f), new Color(1f, 0.48f, 0.94f, 0.92f));
            DrawSolidRect(new Rect(rect.x + 14f, rect.center.y - 1f, rect.width - 28f, 2f), new Color(0.72f, 0.95f, 1f, 0.72f));
            DrawSolidRect(new Rect(rect.center.x - 1f, rect.y + 14f, 2f, rect.height - 28f), new Color(1f, 0.74f, 0.86f, 0.60f));
        }
        else
        {
            DrawSolidRect(new Rect(rect.center.x - 14f, rect.center.y - 14f, 28f, 28f), new Color(0.48f, 0.90f, 1f, 0.90f));
        }
    }

    private void DrawRankingPanel(Rect panel, bool sideBySide)
    {
        float now = Time.unscaledTime;
        if (clearRankingConfirmArmed && now >= clearRankingConfirmExpireAt)
        {
            clearRankingConfirmArmed = false;
        }
        if (!string.IsNullOrEmpty(rankingActionMessage) && now >= rankingActionMessageExpireAt)
        {
            rankingActionMessage = string.Empty;
        }

        DrawPanel(panel, new Color(0.03f, 0.05f, 0.09f, 0.90f), new Color(0.47f, 0.56f, 0.72f, 0.50f));
        DrawPanelFx(panel, new Color(0.64f, 0.74f, 1f, 1f), 0.09f);
        Rect area = new Rect(panel.x + 14f, panel.y + 10f, panel.width - 28f, panel.height - 16f);
        GUILayout.BeginArea(area);
        GUILayout.Label("Ranking Global", rankingTitleStyle);
        GUILayout.Space(8f);

        IReadOnlyList<RankingEntry> entries = RankingStorage.GetTopEntries();
        bool hasEntries = entries != null && entries.Count > 0;
        if (!hasEntries)
        {
            GUILayout.Label("Sin registros aun. Juega una ronda y deja tu marca.", paragraphStyle);
        }
        else
        {
            int rows = Mathf.Min(sideBySide ? 5 : 4, entries.Count);
            for (int i = 0; i < rows; i++)
            {
                RankingEntry entry = entries[i];
                Rect row = GUILayoutUtility.GetRect(area.width, sideBySide ? 29f : 26f);
                if (i % 2 == 0)
                {
                    DrawSolidRect(new Rect(row.x, row.y + 2f, row.width, row.height - 4f), new Color(1f, 1f, 1f, 0.03f));
                }

                if (i == 0)
                {
                    DrawSolidRect(new Rect(row.x, row.y + 3f, row.width, row.height - 6f), new Color(1f, 0.84f, 0.45f, 0.08f));
                }

                GUI.Label(
                    new Rect(row.x + 6f, row.y, row.width * 0.66f, row.height),
                    $"{i + 1}. {entry.playerName}",
                    rankingRowStyle);
                GUI.Label(
                    new Rect(row.x + row.width * 0.68f, row.y, row.width * 0.30f, row.height),
                    entry.score.ToString(),
                    rankingScoreStyle);

                if (i == 0)
                {
                    float sparkle = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3.2f));
                    DrawSolidRect(new Rect(row.x + row.width - 14f, row.y + 9f, 4f, 4f), new Color(1f, 0.88f, 0.55f, 0.32f * sparkle));
                }
            }
        }

        GUILayout.FlexibleSpace();
        string leaderboardStatus = FirebaseLeaderboardService.IsConfigured
            ? FirebaseLeaderboardService.Status
            : "Firebase sin configurar";
        if (!string.IsNullOrEmpty(leaderboardStatus))
        {
            GUILayout.Label(leaderboardStatus, paragraphStyle);
            GUILayout.Space(4f);
        }

        bool oldEnabled = GUI.enabled;
        GUI.enabled = oldEnabled && transitionState == MenuTransitionState.Idle;
        if (GUILayout.Button("ACTUALIZAR", buttonStyle, GUILayout.Height(30f)))
        {
            GlitchAudioManager.PlayMenuToggle();
            FirebaseLeaderboardService.RefreshTop(true);
        }
        GUI.enabled = oldEnabled;

        GUILayout.EndArea();
    }

    private float GetMainMenuLayout(out Rect mainPanel, out Rect rankingPanel, out bool sideBySide)
    {
        const float mainW = 570f, mainH = 450f;
        const float rankW = 430f, rankH = 340f;
        const float margin = 26f, gap = 26f, stackGap = 18f, stackRankH = 248f;
        float preferredScale = PreferredMenuScale;
        float sideWidth = mainW + gap + rankW;
        float sideScale = Mathf.Min(preferredScale, Screen.width / (sideWidth + margin * 2f), Screen.height / (mainH + margin * 2f));
        float stackHeight = mainH + stackGap + stackRankH;
        float stackScale = Mathf.Min(preferredScale, Screen.width / (mainW + margin * 2f), Screen.height / (stackHeight + margin * 2f));

        sideBySide = sideScale >= stackScale;
        float scale = sideBySide ? sideScale : stackScale;
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        if (sideBySide)
        {
            float left = (width - sideWidth) * 0.5f;
            mainPanel = new Rect(left, (height - mainH) * 0.5f, mainW, mainH);
            rankingPanel = new Rect(left + mainW + gap, (height - rankH) * 0.5f, rankW, rankH);
        }
        else
        {
            float left = (width - mainW) * 0.5f;
            mainPanel = new Rect(left, (height - stackHeight) * 0.5f, mainW, mainH);
            rankingPanel = new Rect(left, mainPanel.yMax + stackGap, mainW, stackRankH);
        }

        return scale;
    }

    // --- Opciones y datos de perfil -----------------------------------------
    private void DrawOptionsMenu()
    {
        DrawScreenFade(0.46f);
        float bob = 0f;
        Rect panel = CenterRect(640f, 540f);
        panel.y += bob;
        DrawPanel(panel, new Color(0.03f, 0.05f, 0.09f, 0.90f), new Color(0.47f, 0.56f, 0.72f, 0.55f));
        DrawPanelFx(panel, new Color(0.58f, 0.82f, 1f, 1f), 0.09f);

        if (!string.IsNullOrEmpty(optionsActionMessage) && Time.unscaledTime >= optionsActionMessageExpireAt)
        {
            optionsActionMessage = string.Empty;
        }
        if (clearProgressConfirmArmed && Time.unscaledTime >= clearProgressConfirmExpireAt)
        {
            clearProgressConfirmArmed = false;
        }

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "Opciones", panelTitleStyle);
        if (DrawAnimatedMenuButton(new Rect(area.xMax - 176f, area.y + 4f, 176f, 34f), "Accesibilidad"))
        {
            showAccessibility = true;
            return;
        }
        DrawSolidRect(new Rect(area.x, area.y + 50f, area.width, 1f), new Color(0.70f, 0.90f, 1f, 0.24f));

        Rect audio = new Rect(area.x, area.y + 66f, area.width * 0.48f, 184f);
        Rect interfaceBox = new Rect(audio.xMax + 18f, audio.y, area.width - audio.width - 18f, 184f);
        Rect display = new Rect(area.x, audio.yMax + 18f, audio.width, 184f);
        Rect actions = new Rect(interfaceBox.x, interfaceBox.yMax + 18f, interfaceBox.width, 184f);

        DrawStatsSection(audio, "Audio", new Color(0.55f, 0.95f, 1f, 1f));
        float newMaster = DrawOptionSlider(audio, 42f, "Volumen maestro", masterVolume, 0f, 1f, true);
        if (!Mathf.Approximately(newMaster, masterVolume))
        {
            masterVolume = newMaster;
            AudioListener.volume = masterVolume;
            UserSettings.SetMasterVolume(masterVolume);
        }

        float newMusic = DrawOptionSlider(audio, 90f, "Musica", musicVolume, 0f, 1f, true);
        if (!Mathf.Approximately(newMusic, musicVolume))
        {
            musicVolume = newMusic;
            UserSettings.SetMusicVolume(musicVolume);
        }

        float newSfx = DrawOptionSlider(audio, 138f, "SFX", sfxVolume, 0f, 1f, true);
        if (!Mathf.Approximately(newSfx, sfxVolume))
        {
            sfxVolume = newSfx;
            UserSettings.SetSfxVolume(sfxVolume);
        }

        DrawStatsSection(interfaceBox, "Interfaz", new Color(0.74f, 0.88f, 1f, 1f));
        float newUiScale = DrawMenuScaleSlider(interfaceBox);
        if (!Mathf.Approximately(newUiScale, uiScale))
        {
            uiScale = newUiScale;
            UserSettings.SetMenuUiScale(uiScale);
        }

        float newHudScale = DrawOptionSlider(interfaceBox, 90f, "Escala del HUD", hudScale, UserSettings.MinHudScale, UserSettings.MaxHudScale);
        if (!Mathf.Approximately(newHudScale, hudScale))
        {
            hudScale = newHudScale;
            UserSettings.SetHudScale(hudScale);
        }

        float newMotion = DrawOptionSlider(interfaceBox, 138f, "Movimiento visual", menuMotionIntensity, UserSettings.MinMenuMotion, UserSettings.MaxMenuMotion);
        if (!Mathf.Approximately(newMotion, menuMotionIntensity))
        {
            menuMotionIntensity = newMotion;
            UserSettings.SetMenuMotion(menuMotionIntensity);
        }

        DrawStatsSection(display, "Sistema", new Color(1f, 0.76f, 0.50f, 1f));
        bool newFullscreen = DrawOptionToggle(display, 42f, "Pantalla completa", fullscreen);
        if (newFullscreen != fullscreen)
        {
            fullscreen = newFullscreen;
            UserSettings.SetFullscreen(fullscreen);
            ApplyDisplaySettings();
        }

        bool newVSync = DrawOptionToggle(display, 86f, "VSync", vSyncEnabled);
        if (newVSync != vSyncEnabled)
        {
            vSyncEnabled = newVSync;
            UserSettings.SetVSync(vSyncEnabled);
            ApplyDisplaySettings();
        }

        Rect clearProgressRect = new Rect(display.x + 14f, display.y + 132f, display.width - 28f, 34f);
        string clearProgressLabel = clearProgressConfirmArmed ? "CONFIRMAR BORRADO" : "Borrar progreso";
        if (DrawAnimatedMenuButton(clearProgressRect, clearProgressLabel, danger: true))
        {
            if (!clearProgressConfirmArmed)
            {
                clearProgressConfirmArmed = true;
                clearProgressConfirmExpireAt = Time.unscaledTime + 4f;
                optionsActionMessage = "Confirma: borra progreso y nombre.";
                optionsActionMessageExpireAt = clearProgressConfirmExpireAt;
            }
            else
            {
                MetaProgressionStorage.ResetAllLocalProgress();
                clearProgressConfirmArmed = false;
                LoadSettings();
                showOptions = false;
                showPlayerNameSetup = true;
                playerNameDraft = string.Empty;
                playerNameFieldFocused = false;
                optionsActionMessage = string.Empty;
            }
        }

        DrawStatsSection(actions, "Tutoriales", new Color(0.95f, 0.58f, 1f, 1f));
        if (DrawAnimatedMenuButton(new Rect(actions.x + 14f, actions.y + 40f, actions.width - 28f, 32f), "Practicar en simulador"))
            OpenSimulator();

        bool newContextTutorial = DrawOptionToggle(actions, 84f, "Ayudas de eventos", showContextTutorial);
        if (newContextTutorial != showContextTutorial)
        {
            showContextTutorial = newContextTutorial;
            UserSettings.SetShowContextTutorial(showContextTutorial);
        }

        float buttonW = (actions.width - 34f) * 0.5f;
        Rect resetRect = new Rect(actions.x + 14f, actions.y + 132f, buttonW, 34f);
        Rect resetTutorialRect = new Rect(resetRect.xMax + 6f, resetRect.y, buttonW, 34f);
        if (DrawAnimatedMenuButton(resetRect, "Reset opciones"))
        {
            ResetOptionsToDefault();
        }
        if (DrawAnimatedMenuButton(resetTutorialRect, "Reset tutoriales"))
        {
            UserSettings.ResetTutorialProgress();
            LoadSettings();
            optionsActionMessage = "Tutoriales reiniciados.";
            optionsActionMessageExpireAt = Time.unscaledTime + 2.2f;
            GlitchAudioManager.PlayMenuConfirm();
        }

        if (string.IsNullOrEmpty(optionsActionMessage) &&
            DrawAnimatedMenuButton(new Rect(area.x, area.yMax - 42f, 164f, 34f), "Datos de juego"))
        {
            showTelemetry = true;
        }
        if (!string.IsNullOrEmpty(optionsActionMessage))
        {
            GUI.Label(new Rect(area.x, area.yMax - 38f, area.width * 0.62f, 28f), optionsActionMessage, paragraphStyle);
        }

        Rect backRect = new Rect(area.xMax - 132f, area.yMax - 42f, 132f, 34f);
        if (DrawAnimatedMenuButton(backRect, "Volver", true))
        {
            showOptions = false;
        }
    }

    private void DrawStatsMenu()
    {
        DrawScreenFade(0.46f);
        float bob = 0f;
        Rect panel = CenterRect(720f, 520f);
        panel.y += bob;
        DrawPanel(panel, new Color(0.03f, 0.05f, 0.09f, 0.92f), new Color(0.54f, 0.76f, 1f, 0.55f));
        DrawPanelFx(panel, new Color(0.50f, 0.92f, 1f, 1f), 0.10f);

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "Estadisticas", panelTitleStyle);
        DrawSolidRect(new Rect(area.x, area.y + 50f, area.width, 1f), new Color(0.70f, 0.90f, 1f, 0.24f));

        MetaProgressionStorage.CareerStats stats = MetaProgressionStorage.Stats;
        MetaProgressionStorage.RunReward last = MetaProgressionStorage.LastRunReward;
        DailyChallengeStorage.DailyChallenge daily = DailyChallengeStorage.CurrentChallenge;
        int dailyProgress = DailyChallengeStorage.CurrentProgress;
        bool dailyComplete = DailyChallengeStorage.IsCompleted;

        float footerH = 52f;
        Rect contentArea = new Rect(area.x, area.y + 66f, area.width, area.height - 122f - footerH);
        Rect left = new Rect(contentArea.x, contentArea.y, contentArea.width * 0.48f, contentArea.height);
        Rect right = new Rect(left.xMax + 18f, left.y, area.width - left.width - 18f, left.height);

        DrawStatsSection(left, "Perfil", new Color(0.45f, 0.90f, 1f, 1f));
        DrawStatLine(left, 34f, "Datos recuperados", MetaProgressionStorage.CurrentData.ToString());
        DrawStatLine(left, 64f, "Runs totales", stats.totalRuns.ToString());
        DrawStatLine(left, 94f, "Mejor puntuacion", $"{stats.bestScore} pts");
        DrawStatLine(left, 124f, "Mejor supervivencia", $"{stats.bestSurvivalTime:F1}s");
        DrawStatLine(left, 154f, "Puntos acumulados", stats.totalScore.ToString());
        DrawStatLine(left, 184f, "Tiempo acumulado", FormatDuration(stats.totalSurvivalTime));

        Rect records = new Rect(left.x, left.y + 230f, left.width, left.height - 230f);
        DrawStatsSection(records, "Records por zona", new Color(0.74f, 0.88f, 1f, 1f));
        DrawStatLine(records, 34f, "Lab", MetaProgressionStorage.GetArenaRecordLabel("Lab"));
        DrawStatLine(records, 64f, "Storage", MetaProgressionStorage.GetArenaRecordLabel("Storage"));
        DrawStatLine(records, 94f, "Rupture", MetaProgressionStorage.GetArenaRecordLabel("Rupture"));
        DrawStatLine(records, 124f, "Core", MetaProgressionStorage.GetArenaRecordLabel("Core"));
        DrawStatLine(records, 154f, "Archive", MetaProgressionStorage.GetArenaRecordLabel("Archive"));

        DrawStatsSection(right, "Operacion diaria", dailyComplete ? new Color(1f, 0.82f, 0.46f, 1f) : new Color(0.95f, 0.58f, 1f, 1f));
        Rect dailyTitleRect = new Rect(right.x + 14f, right.y + 30f, right.width - 28f, 42f);
        GUI.Label(dailyTitleRect, daily.title, BuildFittedSingleLineStyle(rankingTitleStyle, daily.title, dailyTitleRect.width, dailyTitleRect.height, 12));
        GUIStyle wrapped = new GUIStyle(paragraphStyle)
        {
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };
        GUI.Label(new Rect(right.x + 14f, right.y + 76f, right.width - 28f, 48f), daily.description, wrapped);
        DrawStatLine(right, 132f, daily.progressLabel, dailyComplete ? "COMPLETADA" : $"{dailyProgress}/{daily.target}");

        Rect bar = new Rect(right.x + 14f, right.y + 166f, right.width - 28f, 10f);
        float normalized = dailyComplete ? 1f : Mathf.Clamp01(dailyProgress / Mathf.Max(1f, daily.target));
        DrawSolidRect(bar, new Color(0.04f, 0.06f, 0.10f, 0.92f));
        Color dailyAccent = dailyComplete ? new Color(1f, 0.82f, 0.46f, 0.86f) : new Color(0.95f, 0.58f, 1f, 0.78f);
        DrawSolidRect(new Rect(bar.x, bar.y, bar.width * normalized, bar.height), dailyAccent);
        DrawStatLine(right, 186f, "Recompensa", dailyComplete ? "Cobrada" : $"+{daily.dataReward} Datos");

        Rect lastRun = new Rect(right.x, right.y + 218f, right.width, Mathf.Max(146f, right.height - 218f));
        DrawStatsSection(lastRun, "Ultima run", new Color(1f, 0.76f, 0.50f, 1f));
        string lastSummary = last.score > 0
            ? $"{last.score} pts | {last.survivalTime:F1}s | {last.performanceGrade}"
            : "Sin runs registradas";
        DrawStatLine(lastRun, 30f, "Resultado", lastSummary);
        DrawStatLine(lastRun, 58f, "Zona", last.levelLabel);
        DrawStatLine(lastRun, 86f, "Datos ganados", $"+{last.dataEarned}");
        DrawStatLine(lastRun, 114f, "Bonus contratos", $"+{last.contractBonusData}");

        Rect backRect = new Rect(area.xMax - 132f, area.yMax - 36f, 132f, 34f);
        if (DrawAnimatedMenuButton(backRect, "Volver", true))
        {
            showStats = false;
        }
    }

    private void DrawCreditsMenu()
    {
        DrawScreenFade(0.48f);
        float bob = 0f;
        Rect panel = CenterRect(760f, 540f);
        panel.y += bob;
        DrawPanel(panel, new Color(0.03f, 0.05f, 0.09f, 0.92f), new Color(0.72f, 0.62f, 1f, 0.58f));
        DrawPanelFx(panel, new Color(0.82f, 0.64f, 1f, 1f), 0.10f);

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "Creditos", panelTitleStyle);
        DrawSolidRect(new Rect(area.x, area.y + 50f, area.width, 1f), new Color(0.86f, 0.72f, 1f, 0.28f));

        Rect listRect = new Rect(area.x, area.y + 66f, area.width, area.height - 124f);
        DrawSolidRect(listRect, new Color(0.02f, 0.035f, 0.07f, 0.66f));
        DrawSolidRect(new Rect(listRect.x, listRect.y, listRect.width, 2f), new Color(0.86f, 0.72f, 1f, 0.36f));

        GUILayout.BeginArea(new Rect(listRect.x + 12f, listRect.y + 10f, listRect.width - 24f, listRect.height - 20f));
        creditsScroll = GUILayout.BeginScrollView(creditsScroll, false, true);
        DrawCreditSection("Herramientas", GlitchUiPalette.Information);
        DrawCreditSection("Tipografia", GlitchUiPalette.Information);
        DrawCreditSection("Musica", GlitchUiPalette.Information);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        Rect backRect = new Rect(area.xMax - 132f, area.yMax - 36f, 132f, 34f);
        if (DrawAnimatedMenuButton(backRect, "Volver", true))
        {
            showCredits = false;
        }
    }

    private void DrawCreditSection(string section, Color accent)
    {
        int count = CountCreditLinks(section);
        if (count <= 0)
        {
            return;
        }

        Rect header = GUILayoutUtility.GetRect(1f, 28f, GUILayout.ExpandWidth(true));
        DrawSolidRect(new Rect(header.x, header.y + 7f, header.width, 2f), new Color(accent.r, accent.g, accent.b, 0.42f));
        GUI.Label(new Rect(header.x + 8f, header.y, header.width - 16f, header.height), section, rankingScoreStyle);

        for (int i = 0; i < creditLinks.Length; i++)
        {
            CreditLink link = creditLinks[i];
            if (link == null || link.section != section)
            {
                continue;
            }

            DrawCreditEntry(link, accent);
        }

        GUILayout.Space(8f);
    }

    private void DrawCreditEntry(CreditLink link, Color accent)
    {
        Rect row = GUILayoutUtility.GetRect(1f, 46f, GUILayout.ExpandWidth(true));
        bool hasUrl = !string.IsNullOrWhiteSpace(link.url);
        Rect linkRect = new Rect(row.x + 12f, row.y + 5f, row.width - 24f, row.height - 10f);
        bool hovered = hasUrl && linkRect.Contains(Event.current.mousePosition);
        Color fill = hovered ? new Color(0.10f, 0.16f, 0.25f, 0.92f) : new Color(0.05f, 0.08f, 0.14f, 0.82f);
        DrawSolidRect(row, fill);
        DrawSolidRect(new Rect(row.x, row.y, 3f, row.height), new Color(accent.r, accent.g, accent.b, hovered ? 0.76f : 0.42f));

        bool oldEnabled = GUI.enabled;
        GUI.enabled = hasUrl && transitionState == MenuTransitionState.Idle;
        GUIStyle linkStyle = new GUIStyle(creditLinkStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 16
        };
        linkStyle.normal.textColor = hovered ? Color.white : accent;
        if (GUI.Button(linkRect, link.title, linkStyle))
        {
            GlitchAudioManager.PlayMenuConfirm();
            Application.OpenURL(link.url);
        }
        GUI.enabled = oldEnabled;

        if (hovered)
        {
            float underlineWidth = Mathf.Min(linkRect.width, linkStyle.CalcSize(new GUIContent(link.title)).x);
            DrawSolidRect(new Rect(linkRect.x, linkRect.yMax - 5f, underlineWidth, 1f), new Color(accent.r, accent.g, accent.b, 0.86f));
        }
    }

    private int CountCreditLinks(string section)
    {
        if (creditLinks == null)
        {
            return 0;
        }

        int count = 0;
        for (int i = 0; i < creditLinks.Length; i++)
        {
            if (creditLinks[i] != null && creditLinks[i].section == section)
            {
                count++;
            }
        }

        return count;
    }

    private void DrawStatsSection(Rect rect, string title, Color accent)
    {
        GlitchUiSkin.Panel(rect, GlitchUiSkin.Raised, accent, false);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 24f, 24f), title, rankingRowStyle);
    }

    private void DrawStatLine(Rect container, float yOffset, string label, string value)
    {
        Rect row = new Rect(container.x + 14f, container.y + yOffset, container.width - 28f, 26f);
        DrawSolidRect(row, new Color(1f, 1f, 1f, 0.025f));
        Rect labelRect = new Rect(row.x + 6f, row.y, row.width * 0.58f, row.height);
        Rect valueRect = new Rect(row.x + row.width * 0.60f, row.y, row.width * 0.38f, row.height);
        GUI.Label(labelRect, label, BuildFittedSingleLineStyle(paragraphStyle, label, labelRect.width, labelRect.height, 10));
        GUI.Label(valueRect, value, BuildFittedSingleLineStyle(rankingScoreStyle, value, valueRect.width, valueRect.height, 10));
    }

    private float DrawMenuScaleSlider(Rect container)
    {
        const float min = UserSettings.MinMenuUiScale, max = UserSettings.MaxMenuUiScale;
        Rect label = new Rect(container.x + 14f, container.y + 42f, container.width - 28f, 22f);
        Rect hit = new Rect(label.x, label.yMax + 4f, label.width, 18f);
        Rect track = new Rect(hit.x + 6f, hit.center.y - 2f, hit.width - 12f, 4f);
        Event current = Event.current;
        int id = GUIUtility.GetControlID(0x481A9, FocusType.Keyboard);
        EventType action = current.GetTypeForControl(id);
        float value = uiScale;

        if (GUI.enabled && action == EventType.MouseDown && current.button == 0 && hit.Contains(current.mousePosition))
        {
            // The panel resizes while dragging. Keep this gesture mapped to the original screen-space track.
            menuScaleDragRange = new Vector2(GUIUtility.GUIToScreenPoint(track.min).x, GUIUtility.GUIToScreenPoint(track.max).x);
            GUIUtility.hotControl = id;
            GUIUtility.keyboardControl = id;
            value = Mathf.Lerp(min, max, Mathf.InverseLerp(menuScaleDragRange.x, menuScaleDragRange.y, GUIUtility.GUIToScreenPoint(current.mousePosition).x));
            current.Use();
        }
        else if ((action == EventType.MouseDrag || (action == EventType.MouseUp && current.button == 0)) && GUIUtility.hotControl == id)
        {
            value = Mathf.Lerp(min, max, Mathf.InverseLerp(menuScaleDragRange.x, menuScaleDragRange.y, GUIUtility.GUIToScreenPoint(current.mousePosition).x));
            if (action == EventType.MouseUp) GUIUtility.hotControl = 0;
            current.Use();
        }
        else if (GUI.enabled && action == EventType.KeyDown && GUIUtility.keyboardControl == id &&
                 (current.keyCode == KeyCode.LeftArrow || current.keyCode == KeyCode.RightArrow))
        {
            value = Mathf.Clamp(value + (current.keyCode == KeyCode.RightArrow ? .05f : -.05f), min, max);
            current.Use();
        }

        GUI.Label(new Rect(label.x, label.y, label.width - 60f, label.height), "Escala de los menús", paragraphStyle);
        GUI.Label(new Rect(label.xMax - 58f, label.y, 58f, label.height), $"{Mathf.RoundToInt(value * 100f)}%", rankingScoreStyle);
        if (current.type == EventType.Repaint)
        {
            float filled = track.width * Mathf.InverseLerp(min, max, value);
            Color accent = GlitchUiPalette.Information;
            DrawSolidRect(track, GlitchUiSkin.Border);
            DrawSolidRect(new Rect(track.x, track.y, filled, track.height), GlitchUiPalette.WithAlpha(accent, .65f));
            DrawSolidRect(new Rect(track.x + filled - 5f, hit.center.y - 6f, 10f, 12f), GUIUtility.keyboardControl == id ? Color.white : accent);
        }
        return value;
    }

    private float DrawOptionSlider(
        Rect container,
        float yOffset,
        string label,
        float value,
        float min,
        float max,
        bool showPercentage = false)
    {
        Rect labelRect = new Rect(container.x + 14f, container.y + yOffset, container.width - 28f, 22f);
        Rect sliderRect = new Rect(container.x + 14f, labelRect.yMax + 4f, container.width - 28f, 18f);
        Rect valueRect = new Rect(labelRect.x + labelRect.width - 58f, labelRect.y, 58f, labelRect.height);
        GUI.Label(new Rect(labelRect.x, labelRect.y, labelRect.width - 66f, labelRect.height), label, paragraphStyle);
        string valueLabel = showPercentage
            ? $"{Mathf.RoundToInt(Mathf.InverseLerp(min, max, value) * 100f)}%"
            : value.ToString("0.00");
        GUI.Label(valueRect, valueLabel, rankingScoreStyle);
        return GUI.HorizontalSlider(sliderRect, value, min, max);
    }

    private bool DrawOptionToggle(Rect container, float yOffset, string label, bool value)
    {
        Rect row = new Rect(container.x + 14f, container.y + yOffset, container.width - 28f, 34f);
        bool hovered = row.Contains(Event.current.mousePosition);
        Color fill = value
            ? new Color(0.10f, 0.20f, 0.26f, 0.88f)
            : new Color(0.05f, 0.07f, 0.12f, 0.78f);
        if (hovered)
        {
            fill = Color.Lerp(fill, new Color(0.16f, 0.24f, 0.34f, 0.92f), 0.55f);
        }

        DrawSolidRect(row, fill);
        DrawSolidRect(new Rect(row.x, row.y, row.width, 2f), value ? new Color(0.50f, 1f, 0.74f, 0.56f) : new Color(0.48f, 0.72f, 1f, 0.28f));
        GUI.Label(new Rect(row.x + 10f, row.y, row.width - 76f, row.height), label, paragraphStyle);
        GUI.Label(new Rect(row.xMax - 68f, row.y, 58f, row.height), value ? "ON" : "OFF", rankingScoreStyle);
        if (GUI.Button(row, GUIContent.none, GUIStyle.none))
        {
            GlitchAudioManager.PlayMenuToggle();
            return !value;
        }

        return value;
    }

    // --- Progresión, skins y logros -----------------------------------------
    // Las tres secciones comparten layout para que el jugador aprenda una sola forma de navegar y comprar.
    private void DrawUnlocksMenu()
    {
        DrawScreenFade(0.46f);
        float bob = 0f;
        Rect panel = CenterRect(700f, 520f);
        panel.y += bob;
        DrawPanel(panel, new Color(0.03f, 0.05f, 0.09f, 0.92f), new Color(0.52f, 0.78f, 1f, 0.55f));
        DrawPanelFx(panel, new Color(0.48f, 0.94f, 1f, 1f), 0.10f);

        if (!string.IsNullOrEmpty(unlockActionMessage) && Time.unscaledTime >= unlockActionMessageExpireAt)
        {
            unlockActionMessage = string.Empty;
        }

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        MetaProgressionStorage.RunReward last = MetaProgressionStorage.LastRunReward;
        bool showingAchievements = selectedUnlockSection == AchievementStorage.SectionAchievements;
        List<MetaProgressionStorage.UnlockDefinition> unlocks = showingAchievements
            ? null
            : GetUnlocksForSection(selectedUnlockSection);
        IReadOnlyList<AchievementStorage.AchievementDefinition> achievements = AchievementStorage.Definitions;
        if (!showingAchievements && (unlocks == null || unlocks.Count == 0))
        {
            return;
        }

        if (showingAchievements)
        {
            selectedAchievementIndex = Mathf.Clamp(selectedAchievementIndex, 0, Mathf.Max(0, achievements.Count - 1));
        }
        else
        {
            selectedUnlockIndex = Mathf.Clamp(selectedUnlockIndex, 0, unlocks.Count - 1);
        }

        GUI.Label(new Rect(area.x, area.y, area.width, 42f), "Desbloqueos", panelTitleStyle);
        DrawSolidRect(new Rect(area.x, area.y + 50f, area.width, 1f), new Color(0.70f, 0.90f, 1f, 0.24f));

        Rect dataRect = new Rect(area.x, area.y + 62f, area.width * 0.44f, 40f);
        DrawSolidRect(dataRect, new Color(0.05f, 0.09f, 0.14f, 0.82f));
        GUI.Label(new Rect(dataRect.x + 10f, dataRect.y + 2f, dataRect.width - 20f, 18f), "DATOS RECUPERADOS", rankingRowStyle);
        GUI.Label(new Rect(dataRect.x + 10f, dataRect.y + 18f, dataRect.width - 20f, 22f), MetaProgressionStorage.CurrentData.ToString(), rankingScoreStyle);

        Rect lastRunRect = new Rect(area.x + dataRect.width + 12f, area.y + 62f, area.width - dataRect.width - 12f, 40f);
        string lastRun = last.dataEarned > 0
            ? $"+{last.dataEarned} datos | {last.score} pts | {last.survivalTime:F1}s"
            : "Completa una run para recuperar datos.";
        DrawSolidRect(lastRunRect, new Color(0.05f, 0.07f, 0.12f, 0.72f));
        GUI.Label(new Rect(lastRunRect.x + 10f, lastRunRect.y + 2f, lastRunRect.width - 20f, 18f), "ULTIMA RUN", rankingRowStyle);
        GUI.Label(new Rect(lastRunRect.x + 10f, lastRunRect.y + 20f, lastRunRect.width - 20f, 18f), lastRun, paragraphStyle);

        Rect tabsRect = new Rect(area.x, area.y + 114f, area.width, 34f);
        DrawUnlockSectionTabs(tabsRect);

        Rect listRect = new Rect(area.x, area.y + 158f, area.width * 0.43f, area.height - 214f);
        Rect detailRect = new Rect(listRect.xMax + 14f, listRect.y, area.width - listRect.width - 14f, listRect.height);
        if (showingAchievements)
        {
            DrawAchievementList(listRect, achievements);
            DrawAchievementDetails(detailRect, achievements[selectedAchievementIndex]);
        }
        else
        {
            DrawUnlockList(listRect, unlocks);
            DrawUnlockDetails(detailRect, unlocks[selectedUnlockIndex]);
        }

        if (!string.IsNullOrEmpty(unlockActionMessage))
        {
            GUI.Label(new Rect(area.x, area.yMax - 42f, area.width * 0.62f, 32f), unlockActionMessage, paragraphStyle);
        }

        Rect backRect = new Rect(area.xMax - 132f, area.yMax - 42f, 132f, 34f);
        if (DrawAnimatedMenuButton(backRect, "Volver", true))
        {
            showUnlocks = false;
        }
    }

    // --- Herramientas internas ----------------------------------------------
    // Este panel queda oculto en el flujo normal y permite preparar casos concretos sin jugar una run completa.
    private void DrawDeveloperMenu()
    {
        DrawScreenFade(0.52f);
        Rect panel = CenterRect(720f, 620f);
        DrawPanel(panel, new Color(0.04f, 0.035f, 0.06f, 0.94f), new Color(1f, 0.58f, 0.78f, 0.62f));
        DrawPanelFx(panel, new Color(1f, 0.48f, 0.86f, 1f), 0.13f);

        Rect area = new Rect(panel.x + 18f, panel.y + 16f, panel.width - 36f, panel.height - 28f);
        GUILayout.BeginArea(area);
        GUILayout.Label("Modo Desarrollador", panelTitleStyle);
        GUILayout.Space(4f);
        GUILayout.Label("Panel oculto de testing | Ctrl + Shift + D", paragraphStyle);
        GUILayout.Label(DeveloperModeStorage.GetDebugSummary(), rankingRowStyle);
        GUILayout.Space(8f);

        if (!string.IsNullOrEmpty(developerActionMessage) && Time.unscaledTime >= developerActionMessageExpireAt)
        {
            developerActionMessage = string.Empty;
        }

        developerScroll = GUILayout.BeginScrollView(developerScroll, false, true);

        GUILayout.Label("Progresion", rankingScoreStyle);
        GUILayout.Label($"Datos Recuperados: {MetaProgressionStorage.CurrentData}", rankingScoreStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("+25 Datos", buttonStyle, GUILayout.Height(34f)))
        {
            MetaProgressionStorage.AddData(25);
            GlitchAudioManager.PlayUpgradeSelect();
        }
        if (GUILayout.Button("+100 Datos", buttonStyle, GUILayout.Height(34f)))
        {
            MetaProgressionStorage.AddData(100);
            GlitchAudioManager.PlayUpgradeSelect();
        }
        if (GUILayout.Button("-25 Datos", buttonStyle, GUILayout.Height(34f)))
        {
            MetaProgressionStorage.AddData(-25);
            GlitchAudioManager.PlayMenuToggle();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Desbloquear todo", buttonStyle, GUILayout.Height(34f)))
        {
            MetaProgressionStorage.UnlockAll();
            GlitchAudioManager.PlayUpgradeSelect();
        }
        if (GUILayout.Button("Reset progresion", buttonStyle, GUILayout.Height(34f)))
        {
            MetaProgressionStorage.ResetProgress();
            AchievementStorage.ResetAchievements();
            GlitchAudioManager.PlayMenuBack();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Completar logros", buttonStyle, GUILayout.Height(34f)))
        {
            AchievementStorage.UnlockAll();
            GlitchAudioManager.PlayUpgradeSelect();
        }
        if (GUILayout.Button("Reset logros", buttonStyle, GUILayout.Height(34f)))
        {
            AchievementStorage.ResetAchievements();
            GlitchAudioManager.PlayMenuBack();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label($"Operacion diaria: {DailyChallengeStorage.CurrentSummary}", paragraphStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Completar diaria", buttonStyle, GUILayout.Height(34f)))
        {
            DailyChallengeStorage.DailyChallenge challenge;
            DailyChallengeStorage.CompleteCurrentChallenge(out challenge);
            GlitchAudioManager.PlayUpgradeSelect();
        }
        if (GUILayout.Button("Reset diaria", buttonStyle, GUILayout.Height(34f)))
        {
            DailyChallengeStorage.ResetCurrentChallenge();
            GlitchAudioManager.PlayMenuBack();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(14f);
        GUILayout.Label("Run debug", rankingScoreStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(DeveloperModeStorage.ForceBossLevelTwo ? "Jefe Nivel 2: ON" : "Jefe Nivel 2: OFF", buttonStyle, GUILayout.Height(36f)))
        {
            DeveloperModeStorage.ForceBossLevelTwo = !DeveloperModeStorage.ForceBossLevelTwo;
            developerActionMessage = DeveloperModeStorage.ForceBossLevelTwo ? "El jefe entrara en Nivel 2 al iniciar." : "Nivel 2 vuelve a curva normal.";
            developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button(DeveloperModeStorage.ForceBossLevelThree ? "Jefe Nivel 3: ON" : "Jefe Nivel 3: OFF", buttonStyle, GUILayout.Height(36f)))
        {
            DeveloperModeStorage.ForceBossLevelThree = !DeveloperModeStorage.ForceBossLevelThree;
            developerActionMessage = DeveloperModeStorage.ForceBossLevelThree ? "El jefe iniciara con estados de Nivel 3." : "Nivel 3 vuelve a curva normal.";
            developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
            GlitchAudioManager.PlayMenuToggle();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(DeveloperModeStorage.SkipCountdown ? "Sin cuenta: ON" : "Sin cuenta: OFF", buttonStyle, GUILayout.Height(36f)))
        {
            DeveloperModeStorage.SkipCountdown = !DeveloperModeStorage.SkipCountdown;
            developerActionMessage = DeveloperModeStorage.SkipCountdown ? "La run empieza instantaneamente." : "Cuenta regresiva restaurada.";
            developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
            GlitchAudioManager.PlayMenuToggle();
        }

        if (GUILayout.Button(DeveloperModeStorage.FastRunLoops ? "Loops rapidos: ON" : "Loops rapidos: OFF", buttonStyle, GUILayout.Height(36f)))
        {
            DeveloperModeStorage.FastRunLoops = !DeveloperModeStorage.FastRunLoops;
            developerActionMessage = DeveloperModeStorage.FastRunLoops ? "Mejoras, contratos y eventos apareceran antes." : "Ritmo normal restaurado.";
            developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button("Reset flags run", buttonStyle, GUILayout.Height(36f)))
        {
            DeveloperModeStorage.ClearRunDebugOptions();
            developerActionMessage = "Flags de run limpiadas.";
            developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
            GlitchAudioManager.PlayMenuBack();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        GUILayout.Label($"Tiempo inicial: {DeveloperModeStorage.GetStartTimeLabel()}", paragraphStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("0s", buttonStyle, GUILayout.Height(34f)))
        {
            SetDeveloperStartTime(0f);
        }
        if (GUILayout.Button("60s", buttonStyle, GUILayout.Height(34f)))
        {
            SetDeveloperStartTime(60f);
        }
        if (GUILayout.Button("Nivel 2", buttonStyle, GUILayout.Height(34f)))
        {
            SetDeveloperStartTime(151f);
        }
        if (GUILayout.Button("5m", buttonStyle, GUILayout.Height(34f)))
        {
            SetDeveloperStartTime(300f);
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(14f);
        GUILayout.Label("Arena", rankingScoreStyle);
        GUILayout.Label($"Arena override: {DeveloperModeStorage.GetArenaOverrideLabel()}", rankingScoreStyle);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Lab", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.SetArenaOverride(ProceduralArenaGenerator.ArenaTheme.ContainmentLab);
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button("Storage", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.SetArenaOverride(ProceduralArenaGenerator.ArenaTheme.StorageBay);
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button("Rupture", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.SetArenaOverride(ProceduralArenaGenerator.ArenaTheme.RuptureZone);
            GlitchAudioManager.PlayMenuToggle();
        }
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Core", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.SetArenaOverride(ProceduralArenaGenerator.ArenaTheme.DataCore);
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button("Archive", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.SetArenaOverride(ProceduralArenaGenerator.ArenaTheme.NullArchive);
            GlitchAudioManager.PlayMenuToggle();
        }
        if (GUILayout.Button("Random", buttonStyle, GUILayout.Height(34f)))
        {
            DeveloperModeStorage.ClearArenaOverride();
            GlitchAudioManager.PlayMenuToggle();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"Ejecutar mapa: {DeveloperModeStorage.GetArenaOverrideLabel()}", buttonStyle, GUILayout.Height(42f)))
        {
            StartGameplay();
        }
        if (GUILayout.Button("Ejecutar Nivel 2", buttonStyle, GUILayout.Height(42f)))
        {
            DeveloperModeStorage.ForceBossLevelTwo = true;
            DeveloperModeStorage.StartTimeSeconds = Mathf.Max(DeveloperModeStorage.StartTimeSeconds, 151f);
            DeveloperModeStorage.SkipCountdown = true;
            StartGameplay();
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(6f);
        if (GUILayout.Button("Ejecutar Nivel 3", buttonStyle, GUILayout.Height(42f)))
        {
            DeveloperModeStorage.ForceBossLevelTwo = true;
            DeveloperModeStorage.ForceBossLevelThree = true;
            DeveloperModeStorage.StartTimeSeconds = Mathf.Max(DeveloperModeStorage.StartTimeSeconds, 301f);
            DeveloperModeStorage.SkipCountdown = true;
            StartGameplay();
        }
        GUILayout.Label("Nivel 3: F9 recorre estados exclusivos y F10 ataques con Topology Fold.", paragraphStyle);

        if (!string.IsNullOrEmpty(developerActionMessage))
        {
            GUILayout.Space(6f);
            GUILayout.Label(developerActionMessage, paragraphStyle);
        }

        GUILayout.EndScrollView();

        GUILayout.FlexibleSpace();
        if (DrawMenuButton("Cerrar", 38f, true))
        {
            showDeveloperMenu = false;
        }

        GUILayout.EndArea();
    }

    private void SetDeveloperStartTime(float seconds)
    {
        DeveloperModeStorage.StartTimeSeconds = seconds;
        developerActionMessage = $"Tiempo inicial configurado: {DeveloperModeStorage.GetStartTimeLabel()}.";
        developerActionMessageExpireAt = Time.unscaledTime + 2.4f;
        GlitchAudioManager.PlayMenuToggle();
    }

    private void DrawUnlockList(Rect listRect, IReadOnlyList<MetaProgressionStorage.UnlockDefinition> unlocks)
    {
        DrawSolidRect(listRect, new Color(0.02f, 0.035f, 0.07f, 0.62f));
        DrawSolidRect(new Rect(listRect.x, listRect.y, listRect.width, 2f), new Color(0.48f, 0.86f, 1f, 0.35f));

        float rowGap = 7f;
        float rowHeight = 54f;
        float contentHeight = rowGap + unlocks.Count * (rowHeight + rowGap);
        Rect viewRect = new Rect(listRect.x, listRect.y + 4f, listRect.width, listRect.height - 8f);
        Rect contentRect = new Rect(0f, 0f, listRect.width - 18f, Mathf.Max(viewRect.height, contentHeight));
        unlockScroll = GUI.BeginScrollView(viewRect, unlockScroll, contentRect, false, true);
        float y = rowGap;
        for (int i = 0; i < unlocks.Count; i++)
        {
            Rect row = new Rect(8f, y, contentRect.width - 16f, rowHeight);
            DrawUnlockSelectableRow(row, unlocks[i], i);
            y += rowHeight + rowGap;
        }

        GUI.EndScrollView();
    }

    private List<MetaProgressionStorage.UnlockDefinition> GetUnlocksForSection(string section)
    {
        List<MetaProgressionStorage.UnlockDefinition> result = new List<MetaProgressionStorage.UnlockDefinition>();
        IReadOnlyList<MetaProgressionStorage.UnlockDefinition> all = MetaProgressionStorage.UnlockDefinitions;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].section == section)
            {
                result.Add(all[i]);
            }
        }

        return result;
    }

    private void DrawUnlockSectionTabs(Rect tabsRect)
    {
        float gap = 10f;
        float tabW = (tabsRect.width - gap * 2f) / 3f;
        DrawUnlockSectionTab(new Rect(tabsRect.x, tabsRect.y, tabW, tabsRect.height), MetaProgressionStorage.SectionRunUpgrades, "Mejoras");
        DrawUnlockSectionTab(new Rect(tabsRect.x + tabW + gap, tabsRect.y, tabW, tabsRect.height), MetaProgressionStorage.SectionSkins, "Skins");
        DrawUnlockSectionTab(new Rect(tabsRect.x + (tabW + gap) * 2f, tabsRect.y, tabW, tabsRect.height), AchievementStorage.SectionAchievements, "Logros");
    }

    private void DrawUnlockSectionTab(Rect rect, string section, string label)
    {
        bool selected = selectedUnlockSection == section;
        bool hovered = rect.Contains(Event.current.mousePosition);
        Color fill = selected
            ? new Color(0.12f, 0.24f, 0.34f, 0.92f)
            : new Color(0.05f, 0.08f, 0.13f, 0.72f);
        if (hovered && !selected)
        {
            fill = Color.Lerp(fill, new Color(0.10f, 0.18f, 0.26f, 0.88f), 0.6f);
        }

        DrawSolidRect(rect, fill);
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, 2f), new Color(0.48f, 0.86f, 1f, selected ? 0.82f : 0.32f));
        GUI.Label(rect, label, buttonStyle);

        if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
        {
            GlitchAudioManager.PlayMenuToggle();
            selectedUnlockSection = section;
            selectedUnlockIndex = 0;
            selectedAchievementIndex = 0;
            unlockScroll = Vector2.zero;
            achievementScroll = Vector2.zero;
        }
    }

    private void DrawAchievementList(Rect listRect, IReadOnlyList<AchievementStorage.AchievementDefinition> achievements)
    {
        DrawSolidRect(listRect, new Color(0.02f, 0.035f, 0.07f, 0.62f));
        DrawSolidRect(new Rect(listRect.x, listRect.y, listRect.width, 2f), new Color(0.95f, 0.64f, 1f, 0.38f));

        float rowGap = 7f;
        float rowHeight = 50f;
        float contentHeight = rowGap + achievements.Count * (rowHeight + rowGap);
        Rect viewRect = new Rect(listRect.x, listRect.y + 4f, listRect.width, listRect.height - 8f);
        Rect contentRect = new Rect(0f, 0f, listRect.width - 18f, Mathf.Max(viewRect.height, contentHeight));
        achievementScroll = GUI.BeginScrollView(viewRect, achievementScroll, contentRect, false, true);
        float y = rowGap;
        for (int i = 0; i < achievements.Count; i++)
        {
            Rect row = new Rect(8f, y, contentRect.width - 16f, rowHeight);
            DrawAchievementSelectableRow(row, achievements[i], i);
            y += rowHeight + rowGap;
        }

        GUI.EndScrollView();
    }

    private void DrawAchievementSelectableRow(Rect row, AchievementStorage.AchievementDefinition achievement, int index)
    {
        bool unlocked = AchievementStorage.IsUnlocked(achievement.id);
        bool selected = index == selectedAchievementIndex;
        bool hovered = row.Contains(Event.current.mousePosition);
        TrackButtonHover($"achievement_row_{index}", hovered);

        Color fill = unlocked
            ? new Color(0.13f, 0.18f, 0.12f, 0.82f)
            : new Color(0.05f, 0.07f, 0.12f, 0.78f);
        if (selected || hovered)
        {
            fill = Color.Lerp(fill, new Color(0.18f, 0.16f, 0.28f, 0.92f), selected ? 0.85f : 0.45f);
        }

        DrawSolidRect(row, fill);
        DrawSolidRect(new Rect(row.x, row.y, row.width, 2f), unlocked
            ? GlitchUiPalette.WithAlpha(GlitchUiPalette.Success, 0.60f)
            : GlitchUiPalette.WithAlpha(GlitchUiPalette.Neutral, 0.38f));
        if (selected)
        {
            DrawSolidRect(new Rect(row.x, row.y, 4f, row.height), GlitchUiPalette.WithAlpha(GlitchUiPalette.Information, 0.82f));
        }

        int progress = AchievementStorage.GetProgress(achievement, 0f);
        string state = unlocked ? "COMPLETADO" : $"{progress}/{achievement.target}";
        GUI.Label(new Rect(row.x + 10f, row.y + 4f, row.width - 20f, 22f), achievement.title, rankingRowStyle);
        GUI.Label(new Rect(row.x + 10f, row.y + row.height - 23f, row.width - 20f, 19f), state, unlocked ? rankingScoreStyle : paragraphStyle);

        if (GUI.Button(row, GUIContent.none, GUIStyle.none))
        {
            GlitchAudioManager.PlayMenuToggle();
            selectedAchievementIndex = index;
        }
    }

    private void DrawAchievementDetails(Rect detailRect, AchievementStorage.AchievementDefinition achievement)
    {
        bool unlocked = AchievementStorage.IsUnlocked(achievement.id);
        int progress = AchievementStorage.GetProgress(achievement, 0f);
        float normalized = unlocked ? 1f : Mathf.Clamp01(progress / Mathf.Max(1f, achievement.target));
        Color accent = unlocked ? GlitchUiPalette.Success : GlitchUiPalette.Neutral;

        DrawSolidRect(detailRect, new Color(0.025f, 0.045f, 0.085f, 0.76f));
        DrawSolidRect(new Rect(detailRect.x, detailRect.y, detailRect.width, 2f), new Color(accent.r, accent.g, accent.b, 0.55f));
        DrawSolidRect(new Rect(detailRect.x, detailRect.yMax - 2f, detailRect.width, 2f), new Color(accent.r, accent.g, accent.b, 0.30f));

        Rect icon = new Rect(detailRect.x + 18f, detailRect.y + 18f, 62f, 62f);
        DrawSolidRect(icon, new Color(accent.r, accent.g, accent.b, unlocked ? 0.25f : 0.14f));
        DrawSolidRect(new Rect(icon.x, icon.y, icon.width, 2f), new Color(accent.r, accent.g, accent.b, 0.68f));
        GUI.Label(icon, unlocked ? "OK" : "?", rankingScoreStyle);

        Rect titleRect = new Rect(icon.xMax + 14f, detailRect.y + 12f, detailRect.width - 112f, 42f);
        GUI.Label(titleRect, achievement.title, BuildFittedSingleLineStyle(rankingTitleStyle, achievement.title, titleRect.width, titleRect.height, 13));
        GUI.Label(new Rect(icon.xMax + 14f, detailRect.y + 54f, detailRect.width - 112f, 24f), unlocked ? "COMPLETADO" : $"+{achievement.dataReward} DATOS", rankingScoreStyle);

        GUIStyle detailParagraph = new GUIStyle(paragraphStyle)
        {
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };

        Rect desc = new Rect(detailRect.x + 18f, detailRect.y + 100f, detailRect.width - 36f, 58f);
        GUI.Label(desc, achievement.description, detailParagraph);

        Rect progressLabel = new Rect(detailRect.x + 18f, desc.yMax + 14f, detailRect.width - 36f, 22f);
        GUI.Label(progressLabel, $"{achievement.progressLabel}: {progress}/{achievement.target}", paragraphStyle);

        Rect bar = new Rect(detailRect.x + 18f, progressLabel.yMax + 6f, detailRect.width - 36f, 10f);
        DrawSolidRect(bar, new Color(0.04f, 0.06f, 0.10f, 0.92f));
        DrawSolidRect(new Rect(bar.x, bar.y, bar.width * normalized, bar.height), new Color(accent.r, accent.g, accent.b, 0.78f));

        float noteY = bar.yMax + 18f;
        float noteHeight = Mathf.Clamp(detailRect.yMax - noteY - 16f, 0f, 54f);
        Rect noteRect = new Rect(detailRect.x + 18f, noteY, detailRect.width - 36f, noteHeight);
        Color noteFill = unlocked
            ? new Color(0.20f, 0.15f, 0.08f, 0.78f)
            : new Color(accent.r, accent.g, accent.b, 0.10f);
        string note = unlocked
            ? $"Recompensa cobrada: +{achievement.dataReward} Datos."
            : "Completa este objetivo para cobrar Datos y avanzar tu progreso.";
        GUIStyle noteStyle = new GUIStyle(detailParagraph);
        noteStyle.normal.textColor = unlocked
            ? GlitchUiPalette.WithAlpha(GlitchUiPalette.Success, 0.98f)
            : GlitchUiPalette.WithAlpha(GlitchUiPalette.Neutral, 0.94f);
        if (noteHeight >= 22f)
        {
            DrawSolidRect(noteRect, noteFill);
            DrawSolidRect(new Rect(noteRect.x, noteRect.y, noteRect.width, 2f), new Color(accent.r, accent.g, accent.b, unlocked ? 0.46f : 0.22f));
            GUI.Label(new Rect(noteRect.x + 10f, noteRect.y + 6f, noteRect.width - 20f, noteRect.height - 12f), note, noteStyle);
        }
    }

    private void DrawUnlockSelectableRow(Rect row, MetaProgressionStorage.UnlockDefinition unlock, int index)
    {
        bool unlocked = MetaProgressionStorage.IsUnlocked(unlock.id);
        bool selected = index == selectedUnlockIndex;
        bool hovered = row.Contains(Event.current.mousePosition);
        TrackButtonHover($"unlock_row_{index}", hovered);

        Color fill = unlocked
            ? new Color(0.08f, 0.18f, 0.15f, 0.82f)
            : new Color(0.05f, 0.07f, 0.12f, 0.78f);
        if (selected || hovered)
        {
            fill = Color.Lerp(fill, new Color(0.12f, 0.20f, 0.30f, 0.92f), selected ? 0.85f : 0.45f);
        }

        DrawSolidRect(row, fill);
        DrawSolidRect(new Rect(row.x, row.y, row.width, 2f), unlocked
            ? GlitchUiPalette.WithAlpha(GlitchUiPalette.Success, 0.52f)
            : GlitchUiPalette.WithAlpha(GlitchUiPalette.Neutral, 0.38f));
        if (selected)
        {
            DrawSolidRect(new Rect(row.x, row.y, 4f, row.height), GlitchUiPalette.WithAlpha(GlitchUiPalette.Information, 0.82f));
        }

        float textX = row.x + (unlock.skin ? 44f : 10f);
        if (unlock.skin)
        {
            Rect swatch = new Rect(row.x + 10f, row.y + 10f, 24f, row.height - 20f);
            DrawSkinPreview(swatch, unlock);
        }

        GUI.Label(new Rect(textX, row.y + 4f, row.xMax - textX - 10f, 22f), unlock.title, rankingRowStyle);

        string state = GetUnlockStateLabel(unlock, unlocked);
        GUI.Label(new Rect(textX, row.y + row.height - 24f, row.xMax - textX - 10f, 20f), state, unlocked ? rankingScoreStyle : paragraphStyle);

        if (GUI.Button(row, GUIContent.none, GUIStyle.none))
        {
            GlitchAudioManager.PlayMenuToggle();
            selectedUnlockIndex = index;
        }
    }

    private void DrawUnlockDetails(Rect detailRect, MetaProgressionStorage.UnlockDefinition unlock)
    {
        bool unlocked = MetaProgressionStorage.IsUnlocked(unlock.id);
        bool selectedSkin = unlock.skin && MetaProgressionStorage.IsSelectedSkin(unlock.id);
        bool canBuy = !unlocked && MetaProgressionStorage.CurrentData >= unlock.cost;
        bool canSelect = unlock.skin && unlocked && !selectedSkin;
        Color accent = unlocked ? new Color(0.50f, 1f, 0.74f, 1f) : new Color(0.48f, 0.86f, 1f, 1f);

        DrawSolidRect(detailRect, new Color(0.025f, 0.045f, 0.085f, 0.76f));
        DrawSolidRect(new Rect(detailRect.x, detailRect.y, detailRect.width, 2f), new Color(accent.r, accent.g, accent.b, 0.55f));
        DrawSolidRect(new Rect(detailRect.x, detailRect.yMax - 2f, detailRect.width, 2f), new Color(accent.r, accent.g, accent.b, 0.30f));

        Rect icon = new Rect(detailRect.x + 18f, detailRect.y + 18f, 62f, 62f);
        DrawSolidRect(icon, unlock.skin ? new Color(0.02f, 0.035f, 0.07f, 0.92f) : new Color(accent.r, accent.g, accent.b, 0.18f));
        DrawSolidRect(new Rect(icon.x, icon.y, icon.width, 2f), new Color(accent.r, accent.g, accent.b, 0.68f));
        if (unlock.skin)
        {
            DrawSkinPreview(new Rect(icon.x + 9f, icon.y + 9f, icon.width - 18f, icon.height - 18f), unlock);
        }
        else
        {
            GUI.Label(icon, unlocked ? "OK" : "++", rankingScoreStyle);
        }

        Rect titleRect = new Rect(icon.xMax + 14f, detailRect.y + 12f, detailRect.width - 112f, 42f);
        GUI.Label(titleRect, unlock.title, BuildFittedSingleLineStyle(rankingTitleStyle, unlock.title, titleRect.width, titleRect.height, 13));
        GUI.Label(new Rect(icon.xMax + 14f, detailRect.y + 54f, detailRect.width - 112f, 24f), GetUnlockStateLabel(unlock, unlocked), rankingScoreStyle);

        Rect desc = new Rect(detailRect.x + 18f, detailRect.y + 104f, detailRect.width - 36f, 90f);
        GUIStyle detailParagraph = new GUIStyle(paragraphStyle)
        {
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };
        GUI.Label(desc, unlock.description, detailParagraph);

        Rect button = new Rect(detailRect.x + 18f, detailRect.yMax - 42f, detailRect.width - 36f, 34f);
        Rect ruleRect = new Rect(detailRect.x + 18f, button.y - 68f, detailRect.width - 36f, 50f);
        DrawSolidRect(ruleRect, new Color(accent.r, accent.g, accent.b, 0.10f));
        GUI.Label(
            new Rect(ruleRect.x + 10f, ruleRect.y + 5f, ruleRect.width - 20f, ruleRect.height - 10f),
            GetUnlockRuleText(unlock, unlocked, selectedSkin),
            detailParagraph);

        bool oldEnabled = GUI.enabled;
        GUI.enabled = (canBuy || canSelect) && transitionState == MenuTransitionState.Idle;
        if (GUI.Button(button, GetUnlockButtonLabel(unlock, unlocked, selectedSkin), buttonStyle))
        {
            bool success = false;
            if (canSelect)
            {
                success = MetaProgressionStorage.TrySelectSkin(unlock.id);
                unlockActionMessage = success ? $"Skin activa: {unlock.title}" : "No se pudo seleccionar.";
            }
            else if (MetaProgressionStorage.TryUnlock(unlock.id))
            {
                success = true;
                if (unlock.skin)
                {
                    MetaProgressionStorage.TrySelectSkin(unlock.id);
                    unlockActionMessage = $"Skin activa: {unlock.title}";
                }
                else
                {
                    unlockActionMessage = $"Desbloqueado: {unlock.title}";
                }
            }
            else
            {
                unlockActionMessage = "Datos insuficientes.";
            }

            if (success)
            {
                GlitchAudioManager.PlayUpgradeSelect();
            }
            else
            {
                GlitchAudioManager.PlayMenuToggle();
            }

            unlockActionMessageExpireAt = Time.unscaledTime + 2.4f;
        }
        GUI.enabled = oldEnabled;
    }

    private static string GetUnlockStateLabel(MetaProgressionStorage.UnlockDefinition unlock, bool unlocked)
    {
        if (unlock.skin && MetaProgressionStorage.IsSelectedSkin(unlock.id))
        {
            return "SELECCIONADO";
        }

        return unlocked ? "DESBLOQUEADO" : $"{unlock.cost} DATOS";
    }

    private static string GetUnlockButtonLabel(MetaProgressionStorage.UnlockDefinition unlock, bool unlocked, bool selectedSkin)
    {
        if (unlock.skin)
        {
            if (selectedSkin)
            {
                return "Skin activa";
            }

            return unlocked ? "Usar skin" : "Comprar skin";
        }

        return unlocked ? "Desbloqueado" : "Comprar desbloqueo";
    }

    private static string GetUnlockRuleText(MetaProgressionStorage.UnlockDefinition unlock, bool unlocked, bool selectedSkin)
    {
        if (unlock.skin)
        {
            if (selectedSkin)
            {
                return "Skin activa para la proxima run.";
            }

            return unlocked ? "Selecciona esta apariencia para usarla." : "Desbloquea este traje, patron y estela.";
        }

        return unlocked ? "Modulo disponible en futuras runs." : "Suma este modulo al pool de mejoras.";
    }

    private static void DrawSkinPreview(Rect rect, MetaProgressionStorage.UnlockDefinition skin)
    {
        DrawSolidRect(rect, skin.bodyColor);
        Color accent = skin.accentColor;
        float unit = Mathf.Max(1f, Mathf.Min(rect.width, rect.height) / 10f);

        switch (skin.skinPattern)
        {
            case MetaProgressionStorage.SkinPattern.Split:
                DrawSolidRect(new Rect(rect.center.x - unit * 0.6f, rect.y, unit * 1.2f, rect.height), accent);
                DrawSolidRect(new Rect(rect.x, rect.y + rect.height * 0.25f, rect.width * 0.38f, unit), accent);
                DrawSolidRect(new Rect(rect.xMax - rect.width * 0.38f, rect.y + rect.height * 0.68f, rect.width * 0.38f, unit), accent);
                break;
            case MetaProgressionStorage.SkinPattern.Circuit:
                DrawSolidRect(new Rect(rect.x + unit, rect.center.y - unit * 0.45f, rect.width - unit * 2f, unit * 0.9f), accent);
                DrawSolidRect(new Rect(rect.center.x, rect.y + unit, unit * 0.9f, rect.height - unit * 2f), accent);
                DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y - unit, unit * 2f, unit * 2f), Color.Lerp(accent, Color.white, 0.42f));
                break;
            case MetaProgressionStorage.SkinPattern.Hazard:
                for (int i = 0; i < 3; i++)
                {
                    float x = rect.x + rect.width * (0.18f + i * 0.31f);
                    DrawSolidRect(new Rect(x, rect.y, unit * 1.2f, rect.height), accent);
                }
                break;
            case MetaProgressionStorage.SkinPattern.Firewall:
            case MetaProgressionStorage.SkinPattern.Containment:
                DrawSolidRect(new Rect(rect.x, rect.y, rect.width, unit), accent);
                DrawSolidRect(new Rect(rect.x, rect.yMax - unit, rect.width, unit), accent);
                DrawSolidRect(new Rect(rect.x, rect.y, unit, rect.height), accent);
                DrawSolidRect(new Rect(rect.xMax - unit, rect.y, unit, rect.height), accent);
                if (skin.skinPattern == MetaProgressionStorage.SkinPattern.Containment)
                {
                    DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y - unit, unit * 2f, unit * 2f), Color.white);
                }
                break;
            case MetaProgressionStorage.SkinPattern.Fracture:
                DrawSolidRect(new Rect(rect.x + rect.width * 0.28f, rect.y, unit, rect.height * 0.72f), accent);
                DrawSolidRect(new Rect(rect.x + rect.width * 0.60f, rect.y + rect.height * 0.30f, unit, rect.height * 0.70f), accent);
                DrawSolidRect(new Rect(rect.x, rect.center.y - unit * 0.5f, rect.width * 0.42f, unit), accent);
                break;
            case MetaProgressionStorage.SkinPattern.Signal:
                DrawSolidRect(new Rect(rect.x + unit, rect.y + rect.height * 0.24f, rect.width - unit * 2f, unit * 1.2f), accent);
                DrawSolidRect(new Rect(rect.x, rect.y + rect.height * 0.68f, rect.width, unit * 0.8f), Color.Lerp(accent, Color.white, 0.28f));
                break;
            case MetaProgressionStorage.SkinPattern.Prism:
                DrawSolidRect(new Rect(rect.x, rect.y, rect.width * 0.5f, rect.height * 0.5f), accent);
                DrawSolidRect(new Rect(rect.center.x, rect.y, rect.width * 0.5f, rect.height * 0.5f), new Color(1f, 0.46f, 0.76f, 1f));
                DrawSolidRect(new Rect(rect.x, rect.center.y, rect.width * 0.5f, rect.height * 0.5f), new Color(0.46f, 0.72f, 1f, 1f));
                DrawSolidRect(new Rect(rect.center.x, rect.center.y, rect.width * 0.5f, rect.height * 0.5f), new Color(1f, 0.84f, 0.42f, 1f));
                break;
            case MetaProgressionStorage.SkinPattern.Orbit:
                DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y - unit, unit * 2f, unit * 2f), accent);
                DrawSolidRect(new Rect(rect.center.x - unit * 0.6f, rect.y + unit, unit * 1.2f, unit * 1.2f), accent);
                DrawSolidRect(new Rect(rect.xMax - unit * 2.2f, rect.center.y - unit * 0.6f, unit * 1.2f, unit * 1.2f), accent);
                DrawSolidRect(new Rect(rect.x + unit, rect.center.y - unit * 0.6f, unit * 1.2f, unit * 1.2f), accent);
                break;
            default:
                DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y - unit, unit * 2f, unit * 2f), accent);
                break;
        }

        DrawSolidRect(new Rect(rect.x, rect.yMax - Mathf.Max(1f, unit * 0.45f), rect.width, Mathf.Max(1f, unit * 0.45f)), skin.trailColor);
    }

    // Guarda la elección actual y entrega el control al cargador de escena.
    private void StartGameplay()
    {
        if (transitionState != MenuTransitionState.Idle)
        {
            return;
        }

        if (RequireSimulatorIfPending()) return;

        if (!string.IsNullOrWhiteSpace(gameplaySceneName) && Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            transitionState = MenuTransitionState.ExitFadeIn;
            transitionTimer = 0f;
            queuedGameplayLoad = false;
            return;
        }

        Debug.LogError($"Gameplay scene '{gameplaySceneName}' is not in Build Settings.");
    }

    private void UpdateTransition()
    {
        float dt = Time.unscaledDeltaTime;

        switch (transitionState)
        {
            case MenuTransitionState.IntroHold:
                transitionTimer += dt;
                blackOverlayAlpha = 1f;
                if (transitionTimer >= Mathf.Max(0f, introBlackHoldDuration))
                {
                    transitionState = MenuTransitionState.IntroFadeOut;
                    transitionTimer = 0f;
                }
                break;

            case MenuTransitionState.IntroFadeOut:
                transitionTimer += dt;
                blackOverlayAlpha = 1f - Mathf.Clamp01(transitionTimer / Mathf.Max(0.01f, introFadeOutDuration));
                if (transitionTimer >= introFadeOutDuration)
                {
                    blackOverlayAlpha = 0f;
                    transitionState = MenuTransitionState.Idle;
                    transitionTimer = 0f;
                }
                break;

            case MenuTransitionState.ExitFadeIn:
                transitionTimer += dt;
                blackOverlayAlpha = Mathf.Clamp01(transitionTimer / Mathf.Max(0.01f, exitFadeInDuration));
                if (transitionTimer >= exitFadeInDuration && !queuedGameplayLoad)
                {
                    queuedGameplayLoad = true;
                    Time.timeScale = 1f;
                    if (Application.CanStreamedLevelBeLoaded(gameplaySceneName))
                    {
                        SceneTransitionController.LoadScene(gameplaySceneName);
                    }
                    else
                    {
                        SceneManager.LoadScene(gameplaySceneName);
                    }
                }
                break;

            case MenuTransitionState.Idle:
            default:
                blackOverlayAlpha = 0f;
                break;
        }
    }

    private void BeginIntroImmediateBlack()
    {
        transitionState = MenuTransitionState.IntroHold;
        transitionTimer = 0f;
        blackOverlayAlpha = 1f;
        queuedGameplayLoad = false;
        introReady = false;
    }

    private void NormalizeTransitionDurations()
    {
        if (introBlackHoldDuration < 0.05f)
        {
            introBlackHoldDuration = 0.20f;
        }

        if (introFadeOutDuration < 0.25f)
        {
            introFadeOutDuration = 1.30f;
        }

        if (exitFadeInDuration < 0.25f)
        {
            exitFadeInDuration = 1.05f;
        }
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void DrawScreenFade(float alpha)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        GUI.DrawTexture(new Rect(0f, 0f, MenuCanvasWidth, MenuCanvasHeight), Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void DrawTransitionBlackOverlay()
    {
        if (blackOverlayAlpha <= 0.001f)
        {
            return;
        }

        Color old = GUI.color;
        GUI.color = new Color(transitionBlack.r, transitionBlack.g, transitionBlack.b, Mathf.Clamp01(blackOverlayAlpha));
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = old;
    }

    // El fondo funciona como historial visual: solo dibuja arenas que el perfil ya descubrió.
    private void DrawThematicBackground()
    {
        float t = Time.unscaledTime;
        List<ProceduralArenaGenerator.ArenaTheme> visibleThemes = new List<ProceduralArenaGenerator.ArenaTheme>();
        IReadOnlyList<ProceduralArenaGenerator.ArenaTheme> discovered = ArenaDiscoveryStorage.DiscoveredThemes;
        for (int i = 0; i < discovered.Count; i++)
        {
            visibleThemes.Add(discovered[i]);
        }

        if (visibleThemes.Count == 0)
        {
            visibleThemes.Add(ProceduralArenaGenerator.ArenaTheme.ContainmentLab);
        }

        float bandWidth = Screen.width / visibleThemes.Count;
        for (int i = 0; i < visibleThemes.Count; i++)
        {
            ProceduralArenaGenerator.ArenaTheme theme = visibleThemes[i];
            Rect band = new Rect(i * bandWidth, 0f,
                i == visibleThemes.Count - 1 ? Screen.width - i * bandWidth : bandWidth,
                Screen.height);
            GetMenuThemePresentation(theme, out Color color, out string label, out int style);
            DrawBand(band, color, label, style, t);
            if (i > 0)
            {
                float separatorX = i * bandWidth;
                DrawSolidRect(new Rect(separatorX - 1f, 0f, 2f, Screen.height),
                    new Color(1f, 1f, 1f, 0.14f));
                float reveal = Mathf.PingPong(t * 0.35f + i * 0.23f, 1f);
                DrawSolidRect(new Rect(separatorX - 3f, Screen.height * reveal, 6f, 42f),
                    new Color(color.r, color.g, color.b, 0.18f));
            }
        }

        DrawGlobalAmbientOverlay(t);
    }

    private static void GetMenuThemePresentation(
        ProceduralArenaGenerator.ArenaTheme theme,
        out Color color,
        out string label,
        out int style)
    {
        switch (theme)
        {
            case ProceduralArenaGenerator.ArenaTheme.StorageBay:
                color = new Color(0.28f, 0.20f, 0.14f);
                label = "STORAGE";
                style = 1;
                return;
            case ProceduralArenaGenerator.ArenaTheme.RuptureZone:
                color = new Color(0.25f, 0.16f, 0.31f);
                label = "RUPTURE";
                style = 2;
                return;
            case ProceduralArenaGenerator.ArenaTheme.DataCore:
                color = new Color(0.08f, 0.24f, 0.19f);
                label = "CORE";
                style = 3;
                return;
            case ProceduralArenaGenerator.ArenaTheme.NullArchive:
                color = new Color(0.10f, 0.13f, 0.28f);
                label = "ARCHIVE";
                style = 4;
                return;
            default:
                color = new Color(0.14f, 0.18f, 0.26f);
                label = "LAB";
                style = 0;
                return;
        }
    }

    private static void DrawGlobalAmbientOverlay(float time)
    {
        DrawSolidRect(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.02f, 0.03f, 0.06f, 0.14f));

        float stripeStep = Mathf.Max(26f, Screen.height / 24f);
        for (float y = 0f; y < Screen.height + stripeStep; y += stripeStep)
        {
            float alpha = 0.01f + 0.015f * (0.5f + 0.5f * Mathf.Sin((y * 0.045f) + (time * 1.8f)));
            DrawSolidRect(new Rect(0f, y, Screen.width, 1f), new Color(1f, 1f, 1f, alpha));
        }

        for (int i = 0; i < 18; i++)
        {
            float seed = i * 0.173f;
            float x = Mathf.PerlinNoise(seed, time * 0.22f + 2.1f) * Screen.width;
            float y = Mathf.PerlinNoise(seed * 2.3f, time * 0.18f + 7.7f) * Screen.height;
            float w = Mathf.Lerp(2f, 5f, Mathf.PerlinNoise(seed * 4.1f, time * 0.3f));
            float h = Mathf.Lerp(2f, 5f, Mathf.PerlinNoise(seed * 5.2f, time * 0.25f));
            DrawSolidRect(new Rect(x, y, w, h), new Color(0.84f, 0.91f, 1f, 0.08f));
        }

        float band = Mathf.Repeat(time * 85f, Screen.height + 220f) - 110f;
        DrawSolidRect(new Rect(0f, band, Screen.width, 42f), new Color(0.66f, 0.78f, 0.97f, 0.025f));
    }

    private static void DrawMenuAtmosphere(Rect mainPanel, Rect rankingPanel, bool sideBySide)
    {
        float t = Time.unscaledTime;
        Vector2 mainCenter = new Vector2(mainPanel.x + mainPanel.width * 0.5f, mainPanel.y + mainPanel.height * 0.5f);
        Vector2 rankCenter = new Vector2(rankingPanel.x + rankingPanel.width * 0.5f, rankingPanel.y + rankingPanel.height * 0.5f);

        float pulseA = 0.5f + 0.5f * Mathf.Sin(t * 1.3f);
        float pulseB = 0.5f + 0.5f * Mathf.Sin(t * 1.1f + 1.6f);

        DrawFilledCircle(mainCenter, 118f + pulseA * 12f, new Color(0.20f, 0.36f, 0.62f, 0.10f));
        DrawFilledCircle(rankCenter, 102f + pulseB * 10f, new Color(0.38f, 0.24f, 0.68f, 0.09f));

        Color ring = new Color(0.75f, 0.85f, 1f, 0.12f + pulseA * 0.06f);
        DrawEllipseRing(mainCenter, mainPanel.width * 0.56f, mainPanel.height * 0.48f, ring);
        DrawEllipseRing(rankCenter, rankingPanel.width * 0.52f, rankingPanel.height * 0.45f, ring);

        if (sideBySide)
        {
            float x0 = mainPanel.xMax + 8f;
            float x1 = rankingPanel.x - 8f;
            float y = (mainCenter.y + rankCenter.y) * 0.5f;
            DrawSolidRect(new Rect(x0, y - 1f, Mathf.Max(4f, x1 - x0), 2f), new Color(0.88f, 0.95f, 1f, 0.14f));
        }
    }

    private void DrawSignalBeams(float time)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2f);
        float alpha = (0.05f + pulse * 0.04f) * Mathf.Clamp(menuMotionIntensity, 0.4f, 2f);
        float yA = Screen.height * 0.24f + Mathf.Sin(time * 0.9f) * 22f;
        float yB = Screen.height * 0.74f + Mathf.Sin(time * 1.15f + 1.4f) * 18f;
        DrawSolidRect(new Rect(0f, yA, Screen.width, 2f), new Color(0.72f, 0.86f, 1f, alpha));
        DrawSolidRect(new Rect(0f, yB, Screen.width, 1f), new Color(0.98f, 0.52f, 0.72f, alpha * 0.65f));

        float xA = Screen.width * 0.33f + Mathf.Sin(time * 0.75f + 2f) * 16f;
        float xB = Screen.width * 0.66f + Mathf.Sin(time * 0.95f + 0.8f) * 14f;
        DrawSolidRect(new Rect(xA, 0f, 1f, Screen.height), new Color(0.62f, 0.74f, 0.96f, alpha * 0.42f));
        DrawSolidRect(new Rect(xB, 0f, 1f, Screen.height), new Color(0.95f, 0.57f, 0.82f, alpha * 0.32f));
    }

    private static void DrawPanelOrbiters(Rect mainPanel, Rect rankingPanel)
    {
        float t = Time.unscaledTime;
        DrawRectOrbit(mainPanel, t * 0.55f, new Color(0.84f, 0.94f, 1f, 0.22f));
        DrawRectOrbit(rankingPanel, -t * 0.48f, new Color(0.98f, 0.74f, 0.92f, 0.16f));
    }

    private static void DrawRectOrbit(Rect rect, float phase, Color color)
    {
        float perimeter = Mathf.Max(1f, rect.width * 2f + rect.height * 2f);
        float p = Mathf.Repeat(phase * 72f, perimeter);
        Vector2 pos = GetPointOnRectPerimeter(rect, p);
        DrawSolidRect(new Rect(pos.x - 2f, pos.y - 2f, 4f, 4f), color);
        Vector2 pos2 = GetPointOnRectPerimeter(rect, Mathf.Repeat(p + perimeter * 0.5f, perimeter));
        DrawSolidRect(new Rect(pos2.x - 1f, pos2.y - 1f, 2f, 2f), new Color(color.r, color.g, color.b, color.a * 0.7f));
    }

    private static Vector2 GetPointOnRectPerimeter(Rect rect, float dist)
    {
        float top = rect.width;
        float right = rect.height;
        float bottom = rect.width;
        float left = rect.height;

        if (dist < top)
        {
            return new Vector2(rect.x + dist, rect.y);
        }

        dist -= top;
        if (dist < right)
        {
            return new Vector2(rect.xMax, rect.y + dist);
        }

        dist -= right;
        if (dist < bottom)
        {
            return new Vector2(rect.xMax - dist, rect.yMax);
        }

        dist -= bottom;
        return new Vector2(rect.x, rect.yMax - Mathf.Min(left, dist));
    }

    private void DrawBand(Rect band, Color baseColor, string label, int motifType, float time)
    {
        DrawSolidRect(band, baseColor);
        DrawSolidRect(band, new Color(0f, 0f, 0f, BandOverlayAlpha));

        switch (motifType)
        {
            case 0:
                DrawLabMotif(band, time);
                break;
            case 1:
                DrawStorageMotif(band, time);
                break;
            case 2:
                DrawRuptureMotif(band, time);
                break;
            case 3:
                DrawCoreMotif(band, time);
                break;
            default:
                DrawArchiveMotif(band, time);
                break;
        }

        Rect labelRect = new Rect(band.x + 12f, band.y + 10f, band.width - 24f, 30f);
        GUI.Label(labelRect, label, bandLabelStyle);
    }

    private static void DrawLabMotif(Rect band, float time)
    {
        Color lane = new Color(0.50f, 0.63f, 0.83f, 0.24f);
        Color obstacle = new Color(0.31f, 0.38f, 0.49f, 0.58f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 1.7f);
        float yMid = band.y + band.height * (0.44f + Mathf.Sin(time * 0.35f) * 0.02f);
        float xMid = band.x + band.width * (0.52f + Mathf.Sin(time * 0.4f + 1.1f) * 0.02f);

        DrawSolidRect(new Rect(band.x + 16f, yMid - 16f, band.width - 32f, 32f), new Color(0f, 0f, 0f, 0.22f));
        DrawSolidRect(new Rect(xMid - 16f, band.y + 18f, 32f, band.height - 36f), new Color(0f, 0f, 0f, 0.22f));
        DrawSolidRect(new Rect(band.x + 16f, yMid - 2f, band.width - 32f, 4f), lane);
        DrawSolidRect(new Rect(xMid - 2f, band.y + 18f, 4f, band.height - 36f), lane);

        for (float y = band.y + 36f; y < band.yMax - 40f; y += 84f)
        {
            DrawSolidRect(new Rect(band.x + 24f, y, 58f, 30f), obstacle);
            DrawSolidRect(new Rect(band.xMax - 82f, y + 10f, 56f, 28f), obstacle);
        }

        DrawSolidRect(new Rect(band.x + 22f, yMid - 22f, 10f, 44f), new Color(0.65f, 0.78f, 0.98f, 0.12f + pulse * 0.18f));
    }

    private static void DrawStorageMotif(Rect band, float time)
    {
        Color crate = new Color(0.88f, 0.69f, 0.43f, 0.42f);
        Color accent = new Color(0.95f, 0.78f, 0.52f, 0.22f);
        Vector2[] clusterCenters =
        {
            new Vector2(band.x + band.width * 0.30f, band.y + band.height * 0.28f),
            new Vector2(band.x + band.width * 0.70f, band.y + band.height * 0.30f),
            new Vector2(band.x + band.width * 0.36f, band.y + band.height * 0.72f),
            new Vector2(band.x + band.width * 0.72f, band.y + band.height * 0.70f)
        };

        for (int c = 0; c < clusterCenters.Length; c++)
        {
            Vector2 center = clusterCenters[c];
            float driftX = Mathf.Sin(time * 0.65f + c * 1.8f) * 4f;
            float driftY = Mathf.Cos(time * 0.58f + c * 1.3f) * 3f;
            center += new Vector2(driftX, driftY);

            for (int i = 0; i < 5; i++)
            {
                float ox = (i % 3 - 1) * 26f + Mathf.Sin((c + i) * 1.7f) * 4f;
                float oy = (i / 3 - 0.5f) * 32f + Mathf.Cos((c + i) * 1.2f) * 4f;
                float w = 26f + (i % 3) * 10f;
                float h = 18f + (i % 2) * 8f;
                Rect r = new Rect(center.x + ox - w * 0.5f, center.y + oy - h * 0.5f, w, h);
                DrawSolidRect(r, crate);
                DrawSolidRect(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, 2f), accent);
            }
        }
    }

    private static void DrawRuptureMotif(Rect band, float time)
    {
        Vector2 center = new Vector2(band.x + band.width * 0.5f, band.y + band.height * 0.5f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 1.05f);
        Color ring = new Color(0.96f, 0.55f, 0.84f, 0.22f);
        DrawEllipseRing(center, band.width * (0.13f + pulse * 0.01f), band.height * (0.18f + pulse * 0.01f), ring);
        DrawEllipseRing(center, band.width * (0.22f + pulse * 0.012f), band.height * (0.31f + pulse * 0.012f), ring);
        DrawEllipseRing(center, band.width * (0.31f + pulse * 0.014f), band.height * (0.44f + pulse * 0.014f), ring);
        DrawFilledCircle(center, 8f + pulse * 2f, new Color(0.98f, 0.62f, 0.86f, 0.36f));

        Color obstacle = new Color(0.56f, 0.39f, 0.62f, 0.46f);
        float radiusX = band.width * 0.30f;
        float radiusY = band.height * 0.43f;
        for (int i = 0; i < 12; i++)
        {
            float ang = (i / 12f) * Mathf.PI * 2f + time * 0.09f;
            float x = center.x + Mathf.Cos(ang) * radiusX;
            float y = center.y + Mathf.Sin(ang) * radiusY;
            float w = i % 3 == 0 ? 28f : 20f;
            float h = i % 3 == 0 ? 10f : 18f;
            DrawSolidRect(new Rect(x - w * 0.5f, y - h * 0.5f, w, h), obstacle);
        }
    }

    private static void DrawCoreMotif(Rect band, float time)
    {
        Color circuit = new Color(0.30f, 0.96f, 0.69f, 0.22f);
        Color node = new Color(0.55f, 1f, 0.80f, 0.46f);
        float columnWidth = Mathf.Max(26f, band.width * 0.18f);
        float left = band.x + band.width * 0.18f;
        float right = band.xMax - band.width * 0.18f;

        for (int i = 0; i < 7; i++)
        {
            float normalized = (i + 1f) / 8f;
            float y = band.y + band.height * normalized;
            float pulse = 0.45f + 0.55f * Mathf.Sin(time * 1.8f + i * 0.9f);
            float centerX = Mathf.Lerp(left, right, 0.5f + Mathf.Sin(i * 2.1f) * 0.32f);
            float horizontalLength = Mathf.Max(18f, band.width * (0.22f + (i % 3) * 0.07f));

            DrawSolidRect(
                new Rect(centerX - horizontalLength * 0.5f, y, horizontalLength, 2f),
                new Color(circuit.r, circuit.g, circuit.b, circuit.a + pulse * 0.08f));
            DrawSolidRect(
                new Rect(centerX - 1f, y - band.height * 0.055f, 2f, band.height * 0.11f),
                circuit);

            float nodeSize = 5f + pulse * 3f;
            DrawSolidRect(
                new Rect(centerX - nodeSize * 0.5f, y - nodeSize * 0.5f, nodeSize, nodeSize),
                node);
        }

        float scanX = band.x + Mathf.Repeat(time * 34f, band.width + columnWidth) - columnWidth;
        DrawSolidRect(
            new Rect(scanX, band.y + 42f, columnWidth, band.height - 66f),
            new Color(0.35f, 1f, 0.75f, 0.035f));

        Vector2 core = new Vector2(band.center.x, band.center.y);
        float corePulse = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
        DrawFilledCircle(core, 12f + corePulse * 3f, new Color(0.42f, 1f, 0.75f, 0.24f));
        DrawEllipseRing(core, Mathf.Max(22f, band.width * 0.13f), 34f, circuit);
    }

    private static void DrawArchiveMotif(Rect band, float time)
    {
        Vector2 center = new Vector2(
            band.center.x + Mathf.Sin(time * 0.31f) * band.width * 0.04f,
            band.center.y + Mathf.Cos(time * 0.27f) * band.height * 0.025f);
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 1.35f);
        Color orbit = new Color(0.48f, 0.84f, 1f, 0.22f);
        Color anomaly = new Color(0.61f, 0.45f, 0.96f, 0.34f);

        DrawFilledCircle(center, 10f + pulse * 3f, anomaly);
        for (int ring = 0; ring < 4; ring++)
        {
            float radiusX = Mathf.Max(20f, band.width * (0.10f + ring * 0.055f));
            float radiusY = band.height * (0.10f + ring * 0.065f);
            DrawEllipseRing(
                center,
                radiusX,
                radiusY,
                new Color(orbit.r, orbit.g, orbit.b, orbit.a - ring * 0.025f));

            float angle = time * (0.42f + ring * 0.08f) + ring * 1.7f;
            Vector2 satellite = new Vector2(
                center.x + Mathf.Cos(angle) * radiusX,
                center.y + Mathf.Sin(angle) * radiusY);
            float size = ring % 2 == 0 ? 7f : 5f;
            DrawSolidRect(
                new Rect(satellite.x - size * 0.5f, satellite.y - size * 0.5f, size, size),
                new Color(0.65f, 0.91f, 1f, 0.48f));
        }

        for (int i = 0; i < 10; i++)
        {
            float seed = i * 1.73f;
            float x = band.x + Mathf.Repeat(seed * 47f + time * (3f + i % 3), band.width);
            float y = band.y + 52f + Mathf.Repeat(seed * 83f, Mathf.Max(1f, band.height - 88f));
            DrawSolidRect(
                new Rect(x, y, 2f + i % 3, 2f + (i + 1) % 3),
                new Color(0.67f, 0.86f, 1f, 0.15f));
        }
    }

    private static void DrawEllipseRing(Vector2 center, float radiusX, float radiusY, Color color)
    {
        const int segments = 90;
        for (int i = 0; i < segments; i += 2)
        {
            float t = i / (float)segments * Mathf.PI * 2f;
            float x = center.x + Mathf.Cos(t) * radiusX;
            float y = center.y + Mathf.Sin(t) * radiusY;
            DrawSolidRect(new Rect(x, y, 3f, 3f), color);
        }
    }

    private static void DrawFilledCircle(Vector2 center, float radius, Color color)
    {
        for (float y = -radius; y <= radius; y += 1f)
        {
            float x = Mathf.Sqrt(Mathf.Max(0f, radius * radius - y * y));
            DrawSolidRect(new Rect(center.x - x, center.y + y, x * 2f, 1f), color);
        }
    }

    private bool DrawMenuButton(string label, float height, bool backSound = false)
    {
        bool canInteract = transitionState == MenuTransitionState.Idle;
        Color old = GUI.color;
        float pulse = 0.86f + 0.14f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f));
        GUI.color = new Color(pulse, pulse, pulse, 1f);
        bool oldEnabled = GUI.enabled;
        GUI.enabled = canInteract;
        bool clicked = GUILayout.Button(label, buttonStyle, GUILayout.Height(height));
        GUI.enabled = oldEnabled;
        GUI.color = old;
        if (clicked)
        {
            if (backSound)
            {
                GlitchAudioManager.PlayMenuBack();
            }
            else
            {
                GlitchAudioManager.PlayMenuConfirm();
            }
        }

        return clicked;
    }

    private bool DrawAnimatedMenuButton(Rect rect, string label, bool primary = false, bool danger = false)
    {
        bool canInteract = transitionState == MenuTransitionState.Idle;
        bool hovered = rect.Contains(Event.current.mousePosition);
        TrackButtonHover(label, canInteract && hovered);
        float hoverLerp = GetButtonHoverState(label, hovered);
        GlitchUiSkin.Button(rect, danger ? GlitchUiPalette.Danger : GlitchUiPalette.Information,
            hoverLerp, primary, canInteract && GUI.enabled);

        Color old = GUI.color;
        GUI.color = canInteract ? Color.white : new Color(1f, 1f, 1f, 0.45f);
        GUI.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 24f, rect.height - 8f), label,
            BuildFittedSingleLineStyle(menuButtonLabelStyle, label, rect.width - 24f, rect.height - 8f, 12));
        GUI.color = old;

        if (!canInteract)
        {
            return false;
        }

        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (clicked)
        {
            GlitchAudioManager.PlayMenuConfirm();
            RegisterMenuSelection(rect, danger ? GlitchUiPalette.Danger : GlitchUiPalette.Information);
        }

        return clicked;
    }

    private bool DrawTextLink(Rect rect, string label, Color color)
    {
        bool canInteract = transitionState == MenuTransitionState.Idle;
        bool hovered = canInteract && rect.Contains(Event.current.mousePosition);
        GUIStyle style = new GUIStyle(creditLinkStyle)
        {
            alignment = TextAnchor.MiddleRight,
            fontSize = 14
        };
        style.normal.textColor = hovered ? Color.white : new Color(color.r, color.g, color.b, 0.82f);
        GUI.Label(rect, label, style);
        if (hovered)
        {
            float width = Mathf.Min(rect.width, style.CalcSize(new GUIContent(label)).x);
            DrawSolidRect(new Rect(rect.xMax - width, rect.yMax - 3f, width, 1f), new Color(color.r, color.g, color.b, 0.88f));
        }

        if (!canInteract)
        {
            return false;
        }

        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (clicked)
        {
            GlitchAudioManager.PlayMenuConfirm();
            RegisterMenuSelection(rect, color);
        }
        return clicked;
    }

    private bool DrawMainCommandButton(
        Rect rect,
        string icon,
        string title,
        Color accent,
        bool emphasis = false,
        string metric = null)
    {
        bool canInteract = transitionState == MenuTransitionState.Idle;
        string hoverKey = $"main_{icon}_{title}";
        bool hovered = canInteract && rect.Contains(Event.current.mousePosition);
        TrackButtonHover(hoverKey, hovered);
        float hover = GetButtonHoverState(hoverKey, hovered);
        GlitchUiSkin.Button(rect, accent, hover, emphasis, canInteract && GUI.enabled);

        float codeWidth = emphasis ? 66f : 60f;
        float iconSize = emphasis ? 42f : 36f;
        Rect iconRect = new Rect(
            rect.x + 12f + (codeWidth - iconSize) * 0.5f,
            rect.center.y - iconSize * 0.5f,
            iconSize,
            iconSize);
        DrawMainMenuIcon(iconRect, icon, accent, hover);

        float textX = rect.x + codeWidth + 18f;
        float arrowSpace = 34f;
        GUIStyle commandStyle = new GUIStyle(rankingRowStyle)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = emphasis ? 23 : 20,
            clipping = TextClipping.Clip
        };
        commandStyle.normal.textColor = Color.Lerp(new Color(0.84f, 0.90f, 1f, 0.92f), Color.white, hover);
        float availableTextWidth = rect.xMax - textX - arrowSpace;
        float titleWidth = Mathf.Min(availableTextWidth, commandStyle.CalcSize(new GUIContent(title)).x + 8f);
        GUI.Label(new Rect(textX, rect.y, titleWidth, rect.height), title, commandStyle);

        if (!string.IsNullOrWhiteSpace(metric))
        {
            float metricX = textX + titleWidth + 8f;
            float metricWidth = Mathf.Max(0f, rect.xMax - metricX - arrowSpace);
            if (metricWidth >= 78f)
            {
                string metricLabel = $"DATOS  {metric}";
                GUIStyle metricStyle = new GUIStyle(rankingScoreStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 14
                };
                float chipWidth = Mathf.Min(metricWidth, metricStyle.CalcSize(new GUIContent(metricLabel)).x + 18f);
                Rect chip = new Rect(metricX, rect.center.y - 14f, chipWidth, 28f);
                DrawSolidRect(chip, new Color(1f, 0.76f, 0.32f, 0.10f + hover * 0.06f));
                DrawSolidRect(new Rect(chip.x, chip.yMax - 2f, chip.width, 2f), new Color(1f, 0.82f, 0.46f, 0.62f + hover * 0.24f));
                GUI.Label(chip, metricLabel, metricStyle);
            }
        }

        float arrowX = rect.xMax - 22f - hover * 5f;
        DrawSolidRect(new Rect(arrowX, rect.center.y - 1f, 12f, 2f),
            new Color(accent.r, accent.g, accent.b, 0.46f + hover * 0.44f));
        DrawSolidRect(new Rect(arrowX + 8f, rect.center.y - 4f, 2f, 4f),
            new Color(accent.r, accent.g, accent.b, 0.46f + hover * 0.44f));
        DrawSolidRect(new Rect(arrowX + 8f, rect.center.y + 1f, 2f, 4f),
            new Color(accent.r, accent.g, accent.b, 0.46f + hover * 0.44f));


        if (!canInteract)
        {
            return false;
        }

        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        if (clicked)
        {
            GlitchAudioManager.PlayMenuConfirm();
            RegisterMenuSelection(rect, accent);
        }
        return clicked;
    }

    private static void DrawMainMenuIcon(Rect rect, string icon, Color accent, float hover)
    {
        Color color = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(0.72f, 1f, hover));
        float unit = Mathf.Max(1f, rect.width / 12f);
        if (icon == "play")
        {
            for (int i = 0; i < 6; i++)
            {
                DrawSolidRect(new Rect(rect.x + unit * (3f + i), rect.y + unit * (2f + i * 0.65f), unit * 1.4f, rect.height - unit * (4f + i * 1.3f)), color);
            }
        }
        else if (icon == "duel")
        {
            DrawSolidRect(new Rect(rect.x + unit, rect.center.y - unit, rect.width - unit * 2f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit * 2f, rect.y + unit * 2f, unit * 2f, rect.height - unit * 4f), color);
            DrawSolidRect(new Rect(rect.xMax - unit * 4f, rect.y + unit * 2f, unit * 2f, rect.height - unit * 4f), color);
        }
        else if (icon == "unlocks")
        {
            DrawSolidRect(new Rect(rect.x + unit * 2f, rect.center.y - unit, rect.width - unit * 4f, rect.height * 0.42f), color);
            DrawSolidRect(new Rect(rect.x + unit * 3f, rect.y + unit, rect.width - unit * 6f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y, unit * 2f, rect.height * 0.34f), new Color(0.02f, 0.04f, 0.08f, color.a));
        }
        else if (icon == "stats")
        {
            DrawSolidRect(new Rect(rect.x + unit * 2f, rect.yMax - unit * 4f, unit * 2f, unit * 3f), color);
            DrawSolidRect(new Rect(rect.center.x - unit, rect.yMax - unit * 7f, unit * 2f, unit * 6f), color);
            DrawSolidRect(new Rect(rect.xMax - unit * 4f, rect.yMax - unit * 10f, unit * 2f, unit * 9f), color);
        }
        else if (icon == "options")
        {
            DrawSolidRect(new Rect(rect.x + unit, rect.y + unit * 2f, rect.width - unit * 2f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit, rect.center.y - unit, rect.width - unit * 2f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit, rect.yMax - unit * 4f, rect.width - unit * 2f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit * 3f, rect.y + unit, unit * 2f, unit * 4f), color);
            DrawSolidRect(new Rect(rect.xMax - unit * 5f, rect.center.y - unit * 2f, unit * 2f, unit * 4f), color);
            DrawSolidRect(new Rect(rect.center.x - unit, rect.yMax - unit * 5f, unit * 2f, unit * 4f), color);
        }
        else if (icon == "credits")
        {
            DrawSolidRect(new Rect(rect.x + unit * 2f, rect.y + unit, rect.width - unit * 4f, rect.height - unit * 2f), new Color(color.r, color.g, color.b, color.a * 0.32f));
            DrawSolidRect(new Rect(rect.x + unit * 4f, rect.y + unit * 3f, rect.width - unit * 8f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit * 4f, rect.center.y, rect.width - unit * 6f, unit), color);
            DrawSolidRect(new Rect(rect.x + unit * 4f, rect.center.y + unit * 3f, rect.width - unit * 6f, unit), color);
        }
        else if (icon == "exit")
        {
            DrawSolidRect(new Rect(rect.x + unit * 2f, rect.y + unit, unit * 2f, rect.height - unit * 2f), color);
            DrawSolidRect(new Rect(rect.x + unit * 4f, rect.center.y - unit, rect.width - unit * 5f, unit * 2f), color);
            DrawSolidRect(new Rect(rect.xMax - unit * 4f, rect.center.y - unit * 3f, unit * 3f, unit * 6f), color);
        }
        else if (icon == "data")
        {
            DrawSolidRect(new Rect(rect.center.x - unit, rect.y, unit * 2f, rect.height), color);
            DrawSolidRect(new Rect(rect.x, rect.center.y - unit, rect.width, unit * 2f), color);
        }
        else
        {
            DrawSolidRect(new Rect(rect.x + unit, rect.y + unit, rect.width - unit * 2f, rect.height - unit * 2f), new Color(color.r, color.g, color.b, color.a * 0.28f));
            DrawSolidRect(new Rect(rect.center.x - unit, rect.center.y - unit, unit * 2f, unit * 2f), color);
        }
    }

    private static int GetKnownZoneCount()
    {
        int count = 0;
        if (ArenaDiscoveryStorage.IsDiscovered(ProceduralArenaGenerator.ArenaTheme.ContainmentLab)) count++;
        if (ArenaDiscoveryStorage.IsDiscovered(ProceduralArenaGenerator.ArenaTheme.StorageBay)) count++;
        if (ArenaDiscoveryStorage.IsDiscovered(ProceduralArenaGenerator.ArenaTheme.RuptureZone)) count++;
        if (ArenaDiscoveryStorage.IsDiscovered(ProceduralArenaGenerator.ArenaTheme.DataCore)) count++;
        if (ArenaDiscoveryStorage.IsDiscovered(ProceduralArenaGenerator.ArenaTheme.NullArchive)) count++;
        return count;
    }

    private void TrackButtonHover(string key, bool hovered)
    {
        if (Event.current == null || Event.current.type != EventType.Repaint)
        {
            return;
        }

        bool wasHovered = buttonHoverFlags.TryGetValue(key, out bool previous) && previous;
        if (hovered && !wasHovered)
        {
            GlitchAudioManager.PlayMenuHover();
        }

        buttonHoverFlags[key] = hovered;
    }

    private float GetButtonHoverState(string key, bool hovered)
    {
        float current = buttonHoverStates.TryGetValue(key, out float value) ? value : 0f;
        float target = hovered ? 1f : 0f;
        float speed = 8f * Mathf.Clamp(menuMotionIntensity, 0.4f, 2.2f);
        current = Mathf.MoveTowards(current, target, Time.unscaledDeltaTime * speed);
        buttonHoverStates[key] = current;
        return current;
    }

    private static void DrawPanelFx(Rect rect, Color accent, float baseAlpha)
    {
        GlitchUiSkin.Accent(rect, accent);
    }

    private static void DrawGlitchTitle(Rect rect, string text, GUIStyle style, float intensity)
    {
        intensity = VisualAccessibility.ScaleIntensity(intensity, UserSettings.GetFlashIntensity());
        float t = Time.unscaledTime;
        // Keep the brand's signature as an occasional short accent, never as
        // permanent chromatic movement on every section heading.
        if (intensity < 0.9f || Mathf.Repeat(t, 8f) > 0.12f)
        {
            GUI.Label(rect, text, style);
            return;
        }
        float split = (0.7f + 0.6f * Mathf.Sin(t * 5.4f + rect.y * 0.012f)) * Mathf.Clamp01(intensity);
        Color old = GUI.color;

        GUI.color = new Color(1f, 0.46f, 0.54f, 0.22f * intensity);
        GUI.Label(new Rect(rect.x - split, rect.y, rect.width, rect.height), text, style);
        GUI.color = new Color(0.35f, 0.95f, 1f, 0.22f * intensity);
        GUI.Label(new Rect(rect.x + split, rect.y, rect.width, rect.height), text, style);

        GUI.color = old;
        GUI.Label(rect, text, style);
    }

    private static GUIStyle BuildFittedSingleLineStyle(GUIStyle baseStyle, string text, float width, float height, int minSize)
    {
        if (baseStyle == null || string.IsNullOrEmpty(text))
        {
            return baseStyle;
        }

        GUIContent content = new GUIContent(text);
        GUIStyle style = new GUIStyle(baseStyle)
        {
            wordWrap = false,
            clipping = TextClipping.Clip
        };

        int preferred = Mathf.Max(minSize, baseStyle.fontSize);
        for (int size = preferred; size >= minSize; size--)
        {
            style.fontSize = size;
            Vector2 measured = style.CalcSize(content);
            if (measured.x <= width && measured.y <= height)
            {
                return style;
            }
        }

        style.fontSize = minSize;
        return style;
    }

    private static GUIStyle BuildFittedWrappedStyle(GUIStyle baseStyle, string text, float width, float height, int minSize)
    {
        if (baseStyle == null || string.IsNullOrEmpty(text))
        {
            return baseStyle;
        }

        GUIContent content = new GUIContent(text);
        GUIStyle style = new GUIStyle(baseStyle)
        {
            wordWrap = true,
            alignment = TextAnchor.UpperLeft,
            clipping = TextClipping.Clip
        };

        int preferred = Mathf.Max(minSize, baseStyle.fontSize);
        for (int size = preferred; size >= minSize; size--)
        {
            style.fontSize = size;
            if (style.CalcHeight(content, Mathf.Max(1f, width)) <= height)
            {
                return style;
            }
        }

        style.fontSize = minSize;
        return style;
    }

    private static string FormatDuration(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int minutes = total / 60;
        int secs = total % 60;
        if (minutes >= 60)
        {
            int hours = minutes / 60;
            minutes %= 60;
            return $"{hours}h {minutes}m";
        }

        return $"{minutes}m {secs}s";
    }

    private void DrawPanel(Rect rect, Color fill, Color border)
    {
        GlitchUiSkin.Panel(rect, fill, border);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null &&
            cachedScreenWidth == Screen.width &&
            cachedScreenHeight == Screen.height)
        {
            return;
        }

        cachedScreenWidth = Screen.width;
        cachedScreenHeight = Screen.height;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            font = titleFont,
            fontSize = 48,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            clipping = TextClipping.Overflow,
            wordWrap = false
        };
        titleStyle.normal.textColor = new Color(0.94f, 0.97f, 1f, 1f);

        panelTitleStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        panelTitleStyle.normal.textColor = new Color(0.93f, 0.96f, 1f, 1f);

        paragraphStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = GlitchUiSkin.BodySize,
            alignment = TextAnchor.MiddleLeft
        };
        paragraphStyle.normal.textColor = GlitchUiSkin.Text;

        rankingTitleStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = 24,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        rankingTitleStyle.normal.textColor = new Color(0.94f, 0.97f, 1f, 0.98f);

        rankingRowStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = 15,
            alignment = TextAnchor.MiddleLeft
        };
        rankingRowStyle.normal.textColor = new Color(0.90f, 0.94f, 1f, 0.95f);

        rankingScoreStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = 17,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleRight
        };
        rankingScoreStyle.normal.textColor = new Color(1f, 0.84f, 0.56f, 0.98f);

        bandLabelStyle = new GUIStyle(GUI.skin.label)
        {
            font = titleFont,
            fontSize = 22,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.UpperRight
        };
        bandLabelStyle.normal.textColor = new Color(1f, 1f, 1f, 0.92f);

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            font = uiFont,
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(12, 12, 8, 8)
        };
        buttonStyle.normal.textColor = new Color(0.90f, 0.95f, 1f, 0.96f);
        buttonStyle.hover.textColor = new Color(1f, 1f, 1f, 1f);
        buttonStyle.active.textColor = new Color(0.98f, 0.88f, 0.72f, 1f);

        menuButtonLabelStyle = new GUIStyle(GUI.skin.label)
        {
            font = uiFont,
            fontSize = GlitchUiSkin.ControlSize,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        menuButtonLabelStyle.normal.textColor = new Color(0.92f, 0.96f, 1f, 0.98f);
        menuButtonLabelStyle.hover.textColor = new Color(1f, 1f, 1f, 1f);

        creditLinkStyle = new GUIStyle(paragraphStyle)
        {
            font = uiFont,
            fontSize = 13,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            clipping = TextClipping.Clip,
            wordWrap = false
        };
        creditLinkStyle.normal.textColor = new Color(0.48f, 0.94f, 1f, 0.96f);
        creditLinkStyle.hover.textColor = Color.white;
    }

    private void ResolveFonts()
    {
        titleFont = GlobalFontSettings.GetImportantFont();
        uiFont = GlobalFontSettings.GetSecondaryFont();
    }

    private void LoadSettings()
    {
        masterVolume = UserSettings.GetMasterVolume();
        musicVolume = UserSettings.GetMusicVolume();
        sfxVolume = UserSettings.GetSfxVolume();
        uiScale = UserSettings.GetMenuUiScale();
        hudScale = UserSettings.GetHudScale();
        menuMotionIntensity = UserSettings.GetMenuMotion();
        fullscreen = UserSettings.GetFullscreen();
        vSyncEnabled = UserSettings.GetVSync();
        showContextTutorial = UserSettings.GetShowContextTutorial();
        AudioListener.volume = masterVolume;
        ApplyDisplaySettings();
    }

    private void ApplyDisplaySettings()
    {
        Screen.fullScreen = fullscreen;
        QualitySettings.vSyncCount = vSyncEnabled ? 1 : 0;
        Application.targetFrameRate = vSyncEnabled ? -1 : 120;
    }

    private void ResetOptionsToDefault()
    {
        UserSettings.ResetOptions();
        LoadSettings();
        optionsActionMessage = "Opciones restauradas.";
        optionsActionMessageExpireAt = Time.unscaledTime + 2.2f;
        GlitchAudioManager.PlayMenuBack();
    }

    private static Rect IntersectRect(Rect a, Rect b)
    {
        float xMin = Mathf.Max(a.xMin, b.xMin);
        float yMin = Mathf.Max(a.yMin, b.yMin);
        float xMax = Mathf.Min(a.xMax, b.xMax);
        float yMax = Mathf.Min(a.yMax, b.yMax);
        if (xMax <= xMin || yMax <= yMin)
        {
            return new Rect(0f, 0f, 0f, 0f);
        }

        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    private static void DrawSolidRect(Rect rect, Color color)
    {
        Color old = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = old;
    }
}
