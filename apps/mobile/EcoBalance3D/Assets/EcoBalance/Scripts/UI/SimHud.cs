// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Drives Shumin's simulation HUD (Scenes/FreeExplorationHUD.unity) on top of HimalayaSimulation. The UI scene is loaded
/// additively and its objects are found by NAME, so Shumin can restyle it freely as long as the names
/// stay (DayPanel, ResetBtn, Play/PauseBtn, SpeedBtn, EcosystemOverviewPanel, AnimalInspectionPanel...).
/// The old HUD (white Play/Pause/Reset and speed buttons, stats tabs, grey animal card) is hidden; its
/// logic keeps running underneath, so nothing else changes.
/// </summary>
public class SimHud : MonoBehaviour
{
    // Guided mode uses Shumin's Guided Exploration HUD (same panels plus the intro and event cards).
    public const string FreeSceneName = "FreeExplorationHUD", GuidedSceneName = "GuidedExplorationHUD";
    public static string SceneName => ScreenFlow.GuidedMode ? GuidedSceneName : FreeSceneName;

    /// <summary>Loads the HUD scene on top of the simulation (once). Call when the simulation starts running.</summary>
    public static void Enter()
    {
        if (SceneManager.GetSceneByName(SceneName).isLoaded || loading) return;
        loading = true;
        SceneManager.sceneLoaded += OnLoaded;
        SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
    }

    static bool loading;
    /// <summary>True from Start until the HUD scene has loaded.</summary>
    public static bool Loading => loading;

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;
        SceneManager.sceneLoaded -= OnLoaded;
        loading = false;

        GameObject canvas = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            // The HUD scene was built as a standalone mock-up: drop its own camera, light and extra EventSystem.
            if (root.GetComponent<Camera>() != null || root.GetComponent<Light>() != null) { root.SetActive(false); continue; }
            if (root.GetComponent<EventSystem>() != null)
            {
                bool another = false;
                foreach (var es in FindObjectsByType<EventSystem>(FindObjectsSortMode.None)) if (es.gameObject != root) another = true;
                if (another) root.SetActive(false);
                continue;
            }
            if (root.GetComponent<Canvas>() != null) canvas = root;
        }
        if (canvas != null) canvas.AddComponent<SimHud>();
        else ScreenFlow.AddLeaveButton();   // no HUD found: at least keep a way back
    }

    // ---------- Wiring ----------

    /// <summary>True while Shumin's HUD is on screen (Guided hides its own day pill then).</summary>
    public static bool Active { get; private set; }
    void OnDestroy() { Active = false; if (current == this) current = null; }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): the right-hand cards (animal inspection, prediction question) are open;
    // Edit Terrain steps aside until they close.
    static SimHud current;
    /// <summary>Holiday: the Ecosystem Overview details (View Details) are open; a mission goal can wait for this.</summary>
    public static bool OverviewDetailsOpen => current != null && current.expanded != null && current.expanded.activeInHierarchy;
    public static bool RightPanelOpen =>
        ContextualQuestions.Showing || (current != null && current.inspection != null && current.inspection.activeInHierarchy);

    readonly Dictionary<string, List<Transform>> byName = new Dictionary<string, List<Transform>>();
    SimulationSpeedController speed;
    ClockService clock;

    GameObject inspection, expanded, overview;
    static GameObject inspectionPanel;
    /// <summary>True while Shu Min's Animal Inspection panel is showing (the camera view bar hides so it does not overlap).</summary>
    public static bool InspectionOpen => inspectionPanel != null && inspectionPanel.activeInHierarchy;
    AnimalBrain shown;
    AnimalBrain factAnimal;   // the animal the current fun fact was picked for
    string fact;
    float nextRefresh;
    bool weatherMoved;

    Transform Find(string name, Transform under = null)
    {
        if (under != null)
        {
            foreach (var t in under.GetComponentsInChildren<Transform>(true)) if (t.name.Trim().Trim('\'').Trim() == name) return t;
            return null;
        }
        return byName.TryGetValue(name, out var l) ? l[0] : null;
    }

    TextMeshProUGUI Txt(string name, Transform under = null)
    {
        var t = Find(name, under);
        return t != null ? t.GetComponent<TextMeshProUGUI>() : null;
    }

    void Button(string name, UnityEngine.Events.UnityAction action, Transform under = null)
    {
        var t = Find(name, under);
        if (t == null || !t.TryGetComponent(out Button b)) return;
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
    }

    void Awake() { started = false; hudLoadedAt = Time.unscaledTime; ShowWholeHud(false); }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
    // Holiday (Free start): the HUD's Back / Settings showed on their own over the map before the rest of the HUD.
    // The whole HUD now stays invisible until its first Update has worked out "started"; in Free it also stays
    // invisible before Start (the setup screen has its own Back / Settings), so every HUD piece appears together.
    CanvasGroup wholeHud;
    void ShowWholeHud(bool show)
    {
        if (wholeHud == null)
        {
            var c = GetComponentInParent<Canvas>();
            var root = c != null ? c.rootCanvas.gameObject : gameObject;
            if (!root.TryGetComponent(out wholeHud)) wholeHud = root.AddComponent<CanvasGroup>();
        }
        wholeHud.alpha = show ? 1f : 0f;
        wholeHud.blocksRaycasts = show;
    }
    // [AI-GENERATED END]

    void Start()
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            string key = t.name.Trim().Trim('\'').Trim();   // e.g. "'HydrationTxt '" in the mock-up
            if (!byName.TryGetValue(key, out var l)) byName[key] = l = new List<Transform>();
            l.Add(t);
        }
        speed = FindFirstObjectByType<SimulationSpeedController>();
        clock = FindFirstObjectByType<ClockService>();
        Active = true;
        SeeThrough();

        inspection = Find("AnimalInspectionPanel")?.gameObject;
        inspectionPanel = inspection;
        current = this;
        expanded = Find("ExpandedOverviewPanel")?.gameObject;
        overview = Find("EcosystemOverviewPanel")?.gameObject;
        if (inspection != null) inspection.SetActive(false);
        if (expanded != null) expanded.SetActive(false);
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): the animal icon spots were empty boxes; use the same
        // Blue Sheep / Snow Leopard pictures as the Configuration cards.
        foreach (var panel in new[] { overview, expanded })
        {
            if (panel == null) continue;
            SetIcon(Child(Find("AnimalPanel_01", panel.transform), "Image"), AnimalIcon(false));
            SetIcon(Child(Find("AnimalPanel_02", panel.transform), "Image"), AnimalIcon(true));
        }
        var contextual = Find("ContextualPanel");
        if (contextual != null) contextual.gameObject.SetActive(false);   // shown by ContextualQuestions when a question fires
        Mascot.Attach(transform);
        if (!ScreenFlow.GuidedMode) ContextualQuestions.Attach(transform);   // CQ01-05 are for Free Exploration

        Button("ResetBtn", () => { if (speed != null && !Mascot.IntroShowing) speed.Reset(); });
        Button("Play/PauseBtn", TogglePlay);
        Button("SpeedBtn", NextSpeed);
        Button("BackBtn", ScreenFlow.ShowLeaveConfirm);
        Button("FieldJournalBtn", ScreenFlow.OpenJournalOverlay);   // opens on top, Back returns to this run
        Button("EndingGalleryBtn", GuidedScreens.OpenGallery);       // Guided HUD only; opens on top too
        if (overview != null) Button("DetailBtn", () => ShowExpanded(true), overview.transform);
        if (expanded != null) Button("DetailBtn", () => ShowExpanded(false), expanded.transform);
        if (inspection != null)
        {
            Button("CrossBtn", CloseInspection, inspection.transform);
            Button("ViewMoreBtn", () => { FieldJournalScreen.Request(FieldJournalScreen.Page.Facts); ScreenFlow.OpenJournalOverlay(); }, inspection.transform);   // sits under the animal's fun fact, so open the journal's Did You Know? page
        }

        ScreenFlow.AddLeaveButton(ownButton: false);   // the confirm box, opened by BackBtn
        HideOldHud(true);
        SetText("EcosystemTxt", StoryText.Get("SimHud.himalayan_highlands", "Himalayan Highlands"));
        foreach (var n in new[] { "EcosystemTxt", "EcosystemTxt (1)" })   // [AI-GENERATED] Claude Code (Claude Opus 5.5): "Free Exploration" wrapped onto two lines
        {
            var t = Txt(n);
            if (t != null) t.textWrappingMode = TextWrappingModes.NoWrap;
        }
        UpdateSpeedLabel();
        UpdatePlayLabel();
    }

    // The mock-up has a full-screen background that hid the whole world and blocked taps: make any
    // full-screen image clear and click-through. Also let every text shrink to fit its box.
    // Icon spots in the mock-up (ValueImage, AnimalImage, GrassImage, FeedbackImage, ...) are plain white or
    // green squares until the icons are drawn. Kids read them as buttons and tap them, so hide any that has no
    // picture yet; once Shu Min / Nomitha drop a sprite in, it shows again by itself.
    static bool IsIconPlaceholder(Image img)
    {
        string n = img.name.Trim().Trim('\'').Trim();
        return img.sprite == null && (n.EndsWith("Image") || n.EndsWith("Img") || n == "Image")
               && img.GetComponentInChildren<TMP_Text>(true) == null;   // a box holding text is a panel, not an icon
    }

    void SeeThrough()
    {
        foreach (var img in GetComponentsInChildren<Image>(true))
        {
            var rt = img.rectTransform;
            // Only the screen-sized background, not the cards (which also stretch, but inset from the edges).
            bool fullScreen = rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one && rt.sizeDelta.x > -60f && rt.sizeDelta.y > -60f;
            if (img.GetComponent<Button>() != null) continue;
            if (fullScreen)
            {
                var c = img.color; c.a = 0f; img.color = c;
                img.raycastTarget = false;
            }
            else if (IsIconPlaceholder(img)) img.enabled = false;
        }
        foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t.enableAutoSizing) continue;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Min(t.fontSize, 22f);   // shrink to fit, but never under 22 px (tablet rule)
            t.enableAutoSizing = true;
        }
    }

    /// <summary>Finds WeatherManager's live weather line: before the HUD it stays invisible; withHud puts it in the
    /// cream weather tab (CollapsibleWeather). Returns true once that is done.</summary>
    public static bool HideOldHud(bool withHud)
    {
        var sim = SceneManager.GetSceneByName(ScreenFlow.Simulation);
        if (!sim.IsValid()) return false;
        bool moved = false;
        var roots = new List<GameObject>();
        for (int si = 0; si < SceneManager.sceneCount; si++) { var sc = SceneManager.GetSceneAt(si); if (sc.isLoaded) roots.AddRange(sc.GetRootGameObjects()); }   // holiday: every scene (StatsTabs builds its own canvas)
        foreach (var root in roots)
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (withHud && t.name != "Weather Shown" && t.TryGetComponent(out TMP_Text txt) && txt.text != null && (txt.text.StartsWith("Live Everest") || txt.text.Contains("Temp:")) && t is RectTransform rt && !movedWeather.Contains(rt))
                {
                    movedWeather.Add(rt);
                    // Top-left, under the "Himalayan Highlands" title box: the bottom-left is the control bar.
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                    var style = UiStyle.Current;   // holiday: position / size / colour editable in Resources/UI/UiStyle
                    rt.anchoredPosition = style.weatherPosition;   // default clear of the title box and the Back button
                    txt.alignment = TextAlignmentOptions.TopLeft;

                    // White text was lost on the snowy peaks: the same dark pill as the day panel behind it.
                    var bg = new GameObject("Weather Bg", typeof(RectTransform), typeof(Image));
                    bg.transform.SetParent(rt.parent, false);
                    bg.transform.SetSiblingIndex(rt.GetSiblingIndex());   // drawn just before (under) the text
                    var brt = (RectTransform)bg.transform;
                    brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0f, 1f);
                    Vector2 size = txt.GetPreferredValues(txt.text);
                    brt.anchoredPosition = rt.anchoredPosition + new Vector2(-30f, 14f);
                    brt.sizeDelta = size + style.weatherPadding;
                    var img = bg.GetComponent<Image>();
                    img.color = new Color(0.08f, 0.1f, 0.14f, 0.75f);
                    img.raycastTarget = false;
                    // M3: same cream panel + dark ink as Shu Min's title box, so the HUD reads as one set.
                    var cream = ScreenFlow.ShuminSprite("SpeedBtn", "FieldJournalBtn");
                    if (cream != null) { img.sprite = cream; img.type = Image.Type.Sliced; img.color = Color.white; }
                    else img.color = new Color(0.98f, 0.94f, 0.84f, 0.95f);
                    txt.color = style.weatherText;
                    var font = ScreenFlow.ShuminFont("Playpen");
                    if (font != null) txt.font = font;
                    txt.fontSize *= style.weatherTextScale;   // smaller than the title box, it is secondary info
                    bg.AddComponent<CollapsibleWeather>().Setup(txt);   // holiday: small pill, tap to open (keeps it sized to the text)
                }
                if (withHud && t is RectTransform r2 && movedWeather.Contains(r2)) moved = true;
            }
        return moved;
    }
    static readonly HashSet<RectTransform> movedWeather = new HashSet<RectTransform>();

    /// <summary>Holiday: moves a top-left panel (the daily mission tracker) to just under the weather box, so it
    /// moves down when the weather opens and back up when it closes. Works across canvases (screen space).</summary>
    public static void PlaceUnderWeather(RectTransform panel, float gap = 14f)
    {
        var w = CollapsibleWeather.Current;
        if (panel == null || w == null || !w.isActiveAndEnabled || !(panel.parent is RectTransform parent)) return;
        var corners = new Vector3[4];
        ((RectTransform)w.transform).GetWorldCorners(corners);   // 0 = bottom-left
        var cam = panel.GetComponentInParent<Canvas>()?.rootCanvas;
        var wCanvas = w.GetComponentInParent<Canvas>()?.rootCanvas;
        Camera wCam = wCanvas != null && wCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? wCanvas.worldCamera : null;
        Camera pCam = cam != null && cam.renderMode != RenderMode.ScreenSpaceOverlay ? cam.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(wCam, corners[0]);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, pCam, out var local)) return;
        // local is relative to the parent's pivot; convert to the panel's top-left anchor.
        float anchorY = Mathf.Lerp(parent.rect.yMin, parent.rect.yMax, panel.anchorMax.y);
        var p = panel.anchoredPosition;
        p.y = local.y - anchorY - gap;
        panel.anchoredPosition = p;
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): hide the live weather line (and its dark box) while the Guided intro card is up.
    public static void SetWeatherVisible(bool on)
    {
        foreach (var rt in movedWeather)
        {
            if (rt == null) continue;
            rt.gameObject.SetActive(on);
            var bg = rt.parent != null ? rt.parent.Find("Weather Bg") : null;
            if (bg != null) bg.gameObject.SetActive(on);
        }
    }

    // ---------- Controls ----------

    void TogglePlay()
    {
        if (speed == null || Mascot.IntroShowing) return;   // not while the mascot's opening lines are up
        if (speed.IsRunning) speed.Pause(); else speed.Play();
        UpdatePlayLabel();
    }

    void NextSpeed()
    {
        if (speed == null || Mascot.IntroShowing) return;
        speed.CycleSpeed();
        UpdateSpeedLabel();
    }

    // Read from the controller, not kept here: the speed also changes from the Field Journal graph and on Reset.
    void UpdateSpeedLabel()
    {
        int speedIndex = speed != null ? Mathf.Max(0, System.Array.IndexOf(SimulationSpeedController.Steps, speed.CurrentSpeed)) : 0;
        string[] names = { "1xTxt", "2xTxt", "4xTxt", "8xTxt" };
        for (int i = 0; i < names.Length; i++) { var t = Find(names[i]); if (t != null) t.gameObject.SetActive(i == speedIndex); }
    }

    void UpdatePlayLabel()
    {
        bool running = speed == null || speed.IsRunning;
        // The button shows what pressing it does.
        var play = Find("PlayTxt"); var pause = Find("PauseTxt");
        if (play != null) play.gameObject.SetActive(!running);
        if (pause != null) pause.gameObject.SetActive(running);
    }

    float expandedCloseAt;   // holiday: the expanded overview closes itself like the other tabs, to keep the sim clear

    void ShowExpanded(bool on)
    {
        if (expanded != null) expanded.SetActive(on);
        if (overview != null) overview.SetActive(!on);
        expandedCloseAt = Time.unscaledTime + UiStyle.Current.tabOpenSeconds;
    }

    void CloseInspection()
    {
        shown = null;
        if (inspection != null) inspection.SetActive(false);
        if (AnimalInfoUI.Instance != null) AnimalInfoUI.Instance.HidePanel();
    }

    // ---------- Live data ----------

    // Holiday: Ecosystem Overview, the Pause / speed / Reset bar and Help stay hidden before the run starts (Free setup
    // menu, Guided intro card) and while the Back (leave) screen is open. CanvasGroup, not SetActive: other code
    // toggles these objects and we must not fight it.
    List<CanvasGroup> startHidden;

    /// <summary>Holiday: before the run starts (Free setup, Guided intro) only Back and Settings show; same on the Leave screen.
    /// Other HUD pieces (round tabs, stats card, camera buttons) check this too.</summary>
    /// <summary>Holiday: nothing in the world moves or makes sound (animals, river, grass, SFX): before Start and
    /// while the mascot's opening lines play. Only when the HUD exists (tests / other scenes never wait).</summary>
    public static bool Frozen => Active && (BeforeStart || Mascot.IntroShowing);
    public static bool BeforeStart => !started || ConfigurationScreen.Open || (ScreenFlow.GuidedMode && GuidedChallenge.IntroPending);

    // Holiday fix (Guided and Free): while the mascot's opening lines play, Pause / Speed / Reset look greyed and
    // can't be pressed; they come back after Skip or the last Next / Got It.
    Button[] controlButtons;
    void LockControlsDuringIntro()
    {
        if (controlButtons == null)
        {
            var list = new List<Button>();
            foreach (var n in new[] { "ResetBtn", "Play/PauseBtn", "SpeedBtn", "PlayBtn", "PauseBtn", "PlayPauseBtn" })
            {
                var t = Find(n);
                if (t == null || !t.TryGetComponent(out Button b)) continue;
                // Holiday: Unity's faded "disabled" tint made them pale/see-through, not dim like the Ecosystem
                // Overview. The Spotlight's dark layer already dims them, so locked buttons keep their normal colour.
                var c = b.colors; c.disabledColor = c.normalColor; b.colors = c;
                list.Add(b);
            }
            controlButtons = list.ToArray();
        }
        bool on = !Mascot.IntroShowing;
        foreach (var b in controlButtons) if (b != null && b.interactable != on) b.interactable = on;
    }

    // Holiday fix: for the first frames after the HUD scene loads, the setup menu / Guided intro have not said
    // "not started yet" yet, so the whole HUD flashed up. Now the HUD counts as "before start" until the run really
    // started (Free: setup menu closed; Guided: intro card done). If neither exists after 3 s, it shows anyway.
    static bool started;
    float hudLoadedAt;
    void CheckStarted()
    {
        if (started) return;
        float waited = Time.unscaledTime - hudLoadedAt;
        if (ScreenFlow.GuidedMode)
            started = FindFirstObjectByType<GuidedChallenge>() != null ? !GuidedChallenge.IntroPending : waited > 3f;
        else
            started = FindFirstObjectByType<ConfigurationScreen>() != null ? !ConfigurationScreen.Open : waited > 3f;
    }
    public static bool HudHidden => BeforeStart || ScreenFlow.LeaveOpen || ScreenFlow.JournalOpen;   // holiday: round tabs no longer show over the Field Journal
    void HideBeforeStart()
    {
        if (startHidden == null)
        {
            startHidden = new List<CanvasGroup>();
            var speedBtn = Find("SpeedBtn");
            var bar = speedBtn != null && speedBtn.parent != null && speedBtn.parent != transform && speedBtn.parent.GetComponentInChildren<SimHud>(true) == null
                && Find("DayPanel", speedBtn.parent) == null && Find("EcosystemOverviewPanel", speedBtn.parent) == null && Find("BackBtn", speedBtn.parent) == null ? speedBtn.parent : null;   // only its own little bar
            var eco = Find("EcosystemTxt");
            var titleBox = eco != null && eco.parent != null && Find("BackBtn", eco.parent) == null && Find("SettingBtn", eco.parent) == null ? eco.parent : eco;   // the "Himalayan Highlands | Free Exploration" box
            // Top bar too (day pill, title box, Field Journal); Back and Settings stay so the player can leave / change volume.
            foreach (var t in new[] { overview != null ? overview.transform : null, expanded != null ? expanded.transform : null, Find("HelpBtn"), bar,
                                      Find("DayPanel"), titleBox, Find("FieldJournalBtn"), Find("EndingGalleryBtn") })
                if (t != null) startHidden.Add(UiPrefab.GetOrAdd<CanvasGroup>(t.gameObject));
            if (bar == null) foreach (var n in new[] { "SpeedBtn", "ResetBtn", "PlayBtn", "PauseBtn", "PlayPauseBtn" }) { var t = Find(n); if (t != null) startHidden.Add(UiPrefab.GetOrAdd<CanvasGroup>(t.gameObject)); }
        }
        bool hide = HudHidden;
        foreach (var g in startHidden)
        {
            if (g == null) continue;
            float a = hide ? 0f : 1f;
            if (g.alpha != a) { g.alpha = a; g.blocksRaycasts = !hide; g.interactable = !hide; }
        }
    }

    void Update()
    {
        CheckStarted();
        ShowWholeHud(ScreenFlow.GuidedMode || !BeforeStart);   // holiday: Free HUD appears all at once after Start
        HideBeforeStart();
        LockControlsDuringIntro();
        // Holiday: the Pause button stops sounds too (animal calls, river, wind), same as before Start; music and
        // the mascot voice keep going. Both Free and Guided.
        AudioManager.MenuPause(Frozen || (speed != null && !speed.IsRunning), ScreenFlow.LeaveOpen);
        ScreenFlow.PauseScreenTick();
        if (expanded != null && expanded.activeSelf && Time.unscaledTime > expandedCloseAt) ShowExpanded(false);
        // The old grey card stays hidden; its selection drives Shumin's inspection panel.
        var info = AnimalInfoUI.Instance;
        if (info != null && info.panel != null && info.panel.activeSelf) info.panel.SetActive(false);
        var selected = info != null ? info.SelectedAnimal : null;
        if (selected != null && selected.IsCaught) selected = null;
        ExpectingMark.Follow(selected);   // holiday step 9: small icon above a pregnant animal while she is picked
        if (selected != shown)
        {
            shown = selected;
            if (shown != null) Mascot.NoteInspected(shown);
            if (inspection != null) inspection.SetActive(shown != null);
        }

        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.3f;
        UpdatePlayLabel();
        UpdateSpeedLabel();
        // The live weather line gets its text a moment after loading: keep looking until it is moved clear of the controls.
        if (!weatherMoved) weatherMoved = HideOldHud(true);   // once: after that nothing walks the scenes any more
        RefreshOverview();
        if (shown != null) RefreshInspection(shown);
    }

    void RefreshOverview()
    {
        int day = clock != null ? clock.Day : 1;
        // Weather icon beside the day pill (its text is unchanged): sun, rain, snow or heatwave at a glance.
        if (!ScreenFlow.GuidedMode)   // Guided's day panel is filled by GuidedChallenge
        {
            StyleFreeDayPanel();
            SetText("Text (TMP)", $"<b>Day {day}</b>   {SeasonWeather.CurrentSeason} · {SeasonWeather.Describe(SeasonWeather.CurrentWeather)} · {SeasonWeather.Temperature:0}°C", Find("DayPanel"));
        }

        int sheep = 0, leopards = 0;
        foreach (var a in AnimalBrain.All) if (a != null && !a.IsCaught) { if (a.IsPredatorSpecies) leopards++; else sheep++; }
        // Holiday fix: in Free one model stands for several animals (CreatureSpawner.populationPerVisual), so counting
        // models didn't match the numbers chosen on the setup screen. Free shows the simulator's real populations.
        if (!ScreenFlow.GuidedMode)
        {
            var simulator = FindFirstObjectByType<EcosystemSimulator>();
            if (simulator != null && simulator.populations.Count > 0)
            {
                sheep = leopards = 0;
                foreach (var kv in simulator.populations)
                {
                    if (kv.Key == null) continue;
                    int n = Mathf.RoundToInt(kv.Value);
                    if (kv.Key.name.Contains("Leopard")) leopards += n;
                    else if (kv.Key.name.Contains("Sheep")) sheep += n;
                }
            }
        }
        float veg = ResourcePatch.VegetationPercent();
        float water = WaterPercent();

        // Small overview card: four numbers.
        if (overview != null)
        {
            var p = overview.transform;
            SetText("ValueTxt", sheep.ToString(), Find("AnimalPanel_01", p));
            SetText("ValueTxt", leopards.ToString(), Find("AnimalPanel_02", p));
            SetText("ValueTxt", $"{veg:0}%", Find("VegetationPanel", p));
            SetText("ValueTxt", $"{water:0}%", Find("WaterPanel", p));
        }

        // Expanded card: number (ValueNoTxt), trend (ValueTxt), status pill, bar and a line for children.
        if (expanded != null)
        {
            var p = expanded.transform;
            var vp = Find("VegetationPanel", p);
            SetText("ValueNoTxt", $"{veg:0}%", vp);
            SetText("ValueTxt", Trend("veg", veg, 2f), vp);
            StatusPill(Find("Status", vp), veg >= 50f ? 2 : veg >= 30f ? 1 : 0);   // was writing into the icon, so the mock-up's "Low!" stayed
            SetBar(Find("Bar_Fill", vp), veg / 100f, Find("Bar_BG", vp));
            SetText("VegetationTxt", veg < 30f ? StoryText.Get("SimHud.the_grass_is_running_low", "The grass is running low! Blue Sheep may go hungry.") : veg < 60f ? StoryText.Get("SimHud.some_grass_has_been_eaten", "Some grass has been eaten. It grows back over time.") : "Plenty of grass for the Blue Sheep to eat.", vp);

            var wp = Find("WaterPanel", p);
            SetText("ValueNoTxt", $"{water:0}%", wp);
            SetText("ValueTxt", Trend("water", water, 2f), wp);
            StatusPill(Find("Status", wp), water >= 50f ? 2 : water >= 20f ? 1 : 0);
            SetBar(Find("Bar_Fill", wp), water / 100f, Find("Bar_BG", wp));
            SetText("VegetationTxt", water >= 50f ? StoryText.Get("SimHud.melting_glaciers_keep_the_streams", "Melting glaciers keep the streams full.") : StoryText.Get("SimHud.the_streams_are_running_low", "The streams are running low. Animals may get thirsty."), wp);

            var sp = Find("AnimalPanel_01", p);
            SetText("HeaderTxt", StoryText.Get("SimHud.blue_sheep", "Blue Sheep"), sp);
            SetText("ValueNoTxt", sheep.ToString(), sp);
            SetText("ValueTxt", Trend("sheep", sheep, 0.5f), sp);
            SetText("AnimalTxt", sheep == 0 ? StoryText.Get("SimHud.no_blue_sheep_left_snow", "No Blue Sheep left. Snow Leopards will run out of food.") : StoryText.Get("SimHud.blue_sheep_graze_the_meadows", "Blue Sheep graze the meadows. Fewer sheep mean less food for Snow Leopards."), sp);

            var lp = Find("AnimalPanel_02", p);
            SetText("HeaderTxt", StoryText.Get("SimHud.snow_leopard", "Snow Leopard"), lp);
            SetText("ValueNoTxt", leopards.ToString(), lp);
            SetText("ValueTxt", Trend("leopards", leopards, 0.5f), lp);
            SetText("AnimalTxt", leopards == 0 ? StoryText.Get("SimHud.no_snow_leopards_nothing_hunts", "No Snow Leopards. Nothing hunts the Blue Sheep now.") : StoryText.Get("SimHud.snow_leopards_hunt_blue_sheep", "Snow Leopards hunt Blue Sheep. More leopards mean more hunting."), lp);
        }
    }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5): animal pictures from Resources/AnimalIcons.
    static Sprite sheepIcon, leopardIcon;
    public static Sprite AnimalIcon(bool leopard)
    {
        ref Sprite s = ref leopard ? ref leopardIcon : ref sheepIcon;
        if (s == null)
        {
            var all = Resources.LoadAll<Sprite>(leopard ? GameTuning.Current.predatorIcon : GameTuning.Current.preyIcon);   // holiday: paths in GameTuning
            if (all.Length > 0) s = all[0];
        }
        return s;
    }

    static Transform Child(Transform parent, string name)
    {
        if (parent == null) return null;
        foreach (Transform c in parent) if (c.name.Trim().Trim('\'').Trim() == name) return c;
        return null;
    }

    public static void SetIcon(Transform t, Sprite sprite)
    {
        if (t == null || sprite == null || !t.TryGetComponent(out Image img)) return;
        img.sprite = sprite;
        img.color = Color.white;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = true;
    }
    // [AI-GENERATED END]

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): status pill text and colour (0 very low, 1 low, 2 enough).
    void StatusPill(Transform pill, int level)
    {
        if (pill == null) return;
        SetText("Text (TMP)", level == 2 ? StoryText.Get("SimHud.enough", "Enough") : level == 1 ? StoryText.Get("SimHud.low", "Low") : StoryText.Get("SimHud.very_low", "Very low!"), pill);
        var label = Txt("Text (TMP)", pill);   // the mock-up's "Low!" text is red: colour it to match the pill
        if (label != null) { label.textWrappingMode = TextWrappingModes.NoWrap; label.enableAutoSizing = true; label.fontSizeMin = 18f; }   // "Enough" wrapped onto 2 lines in Guided's narrower pill
        if (label != null) label.color = level == 2 ? new Color(0.24f, 0.5f, 0.3f) : level == 1 ? new Color(0.7f, 0.42f, 0.1f) : new Color(0.75f, 0.2f, 0.2f);
        if (pill.TryGetComponent(out Image img))
            img.color = level == 2 ? new Color(0.78f, 0.88f, 0.70f) : level == 1 ? new Color(0.99f, 0.84f, 0.60f) : new Color(0.97f, 0.70f, 0.66f);
    }

    // Increasing / Decreasing / Stable, compared with the value about 20 real seconds ago.
    readonly Dictionary<string, (float value, float time)> history = new Dictionary<string, (float, float)>();
    readonly Dictionary<string, string> trends = new Dictionary<string, string>();
    string Trend(string key, float now, float threshold)
    {
        if (!history.TryGetValue(key, out var h)) { history[key] = (now, Time.unscaledTime); trends[key] = "Stable"; }
        else if (Time.unscaledTime - h.time > 20f)
        {
            trends[key] = now > h.value + threshold ? "Increasing" : now < h.value - threshold ? "Decreasing" : "Stable";
            history[key] = (now, Time.unscaledTime);
        }
        return trends[key];
    }

    void RefreshInspection(AnimalBrain a)
    {
        var p = inspection.transform;
        SetIcon(Child(p, "Image"), AnimalIcon(a.IsPredatorSpecies));   // portrait: the direct child "Image", not the buttons' ones
        string name = a.species_data != null
            ? System.Text.RegularExpressions.Regex.Replace(a.species_data.speciesName, "(?<=[a-z])(?=[A-Z])", " ") : a.name;
        string sex = a.AnimalSex == AnimalBrain.Sex.Male ? "<color=#3A7BD5>Male</color>" : "<color=#D5487A>Female</color>";
        SetText("AnimalTxt", (a.IsYoung ? StoryText.Get("SimHud.baby", "Baby ") : "") + name + "  <size=60%>" + sex + "</size>", p);

        var cond = Find("ConditionPanel", p);
        float hydration = a.HasThirst ? a.curr_thirst : 100f;
        float health = a.maxHealth > 0f ? a.curr_health / a.maxHealth * 100f : 100f;   // research HP: falls only while food or water is empty
        Meter(Find("FullnessTxt", cond), "FullnessBar", a.curr_hunger);
        Meter(Find("HydrationTxt", cond), "HydrationBar", hydration);
        Meter(Find("HealthTxt", cond), "HealthBar", health);
        string need = a.curr_hunger <= 0f ? "Starving" : a.HasThirst && a.curr_thirst <= 0f ? StoryText.Get("SimHud.very_thirsty", "Very thirsty")
                    : a.curr_hunger <= 50f || (a.HasThirst && a.curr_thirst <= 50f) ? StoryText.Get("SimHud.hungry_or_thirsty", "Hungry or thirsty") : "Healthy";
        SetText("CurrentConditionTxt", health < 40f ? StoryText.Get("SimHud.weak", "Weak") : need, cond);

        SetText("ActionTxt", ActionWords(a), p);
        SetText("DescriptionTxt", Describe(a) + LifeLine(a), p);
        if (factAnimal != a) { factAnimal = a; fact = FieldJournalScreen.NextFactFor(a.IsPredatorSpecies); }   // new fact per tap, steady while open
        SetText("DYKTxt", fact, Find("DYKPanel", p));
    }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): crossing the river or a stream at a ford (same check as the swim animation).
    static bool Swimming(AnimalBrain a) => HimalayaRiver.InWater(a.transform.position, AnimalMotionBridge.SwimWithin);

    internal static string ActionWords(AnimalBrain a) => Swimming(a)   // also read by GuidedStatsCard
        ? (a.CurrentAction == AnimalBrain.AnimalAction.Fleeing ? StoryText.Get("SimHud.swimming_away", "Swimming away!") : StoryText.Get("SimHud.swimming", "Swimming"))
        : a.CurrentAction switch
    {
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): only "Grazing"/"Drinking" once it is at the grass or water
        AnimalBrain.AnimalAction.EatingGrass => a.IsHeadDown ? "Grazing" : StoryText.Get("SimHud.going_to_eat", "Going to eat"),
        AnimalBrain.AnimalAction.DrinkingWater => a.IsHeadDown ? "Drinking" : StoryText.Get("SimHud.going_to_drink", "Going to drink"),
        AnimalBrain.AnimalAction.Hunting => a.IsStalking ? "Stalking" : "Hunting",
        AnimalBrain.AnimalAction.Fleeing => StoryText.Get("SimHud.running_away", "Running away!"),
        AnimalBrain.AnimalAction.Reproducing => a.IsMating ? StoryText.Get("SimHud.with_a_partner", "With a partner") : StoryText.Get("SimHud.looking_for_a_mate", "Looking for a mate"),
        _ => a.IsLookingAround ? StoryText.Get("SimHud.looking_around", "Looking around") : "Exploring",
    };

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): holiday step 9, pregnancy and age on Animal Information.
    static string LifeLine(AnimalBrain a)
    {
        if (a.IsPregnant) return (a.PregnancyDaysLeft == 1 ? StoryText.Get("SimHud.expecting_one", "\nShe is expecting a baby tomorrow.") : StoryText.Format("SimHud.expecting", "\nShe is expecting a baby in {0} days.", a.PregnancyDaysLeft));
        if (a.BirthDay > 0) return a.AgeDays == 0 ? StoryText.Get("SimHud.born_today", "\nBorn today!") : a.AgeDays == 1 ? StoryText.Format("SimHud.born_one", "\nBorn on Day {0} (1 day old).", a.BirthDay) : StoryText.Format("SimHud.born_on_day", "\nBorn on Day {0} ({1} days old).", a.BirthDay, a.AgeDays);
        return "";
    }

    static string Describe(AnimalBrain a)
    {
        string who = a.IsPredatorSpecies ? StoryText.Get("SimHud.this_snow_leopard", "This Snow Leopard") : StoryText.Get("SimHud.this_blue_sheep", "This Blue Sheep");
        if (Swimming(a))
            return a.CurrentAction switch
            {
                AnimalBrain.AnimalAction.Fleeing => StoryText.Format("SimHud.is_swimming_across_the_water", "{0} is swimming across the water to get away!", who),
                AnimalBrain.AnimalAction.Hunting => StoryText.Format("SimHud.is_swimming_across_the_water_2", "{0} is swimming across the water after a Blue Sheep!", who),
                _ => StoryText.Format("SimHud.is_swimming_across_at_a", "{0} is swimming across at a shallow crossing.", who),
            };
        return a.CurrentAction switch
        {
            AnimalBrain.AnimalAction.EatingGrass => a.IsHeadDown ? StoryText.Format("SimHud.is_eating_grass_to_stay", "{0} is eating grass to stay full.", who)
                                                                 : StoryText.Format("SimHud.is_hungry_and_walking_to", "{0} is hungry and walking to some grass.", who),
            AnimalBrain.AnimalAction.DrinkingWater => a.IsHeadDown ? StoryText.Format("SimHud.is_drinking_from_the_stream", "{0} is drinking from the stream.", who)
                                                                   : StoryText.Format("SimHud.is_thirsty_and_walking_to", "{0} is thirsty and walking to the stream.", who),
            AnimalBrain.AnimalAction.Hunting => a.IsStalking ? StoryText.Format("SimHud.is_creeping_up_quietly_on", "{0} is creeping up quietly on the herd.", who) : StoryText.Format("SimHud.is_chasing_a_blue_sheep", "{0} is chasing a Blue Sheep!", who),
            AnimalBrain.AnimalAction.Fleeing => StoryText.Format("SimHud.spotted_a_snow_leopard_and", "{0} spotted a Snow Leopard and is running to safety.", who),
            AnimalBrain.AnimalAction.Reproducing => StoryText.Format("SimHud.is_well_fed_and_looking", "{0} is well fed and looking for a partner.", who),
            _ => a.IsLookingAround ? StoryText.Format("SimHud.stopped_to_look_around_before", "{0} stopped to look around before moving on.", who)
                                   : StoryText.Format("SimHud.is_wandering_around_its_home", "{0} is wandering around its home.", who),
        };
    }

    static float WaterPercent()
    {
        float sum = 0f; int n = 0;
        foreach (var p in ResourcePatch.All)
        {
            if (p == null || p.Resource == null || !p.Resource.name.ToLowerInvariant().Contains("water")) continue;
            float max = p.Resource.maxAmount > 0f ? p.Resource.maxAmount : 100f;
            sum += p.Amount / max; n++;
        }
        return n > 0 ? sum / n * 100f : 100f;
    }

    // Free mode: the same dark one-line day pill as Guided, widened leftwards (its right edge stays put)
    // so the season and weather fit; the separate season pill then hides.
    bool dayStyled;
    void StyleFreeDayPanel()
    {
        if (dayStyled) return;
        dayStyled = true;
        DramaDirector.UpdateStatusVisibility();
        var panel = Find("DayPanel") as RectTransform;
        if (panel == null) return;
        float right = panel.anchoredPosition.x + (1f - panel.pivot.x) * panel.sizeDelta.x;
        panel.pivot = new Vector2(1f, panel.pivot.y);
        panel.sizeDelta = new Vector2(Mathf.Max(panel.sizeDelta.x, 620f), panel.sizeDelta.y);   // 28 Nov: 480 still squeezed "Summer · Snow · -8°C"
        panel.anchoredPosition = new Vector2(right, panel.anchoredPosition.y);
        if (!panel.TryGetComponent(out Image bg)) bg = panel.gameObject.AddComponent<Image>();
        ScreenFlow.CreamPanel(bg);   // M3: cream like the rest of the HUD
        bg.raycastTarget = false;
        var t = Txt("Text (TMP)", panel);
        if (t == null) return;
        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(16f, 4f); rt.offsetMax = new Vector2(-16f, -4f);
        t.color = ScreenFlow.InkColor;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.enableAutoSizing = true;
        t.fontSizeMax = 30f;
        t.fontSizeMin = 22f;
    }

    void SetText(string name, string value, Transform under = null)
    {
        if (under == null && byName.TryGetValue(name, out var l) && l.Count > 1) return;   // ambiguous without a parent
        var t = Txt(name, under);
        if (t != null && t.text != value) t.text = value;
    }

    // One row of the inspection panel: the "75%" label and the bar under a FullnessTxt / HydrationTxt / HealthTxt.
    void Meter(Transform row, string bar, float percent)
    {
        if (row == null) return;
        SetText("AmountTxt", $"{percent:0}%", row);
        var amount = Txt("AmountTxt", row);   // "100%" wrapped to "100 / %" in the narrow box
        if (amount != null) { amount.textWrappingMode = TextWrappingModes.NoWrap; amount.overflowMode = TextOverflowModes.Overflow; }
        SetBar(Find(bar + "_Fill", row), percent / 100f, Find(bar + "_BG", row));
    }

    // The mock-up bars are plain images: size the fill to a share of its grey track (Bar_BG), from the track's left edge.
    static void SetBar(Transform fill, float value, Transform track)
    {
        var f = fill as RectTransform; var bg = track as RectTransform;
        if (f == null) return;
        if (bg == null) { SetBar(fill, value); return; }
        f.anchorMin = bg.anchorMin; f.anchorMax = bg.anchorMax;
        f.pivot = new Vector2(0f, bg.pivot.y);
        float width = bg.rect.width;
        f.anchoredPosition = bg.anchoredPosition - new Vector2(bg.pivot.x * width, 0f);
        f.sizeDelta = new Vector2(width * Mathf.Clamp01(value), f.sizeDelta.y);
        f.localScale = Vector3.one;
    }

    static void SetBar(Transform fill, float value)
    {
        if (fill == null) return;
        var rt = fill as RectTransform;
        if (rt != null && rt.pivot.x != 0f)
        {
            float shift = rt.pivot.x * rt.rect.width * rt.localScale.x;   // keep it in place while moving the pivot to the left edge
            rt.pivot = new Vector2(0f, rt.pivot.y);
            rt.anchoredPosition -= new Vector2(shift, 0f);
        }
        var s = fill.localScale;
        fill.localScale = new Vector3(Mathf.Clamp01(value), s.y, s.z);
    }
}

// [AI-GENERATED] Claude Code (Claude Opus 5.5): the dark box behind the live weather text was sized once, from
// whatever the text said at that moment (shorter in Guided), so it did not match. Re-fit it when the text changes.
public class FitBehindText : MonoBehaviour
{
    public TMP_Text text;
    string last;
    void LateUpdate()
    {
        if (text == null) { gameObject.SetActive(false); return; }
        if (text.text == last) return;
        last = text.text;
        var rt = (RectTransform)transform;
        rt.anchoredPosition = text.rectTransform.anchoredPosition + new Vector2(-30f, 14f);
        rt.sizeDelta = text.GetPreferredValues(text.text) + UiStyle.Current.weatherPadding;
    }
}


// [AI-GENERATED] Claude Code (Claude Opus 5.5): holiday, less clutter on the left. The live weather box is a small
// pill ("Everest -43°C" + the Ecosystem Overview arrow); tap it to open the full two lines, it closes itself after
// a few seconds. Things under it (the daily mission tracker) follow its bottom edge via SimHud.PlaceUnderWeather.
// WeatherManager keeps writing the full text into the original line, which stays hidden; we show a copy.
public class CollapsibleWeather : MonoBehaviour
{
    TMP_Text source, shown;
    RectTransform arrow;
    HudIconTab tab;
    string last;
    public static CollapsibleWeather Current { get; private set; }

    public void Setup(TMP_Text text)
    {
        source = text;
        Current = this;
        // Fix: keep the box's top-left where Shu Min put it and grow right/down, and put the text and arrow INSIDE
        // the box so they always line up. The box goes last among its siblings so nothing on top steals the tap.
        var rt = (RectTransform)transform;
        var corners = new Vector3[4]; rt.GetWorldCorners(corners);
        rt.pivot = new Vector2(0f, 1f);
        rt.position = corners[1];
        transform.SetAsLastSibling();
        var copy = Instantiate(text.gameObject, transform, false);
        copy.name = "Weather Shown";
        foreach (var extra in copy.GetComponents<MonoBehaviour>()) if (!(extra is TMP_Text)) Destroy(extra);   // only the text, not WeatherManager
        shown = copy.GetComponent<TMP_Text>();
        shown.raycastTarget = false;
        // Fix (weather box empty): the copy inherited the original's hidden state. WeatherManager switches the original
        // text off (enabled = false) while the setup screen is open, and SimHud fades it (alpha 0) before Start.
        shown.enabled = true;
        shown.alpha = 1f;
        var trt = shown.rectTransform;
        var pad = UiStyle.Current.weatherPadding * 0.5f;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.pivot = new Vector2(0f, 0.5f);
        trt.offsetMin = new Vector2(pad.x, pad.y); trt.offsetMax = new Vector2(-pad.x, -pad.y);
        shown.alignment = TextAlignmentOptions.MidlineLeft;
        source.alpha = 0f;   // WeatherManager still updates it; we read from it
        source.raycastTarget = false;   // the hidden text sat on top of the box and ate the tap

        var img = GetComponent<Image>();
        img.raycastTarget = true;
        var btn = gameObject.AddComponent<Button>();
        btn.transition = UnityEngine.UI.Selectable.Transition.None;
        btn.onClick.AddListener(Toggle);

        // Holiday: folds into a round button on the left (same as Shu Min's camera buttons); opens to its right.
        tab = HudIconTab.Create("WeatherTab", "Weather", UiStyle.Current.weatherTabPosition, rt);
    }

    /// <summary>Sprite from Resources/UI/Icons, also when the PNG was not imported as a Sprite.</summary>
    public static Sprite LoadIcon(string name)
    {
        var all = Resources.LoadAll<Sprite>("UI/Icons/" + name);
        if (all != null && all.Length > 0) return all[0];
        var tex = Resources.Load<Texture2D>("UI/Icons/" + name);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    /// <summary>The Ecosystem Overview arrow (Icons Assets_9) just inside the right edge of a panel, pointing left.</summary>
    public static RectTransform Chevron(Transform parent, Color color)
    {
        Sprite chevron = null;
        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>()) if (sp != null && sp.name == "Icons Assets_9") { chevron = sp; break; }
        if (chevron == null) return null;
        var go = new GameObject("Arrow", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-30f, 0f);   // inset like the Ecosystem Overview's arrow, not on the edge
        rt.sizeDelta = new Vector2(26f, 26f);
        rt.localRotation = Quaternion.Euler(0f, 0f, 90f);   // points left: "tap to fold back"
        var img = go.GetComponent<Image>(); img.sprite = chevron; img.preserveAspect = true; img.raycastTarget = false; img.color = color;
        return rt;
    }

    void Toggle() { if (tab != null) tab.Close(); }   // tapping the open panel folds it back

    static string Short(string full)
    {
        if (string.IsNullOrEmpty(full)) return "";
        var m = System.Text.RegularExpressions.Regex.Match(full, @"-?\d+(\.\d+)?\s*°C");
        return m.Success ? $"Everest {m.Value.Replace(" ", "")}" : full.Split('\n')[0];
    }

    void LateUpdate()
    {
        if (source == null || shown == null) { gameObject.SetActive(false); return; }
        if (!shown.enabled) shown.enabled = true;   // never inherit the original's on/off again
        string want = source.text;
        if (want == last) return;
        last = want;
        shown.text = want;
        var rt = (RectTransform)transform;
        rt.sizeDelta = shown.GetPreferredValues(want) + UiStyle.Current.weatherPadding + new Vector2(arrow != null ? 56f : 0f, 0f);
    }

}


// [AI-GENERATED] Claude Code (Claude Opus 5.5): holiday step 9. Pregnancy isn't visible on the low-poly models, so
// while a pregnant animal is tapped / followed a still pink badge sits above her head (one at a time, no animation,
// to keep the screen clear). Picture: Resources/UI/Icons/Expecting.png (Design can replace it).
public static class ExpectingMark
{
    static GameObject mark;

    public static void Follow(AnimalBrain a)
    {
        bool show = a != null && a.IsPregnant && !a.IsCaught;
        if (!show) { if (mark != null) mark.SetActive(false); return; }
        if (mark == null)
        {
            var sprite = CollapsibleWeather.LoadIcon("Expecting");
            if (sprite == null) return;
            mark = new GameObject("ExpectingMark", typeof(SpriteRenderer));
            var sr = mark.GetComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = 50;
        }
        mark.SetActive(true);
        var r = a.GetComponentInChildren<Renderer>();
        float top = r != null ? r.bounds.max.y : a.transform.position.y + 1.5f;
        mark.transform.position = new Vector3(a.transform.position.x, top + 0.7f, a.transform.position.z);
        var cam = Camera.main;
        if (cam != null)
        {
            mark.transform.rotation = cam.transform.rotation;   // always faces the camera
            float d = Vector3.Distance(cam.transform.position, mark.transform.position);
            mark.transform.localScale = Vector3.one * Mathf.Clamp(d * 0.012f, 0.4f, 3f) / Mathf.Max(0.01f, mark.GetComponent<SpriteRenderer>().sprite.bounds.size.x);
        }
    }
}

// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
/// <summary>Holiday: the water and grass shaders move with GAME time (_EcoTime), so the river and grass stop when the
/// sim is paused (Pause button, Leave screen, cards). One hidden object, made once when the game starts.</summary>
public class EcoClock : MonoBehaviour
{
    static readonly int EcoTimeId = Shader.PropertyToID("_EcoTime");
    float t;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Create()
    {
        var go = new GameObject("[EcoClock]");
        go.hideFlags = HideFlags.HideAndDontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<EcoClock>();
    }

    SimulationSpeedController speed;
    float nextLook;

    void Update()
    {
        if (speed == null && Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 1f; speed = FindFirstObjectByType<SimulationSpeedController>(); }
        bool running = (speed == null || speed.IsRunning) && !SimHud.Frozen;   // Pause button / Leave screen / cards pause the controller; holiday: river and grass also still before Start (Guided intro)
        if (running) t += Time.deltaTime;   // scaled time: also stops while timeScale is 0 (setup menu)
        if (t > 10000f) t -= 10000f;   // keep float precision (ripples repeat long before this)
        Shader.SetGlobalFloat(EcoTimeId, t);
    }
}

/// <summary>Holiday: only one EventSystem at a time. A scene loaded on top (Field Journal, Configuration, gallery)
/// brings its own; the newer one is switched off so Unity stops warning "There are 2 event systems".</summary>
static class SingleEventSystem
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init() { SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded; }

    static void OnLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Additive) return;
        foreach (var root in scene.GetRootGameObjects())
            foreach (var es in root.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true))
                if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current != es) es.gameObject.SetActive(false);
    }
}
