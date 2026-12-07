// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

/// <summary>
/// Holiday: finds what makes a mode lag without opening the Profiler window. Every 5 s while playing, the Console
/// gets one "[Perf]" line: average and worst frame time, then the 8 scripts / engine steps that used the most time.
/// Unity Editor only; builds for the tablet do not include it.
/// </summary>
public class PerfReport : MonoBehaviour
{
    const float Every = 5f;
    const int Top = 8;

    readonly List<(string name, ProfilerRecorder rec)> recorders = new List<(string, ProfilerRecorder)>();
    readonly Dictionary<string, double> totals = new Dictionary<string, double>();
    float nextReport, worstMs;
    double frameMsSum;
    int frames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("[PerfReport]");
        go.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<PerfReport>();
    }

    readonly HashSet<string> watched = new HashSet<string>();

    void OnEnable() { Scan(); nextReport = Time.unscaledTime + Every; }

    // Scripts register their timing marker the first time they run, so look again at every report.
    void Scan()
    {
        // Every script Update / LateUpdate / coroutine, plus the big engine steps (NavMesh, physics, rendering, UI).
        var all = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(all);
        foreach (var h in all)
        {
            var d = ProfilerRecorderHandle.GetDescription(h);
            bool script = d.Category == ProfilerCategory.Scripts && (d.Name.Contains(".Update()") || d.Name.Contains(".LateUpdate()") || d.Name.Contains(".FixedUpdate()") || d.Name.Contains("Coroutine"));   // the editor adds " [Invoke]"
            bool engine = d.Name == "NavMeshManager" || d.Name == "Physics.Simulate" || d.Name == "Camera.Render" || d.Name == "UIEvents.WillRenderCanvases" || d.Name == "Canvas.SendWillRenderCanvases" || d.Name == "GC.Collect";
            if ((script || engine) && watched.Add(d.Name)) recorders.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name)));
        }
    }

    void OnDisable() { foreach (var r in recorders) r.rec.Dispose(); recorders.Clear(); watched.Clear(); }

    void Update()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        frameMsSum += ms; frames++;
        if (ms > worstMs) worstMs = ms;
        foreach (var r in recorders)
            if (r.rec.Valid && r.rec.LastValue > 0)
                totals[r.name] = (totals.TryGetValue(r.name, out var t) ? t : 0) + r.rec.LastValue / 1e6;   // ns -> ms

        if (Time.unscaledTime < nextReport || frames == 0) return;
        string mode = ScreenFlow.GuidedMode ? "Guided" : "Free";
        var top = totals.OrderByDescending(kv => kv.Value).Take(Top).Select(kv => $"{kv.Key} {kv.Value / frames:0.00}ms");
        Debug.Log($"[Perf] {mode}: avg {frameMsSum / frames:0.0} ms/frame ({1000.0 / (frameMsSum / frames):0} fps), worst {worstMs:0} ms | slowest per frame: {string.Join(", ", top)}");
        totals.Clear(); frameMsSum = 0; frames = 0; worstMs = 0;
        nextReport = Time.unscaledTime + Every;
        Scan();
    }
}
#endif
