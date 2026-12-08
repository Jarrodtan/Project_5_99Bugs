// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using UnityEngine;

/// <summary>
/// Release builds only show warnings and errors in the log. Debug.Log lines (about 100 across the scripts)
/// still print in the Editor and in Development builds, but in a Release APK they are skipped,
/// so the tablet does not spend time writing them.
/// </summary>
public static class ReleaseLogFilter
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Apply()
    {
        Debug.unityLogger.filterLogType = Debug.isDebugBuild ? LogType.Log : LogType.Warning;
    }
}
