// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// What a menu button does, chosen in the Inspector (no code): add this to any Button, pick an
/// <see cref="MenuButton.Action"/> and, for Go To Scene, type the scene name.
/// </summary>
/// <remarks>
/// Designers wire screens in Unity with this. Only the fixed game logic behind an action (starting a story,
/// the resume box, the journal overlay) lives in code, in <see cref="ScreenFlow"/>.
/// A button with a MenuButton is skipped by ScreenFlow's old by-name wiring, so the Inspector choice always wins.
/// </remarks>
[RequireComponent(typeof(Button))]
public class MenuButton : MonoBehaviour
{
    /// <summary>The things a menu button can do.</summary>
    public enum Action
    {
        /// <summary>Open the scene named in <see cref="scene"/>.</summary>
        GoToScene,
        /// <summary>Open the Field Journal (Back returns to this screen).</summary>
        OpenFieldJournal,
        /// <summary>Open the sound settings.</summary>
        OpenSettings,
        /// <summary>Close the Field Journal (overlay or full screen).</summary>
        CloseFieldJournal,
        /// <summary>Guided Exploration: resume box if a save exists, otherwise Choose Your Animal.</summary>
        StartGuided,
        /// <summary>Free Exploration: population setup, then the world.</summary>
        StartFree,
        /// <summary>Start the Guided story with the animal picked on Choose Your Animal.</summary>
        StartChosenStory,
        /// <summary>Quit the app.</summary>
        Quit,
    }

    [Tooltip("What this button does when tapped.")]
    [SerializeField] Action action = Action.GoToScene;

    [Tooltip("Only for Go To Scene: the scene's file name in Assets/Scenes (must be in Build Profiles).")]
    [SerializeField] string scene = "";

    void Awake() => GetComponent<Button>().onClick.AddListener(() => ScreenFlow.Run(action, scene));
}

public static partial class ScreenFlow
{
    /// <summary>Runs a <see cref="MenuButton"/> action. The fixed logic for each action is here.</summary>
    internal static void Run(MenuButton.Action action, string scene)
    {
        switch (action)
        {
            case MenuButton.Action.GoToScene:
                if (string.IsNullOrEmpty(scene)) Debug.LogWarning("[MenuButton] Go To Scene has no scene name.");
                else Load(scene);
                break;
            case MenuButton.Action.OpenFieldJournal: OpenJournal(); break;
            case MenuButton.Action.OpenSettings: OpenVolume(); break;
            case MenuButton.Action.CloseFieldJournal:
                if (FieldJournalScreen.BackInside()) break;   // holiday fix: Himalayan Highlands page -> back to the Ecosystem cards first
                if (SceneManager.GetActiveScene().name != Journal) CloseJournalOverlay();   // opened on top of the world
                else Load(journalReturn);
                break;
            case MenuButton.Action.StartGuided:
                if (GuidedChallenge.HasSave) ShowResumeBox(); else Load(AnimalSelect);
                break;
            case MenuButton.Action.StartFree: StartSimulation(false); break;
            case MenuButton.Action.StartChosenStory: StartChosenStory(); break;
            case MenuButton.Action.Quit: Quit(); break;
        }
    }
}
