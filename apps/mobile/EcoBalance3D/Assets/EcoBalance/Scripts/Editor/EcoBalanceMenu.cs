// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// EcoBalance editor menu (Unity top bar &gt; EcoBalance): the team's custom tools in one place, so designers can
/// edit content, check it and make builds without code.
/// </summary>
/// <remarks>
/// Layout (numbers are Unity menu priorities; a gap of 11 or more draws a separator line):
/// <list type="bullet">
/// <item>1: Start Play Mode from Home Screen (PlayFromHome.cs)</item>
/// <item>20-21: Content / Species Creator... (AnimalCreator.cs), Regenerate UI Prefabs (UiPrefabMaker.cs)</item>
/// <item>40-52: Data / open the files edited without code; Validate Story Data (this file)</item>
/// <item>70-71: Build / Android APK, release or development (this file)</item>
/// </list>
/// The runtime modules themselves are the two Unity packages in /packages: EcoSim (simulation core) and
/// ProcAnim (procedural animation).
/// </remarks>
public static class EcoBalanceMenu
{
    const string Root = "Assets/EcoBalance/";
    const string StoryTextPath = Root + "Resources/Guided/StoryText.json";
    const string EventsPath = Root + "Resources/Guided/Events.json";

    // ---------- Data: open the files UX / GD edit ----------

    /// <summary>Every line the player reads (buttons, mascot, cards, HUD, Field Journal).</summary>
    [MenuItem("EcoBalance/Data/Player Text (StoryText.json)", false, 20)]
    static void OpenStoryText() => Open(StoryTextPath);

    /// <summary>The Guided story events (BS / SL ids from the Google Doc).</summary>
    [MenuItem("EcoBalance/Data/Story Events (Events.json)", false, 21)]
    static void OpenEvents() => Open(EventsPath);

    /// <summary>Balance numbers: pacing, missions, fire, starting animals, icons.</summary>
    [MenuItem("EcoBalance/Data/Game Balance (GameTuning)", false, 22)]
    static void OpenTuning() => Select(Root + "Resources/Config/GameTuning.asset");

    /// <summary>HUD layout and colours: tab positions, weather box, Got It button.</summary>
    [MenuItem("EcoBalance/Data/UI Layout and Colours (UiStyle)", false, 23)]
    static void OpenStyle() => Select(Root + "Resources/UI/UiStyle.asset");

    // ---------- Data: Validate ----------

    [System.Serializable] class TextEntry { public string key; public string text; }
    [System.Serializable] class TextFile { public List<TextEntry> lines; }
    [System.Serializable] class EventEntry { public string id; public string story; public string slot; public int fromDay; public int toDay; public string fallbackFor; public string title; public string text; }
    [System.Serializable] class EventFile { public List<EventEntry> events; }

    /// <summary>
    /// Checks StoryText.json and Events.json after an edit and lists every problem in the Console, so a typo is
    /// found in the Editor instead of in a playtest. Checks: valid JSON, duplicate or empty keys / ids, empty text,
    /// story names, slot names, day windows (1-96), and that every fallbackFor names a real event.
    /// </summary>
    [MenuItem("EcoBalance/Data/Validate Story Data", false, 24)]
    static void Validate()
    {
        var problems = new List<string>();

        // StoryText.json
        TextFile text = null;
        try { text = JsonUtility.FromJson<TextFile>(File.ReadAllText(StoryTextPath)); }
        catch (System.Exception e) { problems.Add($"StoryText.json is not valid JSON: {e.Message}"); }
        int lines = 0;
        if (text?.lines != null)
        {
            var seen = new HashSet<string>();
            foreach (var e in text.lines)
            {
                lines++;
                if (string.IsNullOrWhiteSpace(e.key)) { problems.Add($"StoryText.json: entry {lines} has no key."); continue; }
                if (!seen.Add(e.key)) problems.Add($"StoryText.json: key '{e.key}' is listed twice (only the first is used).");
                if (string.IsNullOrWhiteSpace(e.text)) problems.Add($"StoryText.json: '{e.key}' has empty text (the game shows its built-in line).");
            }
        }

        // Events.json
        EventFile events = null;
        try { events = JsonUtility.FromJson<EventFile>(File.ReadAllText(EventsPath)); }
        catch (System.Exception e) { problems.Add($"Events.json is not valid JSON: {e.Message}"); }
        int count = 0;
        if (events?.events != null)
        {
            var ids = new HashSet<string>(events.events.Where(e => !string.IsNullOrEmpty(e.id)).Select(e => e.id));
            var seen = new HashSet<string>();
            string[] stories = { "any", "BlueSheep", "SnowLeopard", "prey", "Prey", "predator", "Predator" };
            string[] slots = { "", "scheduled", "conditional", "flexible" };
            foreach (var e in events.events)
            {
                count++;
                string id = string.IsNullOrEmpty(e.id) ? $"(event {count})" : e.id;
                if (string.IsNullOrEmpty(e.id)) problems.Add($"Events.json: event {count} has no id (it is skipped in game).");
                else if (!seen.Add(e.id)) problems.Add($"Events.json: id '{e.id}' is used twice.");
                if (!stories.Contains(e.story ?? "any")) problems.Add($"Events.json {id}: story '{e.story}' should be any, BlueSheep, SnowLeopard, prey or predator.");
                if (!slots.Contains(e.slot ?? "")) problems.Add($"Events.json {id}: slot '{e.slot}' should be scheduled, conditional or flexible.");
                if (e.fromDay < 0 || e.fromDay > 96 || e.toDay < 0 || e.toDay > 96) problems.Add($"Events.json {id}: days {e.fromDay}-{e.toDay} are outside 1-96.");
                if (e.toDay > 0 && e.toDay < e.fromDay) problems.Add($"Events.json {id}: toDay {e.toDay} is before fromDay {e.fromDay}.");
                if (!string.IsNullOrEmpty(e.fallbackFor) && !ids.Contains(e.fallbackFor)) problems.Add($"Events.json {id}: fallbackFor '{e.fallbackFor}' is not an event id.");
                if (string.IsNullOrWhiteSpace(e.title)) problems.Add($"Events.json {id}: no title.");
            }
        }

        foreach (var p in problems) Debug.LogWarning("[Validate] " + p);
        string summary = problems.Count == 0
            ? $"All good: {lines} text lines and {count} events checked."
            : $"{problems.Count} problem(s) found in {lines} text lines and {count} events. See the Console.";
        Debug.Log("[Validate] " + summary);
        EditorUtility.DisplayDialog("Validate Story Data", summary, "OK");
    }

    // ---------- Build ----------

    /// <summary>Release APK for the tablet: test hotkeys off. Output: Build/Android/EcoBalance.apk.</summary>
    [MenuItem("EcoBalance/Build/Android APK (Release)", false, 80)]
    static void BuildRelease() => BuildAndroid(BuildOptions.None, "Build/Android/EcoBalance.apk");

    /// <summary>Development APK: test hotkeys (N, M, 5, B, P, Y), debug overlay, Profiler auto-connect. Output: Build/Android/EcoBalance-dev.apk.</summary>
    [MenuItem("EcoBalance/Build/Android APK (Development, test keys on)", false, 81)]
    static void BuildDev() => BuildAndroid(BuildOptions.Development | BuildOptions.ConnectWithProfiler, "Build/Android/EcoBalance-dev.apk");   // Profiler auto-connects on launch

    /// <summary>Builds every scene enabled in Build Profiles and shows the result. Never closes the Editor.</summary>
    static void BuildAndroid(BuildOptions options, string output)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) { EditorUtility.DisplayDialog("Build", "No scenes are enabled in Build Profiles.", "OK"); return; }
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes, locationPathName = output, target = BuildTarget.Android, options = options,
        });
        bool ok = report.summary.result == BuildResult.Succeeded;
        string msg = ok ? $"Built {output} ({report.summary.totalSize / 1048576} MB)." : $"Build {report.summary.result}: {report.summary.totalErrors} error(s). See the Console.";
        Debug.Log("[Build] " + msg);
        if (EditorUtility.DisplayDialog("Build", msg, ok ? "Show file" : "OK") && ok) EditorUtility.RevealInFinder(output);
    }

    // ---------- helpers ----------

    /// <summary>Selects an asset so the Inspector shows it.</summary>
    static void Select(string path)
    {
        var a = AssetDatabase.LoadAssetAtPath<Object>(path);
        if (a == null) { Debug.LogWarning($"[EcoBalance] Not found: {path}"); return; }
        Selection.activeObject = a;
        EditorGUIUtility.PingObject(a);
    }

    /// <summary>Opens a text asset in the external editor (and selects it).</summary>
    static void Open(string path)
    {
        Select(path);
        var a = AssetDatabase.LoadAssetAtPath<Object>(path);
        if (a != null) AssetDatabase.OpenAsset(a);
    }
}
