using System;

public static class ContextTutorialRunGate
{
    // Remember handled offers locally even when completion was loaded from disk.
    // This never writes completion: only the confirmed tutorial close may do that.
    public static bool TryOffer(bool enabled, bool alreadyHandled, Action rememberForThisRun)
    {
        return TryOffer(enabled, alreadyHandled, true, rememberForThisRun);
    }

    public static bool TryOffer(bool enabled, bool alreadyHandled, bool lessonReady, Action rememberForThisRun)
    {
        // Defer unseen cards without consuming them. Seen/disabled cards still populate the run cache.
        if (enabled && !alreadyHandled && !lessonReady) return false;
        rememberForThisRun();
        return enabled && !alreadyHandled;
    }
}
