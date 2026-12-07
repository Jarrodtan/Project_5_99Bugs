// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// Holiday: pressing Play in the editor always starts at the Home Screen (like the real game), whatever scene is
/// open, so nobody has to open HomeScreen first. The open scene stays open for editing; after Play it comes back.
/// Menu EcoBalance > Play From Home Screen turns it off (e.g. to test one scene alone). Saved per computer.
/// </summary>
[InitializeOnLoad]
public static class PlayFromHome
{
    const string Menu = "EcoBalance/Start Play Mode from Home Screen", Key = "EcoBalance.PlayFromHome", Home = "Assets/Scenes/HomeScreen.unity";

    static PlayFromHome() => EditorApplication.delayCall += Apply;

    static bool On => EditorPrefs.GetBool(Key, true);

    static void Apply()
    {
        EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(Home) : null;
        UnityEditor.Menu.SetChecked(Menu, On);
    }

    [MenuItem(Menu, false, 1)]   // top of the EcoBalance menu
    static void Toggle()
    {
        EditorPrefs.SetBool(Key, !On);
        Apply();
    }
}
