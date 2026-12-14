// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Holiday: code-built UI becomes prefabs that UX/GD can edit without code.
/// Menu EcoBalance > Content > Regenerate UI Prefabs saves each code-built panel's default look as a prefab in
/// Assets/EcoBalance/Resources/UI/. At runtime the scripts load the prefab if it exists, else build the default.
/// An existing prefab is never overwritten (a designer may have edited it): delete it first to reset it.
/// </summary>
public static class UiPrefabMaker
{
    const string Folder = "Assets/EcoBalance/Resources/UI";

    [MenuItem("EcoBalance/Content/Regenerate UI Prefabs", false, 21)]
    public static void MakeAll()
    {
        // Shumin's button sprites and fonts are borrowed from her scene UI while the defaults are built.
        if (GameObject.Find("Canvas") == null && UnityEngine.SceneManagement.SceneManager.GetSceneByName("GuidedExplorationHUD").isLoaded == false)
            Debug.LogWarning("[UiPrefabMaker] Open Scenes/GuidedExploration first for Shumin's look (cream buttons, Chewy font). Making plain defaults.");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/EcoBalance/Resources", "UI");
        int made = 0;
        made += Make(GuidedStatsCard.PrefabPath, parent => GuidedStatsCard.BuildDefault(parent), StatsCardSprites);
        made += Make(GuidedChallenge.TrackerPrefab, GuidedChallenge.BuildMissionTracker, null);
        made += Make(GuidedChallenge.DonePrefab, GuidedChallenge.BuildMissionDone, null);
        made += Make(GuidedChallenge.DailyTrackerPrefab, GuidedChallenge.BuildDailyTracker, null);
        made += Make(GuidedChallenge.DailyCardPrefab, GuidedChallenge.BuildDailyCard, null);
        made += Make(GuidedChallenge.ChapterPrefab, GuidedChallenge.BuildChapterCard, null);
        made += Make(DramaDirector.BannerPrefab, DramaDirector.BuildBanner, null);
        made += Make(DramaDirector.StatusPrefab, DramaDirector.BuildStatusPill, null);
        made += Make(CaseDiscoveryToast.PrefabPath, CaseDiscoveryToast.BuildDefault, null);
        made += Make(HudIconTab.PrefabPath, HudIconTab.Build, null);   // holiday: round weather / mission button
        made += Make(CollapsibleWeather.PrefabPath, CollapsibleWeather.Build, null);   // live weather pill
        made += Make(ScreenFlow.LeaveBoxPrefab, ScreenFlow.BuildLeaveBox, null);       // Back > Leave? box
        made += Make(ScreenFlow.VolumeBoxPrefab, ScreenFlow.BuildVolumeBox, null);     // Settings > sound sliders
        made += Make(ScreenFlow.ResumeBoxPrefab, ScreenFlow.BuildResumeBox, null);     // Guided > Continue saved story?
        made += Make(TerrainEditTool.PrefabPath, TerrainEditTool.BuildDefault, null);  // Free > Edit Terrain button + panel
        made += Make(FieldJournalScreen.RowPrefab, FieldJournalScreen.BuildRow, null);    // Field Journal case / run row

        // Look settings for UI made while the game runs (name tags, weather line, terrain panel).
        string stylePath = "Assets/EcoBalance/Resources/" + UiStyle.Path + ".asset";
        if (!File.Exists(stylePath)) { AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UiStyle>(), stylePath); made++; Debug.Log($"[UiPrefabMaker] Made {stylePath}"); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[UiPrefabMaker] {made} new UI prefab(s) in {Folder}. Existing ones were left as they are.");
    }

    static int Make(string resourcesPath, System.Func<Transform, GameObject> build, System.Action<GameObject> fix)
    {
        string path = "Assets/EcoBalance/Resources/" + resourcesPath + ".prefab";
        if (File.Exists(path)) { Debug.Log($"[UiPrefabMaker] Kept {path} (delete it to rebuild the default)."); return 0; }
        // Build under a switched-off holder: buttons then never "wake up" in the editor (Unity's Selectable list
        // threw IndexOutOfRange when buttons were enabled outside a scene). The saved prefab is still active.
        var holder = new GameObject("UiPrefabMaker holder") { hideFlags = HideFlags.HideAndDontSave };
        holder.SetActive(false);
        var go = build(holder.transform);
        fix?.Invoke(go);
        KeepGeneratedSprites(go);
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(holder);   // also removes go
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

    // Some defaults draw with a sprite made in code (RoundedSprite). A prefab can't keep that, so save it once
    // as a real image (Art & Design/UI/Generated/RoundedPanel.png) and point the prefab at the file.
    static void KeepGeneratedSprites(GameObject root)
    {
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null || EditorUtility.IsPersistent(img.sprite)) continue;
            img.sprite = img.sprite.name.Contains("Rounded") ? RoundedAsset(img.sprite) : null;
        }
    }

    static Sprite RoundedAsset(Sprite generated)
    {
        const string dir = "Assets/EcoBalance/Art & Design/UI/Generated", path = dir + "/RoundedPanel.png";
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(dir);
            // The generated texture isn't readable (made non-readable to save memory): copy it through the GPU.
            var src = generated.texture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, copy.EncodeToPNG());
            Object.DestroyImmediate(copy);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;   // one sprite with the border (Multiple gave a sprite with no border = oval)
            ti.spriteBorder = generated.border;   // keeps the 9-slice corners
            var ts = new TextureImporterSettings(); ti.ReadTextureSettings(ts);
            ts.spriteMeshType = SpriteMeshType.FullRect;   // Tight would stretch it into an oval (Sliced needs Full Rect)
            ti.SetTextureSettings(ts);
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void Set(GameObject root, string name, Sprite s)
    {
        if (s == null) return;
        foreach (var img in root.GetComponentsInChildren<Image>(true))
            if (img.name == name) { img.sprite = s; img.enabled = true; }
    }
}
