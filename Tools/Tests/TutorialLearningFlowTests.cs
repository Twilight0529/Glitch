using System;
using System.Collections.Generic;

internal static class TutorialLearningFlowTests
{
    private static int checks;
    private static void Check(bool condition, string name)
    { if (!condition) throw new Exception(name); checks++; }
    private static void Play(TutorialLearningFlow flow, float seconds, bool moving = true)
    { for (int i = 0; i < (int)(seconds * 4); i++) flow.Tick(.25f, moving); }
    private static TutorialLearningFlow At(TutorialLearningFlow.Phase phase) =>
        new TutorialLearningFlow(new TutorialLearningFlow.Progress { phase = (int)phase });

    private static int Main()
    {
        var flow = new TutorialLearningFlow();
        Check(flow.Current == TutorialLearningFlow.Phase.Movement, "New players start with movement only.");
        Check(!flow.CanOffer(TutorialLearningFlow.Lesson.Dash) && !flow.CanOffer(TutorialLearningFlow.Lesson.World), "Advanced lessons wait for their phases.");
        Play(flow, 20); Check(flow.Current == TutorialLearningFlow.Phase.Movement, "Time alone never confirms a lesson.");
        flow.MarkRead(TutorialLearningFlow.Lesson.Movement); flow.PanelClosed();
        Play(flow, 7, false); Check(!flow.CanOffer(TutorialLearningFlow.Lesson.Movement), "Seven seconds cannot trigger another ordinary card.");
        Play(flow, 3, false); Check(flow.Current == TutorialLearningFlow.Phase.Movement, "Standing still is not movement practice.");
        Play(flow, 3); Check(flow.Current == TutorialLearningFlow.Phase.Dash, "Real movement plus practice unlocks dash.");
        Check(flow.State.practiceSeconds == 0, "Every new phase starts its own practice clock.");
        flow.DashUsed(); Check(flow.State.dashUses == 0, "Actions before their lesson are not treated as trained mastery.");
        Play(flow, 30); flow.MarkRead(TutorialLearningFlow.Lesson.Dash); flow.DashUsed(); flow.DashUsed();
        flow.Tick(.25f, true); Check(flow.Current == TutorialLearningFlow.Phase.Dash, "Waiting before reading cannot skip practice after reading.");
        Play(flow, 11.5f); Check(flow.Current == TutorialLearningFlow.Phase.Dash, "Two dashes do not skip the minimum gameplay window.");
        flow.Tick(.25f,true); Check(flow.Current == TutorialLearningFlow.Phase.Parry, "Two dashes plus twelve seconds advance.");
        flow.MarkRead(TutorialLearningFlow.Lesson.Parry); flow.ParryAttempted();
        Play(flow,12); Check(flow.Current == TutorialLearningFlow.Phase.Parry, "One attempted parry does not imply success.");
        flow.ParrySucceeded(); flow.Tick(.25f,true);
        Check(flow.Current == TutorialLearningFlow.Phase.Resources, "A confirmed hit with enough practice advances.");
        flow.MarkRead(TutorialLearningFlow.Lesson.Resources); flow.PickupCollected();
        Play(flow,11.75f); Check(flow.Current == TutorialLearningFlow.Phase.Resources, "A pickup does not immediately advance the resource lesson.");
        flow.Tick(.25f,true); Check(flow.Current == TutorialLearningFlow.Phase.Integration, "Resources get their own practice window.");
        flow.PanelClosed(); Check(!flow.CanOffer(TutorialLearningFlow.Lesson.World), "New world lessons still have spacing.");
        Check(flow.CanOffer(TutorialLearningFlow.Lesson.World,true), "An imminent breach may bypass spacing after basics.");
        Play(flow,8); Check(flow.CanOffer(TutorialLearningFlow.Lesson.World), "Eight active seconds permit another ordinary card.");
        var novice=At(TutorialLearningFlow.Phase.Parry);
        Check(!novice.CanOffer(TutorialLearningFlow.Lesson.World,true), "Urgency cannot silently skip the core curriculum.");
        novice.MarkRead(TutorialLearningFlow.Lesson.Parry); novice.ParryAttempted(); novice.ParryAttempted(); Play(novice,12);
        Check(novice.Current == TutorialLearningFlow.Phase.Resources, "Two real attempts suffice without demanding a perfect hit.");
        var fallback=At(TutorialLearningFlow.Phase.Parry); fallback.MarkRead(TutorialLearningFlow.Lesson.Parry);
        Play(fallback,30); Check(fallback.Current==TutorialLearningFlow.Phase.Resources, "A bounded practice fallback avoids permanently blocking struggling learners.");
        var dashFallback=At(TutorialLearningFlow.Phase.Dash); dashFallback.MarkRead(TutorialLearningFlow.Lesson.Dash);
        Play(dashFallback,26); Check(dashFallback.Current==TutorialLearningFlow.Phase.Parry, "Dash practice has a bounded fallback too.");
        var paused=At(TutorialLearningFlow.Phase.Dash); paused.MarkRead(TutorialLearningFlow.Lesson.Dash); paused.PanelClosed();
        for(int i=0;i<100;i++)paused.Tick(0,true);
        Check(paused.State.practiceSeconds==0 && paused.QuietSeconds==0, "Paused or reading time never counts.");
        paused.Tick(float.NaN,true); paused.Tick(float.PositiveInfinity,true); paused.Tick(-2,true);
        Check(paused.State.practiceSeconds==0, "Invalid clock values do not advance learning.");
        paused.Tick(100,true); Check(paused.State.practiceSeconds==.25f, "One frame hitch cannot skip phases.");
        paused.DashUsed(); Play(paused,4);
        var resumed=new TutorialLearningFlow(new TutorialLearningFlow.Progress {
            phase=paused.State.phase, readMask=paused.State.readMask, phaseSeconds=paused.State.phaseSeconds,
            practiceSeconds=paused.State.practiceSeconds, movementSeconds=paused.State.movementSeconds,
            dashUses=paused.State.dashUses, quietSeconds=paused.State.quietSeconds });
        Check(resumed.Current==paused.Current && resumed.State.practiceSeconds==paused.State.practiceSeconds && resumed.State.dashUses==1,
            "The checkpoint retains partial practice across defeat and restart.");
        Check(resumed.QuietSeconds==paused.QuietSeconds, "Restart does not erase the gap between lessons.");
        var corrupt=new TutorialLearningFlow(new TutorialLearningFlow.Progress {phase=99,practiceSeconds=float.NaN,movementSeconds=-5});
        Check(corrupt.Current==TutorialLearningFlow.Phase.Integration && corrupt.State.practiceSeconds==0 && corrupt.State.movementSeconds==0,
            "Corrupt progress is sanitized.");
        var handled=new HashSet<string>();
        Check(!ContextTutorialRunGate.TryOffer(true,false,false,()=>handled.Add("dash")) && handled.Count==0,
            "A paced-out lesson is not consumed in the run cache.");
        Check(ContextTutorialRunGate.TryOffer(true,false,true,()=>handled.Add("dash")) && handled.Contains("dash"),
            "The same unseen lesson remains available when its phase opens.");
        Check(!ContextTutorialRunGate.TryOffer(true,true,false,()=>handled.Add("movement")) && handled.Contains("movement"),
            "Persisted completion populates the cache even while other lessons are deferred.");
        Check(!ContextTutorialRunGate.TryOffer(false,false,false,()=>handled.Add("disabled")), "Disabled tutorials remain disabled.");
        var independent=At(TutorialLearningFlow.Phase.Integration); independent.MarkRead(TutorialLearningFlow.Lesson.Firewall); independent.PanelClosed();
        Play(independent,8); Check(independent.CanOffer(TutorialLearningFlow.Lesson.World), "An unavailable or unused Firewall never blocks world lessons forever.");
        Console.WriteLine("Tutorial learning: "+checks+" checks passed."); return 0;
    }
}
