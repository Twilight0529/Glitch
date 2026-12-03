using UnityEngine;

public partial class GameManager
{
    private TutorialLearningFlow tutorialLearning;
    private bool deferredScoreLesson, deferredPowerupLesson;
    private bool TutorialLearningEnabled => !IsLocalVersus && !debugQaModeActive &&
        !devForceBossLevelTwo && !devForceBossLevelThree && !devFastRunLoops &&
        DeveloperModeStorage.StartTimeSeconds <= 0f && UserSettings.GetShowContextTutorial();
    private bool TutorialBasicsReady => !TutorialLearningEnabled || tutorialLearning == null || !tutorialLearning.BasicsInProgress;

    private void InitializeTutorialLearning()
    {
        TutorialLearningFlow.Progress progress = null;
        string saved = UserSettings.GetTutorialLearningProgress();
        if (!string.IsNullOrEmpty(saved))
        {
            try { progress = JsonUtility.FromJson<TutorialLearningFlow.Progress>(saved); } catch { }
        }
        // Existing players keep completed cards. Do not force the new curriculum on veterans.
        if (progress == null && UserSettings.HasSeenContextTutorial("movement") &&
            UserSettings.HasSeenContextTutorial("ghost_dash") && UserSettings.HasSeenContextTutorial("parry") &&
            UserSettings.HasSeenContextTutorial("score_pickup"))
            progress = new TutorialLearningFlow.Progress { phase = (int)TutorialLearningFlow.Phase.Integration, phaseSeconds = 9f };
        tutorialLearning = new TutorialLearningFlow(progress);
        SeedLearningLesson("movement", TutorialLearningFlow.Lesson.Movement);
        SeedLearningLesson("ghost_dash", TutorialLearningFlow.Lesson.Dash);
        SeedLearningLesson("parry", TutorialLearningFlow.Lesson.Parry);
        SeedLearningLesson("score_pickup", TutorialLearningFlow.Lesson.Resources);
        SeedLearningLesson("firewall", TutorialLearningFlow.Lesson.Firewall);
        deferredScoreLesson = deferredPowerupLesson = false;
    }
    private void SeedLearningLesson(string key, TutorialLearningFlow.Lesson lesson)
    { if (UserSettings.HasSeenContextTutorial(key)) tutorialLearning.MarkRead(lesson); }
    private void TickTutorialLearning()
    {
        if (!TutorialLearningEnabled || tutorialLearning == null || Time.timeScale <= 0f ||
            SceneTransitionController.IsFading || !IsRunActive) return;
        bool moving = playerController != null && playerController.CurrentMoveInput.sqrMagnitude > 0.01f &&
            playerController.CurrentVelocity.sqrMagnitude > 0.04f;
        if (tutorialLearning.Tick(Time.deltaTime, moving)) SaveTutorialLearning();
    }
    private void SaveTutorialLearning()
    {
        if (TutorialLearningEnabled && tutorialLearning != null)
            UserSettings.SaveTutorialLearningProgress(JsonUtility.ToJson(tutorialLearning.State));
    }
    public void NotifyTutorialDashUsed()
    { if (TutorialLearningEnabled) tutorialLearning?.DashUsed(); }
    public void NotifyTutorialParryAttempted()
    { if (TutorialLearningEnabled) tutorialLearning?.ParryAttempted(); }

    private bool CanOfferLearningTutorial(ContextTutorialKind kind)
    {
        if (debugQaModeActive || IsLocalVersus) return false;
        if (!TutorialLearningEnabled || tutorialLearning == null) return true;
        TutorialLearningFlow.Lesson lesson;
        bool urgent = false;
        switch (kind)
        {
            case ContextTutorialKind.Movement: lesson = TutorialLearningFlow.Lesson.Movement; break;
            case ContextTutorialKind.GhostDash: lesson = TutorialLearningFlow.Lesson.Dash; break;
            case ContextTutorialKind.Parry: lesson = TutorialLearningFlow.Lesson.Parry; break;
            case ContextTutorialKind.Interface:
                return tutorialLearning.HasRead(TutorialLearningFlow.Lesson.Movement) &&
                    tutorialLearning.State.movementSeconds >= 3f && tutorialLearning.QuietSeconds >= TutorialLearningFlow.LessonGapSeconds;
            case ContextTutorialKind.ScorePickup:
            case ContextTutorialKind.Powerup:
            case ContextTutorialKind.Upgrade: lesson = TutorialLearningFlow.Lesson.Resources; break;
            case ContextTutorialKind.Firewall: lesson = TutorialLearningFlow.Lesson.Firewall; break;
            default:
                lesson = TutorialLearningFlow.Lesson.World;
                // Do not hide an imminent hazard behind an ordinary lesson cooldown.
                urgent = kind == ContextTutorialKind.Breach;
                break;
        }
        return tutorialLearning.CanOffer(lesson, urgent);
    }
    private void CompleteLearningCard(ContextTutorialKind kind)
    {
        if (!TutorialLearningEnabled || tutorialLearning == null) return;
        switch (kind)
        {
            case ContextTutorialKind.Movement: tutorialLearning.MarkRead(TutorialLearningFlow.Lesson.Movement); break;
            case ContextTutorialKind.GhostDash: tutorialLearning.MarkRead(TutorialLearningFlow.Lesson.Dash); break;
            case ContextTutorialKind.Parry: tutorialLearning.MarkRead(TutorialLearningFlow.Lesson.Parry); break;
            case ContextTutorialKind.ScorePickup: tutorialLearning.MarkRead(TutorialLearningFlow.Lesson.Resources); deferredScoreLesson = false; break;
            case ContextTutorialKind.Powerup: deferredPowerupLesson = false; break;
            case ContextTutorialKind.Firewall: tutorialLearning.MarkRead(TutorialLearningFlow.Lesson.Firewall); break;
        }
        tutorialLearning.PanelClosed(); SaveTutorialLearning();
    }
    private string LearningCardTitle()
    {
        string title = GetContextTutorialTitle();
        return TutorialLearningEnabled && tutorialLearning != null && tutorialLearning.BasicsInProgress
            ? $"{(int)tutorialLearning.Current + 1}/5 · {title}" : title;
    }
    private void DrawLearningHudFocus(Color accent, float pulse)
    {
        int phase;
        switch (contextTutorialKind)
        {
            case ContextTutorialKind.Parry: phase = 2; break;
            case ContextTutorialKind.GhostDash: phase = 3; break;
            case ContextTutorialKind.Firewall: phase = 4; break;
            case ContextTutorialKind.ScorePickup: phase = 1; break;
            case ContextTutorialKind.BossState:
            case ContextTutorialKind.ArenaEvent: phase = 5; break;
            default: return;
        }
        Rect target = GetInterfaceTutorialTarget(GetHudTopLayout(hudScale), phase);
        target = new Rect(target.x - 5, target.y - 5, target.width + 10, target.height + 10);
        DrawTutorialFrame(target, new Color(accent.r, accent.g, accent.b, .8f + pulse * .15f), 2f);
    }
    private void DrawTutorialPracticeHint()
    {
        if (!TutorialLearningEnabled || tutorialLearning == null || !IsRunActive || Time.timeScale <= 0f ||
            upgradeSelectionOpen || bossLevelTwoIntroTimer > 0f || bossLevelThreeIntroTimer > 0f || bossStateBannerTimer > 0f) return;
        string hint;
        switch (tutorialLearning.Current)
        {
            case TutorialLearningFlow.Phase.Movement: hint = "Movete y rodeá un obstáculo · WASD / Flechas"; break;
            case TutorialLearningFlow.Phase.Dash: hint = tutorialLearning.HasRead(TutorialLearningFlow.Lesson.Dash)
                ? tutorialLearning.State.dashUses >= 2 ? "Dash practicado · seguí moviéndote y buscando rutas"
                : $"Practicá Dash · SHIFT · {tutorialLearning.State.dashUses}/2" : "Conservá una salida mientras explorás"; break;
            case TutorialLearningFlow.Phase.Parry: hint = tutorialLearning.HasRead(TutorialLearningFlow.Lesson.Parry)
                ? "Practicá Parry · ESPACIO / E / clic izquierdo" : "Observá cómo se acerca la anomalía"; break;
            case TutorialLearningFlow.Phase.Resources: hint = "Recogé Datos y observá el puntaje"; break;
            default:
                if (tutorialLearning.State.phaseSeconds > 8f) return;
                hint = "Combiná tus recursos y leé las señales del mapa"; break;
        }
        string text = $"FASE {(int)tutorialLearning.Current + 1}/5 · {hint}";
        Rect rect = new Rect((Screen.width - Mathf.Min(620f, Screen.width - 32f)) * .5f,
            Screen.height - 46f, Mathf.Min(620f, Screen.width - 32f), 30f);
        EnsureTutorialStyles();
        DrawSolidRect(rect, new Color(.012f, .024f, .045f, .88f));
        GUI.Label(rect, text, BuildFittedSingleLineStyle(tutorialHeaderStyle, text, rect.width - 12f, rect.height, 11));
    }
}
