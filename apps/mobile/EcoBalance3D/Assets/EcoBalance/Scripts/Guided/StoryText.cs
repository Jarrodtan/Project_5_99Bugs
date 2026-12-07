// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holiday: every line of story text UX/GD may want to change, in one file they edit without code:
/// Assets/EcoBalance/Resources/Guided/StoryText.json  ({"lines":[{"key":"GE-M05","text":"..."}, ...]}).
/// Keys follow the research doc's IDs where it has them (FE-M01, GE-M05, ...). The code keeps the doc's text as a
/// fallback, so a missing key, a typo in the JSON or a missing file never breaks the game; it just uses the default.
/// Note: a recorded voice clip is matched to its exact line, so a changed line plays without the recording.
/// </summary>
public static class StoryText
{
    public const string ResourcePath = "Guided/StoryText";

    [Serializable] class Line { public string key; public string text; }
    [Serializable] class File { public List<Line> lines = new List<Line>(); }

    static Dictionary<string, string> map;

    static void Load()
    {
        map = new Dictionary<string, string>();
        var asset = Resources.Load<TextAsset>(ResourcePath);
        if (asset == null) return;
        try
        {
            var f = JsonUtility.FromJson<File>(asset.text);
            if (f?.lines != null)
                foreach (var l in f.lines)
                    if (!string.IsNullOrEmpty(l.key) && !string.IsNullOrEmpty(l.text)) map[l.key] = l.text;
        }
        catch (Exception e) { Debug.LogWarning($"[StoryText] {ResourcePath}.json could not be read, using the built-in text: {e.Message}"); }
    }

    /// <summary>The text for <paramref name="key"/> from StoryText.json, else <paramref name="fallback"/>.</summary>
    public static string Get(string key, string fallback)
    {
        if (map == null)
        {
            // Unity forbids Resources.Load while it is loading a scene / deserialising: use the built-in text then
            // and try the file again on the next call.
            try { Load(); }
            catch (UnityException) { map = null; return fallback; }
        }
        return map.TryGetValue(key, out var t) ? t : fallback;
    }

    /// <summary>Text with live numbers: the JSON line uses {0}, {1}, ... where the numbers go
    /// (e.g. "She is expecting a baby in {0} days."). A broken line falls back to the built-in one.</summary>
    public static string Format(string key, string fallback, params object[] args)
    {
        try { return string.Format(Get(key, fallback), args); }
        catch (FormatException) { return string.Format(fallback, args); }
    }

    /// <summary>Several keyed lines in order (e.g. the mascot's intro lines).</summary>
    public static string[] Lines(params (string key, string fallback)[] lines)
    {
        var r = new string[lines.Length];
        for (int i = 0; i < lines.Length; i++) r[i] = Get(lines[i].key, lines[i].fallback);
        return r;
    }

    /// <summary>Re-read the file (e.g. after editing it during Play).</summary>
    public static void Reload() => map = null;
}
