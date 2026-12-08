// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Connects the menu screens from the wireframes:
///   HomeScreen -> EcosystemSelectionScreen -> ModeSelectionScreen -> Guided (HimalayaSimulation)
///                                                                 -> Free (ConfigurationScreen)
///   Field Journal button on any menu -> FieldJournalScene, its Back button returns.
/// Buttons are found by their object names in the scenes (StartBtn, ExploreBtn, StartGuidedBtn...),
/// so the scenes need no setup; keep those names when restyling. Runs on its own at startup.
/// </summary>
public static partial class ScreenFlow   // partial: the Guided animal choice is in Guided/Family/AnimalSelection.cs
{
    public const string Home = "HomeScreen", Ecosystems = "EcosystemSelectionScreen", Modes = "ModeSelectionScreen",
        Journal = "FieldJournalScreen", Configuration = "ConfigurationScreen", Simulation = "HimalayaSimulation";

    /// <summary>True when the player picked Guided Exploration (the simulation can ask for predictions).</summary>
    public static bool GuidedMode { get; private set; }

    static string journalReturn = Home;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        // The project skips domain and scene reload on Play (Enter Play Mode Options), so statics survive
        // from the last run: start fresh.
        GuidedMode = false;
        journalReturn = Home;
        journalLoading = closeJournalWhenLoaded = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // With scene reload skipped, Unity sends no sceneLoaded for the scene already open when Play starts,
    // so wire that one here (otherwise Start kept its old "go to Configuration" action).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void WireOpenScene() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        var buttons = new Dictionary<string, List<Button>>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                if (!buttons.TryGetValue(b.name, out var list)) buttons[b.name] = list = new List<Button>();
                list.Add(b);
            }

        // What each button does is set in the Inspector (MenuButton). Only screen set-up that is fixed logic is here.
        switch (scene.name)
        {
            case Modes:
                Mascot.SetMenuLine(scene, Mascot.ModeSelectLine);
                break;
            case Configuration:
                Mascot.SetMenuLine(scene, Mascot.ConfigureLine);
                break;
            case AnimalSelect:   // holiday: Guided start, Shu Min's scenes (Guided/Family/AnimalSelection.cs)
                SetUpAnimalSelect(scene);
                break;
            case MeetAnimal:
                SetUpMeetAnimal(scene);
                break;
            case Journal:
                journalLoading = false;
                if (mode == LoadSceneMode.Additive && closeJournalWhenLoaded)   // closed (e.g. a Guided ending) while it was loading
                {
                    closeJournalWhenLoaded = false;
                    SceneManager.UnloadSceneAsync(scene);
                    break;
                }
                if (mode == LoadSceneMode.Additive) SetUpJournalOverlay(scene);   // Back is a MenuButton (Close Field Journal)
                FieldJournalScreen.Attach(scene);   // tabs, Investigations and Observations pages
                break;
            case Simulation:
                // Holiday (Free lag): Free's setup screen loads the world behind itself, and it ended up loaded TWICE
                // (two terrains, 1,064 trees, two NavMeshes). Guided loads it once directly. Keep only the first copy.
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var other = SceneManager.GetSceneAt(i);
                    if (other != scene && other.name == Simulation && other.isLoaded)
                    {
                        Debug.Log("[ScreenFlow] A second HimalayaSimulation was loaded; unloading the copy.");
                        foreach (var root in scene.GetRootGameObjects()) root.SetActive(false);   // its builder must not start
                        SceneManager.UnloadSceneAsync(scene);
                        return;
                    }
                }
                HideActionMenu(scene);
                FieldJournalInstaller.InstallInSimulation(scene);   // history graph + "New case discovered" popup
                if (mode == LoadSceneMode.Single) SimHud.Enter();   // Shumin's HUD on top; not when Configuration loads it behind itself
                // (Free behind the setup screen: nothing to hide any more; the old button bar is deleted, the weather line starts invisible.)
                break;
        }

        // the Back buttons are blank white squares in every scene (no icon yet)
        if (buttons.TryGetValue("BackBtn", out var backs))
            foreach (var b in backs) ButtonCaption.Ensure(b, "‹ Back", 26f);

        // The settings square (top right in every screen) has no settings page yet: it opens a volume slider.
        if (buttons.TryGetValue("SettingBtn", out var settings))
            foreach (var b in settings) ButtonCaption.Ensure(b, "Sound", 20f);
        AudioPrefs.Apply();
    }

    // Yande's FAB (add animals, island swap, season / weather / hazard) is a prototype: the design says
    // children can't add animals during a run (Shu Min, 4 Nov) and three of its menus do nothing yet.
    // Kept in the scene and kept running (its island handlers build the map), only made invisible and
    // untouchable here in both modes. Switching the objects off left the world empty.
    static void HideActionMenu(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "FAB") continue;
                if (!t.TryGetComponent(out CanvasGroup g)) g = t.gameObject.AddComponent<CanvasGroup>();
                g.alpha = 0f;
                g.interactable = false;
                g.blocksRaycasts = false;
            }
    }

    // Back button on the simulation (both modes), bottom-left above the weather text. Asks first, so a
    // child doesn't lose a Guided challenge by accident, and pauses while asking.
    /// <summary>Adds the simulation's Back button (once per scene). Free mode calls it when Configuration starts the run.</summary>
    public static void AddLeaveButton(bool ownButton = true)
    {
        if (Object.FindAnyObjectByType<LeaveMarker>() != null) return;
        var canvasGo = new GameObject("[Leave Canvas]", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(LeaveMarker));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;   // above the Guided intro / event cards (80) so Leave works before Start; under the journal (90)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Look: prefab Resources/UI/LeaveBox (edit in Unity). Code only fills the words and hooks the buttons.
        var confirm = UiPrefab.LoadOrBuild(LeaveBoxPrefab, canvasGo.transform, BuildLeaveBox);
        confirm.name = "Confirm";
        var speed = Object.FindAnyObjectByType<SimulationSpeedController>();
        bool wasRunning = false;
        bool canSave = GuidedMode;   // SCRUM-375: Guided only gets Save & Exit
        SetPartText(confirm, "Message", GuidedMode ? StoryText.Get("ScreenFlow.leave_the_story_size_save", "Leave the story?\n<size=70%>Save & Exit to continue it later.</size>") : StoryText.Get("ScreenFlow.leave_the_simulation_size_your", "Leave the simulation?\n<size=70%>Your ecosystem in this run will be lost.</size>"));
        SetPartText(confirm, "StayBtn", StoryText.Get("ScreenFlow.stay", "Stay"));
        SetPartText(confirm, "SaveBtn", StoryText.Get("ScreenFlow.save_exit", "Save & Exit"));
        SetPartText(confirm, "LeaveBtn", StoryText.Get("ScreenFlow.leave", "Leave"));
        SetPartText(confirm, "RestartBtn", StoryText.Get("ScreenFlow.start_over", "Start over"));
        UiPrefab.OnClick(confirm, "StayBtn", () => { confirm.SetActive(false); if (wasRunning && speed != null) speed.Play(); });
        UiPrefab.OnClick(confirm, "SaveBtn", () => { GuidedChallenge.SaveNow(); Load(Modes); });
        UiPrefab.OnClick(confirm, "LeaveBtn", () => Load(Modes));
        // Start over: Guided = same story from Day 1 (endings and badges kept); Free = back to the setup screen.
        UiPrefab.OnClick(confirm, "RestartBtn", canSave ? (UnityAction)RestartGuided : () => Load(Configuration));
        var saveBtn = UiPrefab.PartGo(confirm, "SaveBtn");
        if (saveBtn != null) saveBtn.SetActive(canSave);
        confirm.SetActive(false);
        leaveConfirm = confirm;
        openConfirm = () =>
        {
            Mascot.Hide();   // stop the mascot talking first (it may have paused the sim itself)
            // 28 Nov: Guided story not started yet (intro card still up): nothing to save or lose, just leave.
            if (GuidedMode && GuidedChallenge.IntroPending) { Load(Modes); return; }
            wasRunning = speed != null && speed.IsRunning;
            if (speed != null) speed.Pause();
            confirm.SetActive(true);
            confirm.transform.SetAsLastSibling();
        };
        if (!ownButton) return;   // Shumin's HUD has its own BackBtn, which calls ShowLeaveConfirm

        var back = Btn(canvasGo.transform, StoryText.Get("ScreenFlow.back", "Back"), Vector2.zero, new Color(0.08f, 0.1f, 0.14f, 0.8f), () =>
        {
            Mascot.Hide();
            wasRunning = speed != null && speed.IsRunning;
            if (speed != null) speed.Pause();
            confirm.SetActive(true);
            confirm.transform.SetAsLastSibling();
        });
        var brt = (RectTransform)back.transform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 0f);
        brt.anchoredPosition = new Vector2(30f, 150f);
        brt.sizeDelta = new Vector2(220f, 80f);
    }

    class LeaveMarker : MonoBehaviour { }
    static System.Action openConfirm;
    static GameObject leaveConfirm;

    // ---------- Holiday: the pause (Leave) screen shows only its card, Back and Settings ----------
    // Everything else (mascot, animal inspection, mission / event cards, name tags, Edit Terrain, tabs...) is hidden
    // while it is open, and stays hidden even if it tries to pop up again; it all comes back on Stay.
    // Kept: the Leave canvas, the Volume (Settings) and Journal overlays, and Back / Settings in the HUD.
    static readonly List<Canvas> pausedCanvases = new List<Canvas>();
    static readonly List<(CanvasGroup g, float alpha, bool rays)> pausedGroups = new List<(CanvasGroup, float, bool)>();
    static float nextPauseScan;
    static readonly string[] KeepOnPause = { "BackBtn", "SettingBtn" };

    /// <summary>Called every frame by SimHud.</summary>
    public static void PauseScreenTick()
    {
        if (!LeaveOpen) { RestorePaused(); return; }
        if (Time.unscaledTime < nextPauseScan) return;
        nextPauseScan = Time.unscaledTime + 0.15f;
        foreach (var c in Object.FindObjectsByType<Canvas>())
        {
            if (c == null || !c.enabled || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
            if (leaveConfirm != null && leaveConfirm.transform.IsChildOf(c.transform)) continue;
            string n = c.name;
            if (n.Contains("Volume") || n.Contains("Journal") || n.Contains("EventSystem")) continue;
            if (HasKept(c.transform)) { HideAllBut(c.transform); continue; }
            c.enabled = false;
            pausedCanvases.Add(c);
        }
    }

    static bool HasKept(Transform t)
    {
        foreach (var k in KeepOnPause) if (FindDeep(t, k) != null) return true;
        return false;
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }

    static void HideAllBut(Transform parent)
    {
        foreach (Transform child in parent)
        {
            if (System.Array.IndexOf(KeepOnPause, child.name) >= 0) continue;
            if (HasKept(child)) { HideAllBut(child); continue; }
            if (!child.gameObject.activeInHierarchy) continue;
            var g = child.GetComponent<CanvasGroup>();
            if (g == null) g = child.gameObject.AddComponent<CanvasGroup>();
            if (g.alpha == 0f && !g.blocksRaycasts) continue;
            pausedGroups.Add((g, g.alpha, g.blocksRaycasts));
            g.alpha = 0f; g.blocksRaycasts = false;
        }
    }

    static void RestorePaused()
    {
        if (pausedCanvases.Count == 0 && pausedGroups.Count == 0) return;
        foreach (var c in pausedCanvases) if (c != null) c.enabled = true;
        foreach (var (g, a, r) in pausedGroups) if (g != null) { g.alpha = a; g.blocksRaycasts = r; }
        pausedCanvases.Clear();
        pausedGroups.Clear();
    }
    /// <summary>The "Leave the story / simulation?" box is up.</summary>
    public static bool LeaveOpen => leaveConfirm != null && leaveConfirm.activeSelf;

    /// <summary>Opens the "Leave?" box (Back, Field Journal and View More in the simulation HUD).</summary>
    public static void ShowLeaveConfirm() { if (openConfirm != null) openConfirm(); else Load(Modes); }

    static GameObject Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static GameObject Btn(Transform parent, string label, Vector2 pos, Color color, UnityAction onClick)
    {
        var go = Rect(parent, label, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(320f, 100f), color);
        go.AddComponent<Button>().onClick.AddListener(onClick);
        Text(go.transform, label, 38f, Color.white, Vector2.zero, Vector2.zero, true);
        return go;
    }

    static void Text(Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, bool fill = false)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TMPro.TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        var rt = t.rectTransform;
        if (fill) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        else { rt.anchoredPosition = pos; rt.sizeDelta = box; }
        t.text = text; t.fontSize = size; t.color = color; t.raycastTarget = false;
        t.alignment = TMPro.TextAlignmentOptions.Center;
        t.textWrappingMode = TMPro.TextWrappingModes.Normal;
    }

    // ---------- Field Journal on top of a running simulation ----------

    /// <summary>The Field Journal is open (on top of a simulation or on its own), or opening: it loads over a few
    /// frames, and nothing should start talking or pop up under it meanwhile.</summary>
    public static bool JournalOpen => journalLoading || SceneManager.GetSceneByName(Journal).isLoaded;
    static bool journalLoading, closeJournalWhenLoaded;

    /// <summary>
    /// Opens the Field Journal over the simulation; its Back button returns to the same run. The run keeps
    /// going as it was (running or paused), so the Observations graph moves while the player watches it.
    /// </summary>
    public static void OpenJournalOverlay()
    {
        if (JournalOpen) return;
        Mascot.NoteJournalOpened();
        Mascot.Hide();   // like the Leave box: a mascot line may have paused the run, and it would be hidden under the journal
        OverlayAudio.Hush();   // same as the Ending Gallery: music on, river and animals quiet (restored when it closes)
        journalLoading = true;
        SceneManager.LoadSceneAsync(Journal, LoadSceneMode.Additive);
    }

    // The journal scene is a full screen of its own: drop its camera, light and extra EventSystem, draw it on top.
    static void SetUpJournalOverlay(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<Camera>() != null || root.GetComponent<Light>() != null) { root.SetActive(false); continue; }
            if (root.GetComponent<UnityEngine.EventSystems.EventSystem>() != null) { root.SetActive(false); continue; }
            foreach (var c in root.GetComponentsInChildren<Canvas>(true))
                if (c.isRootCanvas) { c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 90; }
        }
    }

    /// <summary>Closes the journal opened over the simulation (Back, or the Guided challenge ending).</summary>
    public static void CloseJournalOverlay()
    {
        if (SceneManager.GetSceneByName(Journal).isLoaded) SceneManager.UnloadSceneAsync(Journal);
        else if (journalLoading) closeJournalWhenLoaded = true;
    }

    // ---------- Volume: Music / Voice / Sounds sliders (AudioPrefs), kept between runs ----------
    static void OpenVolume()
    {
        var canvasGo = new GameObject("[Volume Canvas]", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;   // above the journal and gallery overlays
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Look: prefab Resources/UI/VolumeBox (edit in Unity). Code only reads / saves the three volumes.
        var box = UiPrefab.LoadOrBuild(VolumeBoxPrefab, canvasGo.transform, BuildVolumeBox);
        UnityAction close = () => { PlayerPrefs.Save(); Object.Destroy(canvasGo); };
        UiPrefab.GetOrAdd<Button>(box).onClick.AddListener(close);   // tap outside the card to close
        UiPrefab.OnClick(box, "DoneBtn", close);
        SetPartText(box, "Title", StoryText.Get("ScreenFlow.sound_settings", "Sound Settings"));
        SetPartText(box, "DoneBtn", StoryText.Get("ScreenFlow.done", "Done"));
        Hook(box, "MusicSlider", AudioPrefs.Music, v => AudioPrefs.Music = v);
        Hook(box, "VoiceSlider", AudioPrefs.Voice, v => AudioPrefs.Voice = v);
        Hook(box, "SoundsSlider", AudioPrefs.Sounds, v => AudioPrefs.Sounds = v);
        SetPartText(box, "SoundsLabel", StoryText.Get("ScreenFlow.sound_effects", "Sound Effects"));
    }

    static void Hook(GameObject root, string name, float value, UnityAction<float> changed)
    {
        var s = UiPrefab.Part<Slider>(root, name);
        if (s == null) return;
        s.minValue = 0f; s.maxValue = 1f; s.SetValueWithoutNotify(value);
        s.onValueChanged.AddListener(changed);
    }

    static void SetPartText(GameObject root, string name, string text)
    {
        var t = UiPrefab.Part<TMPro.TMP_Text>(root, name);
        if (t != null) t.text = text;
    }

    // ---------- Popup prefabs (Resources/UI). Build* = the default look, used by EcoBalance > Content >
    // Regenerate UI Prefabs and when a prefab is missing. Designers edit the prefab; keep the part names. ----------
    public const string LeaveBoxPrefab = "UI/LeaveBox", VolumeBoxPrefab = "UI/VolumeBox", ResumeBoxPrefab = "UI/ResumeBox";

    static readonly Color Dim = new Color(0f, 0f, 0f, 0.55f), StayGreen = new Color(0.3f, 0.62f, 0.38f), Grey = new Color(0.55f, 0.55f, 0.55f);

    static (GameObject root, GameObject card) PopupShell(Transform parent, string rootName, Vector2 cardSize)
    {
        var root = Rect(parent, rootName, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Dim);
        var card = Rect(root.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, cardSize, Cream);
        card.AddComponent<Button>().transition = UnityEngine.UI.Selectable.Transition.None;   // taps on the card don't fall through
        return (root, card);
    }

    static GameObject ButtonRow(Transform card, float y, float width)
    {
        var row = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        row.transform.SetParent(card, false);
        var rt = (RectTransform)row.transform;
        rt.anchoredPosition = new Vector2(0f, y); rt.sizeDelta = new Vector2(width, 100f);
        var h = row.GetComponent<HorizontalLayoutGroup>();
        h.spacing = 50f; h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false;
        return row;
    }

    static GameObject NamedBtn(Transform parent, string name, Vector2 pos, Vector2 size, Color fallback, bool red)
    {
        var go = Btn(parent, name, pos, fallback, () => { });
        go.GetComponent<Button>().onClick.RemoveAllListeners();
        ((RectTransform)go.transform).sizeDelta = size;
        var s = red ? (ShuminSprite(RedButtons) ?? ShuminSprite(GreenButtons)) : ShuminSprite(GreenButtons);
        if (s != null) { var i = go.GetComponent<Image>(); i.sprite = s; i.type = Image.Type.Sliced; i.color = Color.white; }
        return go;
    }

    static void StyleCard(GameObject card)
    {
        var edge = UiPrefab.GetOrAdd<Outline>(card);
        edge.effectColor = Brown; edge.effectDistance = new Vector2(6f, -6f);
        var font = ShuminFont("Chewy");
        foreach (var t in card.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
        {
            if (font != null) t.font = font;
            if (t.GetComponentInParent<Button>() == null || t.transform.parent == card.transform) t.color = Ink;
        }
    }

    static GameObject Label(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box)
    {
        Text(parent, text, size, Ink, pos, box);
        var t = parent.GetChild(parent.childCount - 1);
        t.name = name;
        return t.gameObject;
    }

    public static GameObject BuildLeaveBox(Transform parent)
    {
        var (root, card) = PopupShell(parent, "Confirm", new Vector2(1160f, 520f));
        Label(card.transform, "Message", "Leave?", 48f, new Vector2(0f, 130f), new Vector2(1080f, 200f));
        var row = ButtonRow(card.transform, -40f, 1100f);
        NamedBtn(row.transform, "StayBtn", Vector2.zero, new Vector2(320f, 100f), StayGreen, false);
        NamedBtn(row.transform, "SaveBtn", Vector2.zero, new Vector2(320f, 100f), new Color(0.28f, 0.5f, 0.75f), false);
        NamedBtn(row.transform, "LeaveBtn", Vector2.zero, new Vector2(320f, 100f), Grey, true);
        var restart = NamedBtn(card.transform, "RestartBtn", new Vector2(0f, -170f), new Vector2(1060f, 90f), Cream, false);
        CreamPanel(restart.GetComponent<Image>());   // Start over = Shu Min's cream pill
        StyleCard(card);
        foreach (var tx in restart.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) tx.color = Ink;
        root.SetActive(false);
        return root;
    }

    public static GameObject BuildVolumeBox(Transform parent)
    {
        var (root, card) = PopupShell(parent, "Dim", new Vector2(900f, 620f));
        root.AddComponent<Button>();   // tap outside to close
        Label(card.transform, "Title", "Sound Settings", 48f, new Vector2(0f, 240f), new Vector2(820f, 80f));
        VolumeRow(card.transform, "Music", 120f);
        VolumeRow(card.transform, "Voice", 10f);
        VolumeRow(card.transform, "Sounds", -100f);
        NamedBtn(card.transform, "DoneBtn", new Vector2(0f, -230f), new Vector2(320f, 100f), StayGreen, false);
        StyleCard(card);
        foreach (var t in card.GetComponentsInChildren<Slider>(true)) StyleSlider(t);
        return root;
    }

    public static GameObject BuildResumeBox(Transform parent)
    {
        var (root, card) = PopupShell(parent, "Resume", new Vector2(1160f, 420f));
        Label(card.transform, "Message", "Continue?", 48f, new Vector2(0f, 60f), new Vector2(1080f, 200f));
        var row = ButtonRow(card.transform, -110f, 1100f);
        NamedBtn(row.transform, "ContinueBtn", Vector2.zero, new Vector2(320f, 100f), StayGreen, false);
        NamedBtn(row.transform, "NewStoryBtn", Vector2.zero, new Vector2(320f, 100f), new Color(0.28f, 0.5f, 0.75f), false);
        NamedBtn(row.transform, "BackBtn", Vector2.zero, new Vector2(320f, 100f), Grey, true);
        StyleCard(card);
        return root;
    }

    // One labelled slider row (finger-sized knob).
    static void VolumeRow(Transform card, string key, float y)
    {
        Label(card, key + "Label", key, 32f, new Vector2(-290f, y), new Vector2(250f, 60f));
        var slider = DefaultControls.CreateSlider(new DefaultControls.Resources());
        slider.name = key + "Slider";
        slider.transform.SetParent(card, false);
        var srt = (RectTransform)slider.transform;
        srt.anchoredPosition = new Vector2(120f, y);
        srt.sizeDelta = new Vector2(520f, 50f);
    }

    // Shu Min's palette: brown track, green fill, round green knob.
    static void StyleSlider(Slider s)
    {
        var handle = s.transform.Find("Handle Slide Area/Handle") as RectTransform;
        if (handle != null) handle.sizeDelta = new Vector2(56f, 0f);
        var fill = s.transform.Find("Fill Area/Fill");
        if (fill != null) fill.GetComponent<Image>().color = new Color(0.3f, 0.62f, 0.38f);
        var bg = s.transform.Find("Background");
        if (bg != null) bg.GetComponent<Image>().color = new Color(0.86f, 0.78f, 0.62f);
        if (handle != null)
        {
            var hi = handle.GetComponent<Image>();
            hi.color = new Color(0.2f, 0.45f, 0.28f);
            var round = ShuminSprite(GreenButtons);
            if (round != null) { hi.sprite = round; hi.type = Image.Type.Sliced; }
        }
    }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
    // The Leave and Sound volume boxes are built in code: give them Shu Min's look (cream card with a brown
    // edge, her rounded green / red buttons and the Chewy font), borrowed from what is on screen right now.
    internal static readonly string[] GreenButtons = { "Play/PauseBtn", "StartBtn", "StartGuidedBtn", "StartFreeBtn", "ExploreBtn" };
    static readonly string[] RedButtons = { "ResetBtn", "QuitBtn" };
    static readonly Color Cream = new Color(0.98f, 0.94f, 0.84f), Brown = new Color(0.45f, 0.32f, 0.18f), Ink = new Color(0.22f, 0.16f, 0.1f);

    internal static void StyleLikeShumin(GameObject card, string redButton)
    {
        var img = card.GetComponent<Image>();
        img.color = Cream;
        var edge = card.GetComponent<Outline>();
        if (edge == null) edge = card.AddComponent<Outline>();
        edge.effectColor = Brown;
        edge.effectDistance = new Vector2(6f, -6f);

        var title = ShuminFont("Chewy");
        foreach (var t in card.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true))
        {
            bool onButton = t.GetComponentInParent<Button>() != null && t.transform.parent != card.transform;
            if (title != null) t.font = title;
            if (!onButton) t.color = Ink;
        }
        Sprite green = ShuminSprite(GreenButtons), red = ShuminSprite(RedButtons);
        foreach (Transform child in card.transform)
        {
            if (!child.TryGetComponent(out Button b) || !child.TryGetComponent(out Image bi)) continue;
            var s = child.name == redButton ? (red ?? green) : green;
            if (s == null) continue;
            bi.sprite = s; bi.type = Image.Type.Sliced; bi.color = Color.white;
        }
    }

    internal static Color InkColor => Ink;

    /// <summary>M3 HUD consistency: Shu Min's cream pill (borrowed from the speed / Field Journal button) on an Image.</summary>
    internal static void CreamPanel(Image img)
    {
        var s = ShuminSprite("SpeedBtn", "FieldJournalBtn");
        if (s != null) { img.sprite = s; img.type = Image.Type.Sliced; img.color = Color.white; }
        else img.color = new Color(Cream.r, Cream.g, Cream.b, 0.95f);
    }

    // Holiday UI consistency: GameObject.Find only sees ACTIVE objects, so when the HUD was hidden (mission tracker,
    // ending screen) no button was found and code-built boxes fell back to flat squares. Now: remember every sprite
    // once seen, and also look at hidden UI.
    static readonly System.Collections.Generic.Dictionary<string, Sprite> spriteCache = new System.Collections.Generic.Dictionary<string, Sprite>();

    /// <summary>
    /// The rounded sprite for a kind of button. Comes from UiStyle (set in the Inspector), so code-built boxes look
    /// the same in every scene; only if UiStyle has none is it borrowed from a button in the open scene.
    /// </summary>
    internal static Sprite ShuminSprite(params string[] names)
    {
        var style = UiStyle.Current;
        if (style != null && names.Length > 0)
        {
            string first = names[0];
            Sprite set = first == GreenButtons[0] ? style.greenButton
                : first == RedButtons[0] ? style.redButton
                : first == "SpeedBtn" ? style.creamButton
                : first == "SettingBtn" ? style.roundButton : null;
            if (set != null) return set;
        }
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go != null && go.TryGetComponent(out Image i) && i.sprite != null) { spriteCache[n] = i.sprite; return i.sprite; }
        }
        foreach (var n in names)
            if (spriteCache.TryGetValue(n, out var cached) && cached != null) return cached;
        string Leaf(string path) { int k = path.LastIndexOf('/'); return k < 0 ? path : path.Substring(k + 1); }
        foreach (var img in Resources.FindObjectsOfTypeAll<Image>())   // hidden scene UI too
        {
            if (img == null || img.sprite == null || !img.gameObject.scene.IsValid()) continue;
            foreach (var n in names)
                if (img.name == Leaf(n)) { spriteCache[n] = img.sprite; return img.sprite; }
        }
        return null;
    }

    internal static TMPro.TMP_FontAsset ShuminFont(string nameContains)
    {
        // Holiday fix: "Playpen" alone matched whichever weight loaded first (Regular / Medium / Bold...), so the same
        // kind of text changed weight between screens. Plain "Playpen" now means the body font, PlaypenSans-Regular.
        if (nameContains == "Playpen") nameContains = "PlaypenSans-Regular";
        foreach (var f in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>())
            if (f != null && f.name.Contains(nameContains)) return f;
        return null;
    }

    /// <summary>Holiday fix: bold text made in code used TMP's fake bold on Playpen Regular, which looks different from
    /// the real Playpen Bold the scenes use. This swaps in the real Bold font (when loaded) and drops the fake bold.</summary>
    internal static void UseRealBold(TMPro.TMP_Text t)
    {
        if (t == null || (t.fontStyle & TMPro.FontStyles.Bold) == 0 || t.font == null || !t.font.name.Contains("Playpen")) return;
        var bold = ShuminFont("PlaypenSans-Bold");
        if (bold == null) return;
        t.font = bold;
        t.fontStyle &= ~TMPro.FontStyles.Bold;
    }
    // [AI-GENERATED END]

    static void Load(string scene)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    static void OpenJournal()
    {
        journalReturn = SceneManager.GetActiveScene().name;
        Load(Journal);
    }

    // Guided starts straight in the world; Free goes through the population setup first (it loads the world
    // behind itself; a second copy is unloaded in OnSceneLoaded).
    static void StartSimulation(bool guided)
    {
        GuidedMode = guided;
        if (guided) UseGuidedStart();
        if (AudioManager.Instance != null) AudioManager.Instance.SwitchToSimu();
        Load(guided ? Simulation : Configuration);
    }

    // Guided Exploration starts from the chosen story's fixed ecosystem (research doc, Starting Population
    // Configuration): Miloy's story 20 Blue Sheep + 1 Snow Leopard, Snowy's story 25 Blue Sheep + 3 Snow Leopards.
    // [AI-GENERATED] Claude Code (Claude Opus 5.5): was 10 + 2 for every run; now set by FamilyManager.SelectedStory.
    static void UseGuidedStart()
    {
        var (sheep, leopards) = FamilyManager.StartingPopulation(FamilyManager.SelectedStory);
        EcosystemSimulator.StartingPopulationOverrides.Clear();
        foreach (var n in new[] { "BlueSheep", StoryText.Get("ScreenFlow.blue_sheep", "Blue Sheep") }) EcosystemSimulator.StartingPopulationOverrides[n] = sheep;
        foreach (var n in new[] { "SnowLeopard", StoryText.Get("ScreenFlow.snow_leopard", "Snow Leopard") }) EcosystemSimulator.StartingPopulationOverrides[n] = leopards;
    }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5)
    // SCRUM-375: Guided pressed with a saved story: Continue it, or start a New Story (the save is deleted).
    static void ShowResumeBox()
    {
        var canvasGo = new GameObject("[Resume Canvas]", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 85;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        // Look: prefab Resources/UI/ResumeBox (edit in Unity).
        var box = UiPrefab.LoadOrBuild(ResumeBoxPrefab, canvasGo.transform, BuildResumeBox);
        SetPartText(box, "Message", StoryText.Format("ScreenFlow.continue_story", "Continue {0}'s story?\n<size=70%>You saved on Day {1}.</size>", GuidedChallenge.SavedStory == FamilyStory.SnowLeopard ? "Snowy" : "Miloy", GuidedChallenge.SavedDay));
        SetPartText(box, "ContinueBtn", StoryText.Get("ScreenFlow.continue", "Continue"));
        SetPartText(box, "NewStoryBtn", StoryText.Get("ScreenFlow.new_story", "New Story"));
        SetPartText(box, "BackBtn", StoryText.Get("ScreenFlow.back", "Back"));
        UiPrefab.OnClick(box, "ContinueBtn", () =>
        {
            if (!GuidedChallenge.PrepareResume(out int sheep, out int leopards)) { StartSimulation(true); return; }
            GuidedMode = true;
            UseGuidedStart();
            foreach (var n in new[] { "BlueSheep", StoryText.Get("ScreenFlow.blue_sheep", "Blue Sheep") }) EcosystemSimulator.StartingPopulationOverrides[n] = sheep;
            foreach (var n in new[] { "SnowLeopard", StoryText.Get("ScreenFlow.snow_leopard", "Snow Leopard") }) EcosystemSimulator.StartingPopulationOverrides[n] = leopards;
            if (AudioManager.Instance != null) AudioManager.Instance.SwitchToSimu();
            Load(Simulation);
        });
        UiPrefab.OnClick(box, "NewStoryBtn", () => { GuidedChallenge.DeleteSave(); Object.Destroy(canvasGo); Load(AnimalSelect); });
        UiPrefab.OnClick(box, "BackBtn", () => Object.Destroy(canvasGo));
    }
    // [AI-GENERATED END]

    /// <summary>Ending screen: start a fresh Guided challenge (unlocked endings stay in the gallery).</summary>
    public static void RestartGuided()
    {
        GuidedChallenge.DeleteSave();
        GuidedMode = true;
        UseGuidedStart();
        Load(Simulation);
    }

    public static void GoHome() => Load(Home);

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
