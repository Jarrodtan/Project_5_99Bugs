// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Holiday: code-built UI becomes prefabs that UX/GD can edit without code.
/// Menu EcoBalance > UI > Make UI Prefabs saves each code-built panel's default look as a prefab in
/// Assets/EcoBalance/Resources/UI/. At runtime the scripts load the prefab if it exists, else build the default.
/// An existing prefab is never overwritten (a designer may have edited it): delete it first to reset it.
/// </summary>
public static class UiPrefabMaker
{
    const string Folder = "Assets/EcoBalance/Resources/UI";

    [MenuItem("EcoBalance/UI/Make UI Prefabs")]
    public static void MakeAll()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/EcoBalance/Resources", "UI");
        int made = 0;
        made += Make(GuidedStatsCard.PrefabPath, parent => GuidedStatsCard.BuildDefault(parent), StatsCardSprites);
        made += Make(GuidedChallenge.TrackerPrefab, GuidedChallenge.BuildMissionTracker, null);
        made += Make(GuidedChallenge.DonePrefab, GuidedChallenge.BuildMissionDone, null);
        AssetDatabase.SaveAssets();
        Debug.Log($"[UiPrefabMaker] {made} new UI prefab(s) in {Folder}. Existing ones were left as they are.");
    }

    static int Make(string resourcesPath, System.Func<Transform, GameObject> build, System.Action<GameObject> fix)
    {
        string path = "Assets/EcoBalance/Resources/" + resourcesPath + ".prefab";
        if (File.Exists(path)) { Debug.Log($"[UiPrefabMaker] Kept {path} (delete it to rebuild the default)."); return 0; }
        var go = build(null);
        fix?.Invoke(go);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        Debug.Log($"[UiPrefabMaker] Made {path}");
        return 1;
    }

    // Put the Ecosystem Overview leaf and water drop into the prefab, so designers see and can swap them.
    static void StatsCardSprites(GameObject root)
    {
        var sheet = AssetDatabase.LoadAllAssetsAtPath("Assets/EcoBalance/Art & Design/UI/Icons Assets.png");
        Sprite Get(string n) { foreach (var o in sheet) if (o is Sprite s && s.name == n) return s; return null; }
        Set(root, "FullnessPillIcon", Get("Icons Assets_0"));
        Set(root, "FullnessIcon", Get("Icons Assets_0"));
        Set(root, "HydrationPillIcon", Get("Icons Assets_1"));
        Set(root, "HydrationIcon", Get("Icons Assets_1"));
        // Shumin's font, in case it was not loaded when the default was built.
        foreach (var guid in AssetDatabase.FindAssets("PlaypenSans-Regular SDF t:TMP_FontAsset"))
        {
            var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (font == null) continue;
            foreach (var t in root.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) if (t.font == null || !t.font.name.Contains("Playpen")) t.font = font;
            break;
        }
        // Health shows the animal (sheep or leopard), so it is chosen at runtime; the card background
        // stays the code fallback colour until a designer drops Shumin's cream panel sprite on "Card".
    }

    static void Set(GameObject root, string name, Sprite s)
    {
        if (s == null) return;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
            if (img.name == name) { img.sprite = s; img.enabled = true; }
    }
}
