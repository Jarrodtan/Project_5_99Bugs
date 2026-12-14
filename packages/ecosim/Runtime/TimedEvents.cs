// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System;
using System.Diagnostics;

/// <summary>
/// Holiday (frame spikes): a new day froze the game for 0.25-0.5 s, but the Profiler only showed
/// "Update.ScriptRunBehaviourUpdate". This runs each listener of an event one by one and, when one takes longer than
/// <see cref="WarnMs"/>, writes "[Perf] slow ... listener X.Method: N ms" to the Console, naming the culprit.
/// Same order and behaviour as a normal ?.Invoke().
/// </summary>
public static class TimedEvents
{
    public const double WarnMs = 15;

    public static void Invoke(Action evt, string what)
    {
        if (evt == null) return;
        foreach (Action h in evt.GetInvocationList())
        {
            long t = Stopwatch.GetTimestamp();
            h();
            Report(h, what, t);
        }
    }

    public static void Invoke<T>(Action<T> evt, T arg, string what)
    {
        if (evt == null) return;
        foreach (Action<T> h in evt.GetInvocationList())
        {
            long t = Stopwatch.GetTimestamp();
            h(arg);
            Report(h, what, t);
        }
    }

    static void Report(Delegate h, string what, long start)
    {
        double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        if (ms < WarnMs) return;
        string who = (h.Method.DeclaringType != null ? h.Method.DeclaringType.Name + "." : "") + h.Method.Name;
        UnityEngine.Debug.Log($"[Perf] slow {what} listener {who}: {ms:0} ms", h.Target as UnityEngine.Object);
    }
}
