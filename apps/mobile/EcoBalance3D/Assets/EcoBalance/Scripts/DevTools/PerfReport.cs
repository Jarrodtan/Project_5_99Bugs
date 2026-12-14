// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

/// <summary>
/// Holiday: finds what makes a mode lag without opening the Profiler window.
/// - Every 5 s: one "[Perf]" line with average and worst frame time and the markers that cost the most on average.
/// - Holiday (frame spikes): averages hid the freezes (avg 4-7 ms, worst 0.5-1.9 s). Now every frame slower than
///   SpikeMs logs "[Perf] SPIKE" right away with what ran IN THAT FRAME (top markers, GC memory, objects made),
///   and the 5 s line repeats the breakdown of its worst frame.
/// Watched: every script marker (Update, coroutines, Start/Awake, events), NavMesh/AI, loading, physics, UI,
/// rendering, Instantiate/Destroy and GC. Unity Editor only; tablet builds do not include it.
/// </summary>
public class PerfReport : MonoBehaviour
{
    const float Every = 5f;
    const int Top = 8;
    const int SpikeTop = 6;
    const float SpikeMs = 100f;   // a frame this slow is a visible hitch

    static readonly HashSet<string> EngineMarkers = new HashSet<string>
    {
        "NavMeshManager", "Physics.Simulate", "Physics.SyncTransforms", "Camera.Render", "UIEvents.WillRenderCanvases",
        "Canvas.SendWillRenderCanvases", "GC.Collect", "Instantiate", "Destroy", "CoroutinesDelayedCalls",
        "Loading.ReadObject", "Loading.AwakeFromLoad", "Shader.CreateGPUProgram", "Mesh.UploadMeshData",
        "PostLateUpdate.FinishFrameRendering", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate",
        "Update.ScriptRunDelayedDynamicFrameRate", "Initialization.PlayerUpdateTime"
    };

    readonly List<(string name, ProfilerRecorder rec)> recorders = new List<(string, ProfilerRecorder)>();
    readonly HashSet<string> watched = new HashSet<string>();
    readonly Dictionary<string, double> totals = new Dictionary<string, double>();
    readonly List<(string name, double ms)> frameMarkers = new List<(string, double)>();
    ProfilerRecorder gcBytes, gcCount;

    float nextReport, worstMs;
    int skipFrames;      // frames not measured: the one after a Scan (the Scan itself costs 300-500 ms)
    int reports;
    string worstDetail = "";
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

    // Holiday (frame spikes): the Console markers stop at "Update.ScriptRunBehaviourUpdate". The Editor's own Profiler
    // knows which script it was, so PerfReport records with it and, on a spike, walks that frame's call tree and logs
    // "[Perf] CULPRIT ..." with the path of the biggest calls. Editor only; costs a little while recording.
    // Off for submission: set to true again only while hunting a spike in the Editor.
    const bool FindCulprit = false;
    int culpritFrame = -1, culpritTries;
    float culpritMs;

    void OnEnable()
    {
        if (FindCulprit) { UnityEditorInternal.ProfilerDriver.enabled = true; UnityEngine.Profiling.Profiler.enabled = true; }
        gcBytes = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
        Scan();
        skipFrames = 3;
        nextReport = Time.unscaledTime + Every;
    }

    void OnDisable()
    {
        if (FindCulprit) UnityEditorInternal.ProfilerDriver.enabled = false;
        foreach (var r in recorders) r.rec.Dispose();
        recorders.Clear(); watched.Clear();
        gcBytes.Dispose(); gcCount.Dispose();
    }

    // Scripts register their marker the first time they run, so look again at every report.
    void Scan()
    {
        var all = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(all);
        foreach (var h in all)
        {
            var d = ProfilerRecorderHandle.GetDescription(h);
            // Every script marker (not only Update): a coroutine, Start or an event handler (e.g. World.Built) can
            // freeze a frame too. Plus AI (NavMesh bakes), loading and the big engine steps.
            bool want = d.Category == ProfilerCategory.Scripts || d.Category == ProfilerCategory.Ai
                        || d.Category == ProfilerCategory.Loading || EngineMarkers.Contains(d.Name);
            // Only TIME markers: "Object.Register", "Component.SetGameObject" etc. are object COUNTS, which printed as
            // impossible numbers (billions of ms). Main thread only: NavMesh bakes on worker threads don't freeze a frame,
            // and summing every worker thread showed 28 s inside a 2.5 s frame.
            if (d.UnitType != ProfilerMarkerDataUnit.TimeNanoseconds) continue;
            if (want && watched.Add(d.Name))
                recorders.Add((d.Name, ProfilerRecorder.StartNew(d.Category, d.Name, 1, ProfilerRecorderOptions.Default | ProfilerRecorderOptions.CollectOnlyOnCurrentThread)));
        }
    }

    // ProfilerRecorder.LastValue is the previous finished frame, and unscaledDeltaTime read in Update is that
    // same frame's length, so the markers below belong to the frame being measured.
    void Update()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        if (skipFrames > 0) { skipFrames--; return; }
        frameMsSum += ms; frames++;

        frameMarkers.Clear();
        foreach (var r in recorders)
        {
            if (!r.rec.Valid) continue;
            long ns = r.rec.LastValue;
            if (ns <= 0) continue;
            double m = ns / 1e6;
            if (m > ms * 1.5f + 5f) continue;   // impossible on the main thread: a counter, not a time
            totals[r.name] = (totals.TryGetValue(r.name, out var t) ? t : 0) + m;
            frameMarkers.Add((r.name, m));
        }

        if (ms > worstMs || ms >= SpikeMs)
        {
            string detail = FrameDetail(ms);
            if (ms > worstMs) { worstMs = ms; worstDetail = detail; }
            if (ms >= SpikeMs && FindCulprit && culpritFrame < 0) { culpritFrame = UnityEditorInternal.ProfilerDriver.lastFrameIndex; culpritMs = ms; culpritTries = 0; }
            if (ms >= SpikeMs) Debug.Log($"[Perf] SPIKE {Mode()} frame {Time.frameCount - 1}: {ms:0} ms | {detail}");
        }

        if (culpritFrame >= 0) TryLogCulprit();
        if (Time.unscaledTime < nextReport || frames == 0) return;
        var top = totals.OrderByDescending(kv => kv.Value).Take(Top).Select(kv => $"{kv.Key} {kv.Value / frames:0.00}ms");
        Debug.Log($"[Perf] {Mode()}: avg {frameMsSum / frames:0.0} ms/frame ({1000.0 / (frameMsSum / frames):0} fps), " +
                  $"worst {worstMs:0} ms | slowest per frame: {string.Join(", ", top)}\n  worst frame: {worstDetail}");
        totals.Clear(); frameMsSum = 0; frames = 0; worstMs = 0; worstDetail = "";
        nextReport = Time.unscaledTime + Every;
        // Holiday (frame spikes): rescanning every marker froze a frame for 300-500 ms every 5 s, so PerfReport made the
        // very spikes it reported (300-500 ms each). Scan at start and once more at 10 s, then never again.
        if (++reports == 2) { Scan(); skipFrames = 3; }   // one rescan at 10 s only; its cost can land a frame or two later
    }

    // Follows the biggest call at each level of the spike frame's call tree (Hierarchy view of the Profiler).
    void TryLogCulprit()
    {
        // The slow frame is one of the last few recorded; pick the longest of them.
        int last = UnityEditorInternal.ProfilerDriver.lastFrameIndex;
        UnityEditor.Profiling.HierarchyFrameDataView best = null;
        float bestMs = 0f;
        for (int f = Mathf.Max(UnityEditorInternal.ProfilerDriver.firstFrameIndex, culpritFrame - 2); f <= last && f >= 0; f++)
        {
            var v = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0,
                UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime, false);
            if (v == null || !v.valid) { v?.Dispose(); continue; }
            float total = v.frameTimeMs;
            if (total > bestMs) { best?.Dispose(); best = v; bestMs = total; } else v.Dispose();
        }
        if (best == null || bestMs < SpikeMs * 0.8f)
        {
            best?.Dispose();
            if (++culpritTries > 10) culpritFrame = -1;   // data never arrived; give up on this one
            return;
        }
        var sb = new StringBuilder();
        var kids = new List<int>();
        int col = UnityEditor.Profiling.HierarchyFrameDataView.columnTotalTime;
        int id = best.GetRootItemID();
        for (int depth = 0; depth < 12; depth++)
        {
            kids.Clear();
            best.GetItemChildren(id, kids);
            if (kids.Count == 0) break;
            kids.Sort((x, y) => best.GetItemColumnDataAsFloat(y, col).CompareTo(best.GetItemColumnDataAsFloat(x, col)));
            int top = kids[0];
            float topMs = best.GetItemColumnDataAsFloat(top, col);
            float second = kids.Count > 1 ? best.GetItemColumnDataAsFloat(kids[1], col) : 0f;
            string secondName = kids.Count > 1 ? best.GetItemName(kids[1]) : "";
            if (topMs < 5f) break;
            sb.Append(depth == 0 ? "" : " > ").Append(best.GetItemName(top)).Append(' ').Append(topMs.ToString("0")).Append("ms");
            if (second >= 20f) sb.Append(" (next: ").Append(secondName).Append(' ').Append(second.ToString("0")).Append("ms)");
            id = top;
        }
        Debug.Log($"[Perf] CULPRIT {Mode()} {bestMs:0} ms frame: {sb}");
        best.Dispose();
        culpritFrame = -1;
    }

    static string Mode() => ScreenFlow.GuidedMode ? "Guided" : "Free";

    // Top markers of the measured frame, its garbage, and a warning when no watched marker explains it.
    string FrameDetail(float frameMs)
    {
        var sb = new StringBuilder();
        var top = frameMarkers.OrderByDescending(f => f.ms).Take(SpikeTop).ToList();
        sb.Append(top.Count == 0 ? "no marker ran" : string.Join(", ", top.Select(f => $"{f.name} {f.ms:0.0}ms")));
        if (gcBytes.Valid) sb.Append($" | GC {gcBytes.LastValue / 1024f:0} KB in {(gcCount.Valid ? gcCount.LastValue : 0)} allocs");
        // Markers nest (Update.ScriptRunBehaviourUpdate holds every X.Update()), so the biggest one is the best guess.
        double biggest = top.Count > 0 ? top[0].ms : 0;
        if (frameMs >= SpikeMs && biggest < frameMs * 0.3f)
            sb.Append($" | only {biggest:0} of {frameMs:0} ms explained: the editor itself, a scene load, or an un-marked engine step. Open the Profiler on this frame");
        return sb.ToString();
    }
}
#endif
