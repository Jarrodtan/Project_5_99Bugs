using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;

// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong

/// <summary>
/// Pre-fills the TextMeshPro font atlases with every character the game uses, so no glyph has to be
/// rasterised at runtime (this caused 100-770 ms frame spikes in TMP.TryAddCharacter).
/// <para>The font assets stay in Dynamic mode with "Clear Dynamic Data On Build" turned off: the pre-filled
/// glyphs ship with the build (behaving like a Static atlas), and any character added to the JSON later is
/// still generated on demand, so text never shows a missing-glyph box.</para>
/// Symbols the game fonts lack (arrows, stars, ticks) are pre-filled into TextMesh Pro's global fallback fonts.
/// Menu: EcoBalance/Fonts.
/// </summary>
public static class FontAtlasTool
{
    const string FontFolder = "Assets/EcoBalance/Art & Design/Fonts";
    const string TextFolder = "Assets/EcoBalance/Resources/Guided";   // StoryText.json, Events.json
    const string ScriptFolder = "Assets/EcoBalance/Scripts";
    const string ContentFolder = "Assets/EcoBalance";                  // scenes and prefabs

    // Always included besides printable ASCII: common typographic marks, so new UI copy can use them safely.
    // Only symbols the game fonts or fallback can draw belong here; anything else comes from the scanned text.
    const string BaseCharacters = "°·•–—‘’“”…×";

    [MenuItem("EcoBalance/Fonts/Pre-fill Font Atlases", false, 60)]
    public static void PrefillAtlases()
    {
        string characters = CollectCharacters();
        var report = new StringBuilder($"[Fonts] {characters.Length} characters collected.\n");

        // 1. Game fonts. Symbols a font file does not contain (arrows, stars, ticks) are left for step 2.
        var notInGameFonts = new SortedSet<char>();
        foreach (var font in LoadFontAssets())
        {
            string missing = Prefill(font, characters, report);
            foreach (char c in missing) notInGameFonts.Add(c);
        }

        // 2. TMP global fallback fonts (Project Settings > TextMesh Pro), which draw those symbols instead.
        if (notInGameFonts.Count > 0)
            foreach (var fallback in GlobalFallbacks())
                if (fallback.atlasPopulationMode == AtlasPopulationMode.Dynamic)   // Static ones cannot take new glyphs
                    Prefill(fallback, new string(notInGameFonts.ToArray()), report);

        string noFont = new string(characters.Where(c => !CanDraw(c)).ToArray());
        if (noFont.Length > 0)
            report.AppendLine($"  No font can draw (shows as a box, replace in the text): {Describe(noFont)}");

        AssetDatabase.SaveAssets();
        Debug.Log(report.ToString());
    }

    [MenuItem("EcoBalance/Fonts/Check Missing Characters", false, 61)]
    public static void CheckMissing()
    {
        string characters = CollectCharacters();
        var report = new StringBuilder();

        // A character is fine if the game font or one of the global fallback fonts already has it.
        foreach (var font in LoadFontAssets())
        {
            var missing = characters.Where(c => !font.characterLookupTable.ContainsKey(c) && !InFallback(c)).ToArray();
            if (missing.Length > 0) report.AppendLine($"  {font.name}: {Describe(new string(missing))}");
        }

        if (report.Length > 0)
            Debug.LogWarning("[Fonts] Characters used in game text but not pre-filled:\n" + report +
                             "Run EcoBalance/Fonts/Pre-fill Font Atlases. If a character stays listed, no font has it: replace it in the text.");
        else
            Debug.Log("[Fonts] All characters used in game text are pre-filled (game fonts or fallback).");
    }

    /// <summary>Adds the characters to a Dynamic font asset and keeps them in the build. Returns those the font file lacks.</summary>
    static string Prefill(TMP_FontAsset font, string characters, StringBuilder report)
    {
        if (font.atlasPopulationMode != AtlasPopulationMode.Dynamic)
        {
            report.AppendLine($"  {font.name}: skipped (not Dynamic, source font not available).");
            return "";
        }

        font.isMultiAtlasTexturesEnabled = true;   // a second atlas page is added if the first is full
        font.TryAddCharacters(characters);
        SetClearDynamicDataOnBuild(font, false);   // keep the pre-filled glyphs in the build
        EditorUtility.SetDirty(font);

        // Computed here, because TryAddCharacters also reports characters that were already in the atlas.
        string missing = new string(characters.Where(c => !font.characterLookupTable.ContainsKey(c)).ToArray());

        report.AppendLine($"  {font.name}: {font.characterTable.Count} characters, {font.atlasTextures.Length} atlas page(s)" +
                          (string.IsNullOrEmpty(missing) ? "." : $", not in this font file: {Describe(missing)}"));
        return missing;
    }

    /// <summary>
    /// TMP global fallback fonts and their own fallbacks, in search order. The default LiberationSans SDF is Static
    /// and hands missing characters on to "LiberationSans SDF - Fallback", which is the Dynamic one we can fill.
    /// </summary>
    static IEnumerable<TMP_FontAsset> GlobalFallbacks()
    {
        var result = new List<TMP_FontAsset>();
        var queue = new Queue<TMP_FontAsset>(TMP_Settings.fallbackFontAssets?.Where(f => f != null)
                                             ?? Enumerable.Empty<TMP_FontAsset>());
        while (queue.Count > 0)
        {
            var font = queue.Dequeue();
            if (result.Contains(font)) continue;
            result.Add(font);
            foreach (var next in font.fallbackFontAssetTable ?? new List<TMP_FontAsset>())
                if (next != null) queue.Enqueue(next);
        }
        return result;
    }

    static bool InFallback(char c) => GlobalFallbacks().Any(f => f.characterLookupTable.ContainsKey(c));

    static bool CanDraw(char c) =>
        LoadFontAssets().Any(f => f.characterLookupTable.ContainsKey(c)) || InFallback(c);

    static IEnumerable<TMP_FontAsset> LoadFontAssets() =>
        AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { FontFolder })
            .Select(guid => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid)))
            .Where(font => font != null);

    /// <summary>Gathers every distinct character from the base set, JSON text, C# string literals and scene/prefab text.</summary>
    static string CollectCharacters()
    {
        var set = new SortedSet<char>();
        for (char c = ' '; c <= '~'; c++) set.Add(c);
        foreach (char c in BaseCharacters) set.Add(c);

        foreach (var path in Directory.GetFiles(TextFolder, "*.json", SearchOption.AllDirectories))
            AddText(set, File.ReadAllText(path));

        // Editor and DevTools scripts draw with Unity's IMGUI, not TextMeshPro, so their text is skipped.
        foreach (var path in Directory.GetFiles(ScriptFolder, "*.cs", SearchOption.AllDirectories)
                     .Where(p => !p.Replace('\\', '/').Contains("/Editor/") && !p.Replace('\\', '/').Contains("/DevTools/")))
            foreach (Match m in Regex.Matches(File.ReadAllText(path), "\"(?:[^\"\\\\\\n]|\\\\.)*\""))
                AddText(set, m.Value);

        // Scenes and prefabs store TMP text as YAML "m_text:", with non-ASCII written as \uXXXX escapes.
        foreach (var ext in new[] { "*.unity", "*.prefab" })
            foreach (var path in Directory.GetFiles(ContentFolder, ext, SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(path), @"m_text: (.*)"))
                    AddText(set, Regex.Replace(m.Groups[1].Value, @"\\u([0-9A-Fa-f]{4})",
                        u => ((char)System.Convert.ToInt32(u.Groups[1].Value, 16)).ToString()));

        return new string(set.ToArray());
    }

    static void AddText(SortedSet<char> set, string text)
    {
        foreach (char c in text)
            if (!char.IsControl(c) && !char.IsSurrogate(c)) set.Add(c);
    }

    // The property is internal in TextMeshPro, so it is set through the serialized field.
    static void SetClearDynamicDataOnBuild(TMP_FontAsset font, bool value)
    {
        var so = new SerializedObject(font);
        var prop = so.FindProperty("m_ClearDynamicDataOnBuild");
        if (prop == null) return;
        prop.boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static string Describe(string chars) =>
        string.Join(" ", chars.Select(c => $"'{c}' (U+{(int)c:X4})"));
}
// [AI-GENERATED END]
