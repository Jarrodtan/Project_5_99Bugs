// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEditor;
using UnityEngine;

/// <summary>
/// Holiday: one-click shortcuts in the <b>EcoBalance</b> menu to the files designers edit without code.
/// </summary>
/// <remarks>
/// Menu layout (numbers are Unity menu priorities; a gap of 11+ draws a separator line):
/// <list type="bullet">
/// <item>1: Play From Home Screen (PlayFromHome.cs)</item>
/// <item>20: Animals / New Animal Species... (AnimalCreator.cs)</item>
/// <item>40: UI / Rebuild UI Prefabs (UiPrefabMaker.cs)</item>
/// <item>60+: Edit / ... (this file): selects the asset in the Project window so it shows in the Inspector,
/// or opens the JSON in the code editor.</item>
/// </list>
/// </remarks>
public static class EcoBalanceMenu
{
    const string Root = "Assets/EcoBalance/";

    /// <summary>Every line the player reads (buttons, mascot, cards, HUD, Field Journal).</summary>
    [MenuItem("EcoBalance/Edit/Player Text (StoryText.json)", false, 60)]
    static void StoryText() => Open(Root + "Resources/Guided/StoryText.json");

    /// <summary>The Guided story events (BS / SL ids from the Google Doc).</summary>
    [MenuItem("EcoBalance/Edit/Story Events (Events.json)", false, 61)]
    static void Events() => Open(Root + "Resources/Guided/Events.json");

    /// <summary>Balance numbers: pacing, missions, fire, starting animals, icons.</summary>
    [MenuItem("EcoBalance/Edit/Game Balance (GameTuning)", false, 72)]
    static void Tuning() => Select(Root + "Resources/Config/GameTuning.asset");

    /// <summary>HUD layout and colours: tab positions, weather box, Got It button.</summary>
    [MenuItem("EcoBalance/Edit/UI Layout and Colours (UiStyle)", false, 73)]
    static void Style() => Select(Root + "Resources/UI/UiStyle.asset");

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
