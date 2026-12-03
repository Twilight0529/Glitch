using System;

// Active gameplay time only: reading a card or sitting in pause never counts as practice.
public sealed class TutorialLearningFlow
{
    public enum Phase { Movement, Dash, Parry, Resources, Integration }
    public enum Lesson { Movement, Dash, Parry, Resources, Firewall, World }
    [Serializable]
    public sealed class Progress
    {
        public int phase, readMask;
        public float phaseSeconds, practiceSeconds, movementSeconds;
        public float quietSeconds = LessonGapSeconds;
        public int dashUses, parryAttempts, parrySuccesses, pickups;
    }
    public const float LessonGapSeconds = 8f;
    public const float MinimumReadSeconds = 1.25f;
    public Progress State { get; }
    public Phase Current => (Phase)State.phase;
    public float QuietSeconds => State.quietSeconds;
    public bool BasicsInProgress => Current < Phase.Integration;

    public TutorialLearningFlow(Progress progress = null)
    {
        State = progress ?? new Progress();
        State.phase = Math.Max(0, Math.Min(4, State.phase));
        State.phaseSeconds = Clean(State.phaseSeconds);
        State.practiceSeconds = Clean(State.practiceSeconds);
        State.movementSeconds = Clean(State.movementSeconds);
        State.quietSeconds = Math.Min(LessonGapSeconds, Clean(State.quietSeconds));
        State.dashUses = Math.Max(0, State.dashUses);
        State.parryAttempts = Math.Max(0, State.parryAttempts);
        State.parrySuccesses = Math.Max(0, State.parrySuccesses);
        State.pickups = Math.Max(0, State.pickups);
    }
    public bool HasRead(Lesson lesson) => (State.readMask & (1 << (int)lesson)) != 0;
    public void MarkRead(Lesson lesson) { State.readMask |= 1 << (int)lesson; }
    public void PanelClosed() { State.quietSeconds = 0f; }
    public void DashUsed() { if (HasRead(Lesson.Dash)) State.dashUses = Math.Min(1000, State.dashUses + 1); }
    public void ParryAttempted() { if (HasRead(Lesson.Parry)) State.parryAttempts = Math.Min(1000, State.parryAttempts + 1); }
    public void ParrySucceeded() { if (HasRead(Lesson.Parry)) State.parrySuccesses = Math.Min(1000, State.parrySuccesses + 1); }
    public void PickupCollected() { State.pickups = Math.Min(1000000, State.pickups + 1); }

    public bool Tick(float activeSeconds, bool actuallyMoving)
    {
        if (float.IsNaN(activeSeconds) || float.IsInfinity(activeSeconds) || activeSeconds <= 0) return false;
        float dt = Math.Min(activeSeconds, 0.25f); // A hitch does not skip an entire practice window.
        State.quietSeconds = Math.Min(LessonGapSeconds, State.quietSeconds + dt); State.phaseSeconds += dt;
        Lesson currentLesson = Current == Phase.Movement ? Lesson.Movement : Current == Phase.Dash ? Lesson.Dash :
            Current == Phase.Parry ? Lesson.Parry : Current == Phase.Resources ? Lesson.Resources : Lesson.World;
        if (HasRead(currentLesson)) State.practiceSeconds += dt;
        if (actuallyMoving && HasRead(Lesson.Movement)) State.movementSeconds += dt;
        bool advance = false;
        switch (Current)
        {
            case Phase.Movement:
                advance = HasRead(Lesson.Movement) && State.practiceSeconds >= 10f && State.movementSeconds >= 3f; break;
            case Phase.Dash:
                advance = HasRead(Lesson.Dash) && State.practiceSeconds >= 12f &&
                    (State.dashUses >= 2 || State.practiceSeconds >= 26f); break;
            case Phase.Parry:
                advance = HasRead(Lesson.Parry) && State.practiceSeconds >= 12f &&
                    (State.parrySuccesses >= 1 || State.parryAttempts >= 2 || State.practiceSeconds >= 30f); break;
            case Phase.Resources:
                advance = HasRead(Lesson.Resources) && State.practiceSeconds >= 12f &&
                    (State.pickups > 0 || State.practiceSeconds >= 30f); break;
        }
        if (!advance) return false;
        State.phase++; State.phaseSeconds = 0f; State.practiceSeconds = 0f;
        return true; // At most one phase per tick; every phase has its own gameplay window.
    }
    public bool CanOffer(Lesson lesson, bool urgent = false)
    {
        bool phaseReady = lesson == Lesson.Movement ||
            lesson == Lesson.Dash && Current >= Phase.Dash ||
            lesson == Lesson.Parry && Current >= Phase.Parry ||
            (lesson == Lesson.Resources || lesson == Lesson.Firewall) && Current >= Phase.Resources ||
            lesson == Lesson.World && Current == Phase.Integration;
        return phaseReady && (urgent || QuietSeconds >= LessonGapSeconds);
    }
    private static float Clean(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(0f, Math.Min(value, 86400f));
}
