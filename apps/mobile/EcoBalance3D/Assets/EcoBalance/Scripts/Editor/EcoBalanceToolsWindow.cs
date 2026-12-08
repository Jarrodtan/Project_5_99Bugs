using UnityEditor;
using UnityEngine;

// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong

/// <summary>
/// Central hub for the EcoBalance editor tools: every tool with a description and a button, grouped in
/// workflow order (Data, Content, Fonts, Build). Buttons call the existing menu items, so the EcoBalance
/// menu and this window always run the same code.
/// Menu: EcoBalance/Open Tools Window...
/// </summary>
public class EcoBalanceToolsWindow : EditorWindow
{
    struct Tool
    {
        public string Label, MenuPath, Description;
        public Tool(string label, string menuPath, string description)
        { Label = label; MenuPath = menuPath; Description = description; }
    }

    struct Section
    {
        public string Title, Purpose;
        public Tool[] Tools;
        public Section(string title, string purpose, params Tool[] tools) { Title = title; Purpose = purpose; Tools = tools; }
    }

    // Same order as the EcoBalance menu.
    static readonly Section[] Sections =
    {
        new Section("1. Data", "Designer-editable game data. Edit, then validate before playing.",
            new Tool("Player Text", "EcoBalance/Data/Player Text (StoryText.json)",
                "All on-screen text: buttons, cards, banners, journal."),
            new Tool("Story Events", "EcoBalance/Data/Story Events (Events.json)",
                "Guided story events, missions and choices."),
            new Tool("Game Balance", "EcoBalance/Data/Game Balance (GameTuning)",
                "Simulation numbers: hunger, regrowth, effects."),
            new Tool("UI Layout and Colours", "EcoBalance/Data/UI Layout and Colours (UiStyle)",
                "UI positions, sizes and colours."),
            new Tool("Validate Story Data", "EcoBalance/Data/Validate Story Data",
                "Check the JSON files for errors.")),
        new Section("2. Content", "Create or regenerate game content.",
            new Tool("Species Creator", "EcoBalance/Content/Species Creator...",
                "Create a new animal species with its prefab and data."),
            new Tool("Regenerate UI Prefabs", "EcoBalance/Content/Regenerate UI Prefabs",
                "Rebuild the generated UI prefabs (popups, panels, rows).")),
        new Section("3. Fonts", "Run after text changes, before building.",
            new Tool("Pre-fill Font Atlases", "EcoBalance/Fonts/Pre-fill Font Atlases",
                "Add every character the game uses to the font atlases (no text spikes)."),
            new Tool("Check Missing Characters", "EcoBalance/Fonts/Check Missing Characters",
                "List characters in game text that are not pre-filled yet.")),
        new Section("4. Build", "Tablet builds.",
            new Tool("Android APK (Release)", "EcoBalance/Build/Android APK (Release)",
                "Build the tablet APK for submission."),
            new Tool("Android APK (Development)", "EcoBalance/Build/Android APK (Development, test keys on)",
                "Build with test keys and Profiler support.")),
    };

    const string PlayFromHomeMenu = "EcoBalance/Start Play Mode from Home Screen";
    Vector2 scroll;

    [MenuItem("EcoBalance/Open Tools Window...", false, 0)]
    static void Open() => GetWindow<EcoBalanceToolsWindow>("EcoBalance Tools").minSize = new Vector2(420, 360);

    void OnGUI()
    {
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("EcoBalance Tools", EditorStyles.largeLabel);
        EditorGUILayout.LabelField("Every tool is also in the EcoBalance menu. Hover a button to see its menu path.",
            EditorStyles.wordWrappedMiniLabel);

        bool playFromHome = Menu.GetChecked(PlayFromHomeMenu);
        bool toggled = EditorGUILayout.ToggleLeft("Start Play Mode from Home Screen", playFromHome);
        if (toggled != playFromHome) EditorApplication.ExecuteMenuItem(PlayFromHomeMenu);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var section in Sections)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(section.Title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(section.Purpose, EditorStyles.wordWrappedMiniLabel);
            foreach (var tool in section.Tools)
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    var content = new GUIContent(tool.Label, tool.MenuPath);
                    if (GUILayout.Button(content, GUILayout.Width(180), GUILayout.Height(22)))
                        if (!EditorApplication.ExecuteMenuItem(tool.MenuPath))
                            Debug.LogWarning($"[Tools] Menu item not found: {tool.MenuPath}");
                    EditorGUILayout.LabelField(tool.Description, EditorStyles.wordWrappedMiniLabel);
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }
}
// [AI-GENERATED END]
