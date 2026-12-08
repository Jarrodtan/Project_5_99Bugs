// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Guided Exploration (Shumin's research, "Guided Exploration" tab): a 96-day story in four seasonal chapters
/// of 24 days, following Miloy (20 Blue Sheep, 2 Snow Leopards) or Snowy (25 / 3). Events pause the simulation and offer three
/// choices that add temporary buffs or debuffs (<see cref="GuidedEffects"/>); the ending is chosen from the
/// ecosystem's real state at the end of Day 96, or early if the focal animal dies. Endings are kept in an
/// Ending Gallery across restarts. Starts on its own when the simulation scene opens in Guided mode.
/// </summary>
public partial class GuidedChallenge : MonoBehaviour
{
    public const int ChallengeDays = 96;   // 30 Nov (Shumin, PDF p20): 4 seasons x 24 days, was 20
    static float QuietSecondsBetweenEvents => GameTuning.Current.quietSecondsBetweenEvents;   // holiday: tune in Resources/Config/GameTuning
    static float QuietDaysBetweenEvents => GameTuning.Current.quietDaysBetweenEvents;   // holiday: tune in Resources/Config/GameTuning
    public const string GalleryKey = "EcoBalance.GuidedEndings";

    // ---------- Events (BS/SL story events: code missions + Resources/Guided/Events.json) ----------

    class Choice { public string label, feedback; public Action apply; }
    class GuidedEvent
    {
        public string id, title, text;
        public bool conditionBased;      // shown before scheduled ones when both are waiting
        /// <summary>Holiday 3c: PDF "Event Slots": 0 scheduled, 1 condition-based, 2 flexible (code-built missions = 0).</summary>
        public int slot;
        public Func<bool> eligible;
        public Action environment;       // applied whatever the player picks
        public Choice[] choices;
        public Action<GuidedEvent> mission;   // M3 (Shumin's event library): a mission the player plays in the world instead of choices
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): 1-4 = only during that season's chapter (Summer, Autumn, Winter,
        // Spring); 0 = any time. Doc, Event Triggering Rules: "An event must ... belong to the current seasonal chapter."
        public int chapter;
    }

    List<GuidedEvent> events;
    readonly HashSet<string> resolved = new HashSet<string>();

    void BuildEvents()
    {
        // 30 Nov (Shumin): all M2 events GE01-GE08 removed; the story events are the doc's BS/SL missions.
        events = new List<GuidedEvent>();
        AddMissionEvents();   // BS01, BS02, BS03-F (GuidedMissions.cs)
        AddDataEvents();      // holiday 3a: choice events from Resources/Guided/Events.json (GuidedEventData.cs)
    }

    // ---------- Endings: GuidedEndings.cs (doc text, END01-END05, classification) ----------

    int PickEnding() => forcedEnding >= 0 ? forcedEnding : GuidedEndings.Classify(Sheep, Leopards, Vegetation);
    int forcedEnding = -1;          // test key 5: show this ending instead of the real one
    static int nextTestEnding;      // key 5 goes through the 5 endings in turn, one per press (across runs)

    /// <summary>Miloy or Snowy (the focal animal of the chosen story).</summary>
    public static string FocalName
    {
        get
        {
            var fm = FamilyManager.Instance;
            bool sheep = FamilyManager.SelectedStory == FamilyStory.BlueSheep;
            return fm != null ? (sheep ? fm.miloName : fm.snowyName) : (sheep ? "Miloy" : "Snowy");
        }
    }

    /// <summary>
    /// The ending screen's line about the focal animal (doc, Ending Presentation: acknowledge whether Miloy or Snowy
    /// survived until the last day or died earlier). Kind words, never blaming the player.
    /// </summary>
    public static string FocalOutcome(string name, bool died, int day, FamilyDeathCause cause, int lastDay)
    {
        if (!died) return StoryText.Format("GuidedChallenge.made_it_through_all_four", "{0} made it through all four seasons!", name);   // 28 Nov: no "20 days" (Shumin dropped the day limit from the UI)
        return cause switch
        {
            FamilyDeathCause.Caught => StoryText.Format("GuidedChallenge.was_caught_by_a_snow", "{0} was caught by a Snow Leopard on Day {1}. The story ended early.", name, day),
            FamilyDeathCause.Hunger => StoryText.Format("GuidedChallenge.could_not_find_enough_food", "{0} could not find enough food and died on Day {1}. The story ended early.", name, day),
            FamilyDeathCause.Thirst => StoryText.Format("GuidedChallenge.could_not_find_enough_water", "{0} could not find enough water and died on Day {1}. The story ended early.", name, day),
            _ => StoryText.Format("GuidedChallenge.did_not_survive_past_day", "{0} did not survive past Day {1}. The story ended early.", name, day),
        };
    }

    // ---------- State ----------

    ClockService clock;
    SimulationSpeedController speed;
    int lastDay = -1;
    bool started, finished, showing;

    /// <summary>The challenge card or an event card is open (the mascot's hints and Help wait).</summary>
    public static bool PopupOpen { get; private set; }
    /// <summary>Guided run loaded but Start not pressed yet (intro card coming or showing).</summary>
    public static bool IntroPending { get; private set; }
    bool weatherShown;
    float quietUntil;

    int Day => clock != null ? clock.Day : 1;
    static float Vegetation => ResourcePatch.VegetationPercent();
    static int Count(bool predator)
    {
        int n = 0;
        foreach (var a in AnimalBrain.All) if (a != null && !a.IsCaught && a.IsPredatorSpecies == predator) n++;
        return n;
    }
    static int Sheep => Count(false);
    static int Leopards => Count(true);
    // ---------- Startup ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != ScreenFlow.Simulation) return;
        PopupOpen = false;   // a card left open by the last Guided run (Leave from its intro) must not silence the next run's mascot
        SeasonWeather.ForcedStartSeason = ScreenFlow.GuidedMode ? SeasonWeather.Season.Summer : (SeasonWeather.Season?)null;
        GuidedEffects.Clear();
        if (ScreenFlow.GuidedMode) new GameObject("[GuidedChallenge]").AddComponent<GuidedChallenge>();
    }

    void Awake()
    {
        PopupOpen = false;   // statics survive Play without a domain reload
        IntroPending = true;
        ResetChapters();
        instance = this;
        // Real animals and real deaths (Events mode), one model per animal so the counts match what children see.
        var sim = FindAnyObjectByType<EcosystemSimulator>();
        if (sim != null) sim.mode = EcosystemSimulator.SimulationMode.Events;
        foreach (var sp in FindObjectsByType<CreatureSpawner>()) sp.populationPerVisual = 1f;
        BuildEvents();
    }

    void OnDestroy()   // leaving the run: no Guided card is open and nothing waits for Start any more
    {
        IntroPending = false;
        if (instance == this) PopupOpen = false;
    }

    void Start()
    {
        clock = FindAnyObjectByType<ClockService>();
        speed = FindAnyObjectByType<SimulationSpeedController>();
        missionEvents = MissionEvents();   // the chosen story's wording (Miloy or Snowy)
        BuildUI();
    }

    void Update()
    {
        // Holiday feedback: Animal Inspection is only for when the player wants to look. While ANY Guided card, event,
        // chapter card or mission (find-and-tap, planting) is up, a tap on an animal does not open it.
        bool busy = !finished && (!introDone || showing || missionCardOpen || chapterOpen || mission != null || pending != null);
        if (busy && !AnimalInfoUI.Suppressed && AnimalInfoUI.Instance != null) AnimalInfoUI.Instance.HidePanel();
        AnimalInfoUI.Suppressed = busy;
        if (finished) { GuidedStatsCard.SetVisible(false); return; }   // holiday 15: no stats over the ending
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): until Start, keep the live weather box, name tags, ring and
        // camera buttons hidden: they flashed on load (also while the animals are still spawning) before the intro card.
        IntroPending = !introDone;
        // 28 Nov (Shumin): the weather box was drawn over event cards and popups: hide it while any card is up too.
        bool weatherWanted = introDone && !showing && !chapterOpen && !missionCardOpen && !ScreenFlow.LeaveOpen;   // no weather box behind any card or the Leave box
        if (!weatherWanted) { SimHud.SetWeatherVisible(false); weatherShown = false; }   // every frame: it can appear a moment later
        else if (!weatherShown) { SimHud.SetWeatherVisible(true); weatherShown = true; }
        GuidedStatsCard.SetVisible(weatherWanted && !ScreenFlow.LeaveOpen);   // holiday 15: focal stats, hidden behind cards like the weather box
        int day = Day;
        if (day != lastDay) { lastDay = day; GuidedEffects.NewDay(day); }
        if (!started)   // wait for the animals to spawn
        {
            started = Sheep > 0 || Leopards > 0;
            if (started) ApplyResume();   // SCRUM-375: Continue a saved story
            UpdatePill();
            return;
        }
        UpdatePill();

        if (FamilyManager.MainAnimalDead) { Finish(); return; }     // doc: Miloy / Snowy died = early ending, evaluated now
        if (Sheep == 0 && Leopards == 0) { Finish(); return; }       // early collapse
        if (day > ChallengeDays) { Finish(); return; }               // end of Day 96

        if (!string.IsNullOrEmpty(StoryOverReason)) { Finish(); return; }   // SCRUM-374: e.g. main animal died

        // The run keeps going under the Field Journal: the intro, chapter cards, fires and decisions wait until
        // the player is back to see them (an ending still shows: Finish closes the journal first).
        if (ScreenFlow.JournalOpen) return;

        if (!introDone) { ShowIntro(); return; }
        TrackMissionSteps(day);                                      // Badges and Achievement: Day 1-3 missions
        if (UpdateMission()) return;                                 // M3: a BS/SL event mission is running (GuidedMissions.cs)
        if (Mascot.Showing) return;                                  // 28 Nov: let the mascot finish its line (e.g. the intro) before a new card
        if (UpdateChapters(day)) return;                             // SCRUM-374: new season = chapter card
        // Holiday 3c, EVENT DIRECTOR (PDF "Event Progression and Priority Rules"): every story event (code-built
        // BS/SL missions and Events.json) goes through ONE pick: only one at a time, a waiting event holds the queue
        // (nothing else interrupts) and is re-checked when it is shown, one minimum gap after any card.
        if (UpdateNotice()) return;                                  // 3c-2b: an event is announced, waiting for Look
        var next = showing || missionCardOpen ? null : PickNextEvent();
        if (next != null)
        {
            if (EventGapOver && !ScreenFlow.JournalOpen) Notify(next);   // the run keeps going under the Journal: decisions wait for the player
            return;
        }
        if (UpdateMissionCards()) return;                            // daily mission decision, badge or question (lowest priority)
        if (!showing) UpdateFire(day);                               // SCRUM-390: grass fire player action
        if (!showing) UpdatePlanting();                              // player action: plant grass on brown patches
    }

    /// <summary>
    /// The single event pick. Priority (PDF): condition-based, then scheduled, then flexible; inside a slot the
    /// order in the list (code missions first, then Events.json). Due() re-validates day, season and trigger at
    /// the moment of showing, so an event whose condition is no longer true is simply not picked.
    /// </summary>
    GuidedEvent PickNextEvent()
    {
        GuidedEvent best = null;
        foreach (var e in events)
            if (Due(e) && (best == null || Rank(e) < Rank(best))) best = e;
        return best;
    }

    // ---------- 3c-2b: event notification (PDF "Event Notification & Audio") ----------
    // A due event is not opened straight away: the simulation pauses, the mascot says GE-M05 with a Look button,
    // and the card opens when the player taps Look. Camera and taps on the world keep working meanwhile.
    GuidedEvent pending;

    void Notify(GuidedEvent e)
    {
        if (speed != null) speed.Pause();
        pending = e;
        if (!Mascot.EventNotice(OpenPending)) OpenPending();   // no mascot here: open the card directly
    }

    void OpenPending()
    {
        var e = pending;
        pending = null;
        if (e != null && !showing && !finished) Show(e);
    }

    /// <summary>True while an announced event waits for Look. If the bubble was closed some other way, say it again.</summary>
    bool UpdateNotice()
    {
        if (pending == null) return false;
        if (!Mascot.Showing && !ScreenFlow.JournalOpen) Notify(pending);
        return true;
    }

    static int Rank(GuidedEvent e) => e.conditionBased ? 0 : e.slot == 2 ? 2 : 1;

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): a season-bound event that didn't fit into its season is skipped
    // (doc: "Invalidated events are skipped"), so "Summer brings plenty..." can't show in Spring.
    bool Due(GuidedEvent e) =>
        !resolved.Contains(e.id) && (e.chapter == 0 || e.chapter == ChapterForDay(Day)) && e.eligible();


    /// <summary>
    /// The break after a card: 12 real seconds, or a fifth of a game day if that is shorter. At 1x that is still
    /// 12 s; at 8x it is 1.5 s, the same share of a day, so the player sees the same amount happen after a decision
    /// at every speed instead of losing a day and a half to every break.
    /// </summary>
    float QuietGapSeconds
    {
        get
        {
            float realSecondsPerDay = ClockService.DaySeconds / Mathf.Max(1f, speed != null ? speed.CurrentSpeed : 1f);
            return Mathf.Min(QuietSecondsBetweenEvents, QuietDaysBetweenEvents * realSecondsPerDay);
        }
    }

    // quietUntil is set to "closed + 12 s" when a card closes; the break itself is QuietGapSeconds.
    bool EventGapOver => Time.unscaledTime >= quietUntil - QuietSecondsBetweenEvents + QuietGapSeconds;

    // ---------- Decision popup ----------

    void Show(GuidedEvent e)
    {
        showing = true;
        PopupOpen = true;
        if (speed != null) speed.Pause();
        HideSideUiNow();
        if (e.mission != null) { Mascot.Hide(); e.mission(e); return; }   // BS missions: their own cards (GuidedMissions.cs)
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): Shumin's event card has its own mascot beside it (GE-M05);
        // the HUD mascot would sit under the card, so it closes. The code-built popup keeps the HUD line.
        if (FindShuminUI()) { Mascot.Hide(); ShowShumin(e); return; }
        Mascot.GuidedEvent(false);   // GE-M05
        popupTitle.text = e.title;
        popupText.text = e.text;
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool has = i < e.choices.Length;
            choiceButtons[i].gameObject.SetActive(has);
            if (!has) continue;
            var c = e.choices[i];
            choiceLabels[i].text = c.label;
            choiceButtons[i].onClick.RemoveAllListeners();
            choiceButtons[i].onClick.AddListener(() => Choose(e, c));
        }
        popup.SetActive(true);
    }

    /// <param name="decisionSaid">The feedback card's mascot already said GE-M06: don't repeat it on the HUD.</param>
    void Choose(GuidedEvent e, Choice c, bool decisionSaid = false)
    {
        e.environment?.Invoke();
        c.apply();
        resolved.Add(e.id);
        chosenLabels[e.id] = c.label;   // Mission 2's outcome card says what was chosen
        if (popup != null) popup.SetActive(false);
        showing = false;
        PopupOpen = false;
        if (!decisionSaid) Mascot.GuidedEvent(true);    // GE-M06
        quietUntil = Time.unscaledTime + QuietSecondsBetweenEvents;
        if (speed != null) speed.Play();
        DramaDirector.Announce(c.feedback);
    }

    // ---------- Ending ----------

    /// <summary>Test key 5: end the story now with the next ending in turn (Collapse, Predator-Free, Disappearing Herd,
    /// Thriving, Fragile Balance, then round again), so every ending screen can be checked quickly.</summary>
    public void FinishForPresentation()
    {
        forcedEnding = nextTestEnding;
        nextTestEnding = (nextTestEnding + 1) % GuidedEndings.Count;
        Finish();
    }

    void Finish()
    {
        finished = true;
        HideMissionUI();
        DeleteSave();   // SCRUM-375: an ended story can't be continued
        if (speed != null) speed.Pause();
        ScreenFlow.CloseJournalOverlay();   // the ending would be hidden under the journal
        UnlockFinishedMissions();   // a badge earned just before the end is not lost
        int i = PickEnding();
        bool isNew = GuidedEndings.Unlock(i);
        var result = new GuidedScreens.Result {
            ending = i, isNew = isNew, day = Mathf.Min(Day, ChallengeDays),
            sheep = Sheep, leopards = Leopards, vegetation = Vegetation,
            focal = FocalLine(), focalDied = FamilyManager.MainAnimalDead, newBadges = newBadgesThisRun };
        LastResult = result;

        // Shumin's Ending screen when it's in the build; otherwise the card below.
        if (GuidedScreens.ShowEnding(result)) return;

        var e = GuidedEndings.All[i];
        endTitle.text = e.title;
        endText.text = StoryText.Format("GuidedChallenge.blue_sheep_snow_leopards_grass", "<b>{0}</b>\n\n{1}\n\n<i>{2}</i>\n\n<size=80%>Blue Sheep {3} · Snow Leopards {4} · Grass {5:0}%</size>", result.focal, e.description, e.takeaway, Sheep, Leopards, Vegetation)
                     + (isNew ? StoryText.Get("GuidedChallenge.color_e_a_new_ending", "\n<color=#E0A000>New ending unlocked!</color>") : "");
        endPanel.SetActive(true);
    }

    /// <summary>The last ending this session (tests read it).</summary>
    public static GuidedScreens.Result LastResult { get; private set; }

    string FocalLine()
    {
        bool died = FamilyManager.MainAnimalDead;
        int day = Mathf.Min(Day, ChallengeDays);
        var cause = FamilyDeathCause.Other;
        foreach (var loss in FamilyManager.Lost)
            if (loss.Role == FamilyRole.Main) { day = loss.Day; cause = loss.Cause; }
        return FocalOutcome(FocalName, died, day, cause, ChallengeDays);
    }

    void ShowGallery()
    {
        var sb = new System.Text.StringBuilder();
        foreach (int i in GuidedEndings.GalleryOrder)
        {
            var e = GuidedEndings.All[i];
            sb.Append(GuidedEndings.IsUnlocked(i) ? $"<b>{e.title}</b>\n<size=80%>{e.card}</size>\n\n" : StoryText.Get("GuidedChallenge.ending_locked", "<b>???</b>\n<size=80%>Not discovered yet. Try different choices!</size>\n\n"));
        }
        galleryText.text = GuidedEndings.Progress() + "\n\n" + sb;
        gallery.SetActive(true);
    }

    // ---------- Shumin's Guided Exploration HUD (GuidedExploration.unity), found by object name ----------

    Transform shuminRoot, introPanel, eventPanel, eventCard, feedbackCard;
    Transform introMascot, eventMascot, feedbackMascot;   // Shumin's mascots beside the intro, event and feedback cards
    bool introDone, introShown;

    // 28 Nov (Shumin): her Guided texts say "Miloy and his herd"; in Snowy's story use Snowy's name instead.
    static void UseStoryNames(Transform root)
    {
        if (root == null || FamilyManager.SelectedStory != FamilyStory.SnowLeopard) return;
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (string.IsNullOrEmpty(t.text) || !t.text.Contains("Miloy")) continue;
            t.text = t.text.Replace("Miloy and his herd", "Snowy and her family").Replace("Miloy's", "Snowy's")
                           .Replace("Miloy", "Snowy").Replace("Miloy and his family", "Snowy and her family").Replace("Miloy", "Snowy");
        }
    }

    // 28 Nov (Shumin): a dark see-through overlay behind the event cards and completion popup, so the busy world
    // behind doesn't distract. It is the event panel's first child, so it sits under every card in it.
    static void AddDimOverlay(Transform panel)
    {
        if (panel == null || panel.Find("[Dim Overlay]") != null) return;
        var dim = new GameObject("[Dim Overlay]", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)dim.transform;
        rt.SetParent(panel, false);
        rt.SetAsFirstSibling();
        // Cover the whole screen even if the panel itself is smaller.
        var canvas = panel.GetComponentInParent<Canvas>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        if (canvas != null && panel is RectTransform prt && prt.rect.width < ((RectTransform)canvas.transform).rect.width - 1f)
            rt.sizeDelta = ((RectTransform)canvas.transform).rect.size * 1.5f;
        var img = dim.GetComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
        img.raycastTarget = true;   // taps on the world behind are blocked while a card is up
    }

    bool FindShuminUI()
    {
        if (shuminRoot != null) return eventCard != null;
        var scene = SceneManager.GetSceneByName(SimHud.GuidedSceneName);
        if (!scene.isLoaded) return false;
        foreach (var root in scene.GetRootGameObjects())
            if (shuminRoot == null && root.GetComponent<Canvas>() != null && !root.name.StartsWith("[")) shuminRoot = root.transform;   // Shumin's canvas, not one made in code ([WeatherTab] ...)
        if (shuminRoot == null) return false;
        introPanel = Find(shuminRoot, "IntroPanel");
        eventPanel = Find(shuminRoot, "EventPanel");
        // Shumin's 27 Nov UI renamed the cards (Decision / Investigation event, Completion popup); the old
        // names stay as a fallback so an older GuidedExploration scene still works.
        eventCard = Find(eventPanel, "EventCard-DecisionMission") ?? Find(eventPanel, "EventCard");
        feedbackCard = Find(eventPanel, "OptionFeedbackCard") ?? Find(eventPanel, "FeedbackCard");
        introMascot = Find(shuminRoot, "IntroMascotPanel");
        eventMascot = Find(eventPanel, "MascotPanel");
        feedbackMascot = Find(eventPanel, "MascotPanel(CompletionVer)") ?? Find(eventPanel, "MascotPanel(FeedbackVer)");
        // Not used yet (no investigation events in the event list): keep them hidden.
        foreach (var unused in new[] { "EventCard-InvestigationMission", "InvestigationCompleteCard" })
        {
            var t = Find(eventPanel, unused);
            if (t != null) t.gameObject.SetActive(false);
        }
        // The intro mascot panel is a see-through, screen-sized image drawn over the intro card: it ate every tap
        // (Start could not be pressed). Only its bubble and buttons should catch taps.
        foreach (var m in new[] { introMascot, eventMascot, feedbackMascot })
        {
            if (m == null) continue;
            if (m.TryGetComponent(out Image mascotBg)) mascotBg.raycastTarget = false;
            var mascotArt = Find(m, "Mascot");
            if (mascotArt != null && mascotArt.TryGetComponent(out Image art)) art.raycastTarget = false;
        }
        UseStoryNames(shuminRoot);
        AddDimOverlay(eventPanel);
        if (eventPanel != null) eventPanel.gameObject.SetActive(false);
        if (introPanel != null) introPanel.gameObject.SetActive(false);
        if (introMascot != null) introMascot.gameObject.SetActive(false);
        OnTop(introPanel);
        OnTop(introMascot);   // after IntroPanel in the hierarchy, so it draws over the card's edge
        OnTop(eventPanel);
        return eventCard != null;
    }

    // The cards are part of the HUD canvas, so the season banner and the live weather line drew over
    // them. Their own canvas puts them above everything in the run (the journal overlay is 90).
    static void OnTop(Transform panel)
    {
        if (panel == null || panel.GetComponent<Canvas>() != null) return;
        var c = panel.gameObject.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 80;
        panel.gameObject.AddComponent<GraphicRaycaster>();
    }

    // The mock-up's day text is small and pale grey over the world: make it a readable dark pill.
    bool dayPanelStyled;
    void StyleDayPanel()
    {
        dayPanelStyled = true;
        DramaDirector.UpdateStatusVisibility();
        var panel = Find(shuminRoot, "DayPanel");
        if (panel == null) return;
        if (!panel.TryGetComponent(out Image bg)) bg = panel.gameObject.AddComponent<Image>();
        ScreenFlow.CreamPanel(bg);   // M3: same cream pill as the rest of Shu Min's HUD (was a dark pill)
        bg.raycastTarget = false;
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): "Day 1 / 20  Summer · Snow · -8°C" was squeezed to the
        // smallest size in the 467-wide pill; widen it into the free space before Field Journal (keeps its centre).
        // Grows leftwards only: its right edge stays a clear gap before the Field Journal button.
        if (panel is RectTransform prt && prt.sizeDelta.x < 620f)
        {
            float right = prt.anchoredPosition.x + (1f - prt.pivot.x) * prt.sizeDelta.x;
            if (Find(shuminRoot, "FieldJournalBtn") is RectTransform fj && fj.parent == prt.parent && fj.anchorMin == prt.anchorMin)   // same anchor, else the numbers don't compare
                right = Mathf.Min(right, fj.anchoredPosition.x - fj.pivot.x * fj.sizeDelta.x - 24f);
            prt.pivot = new Vector2(1f, prt.pivot.y);
            prt.sizeDelta = new Vector2(620f, prt.sizeDelta.y);
            prt.anchoredPosition = new Vector2(right, prt.anchoredPosition.y);
        }
        foreach (var name in new[] { "SeasonTxt", "Divider" })
        {
            var hide = Find(panel, name);
            if (hide != null) hide.gameObject.SetActive(false);
        }
        var day = Find(panel, "DayCounterTxt");
        if (day != null && day.TryGetComponent(out TextMeshProUGUI t))
        {
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16f, 4f); rt.offsetMax = new Vector2(-16f, -4f);
            t.color = ScreenFlow.InkColor;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMax = 30f;
            t.fontSizeMin = 22f;   // readable on a 10" tablet
        }
    }

    static Transform Find(Transform under, string name)
    {
        if (under == null) return null;
        foreach (var t in under.GetComponentsInChildren<Transform>(true))
            if (t.name.Trim().Trim('\'').Trim() == name) return t;
        return null;
    }

    static void SetText(Transform under, string name, string text)
    {
        var t = Find(under, name);
        if (t != null && t.TryGetComponent(out TextMeshProUGUI tmp)) tmp.text = text;
    }

    static void OnClick(Transform under, string name, UnityEngine.Events.UnityAction action)
    {
        var t = Find(under, name);
        if (t == null) return;
        if (!t.TryGetComponent(out Button b)) b = t.gameObject.AddComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(action);
    }

    // Shumin's intro card (wireframe 17): the run waits, paused, until Start. No Guided HUD after a few
    // seconds = skip the intro (the code-built popups still work).
    void ShowIntro()
    {
        if (introShown) return;
        if (!FindShuminUI())
        {
            if (Time.timeSinceLevelLoad > 5f) introDone = true;
            return;
        }
        introShown = true;
        if (introPanel == null) { introDone = true; return; }
        if (speed != null) speed.Pause();
        int card = 0;
        foreach (var t in introPanel.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith("AnimalCard"))
            {
                SimHud.SetIcon(Find(t, "AnimalImage"), SimHud.AnimalIcon(card == 1));   // [AI-GENERATED] Claude Code (Claude Opus 5.5): the picture spot was empty
                SetText(t, "AmountTxt", $"x{(card++ == 0 ? Sheep : Leopards)}");
            }
        SetText(Find(introPanel, "GrassCard"), "ValueTxt", $"{Vegetation:0}%");
        FillShuminChapterCard(1);   // holiday: the doc's Chapter 1 text for this story (Snowy had Miloy's)
        introPanel.gameObject.SetActive(true);
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): only the intro card can be used until Start: dim and
        // block the run behind it (Back still works), and no mascot until the run starts.
        Mascot.Hide();
        ShowIntroMascot();   // the intro card's own mascot on the right stays
        var blocker = IntroBlocker();
        SimHud.SetWeatherVisible(false);   // it is drawn above the card
        PopupOpen = true;
        OnClick(introPanel, "StartBtn", () =>
        {
            introPanel.gameObject.SetActive(false);
            if (blocker != null) Destroy(blocker);
            SimHud.SetWeatherVisible(true);
            SetTerrainEditVisible(true);
            if (introMascot != null) { Spotlight.Hide(introMascot); introMascot.gameObject.SetActive(false); }
            introDone = true;
            PopupOpen = false;
            Mascot.PlayGuidedIntro();   // GE-M01..03
            quietUntil = Time.unscaledTime + QuietSecondsBetweenEvents;
            if (speed != null) speed.Play();
        });
    }

    // [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5)
    // Full-screen dimmer just under the intro card (80) that eats every tap. The HUD's Back button is lifted
    // above it so a child can still leave before pressing Start.
    GameObject IntroBlocker()
    {
        // Plain dimmer in the HUD canvas, one sibling under the intro panel: the card, its mascot, Settings
        // and Back (later siblings / own canvases) stay tappable, everything else in the HUD does not.
        // The intro panel itself is screen-sized: only its card should catch taps, or it hides Back and the mascot.
        if (introPanel.TryGetComponent(out Image panelBg)) panelBg.raycastTarget = false;
        var go = new GameObject("IntroBlocker", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(introPanel.parent, false);
        go.transform.SetSiblingIndex(introPanel.GetSiblingIndex());
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(-4000f, -4000f); rt.offsetMax = new Vector2(4000f, 4000f);   // whole screen, whatever the parent's size
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.4f);
        SetTerrainEditVisible(false);   // its own canvas sits above the HUD
        return go;
    }

    static void SetTerrainEditVisible(bool on)
    {
        var c = GameObject.Find("TerrainEditCanvas");
        if (c != null && c.TryGetComponent(out Canvas canvas)) canvas.enabled = on;
    }
    // [AI-GENERATED END]

    // [AI-GENERATED] Claude Code (Claude Opus 5.5)
    // Guided Exploration Introduction screen (doc "Mascot Guidance System"): one friendly line beside the
    // challenge card, every time the card opens. Got It closes only the mascot; Start closes both.
    void ShowIntroMascot()
    {
        if (introMascot == null) return;
        SetText(introMascot, "DynamicTxt", Mascot.GuidedIntroScreenLine);
        Mascot.Speak(Mascot.GuidedIntroScreenLine);
        var bubble = Find(introMascot, "SpeechBubble") as RectTransform;
        if (bubble != null && Find(bubble, "GotItBtn") == null)
        {
            // The panel has no button: borrow the HUD mascot's Next button (same art) and put it under the bubble.
            var hudNext = Find(Find(shuminRoot, "MascotPanel"), "NextBtn");
            if (hudNext != null)
            {
                var btn = (RectTransform)Instantiate(hudNext.gameObject, bubble, false).transform;
                btn.name = "GotItBtn";
                // The button's top-right corner sits just under the bubble's bottom-right corner.
                // Shumin's 27 Nov bubble is turned 180° to mirror its tail: its left edge is then the
                // screen's right, so pick that corner and keep the button itself unturned (readable).
                bool flipped = bubble.right.x < 0f;
                btn.anchorMin = btn.anchorMax = new Vector2(flipped ? 0f : 1f, 0f);
                btn.pivot = new Vector2(1f, 1f);
                btn.rotation = Quaternion.identity;
                btn.anchoredPosition = new Vector2(flipped ? 10f : -10f, -8f);
                foreach (var t in btn.GetComponentsInChildren<TMP_Text>(true)) t.text = StoryText.Get("GuidedChallenge.got_it", "Got It");
                btn.gameObject.SetActive(true);
            }
        }
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): the card dims while the mascot speaks; Got It brings it back.
        OnClick(introMascot, "GotItBtn", () => { Mascot.StopVoice(); Spotlight.Hide(introMascot); introMascot.gameObject.SetActive(false); });
        introMascot.gameObject.SetActive(true);
        FitIntroMascot();
        Spotlight.Show(introMascot, card: introPanel);   // chapter card stays bright, like the doc wireframe
    }

    // 28 Nov visual check: the intro mascot's bubble + Got It sat on the Ecosystem Overview. Done once.
    bool introMascotFitted;
    void FitIntroMascot()
    {
        if (introMascotFitted || !(introMascot is RectTransform rt)) return;
        introMascotFitted = true;
        // Keep Shumin's spot and size; only lift it so the bubble and Got It sit above the Ecosystem Overview.
        rt.anchoredPosition += new Vector2(0f, 70f);
    }

    // GE-M05 beside the event card, GE-M06 beside the feedback card (Shumin's two panels inside EventPanel).
    void ShowEventMascot(bool feedback)
    {
        if (eventMascot != null)
        {
            eventMascot.gameObject.SetActive(!feedback);
            if (!feedback) { SetText(eventMascot, "DynamicTxt", Mascot.EventLine); Mascot.Speak(Mascot.EventLine); }
        }
        if (feedbackMascot != null)
        {
            feedbackMascot.gameObject.SetActive(feedback);
            if (feedback)
            {
                SetText(feedbackMascot, "DynamicTxt", Mascot.DecisionLine);
                SetText(feedbackMascot, "DynamicTxt-Completion Feedback", Mascot.DecisionLine);   // Shumin's 27 Nov name
                Mascot.Speak(Mascot.DecisionLine);
            }
        }
    }

    // Event card (wireframes 18-19): pick one of three options, then Confirm; the feedback card follows.
    // 28 Nov: the decision card left a big empty band between its title and the description: move the description
    // (keeping its size) up to sit just under the title. Done once; a later card reuses the moved text.
    // 28 Nov visual check: the feedback card's effect text ran past the bottom of its box. Keep the text's top where
    // Shumin put it, end it inside the box (the heading's parent), and let it shrink to fit.
    void FitInside(Transform text, Transform effectHeadingBox)
    {
        if (effectHeadingBox != null) FitTextInBox(text, effectHeadingBox.parent as RectTransform, widen: true);
    }

    /// <summary>Ends <paramref name="text"/> inside <paramref name="box"/> (and shrinks it to fit). widen: also use
    /// the box's width (not for option boxes: their radio button sits on the right).</summary>
    void FitTextInBox(Transform text, RectTransform box, bool widen)
    {
        if (!(text is RectTransform r) || box == null || r.parent == null) return;
        if (!r.TryGetComponent(out TMP_Text t)) return;
        if (!baseFontSize.TryGetValue(t, out float baseSize)) baseFontSize[t] = baseSize = t.fontSize;
        t.enableAutoSizing = false;
        t.fontSize = baseSize;
        var bc = new Vector3[4]; var rc = new Vector3[4];
        box.GetWorldCorners(bc); r.GetWorldCorners(rc);
        var parent = (RectTransform)r.parent;
        float boxBottom = parent.InverseTransformPoint(bc[0]).y + 8f;
        float textTop = parent.InverseTransformPoint(rc[1]).y;
        float textBottom = parent.InverseTransformPoint(rc[0]).y;
        if (textBottom < boxBottom) r.offsetMin += new Vector2(0f, boxBottom - textBottom);   // raise only its bottom edge
        // It only used a third of the box's width (long effects wrapped to 4 lines): use the box's width.
        if (widen)
        {
            float boxRight = parent.InverseTransformPoint(bc[2]).x - 24f;
            float textRight = parent.InverseTransformPoint(rc[2]).x;
            if (textRight < boxRight) r.offsetMax += new Vector2(boxRight - textRight, 0f);
        }
        // 28 Nov: auto-size didn't shrink it (the text area was already "big enough"): measure the wrapped text and
        // step the font down until it really fits between its top and the bottom of the box.
        float room = textTop - boxBottom;
        float width = r.rect.width - t.margin.x - t.margin.z;
        if (room <= 0f || width <= 0f) return;
        for (float size = baseSize; size >= baseSize * 0.6f; size -= 0.5f)
        {
            t.fontSize = size;
            if (t.GetPreferredValues(t.text, width, 0f).y <= room) break;
        }
    }
    readonly Dictionary<TMP_Text, float> baseFontSize = new Dictionary<TMP_Text, float>();

    readonly HashSet<Transform> gapsClosed = new HashSet<Transform>();
    /// <summary>Centres <paramref name="desc"/> in the space between <paramref name="title"/> and <paramref name="below"/>
    /// (decision card: "Choose an Option"; feedback card: the effect box). Once per text object.</summary>
    void CloseTitleGap(Transform title, Transform desc, Transform below)
    {
        if (desc == null || gapsClosed.Contains(desc) || !(title is RectTransform t) || !(desc is RectTransform d) || d.parent == null) return;
        gapsClosed.Add(desc);
        // 28 Nov (2nd look): moving it up just moved the empty band below it. Instead the description fills the whole
        // space between the title and "Choose an Option" (OptionTxt), with its text centred vertically in it, so the
        // space is even above and below whatever the text length.
        var parent = (RectTransform)d.parent;
        var option = below as RectTransform;
        if (option == null) return;
        var tc = new Vector3[4]; var dc = new Vector3[4]; var oc = new Vector3[4];
        t.GetWorldCorners(tc); d.GetWorldCorners(dc); option.GetWorldCorners(oc);
        const float Margin = 20f;
        float top = parent.InverseTransformPoint(tc[0]).y - Margin;      // under the title
        float bottom = parent.InverseTransformPoint(oc[1]).y + Margin;   // above "Choose an Option"
        float left = parent.InverseTransformPoint(dc[0]).x, right = parent.InverseTransformPoint(dc[2]).x;
        if (top - bottom < 60f) return;   // unexpected layout: leave it as Shumin placed it
        var pc = parent.rect.center;
        d.anchorMin = d.anchorMax = new Vector2(0.5f, 0.5f);
        d.pivot = new Vector2(0.5f, 0.5f);
        d.sizeDelta = new Vector2(right - left, top - bottom);
        d.anchoredPosition = new Vector2((left + right) * 0.5f - pc.x, (top + bottom) * 0.5f - pc.y);
        if (d.TryGetComponent(out TMP_Text txt)) txt.verticalAlignment = VerticalAlignmentOptions.Middle;
    }

    /// <param name="onDecided">Holiday 3c-2c: missions (BS01, BS02...) use the same card. Given, Confirm calls this
    /// instead of applying the choice and showing the "Today's effect" card (the mission runs its own flow).</param>
    void ShowShumin(GuidedEvent e, Action<Choice> onDecided = null)
    {
        Choice picked = null;
        SetText(eventCard, "FeedbackTitleTxt", e.title);
        // 28 Nov: long titles ("Mission 1: Find What You Need") wrapped onto two lines: shrink to fit one line instead.
        var titleTf = Find(eventCard, "FeedbackTitleTxt");
        if (titleTf != null && titleTf.TryGetComponent(out TMP_Text titleTxt))
        {
            if (!titleTxt.enableAutoSizing) { titleTxt.fontSizeMax = titleTxt.fontSize; titleTxt.fontSizeMin = titleTxt.fontSize * 0.6f; }
            titleTxt.enableAutoSizing = true;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
        }
        SetText(eventCard, "EventDescriptionTxt", e.text);
        CloseTitleGap(titleTf, Find(eventCard, "EventDescriptionTxt"), Find(eventCard, "OptionTxt"));
        var confirm = Find(eventCard, "ConfirmBtn");
        Button confirmButton = confirm != null ? confirm.GetComponent<Button>() : null;
        if (confirmButton != null) confirmButton.interactable = false;
        // Holiday 3c-2c: a find-and-tap mission has nothing to choose. No "Choose an Option" and no option boxes:
        // the goals are in the text and the button itself says "Let's explore!".
        bool noChoice = e.choices.Length == 0 && onDecided != null;
        var optionHeading = Find(eventCard, "OptionTxt");
        if (optionHeading != null) optionHeading.gameObject.SetActive(!noChoice);
        var confirmLabel = confirm != null ? confirm.GetComponentInChildren<TMP_Text>(true) : null;
        if (confirmLabel != null) confirmLabel.text = noChoice ? StoryText.Get("GuidedChallenge.lets_explore", "Let's explore!") : StoryText.Get("GuidedChallenge.confirm_choice", "Confirm Choice");
        if (noChoice && confirmButton != null) confirmButton.interactable = true;
        for (int i = 0; i < 3; i++)
        {
            var box = Find(eventCard, $"OptionBox0{i + 1}");
            if (box == null) continue;
            bool has = i < e.choices.Length;
            box.gameObject.SetActive(has);
            if (!has) continue;
            var c = e.choices[i];
            SetText(box, "Option Title", c.label);
            SetText(box, "EffectDescriptionTxt (1)", c.feedback);
            // 28 Nov: two-line effects ran out of the bottom of their option box: shrink to fit instead.
            // The text's own area reached below the box, so it never shrank: end it inside the box first.
            FitTextInBox(Find(box, "EffectDescriptionTxt (1)"), box as RectTransform, widen: false);
            if (box.TryGetComponent(out Image boxImage)) boxImage.color = Color.white;
            SelectedDot.Set(Find(box, "SelectionBtn"), false);
            OnClick(box, "SelectionBtn", () =>
            {
                picked = c;
                for (int j = 1; j <= 3; j++)
                {
                    var other = Find(eventCard, $"OptionBox0{j}");
                    if (other != null && other.TryGetComponent(out Image img)) img.color = other == box ? new Color(0.85f, 0.95f, 0.85f) : Color.white;
                    if (other != null) SelectedDot.Set(Find(other, "SelectionBtn"), other == box);
                }
                if (confirmButton != null) confirmButton.interactable = true;
            });
        }
        OnClick(eventCard, "ConfirmBtn", () =>
        {
            if (noChoice) { eventCard.gameObject.SetActive(false); eventPanel.gameObject.SetActive(false); onDecided(null); return; }
            if (picked == null) return;
            var chosen = picked;
            eventCard.gameObject.SetActive(false);
            if (onDecided != null) { eventPanel.gameObject.SetActive(false); onDecided(chosen); return; }
            if (feedbackCard == null) { eventPanel.gameObject.SetActive(false); Choose(e, chosen); return; }
            ShowEventMascot(true);   // GE-M06 beside the feedback card
            SetText(feedbackCard, "FeedbackTitleTxt", chosen.label);
            // 28 Nov: the effect was in the middle AND in the box, and the box heading still said "Option Name"
            // (Shumin's placeholder): the middle asks the player to watch, the box holds the effect.
            string WatchLine = StoryText.Get("GuidedChallenge.watch_line", "Watch the animals and the grass over the next few days. What changes?");
            SetText(feedbackCard, "FeedbackDescriptionTxt", WatchLine);
            SetText(feedbackCard, "EffectDurationTxt", StoryText.Get("GuidedChallenge.todays_effect", "Today's effect"));
            SetText(feedbackCard, "EffectDescriptionTxt (1)", chosen.feedback);
            SetText(feedbackCard, "ObservationDescriptionTxt (1)", WatchLine);
            feedbackCard.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();   // its rects are laid out now that it's shown
            FitInside(Find(feedbackCard, "EffectDescriptionTxt (1)"), effectHeadingBox: Find(feedbackCard, "EffectDurationTxt"));
            var effectHeading = Find(feedbackCard, "EffectDurationTxt");
            CloseTitleGap(Find(feedbackCard, "FeedbackTitleTxt"), Find(feedbackCard, "FeedbackDescriptionTxt"), effectHeading != null ? effectHeading.parent : null);
            OnClick(feedbackCard, "ContinueBtn", () =>
            {
                feedbackCard.gameObject.SetActive(false);
                eventPanel.gameObject.SetActive(false);
                Choose(e, chosen, feedbackMascot != null);
            });
        });
        ShowEventMascot(false);   // GE-M05 beside the event card
        eventCard.gameObject.SetActive(true);
        if (feedbackCard != null) feedbackCard.gameObject.SetActive(false);
        eventPanel.gameObject.SetActive(true);
    }


    // ---------- UI (built in code, 1920x1200 reference like the wireframes) ----------

    GameObject popup, endPanel, gallery, pillBox;
    TextMeshProUGUI pill, popupTitle, popupText, endTitle, endText, galleryText;
    Button[] choiceButtons; TextMeshProUGUI[] choiceLabels;

    void UpdatePill()
    {
        if (pill != null) pill.text = StoryText.Format("GuidedChallenge.day_pill", "Guided challenge · Day {0}", Day);   // 28 Nov (Shumin): no "/ 20", the story isn't a fixed day count
        if (FindShuminUI())   // Shumin's DayPanel: "Day 12 / 20 | Summer" in the mock-up
        {
            // One line across the whole panel: the season box alone was too narrow to read on a tablet.
            SetText(shuminRoot, "DayCounterTxt", $"<b>Day {Day}</b>   {SeasonWeather.CurrentSeason} · {SeasonWeather.Describe(SeasonWeather.CurrentWeather)} · {SeasonWeather.Temperature:0}°C");   // weather word dropped: the icon beside the pill shows it
            if (!dayPanelStyled) StyleDayPanel();
        }
        if (pillBox != null && pillBox.activeSelf == SimHud.Active) pillBox.SetActive(!SimHud.Active);   // Shumin's DayPanel shows it
    }

    void BuildUI()
    {
        var canvasGo = new GameObject("Guided Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;   // above the HUD and the Watch banner
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var root = canvasGo.transform;

        // Day counter, bottom-right (top is taken by Play/Pause/Reset, the banner and the season pill).
        pillBox = Box(root, "Day pill", new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(520f, 70f), new Color(0.08f, 0.1f, 0.14f, 0.8f), new Vector2(1f, 0f));
        pill = Label(pillBox.transform, "", 30f, Color.white);

        BuildMissionUI(root);   // tracker first, so every popup in this canvas draws over it

        // Decision popup.
        popup = Dim(root, "Decision");
        var card = Box(popup.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f), new Color(0.97f, 0.97f, 0.95f, 1f));
        popupTitle = Label(card.transform, "", 54f, new Color(0.12f, 0.16f, 0.2f), 60f, 40f, 620f, TextAlignmentOptions.Top);
        popupText = Label(card.transform, "", 36f, new Color(0.2f, 0.24f, 0.28f), 70f, 150f, 420f, TextAlignmentOptions.Top);
        choiceButtons = new Button[3]; choiceLabels = new TextMeshProUGUI[3];
        var colors = new[] { new Color(0.3f, 0.62f, 0.38f), new Color(0.28f, 0.5f, 0.75f), new Color(0.55f, 0.55f, 0.55f) };
        for (int i = 0; i < 3; i++)
        {
            var b = Box(card.transform, $"Choice {i + 1}", new Vector2(0.5f, 0f), new Vector2(0f, 300f - i * 125f), new Vector2(900f, 105f), colors[i], new Vector2(0.5f, 0f));
            choiceButtons[i] = b.AddComponent<Button>();
            choiceLabels[i] = Label(b.transform, "", 36f, Color.white);
        }
        popup.SetActive(false);

        BuildChapterUI(root);   // SCRUM-374
        BuildEventMissionUI(root);   // M3 event missions (BS/SL), under the ending screen

        // Ending screen.
        endPanel = Dim(root, "Ending");
        var endCard = Box(endPanel.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 820f), new Color(0.97f, 0.97f, 0.95f, 1f));
        endTitle = Label(endCard.transform, "", 64f, new Color(0.12f, 0.16f, 0.2f), 60f, 40f, 670f, TextAlignmentOptions.Top);
        endText = Label(endCard.transform, "", 36f, new Color(0.2f, 0.24f, 0.28f), 80f, 160f, 170f, TextAlignmentOptions.Top);
        Button(endCard.transform, StoryText.Get("GuidedChallenge.play_again", "Play again"), new Vector2(-370f, 50f), new Color(0.3f, 0.62f, 0.38f), ScreenFlow.RestartGuided);
        Button(endCard.transform, StoryText.Get("GuidedChallenge.ending_gallery", "Ending Gallery"), new Vector2(0f, 50f), new Color(0.28f, 0.5f, 0.75f), ShowGallery);
        Button(endCard.transform, "Home", new Vector2(370f, 50f), new Color(0.55f, 0.55f, 0.55f), ScreenFlow.GoHome);
        endPanel.SetActive(false);

        // Ending Gallery.
        gallery = Dim(root, "Gallery");
        var galCard = Box(gallery.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 1000f), new Color(0.97f, 0.97f, 0.95f, 1f));
        Label(galCard.transform, StoryText.Get("GuidedChallenge.ending_gallery", "Ending Gallery"), 56f, new Color(0.12f, 0.16f, 0.2f), 60f, 30f, 880f, TextAlignmentOptions.Top);
        galleryText = Label(galCard.transform, "", 32f, new Color(0.2f, 0.24f, 0.28f), 80f, 130f, 150f, TextAlignmentOptions.TopLeft);
        Button(galCard.transform, "Back", new Vector2(0f, 30f), new Color(0.55f, 0.55f, 0.55f), () => gallery.SetActive(false));
        gallery.SetActive(false);
    }

    static GameObject Dim(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);   // also blocks taps on the world behind
        return go;
    }

    static GameObject Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Vector2? pivot = null)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static void Button(Transform parent, string text, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var b = Box(parent, text, new Vector2(0.5f, 0f), pos, new Vector2(330f, 100f), color, new Vector2(0.5f, 0f));
        b.AddComponent<Button>().onClick.AddListener(onClick);
        Label(b.transform, text, 36f, Color.white);
    }

    // Text filling its parent, inset from each side, the top and the bottom; wraps and shrinks to fit.
    static TextMeshProUGUI Label(Transform parent, string text, float size, Color color,
                                 float side = 0f, float top = 0f, float bottom = 0f, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(parent, false);
        var rt = t.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(side, bottom);
        rt.offsetMax = new Vector2(-side, -top);
        t.text = text;
        t.color = color;
        t.alignment = align;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = size * 0.5f;
        t.raycastTarget = false;
        return t;
    }
}
