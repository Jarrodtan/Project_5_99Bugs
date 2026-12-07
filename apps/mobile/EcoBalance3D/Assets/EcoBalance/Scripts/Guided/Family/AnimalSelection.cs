// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Guided Exploration start, using Shu Min's two designed scenes (Google Doc wireframes "Select Animal Scene" and
/// "Animal Introduction Scene"). Replaces the old code-built family picker, so the layout is edited in Unity.
/// </summary>
/// <remarks>
/// Flow: Mode Selection (Guided) -&gt; <b>AnimalSelectionScreen</b> (tap Miloy or Snowy, then Start Adventure!)
/// -&gt; <b>MeetAnimalScreen</b> (the chosen animal's panel, then Start Adventure!) -&gt; the Guided run.
/// Objects are found by name, like every other screen: Animal01Btn (Blue Sheep), Animal2Btn (Snow Leopard),
/// StartAdventureBtn, BackBtn, FieldJournalBtn, SettingBtn, MiloyPanel, SnowyPanel.
/// </remarks>
public static partial class ScreenFlow
{
    /// <summary>Scene names (must match the files in Assets/Scenes and be in Build Profiles).</summary>
    public const string AnimalSelect = "AnimalSelectionScreen", MeetAnimal = "MeetAnimalScreen";

    /// <summary>How much darker the animal that is not picked looks (1 = same as picked).</summary>
    const float NotPickedTint = 0.7f;

    /// <summary>Wires the Choose Your Animal screen. Called from OnSceneLoaded.</summary>
    static void SetUpAnimalSelect(Scene scene)
    {
        Mascot.SetMenuLine(scene, StoryText.Get("FamilyPicker.every_animal_has_a_story",
            "Every animal has a story to tell. Would you like to follow Miloy the Blue Sheep, or Snowy the Snow Leopard, on their adventure?"));
        var sheep = FindIn(scene, "Animal01Btn");
        var leopard = FindIn(scene, "Animal2Btn");
        void Pick(FamilyStory story)
        {
            FamilyManager.SelectedStory = story;
            Highlight(sheep, story == FamilyStory.BlueSheep);
            Highlight(leopard, story == FamilyStory.SnowLeopard);
        }
        Click(sheep, () => Pick(FamilyStory.BlueSheep));
        Click(leopard, () => Pick(FamilyStory.SnowLeopard));
        Pick(FamilyManager.SelectedStory);   // the last choice stays picked when coming back
    }

    /// <summary>Wires the Meet Your Animal screen: only the chosen animal's panel shows.</summary>
    static void SetUpMeetAnimal(Scene scene)
    {
        bool snowy = FamilyManager.SelectedStory == FamilyStory.SnowLeopard;
        FindIn(scene, "MiloyPanel")?.gameObject.SetActive(!snowy);
        FindIn(scene, "SnowyPanel")?.gameObject.SetActive(snowy);
        // The mascot's line comes from StoryText.json (voice: Resources/MascotVoice, recorded by the team).
        string line = snowy
            ? StoryText.Get("MeetAnimal.snowy_line", "Meet Snowy! Follow her and her family as they explore the highlands and learn what it takes to survive.")
            : StoryText.Get("MeetAnimal.miloy_line", "Meet Miloy! Follow him and his herd as they explore the highlands, find food, and face new challenges together!");
        var panel = FindIn(scene, snowy ? "SnowyPanel" : "MiloyPanel");
        var bubble = panel != null ? FindInChildren(panel, "DynamicTxt") : null;
        if (bubble != null && bubble.TryGetComponent(out TMPro.TMP_Text tmp)) tmp.text = line;
        Mascot.Speak(line);
        if (panel != null) MarkMissingArt(panel);
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): until Shu Min's art is in, the empty "Image" boxes on the Meet
    // screen were plain white. Show them as soft grey with "Art coming soon" so they look planned, not broken.
    // As soon as a Source Image is dragged in, the box has a sprite and this leaves it alone.
    static void MarkMissingArt(Transform panel)
    {
        foreach (var img in panel.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite != null || !img.name.StartsWith("Image")) continue;
            img.color = new Color(0.86f, 0.84f, 0.80f);   // paper grey, matches BG_Paper
            var rt = (RectTransform)img.transform;
            if (rt.rect.width < 80f || rt.rect.height < 60f || img.transform.Find("ComingSoonTxt") != null) continue;
            var go = new GameObject("ComingSoonTxt", typeof(RectTransform));
            go.transform.SetParent(img.transform, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var t = go.AddComponent<TMPro.TextMeshProUGUI>();
            t.text = StoryText.Get("MeetAnimal.art_coming_soon", "Art coming soon");
            t.alignment = TMPro.TextAlignmentOptions.Center;
            t.enableAutoSizing = true; t.fontSizeMin = 10; t.fontSizeMax = 24;
            t.color = new Color(0.45f, 0.42f, 0.38f);
            t.raycastTarget = false;
            var body = FindInChildren(panel, "DescriptionTxt");
            if (body != null && body.TryGetComponent(out TMPro.TMP_Text bt)) t.font = bt.font;   // Playpen Sans like the rest
        }
    }

    /// <summary>First child with this name under a parent (hidden ones too).</summary>
    static Transform FindInChildren(Transform parent, string name)
    {
        foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            if (t.name == name) return t;
        return null;
    }

    /// <summary>Starts a new Guided story with the chosen family (starting numbers come from GameTuning).</summary>
    static void StartChosenStory()
    {
        GuidedChallenge.DeleteSave();
        StartSimulation(true);
    }

    /// <summary>Picked = full colour and slightly bigger; not picked = darker.</summary>
    static void Highlight(Transform t, bool picked)
    {
        if (t == null) return;
        t.localScale = Vector3.one * (picked ? 1.05f : 1f);
        foreach (var img in t.GetComponentsInChildren<Image>(true))
            img.color = new Color(picked ? 1f : NotPickedTint, picked ? 1f : NotPickedTint, picked ? 1f : NotPickedTint, img.color.a);
    }

    static void Click(Transform t, UnityEngine.Events.UnityAction action)
    {
        if (t == null || !t.TryGetComponent(out Button b)) return;
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
    }

    /// <summary>First object with this name anywhere in the scene (hidden ones too).</summary>
    static Transform FindIn(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
        return null;
    }
}
