// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Shumin's updated Blue Sheep event library (research doc, "Blue Sheep Event &amp; Decision Library"), M3 subset:
/// BS01 Miloy's First Summer (Investigation), BS02 A Season of Plenty (Decision + planting) and
/// BS03-F A Predator's Home (Investigation). The player does something in the 3D world instead of only
/// picking a button: find and tap animals, grass and water, or plant grass.
/// Days follow the doc's 96-day story: BS01 from Day 2, BS02 Days 9-12, BS03-F Day 22 (fallback), SL01 Days 4-6.
/// All are Summer events (chapter 1, Days 1-24): they are skipped if Summer ends first (GuidedChallenge.Due).
/// </summary>
public partial class GuidedChallenge
{
    static float MissionTapRadiusPx => GameTuning.Current.missionTapRadiusPx;   // holiday: tune in Resources/Config/GameTuning
    static float MissionSkipAfterSeconds => GameTuning.Current.missionSkipAfterSeconds;   // holiday: tune in Resources/Config/GameTuning
    static int MissionPlantsNeeded => GameTuning.Current.missionPlantsNeeded;   // holiday: tune in Resources/Config/GameTuning

    class Objective
    {
        public string label, feedback;
        public bool done;
        public Func<Vector2, Camera, Vector3?> tryTap;   // returns where the valid target is, or null
        public Func<bool> poll;   // holiday: a goal done by looking at the UI (the Ecosystem Overview), checked every frame
    }

    GuidedEvent mission;
    readonly List<Objective> objectives = new List<Objective>();
    bool missionPlanting;      // BS02 "Grow More Grass" in progress
    int missionPlanted;
    float missionStartedAt;
    string missionCompletion, missionChallenge, lastFound;

    GameObject eventCardGo, missionTracker, missionDone, trackerBack, trackerSkip;
    float completeAt = -1f;   // holiday: last find is read for a moment before the completion card
    TextMeshProUGUI eventCardTitle, missionText, trackerTitle, trackerList, doneTitle, doneText;
    GameObject missionGoBtn, missionGrowBtn, missionNatureBtn;

    /// <summary>A mission's small tracker is up and the player is looking around the world (camera buttons stay usable).</summary>
    public static bool MissionSearching => instance != null && instance.missionTracker != null && instance.missionTracker.activeInHierarchy;

    /// <summary>A card is opening: hide the side UI (Dillon's mission tracker, the live weather box) this frame,
    /// not one frame later, so nothing is drawn over the card's edge (28 Nov visual check).</summary>
    void HideSideUiNow()
    {
        if (trackerBox != null) trackerBox.SetActive(false);
        SimHud.SetWeatherVisible(false);
        weatherShown = false;
    }

    static bool BlueSheepStory => FamilyManager.SelectedStory == FamilyStory.BlueSheep;

    void AddMissionEvents()
    {
        var list = new List<GuidedEvent>
        {
            new GuidedEvent {
                id = "BS01", title = StoryText.Get("GuidedMissions.miloy_s_first_summer", "Miloy's First Summer"), mission = StartBS01,
                text = StoryText.Get("GuidedMissions.summer_has_arrived_in_the", "Summer has arrived in the highlands! Miloy and his herd are surrounded by fresh grass and open mountain landscapes. ") +
                       StoryText.Get("GuidedMissions.as_miloy_explores_his_home", "As Miloy explores his home, he needs food and water to grow and stay healthy. Let's discover where he can find them!"),
                eligible = () => BlueSheepStory && Day >= 2, chapter = 1 },
            new GuidedEvent {
                id = "BS02", title = StoryText.Get("GuidedMissions.a_season_of_plenty", "A Season of Plenty"), mission = StartBS02,
                text = StoryText.Get("GuidedMissions.summer_brings_plenty_of_fresh", "Summer brings plenty of fresh grass to the highlands. As the sheep eat, the grass slowly grows back. ") +
                       StoryText.Get("GuidedMissions.should_we_help_more_grass", "Should we help more grass grow, or let nature take care of itself?"),
                eligible = () => BlueSheepStory && Day >= 9 && resolved.Contains("BS01"), chapter = 1 },   // PDF: Days 9-12
            new GuidedEvent {
                id = "BS03-F", title = StoryText.Get("GuidedMissions.a_predator_s_home", "A Predator's Home"), mission = StartBS03F,
                text = StoryText.Get("GuidedMissions.snow_leopards_share_the_highlands", "Snow Leopards share the highlands with Miloy's herd. They can be dangerous to Blue Sheep, ") +
                       StoryText.Get("GuidedMissions.but_they_also_play_an", "but they also play an important role in the ecosystem."),
                eligible = () => BlueSheepStory && Day >= 22 && resolved.Contains("BS02") && !resolved.Contains("BS03"), chapter = 1 },   // PDF: fallback on Day 22 when BS03 (Events.json) never came   // doc: Day 22 of 24, late Summer (was Day 6 = Autumn)
            // Snow Leopard library (Snowy's story).
            new GuidedEvent {
                id = "SL01", title = StoryText.Get("GuidedMissions.snowy_s_first_summer", "Snowy's First Summer"), mission = StartSL01,
                text = StoryText.Get("GuidedMissions.summer_has_arrived_in_the_2", "Summer has arrived in the highlands! Snowy is a young Snow Leopard living with her mother and sibling. ") +
                       StoryText.Get("GuidedMissions.while_the_cubs_grow_and", "While the cubs grow and explore, their mother searches for Blue Sheep to keep the family fed. Let's discover Snowy's family and the animals they depend on."),
                eligible = () => !BlueSheepStory && Day >= 4, chapter = 1 },   // PDF: Days 4-6
        };
        events.InsertRange(0, list);   // before the older GE events, so a mission wins when both are due
    }

    // ---------- The three missions ----------

    void StartBS01(GuidedEvent e)
    {
        objectives.Clear();
        var milo = FamilyManager.MainAnimal;
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.meet_miloy_find_and_tap", "Meet Miloy: find and tap Miloy"), feedback = StoryText.Get("GuidedMissions.you_found_miloy", "You found Miloy!"),
            done = milo == null,
            tryTap = (tap, cam) => milo != null && milo.Brain != null && Near(cam, tap, milo.Brain.transform.position) ? milo.Brain.transform.position : (Vector3?)null });
        bool anyGrass = false;
        foreach (var p in ResourcePatch.All) if (p != null && !p.IsWater && p.Amount > p.MaxAmount * 0.1f) { anyGrass = true; break; }
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.discover_food_tap_a_patch", "Discover Food: tap a patch of grass"),
            feedback = anyGrass ? StoryText.Get("GuidedMissions.blue_sheep_eat_grass_to", "Blue Sheep eat grass to get energy.") : StoryText.Get("GuidedMissions.there_s_no_green_grass", "There's no green grass right now, but Blue Sheep eat grass to get energy."),
            done = !anyGrass,
            tryTap = (tap, cam) => NearestPatch(cam, tap, false) });
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.discover_water_tap_a_water", "Discover Water: tap a water pool"), feedback = StoryText.Get("GuidedMissions.miloy_needs_water_to_stay", "Miloy needs water to stay healthy."),
            tryTap = (tap, cam) => NearestPatch(cam, tap, true) });
        missionCompletion = StoryText.Get("GuidedMissions.great_job_you_ve_discovered", "Great job! You've discovered what Miloy needs to grow and thrive in the highlands!");
        ShowMissionCard(e, StoryText.Get("GuidedMissions.can_you_discover_what_miloy", "Can you discover what Miloy needs to grow and stay healthy?"), false);
    }

    void StartBS02(GuidedEvent e)
    {
        objectives.Clear();
        missionPlanted = 0;
        ShowMissionCard(e, StoryText.Get("GuidedMissions.can_you_help_miloy_s", "Can you help Miloy's herd make the most of Summer while keeping the grassland healthy?"), true);
    }

    void StartBS03F(GuidedEvent e)
    {
        objectives.Clear();
        bool leopardAlive = AnyAlive(true);
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.discover_the_predator_tap_a", "Discover the Predator: tap a Snow Leopard"),
            feedback = leopardAlive ? StoryText.Get("GuidedMissions.snow_leopards_need_to_hunt", "Snow Leopards need to hunt other animals for food.") : StoryText.Get("GuidedMissions.no_snow_leopards_are_left", "No Snow Leopards are left, but they need to hunt other animals for food."),
            done = !leopardAlive,
            tryTap = (tap, cam) => NearestAnimal(cam, tap, true) });
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.discover_the_prey_tap_a", "Discover the Prey: tap a Blue Sheep"), feedback = StoryText.Get("GuidedMissions.blue_sheep_are_an_important", "Blue Sheep are an important food source for Snow Leopards."),
            done = !AnyAlive(false),
            tryTap = (tap, cam) => NearestAnimal(cam, tap, false) });
        missionCompletion = StoryText.Get("GuidedMissions.blue_sheep_and_snow_leopards", "Blue Sheep and Snow Leopards are connected through the food chain. Both play important roles in the highlands.");
        ShowMissionCard(e, StoryText.Get("GuidedMissions.can_you_discover_how_blue", "Can you discover how Blue Sheep and Snow Leopards depend on the highlands?"), false);
    }

    void StartSL01(GuidedEvent e)
    {
        objectives.Clear();
        objectives.Add(MemberObjective(FamilyRole.Main, StoryText.Get("GuidedMissions.meet_snowy_find_and_tap", "Meet Snowy: find and tap Snowy"),
            StoryText.Get("GuidedMissions.you_found_snowy_she_is", "You found Snowy! She is still growing and depends on her mother for food.")));
        objectives.Add(MemberObjective(FamilyRole.Mother, StoryText.Get("GuidedMissions.meet_the_family_tap_snowy", "Meet the Family: tap Snowy's mother"),
            StoryText.Get("GuidedMissions.snowy_s_mother_hunts_to", "Snowy's mother hunts to feed the family.")));
        objectives.Add(MemberObjective(FamilyRole.Sibling, StoryText.Get("GuidedMissions.meet_the_family_tap_snowy_2", "Meet the Family: tap Snowy's sibling"),
            StoryText.Get("GuidedMissions.snowy_and_her_sibling_depend", "Snowy and her sibling depend on their mother as they grow up together.")));
        objectives.Add(new Objective {
            label = StoryText.Get("GuidedMissions.discover_the_food_source_tap", "Discover the Food Source: tap a Blue Sheep"),
            feedback = StoryText.Get("GuidedMissions.snow_leopards_hunt_blue_sheep", "Snow Leopards hunt Blue Sheep for food. Both animals are important parts of the highlands."),
            done = !AnyAlive(false),
            tryTap = (tap, cam) => NearestAnimal(cam, tap, false) });
        missionCompletion = StoryText.Get("GuidedMissions.snowy_and_her_sibling_depend_2", "Snowy and her sibling depend on their mother for food. Their mother depends on the Blue Sheep living in the highlands. ") +
                            StoryText.Get("GuidedMissions.let_s_follow_snowy_s", "Let's follow Snowy's family and see how they survive together.");
        ShowMissionCard(e, StoryText.Get("GuidedMissions.can_you_find_snowy_s", "Can you find Snowy's family and discover where they get their food?"), false);
    }

    // A family member to find; already done (with a note) if that member is no longer alive.
    static Objective MemberObjective(FamilyRole role, string label, string feedback)
    {
        var m = FamilyManager.Get(role);
        return new Objective {
            label = label,
            feedback = m != null ? feedback : StoryText.Get("GuidedMissions.this_family_member_is_no", "This family member is no longer with Snowy, but the family keeps going."),
            done = m == null,
            tryTap = (tap, cam) => m != null && m.IsAlive && m.Brain != null && Near(cam, tap, m.Brain.transform.position) ? m.Brain.transform.position : (Vector3?)null };
    }

    // ---------- Flow: card -> tracker (tap in the world) -> completion card ----------

    void ShowMissionCard(GuidedEvent e, string challenge, bool decision)
    {
        mission = e;
        missionPlanting = false;
        missionChallenge = challenge;
        lastFound = null;
        missionDecision = decision;
        // Holiday 3c-2c (one card design for everything): the mission opens on Shumin's event card like every other
        // event; the code-built card below is only the fallback for a scene without her UI.
        if (FindShuminUI())
        {
            Mascot.Hide();
            HideSideUiNow();
            ShowShumin(MissionCardEvent(e, challenge, decision), c =>
            {
                if (c != null && c.label == GrowLabel) ChooseGrowGrass();
                else if (c != null && c.label == NatureLabel) ChooseLetNatureGrow();
                else BeginInvestigation();
            });
            return;
        }
        eventCardTitle.text = e.title;
        string goals = "";
        foreach (var o in objectives) goals += $"\n-  {o.label}";
        missionText.text = $"{e.text}\n\n<b>{challenge}</b>" + (decision ? "" : $"\n<size=85%>{goals}</size>");
        missionGoBtn.SetActive(!decision);
        missionGrowBtn.SetActive(decision);
        missionNatureBtn.SetActive(decision);
        missionTracker.SetActive(false);
        missionDone.SetActive(false);
        HideSideUiNow();
        eventCardGo.SetActive(true);
        missionChallenge = challenge;
        lastFound = null;
    }

    void BeginInvestigation()
    {
        eventCardGo.SetActive(false);
        missionStartedAt = Time.unscaledTime;
        trackerBack.SetActive(false);
        RefreshTracker();
        missionTracker.SetActive(true);
        if (AllObjectivesDone()) CompleteMission(missionCompletion);   // nothing left to find (e.g. no animals alive)
    }

    void ChooseGrowGrass()
    {
        eventCardGo.SetActive(false);
        missionPlanting = true;
        missionStartedAt = Time.unscaledTime;
        trackerBack.SetActive(true);
        RefreshTracker();
        missionTracker.SetActive(true);
    }

    void ChooseLetNatureGrow()
    {
        missionPlanting = false;
        eventCardGo.SetActive(false);
        missionTracker.SetActive(false);
        CompleteMission(missionPlanted > 0
            ? (missionPlanted == 1 ? StoryText.Get("GuidedMissions.planted_one", "You planted 1 patch of grass, and now nature can do the rest. Let's watch how the grass grows!") : StoryText.Format("GuidedMissions.planted_many", "You planted {0} patches of grass, and now nature can do the rest. Let's watch how the grass grows!", missionPlanted))
            : StoryText.Get("GuidedMissions.summer_already_provides_plenty_of", "Summer already provides plenty of grass. Let's watch how nature takes care of itself!"));
    }

    void BackToChoices()
    {
        missionPlanting = false;
        missionTracker.SetActive(false);
        if (mission != null && FindShuminUI()) { ShowMissionCard(mission, missionChallenge, missionDecision); return; }
        eventCardGo.SetActive(true);
    }

    bool missionDecision;
    static string GrowLabel => StoryText.Get("GuidedMissions.grow_more_grass", "Grow More Grass");
    static string NatureLabel => StoryText.Get("GuidedMissions.let_nature_grow", "Let Nature Grow");

    /// <summary>The mission as a card for Shumin's layout: the story text plus the challenge, and its options
    /// (a decision mission: grow grass or let nature grow; a find-and-tap mission: one "Let's explore!" with the goals).</summary>
    GuidedEvent MissionCardEvent(GuidedEvent e, string challenge, bool decision)
    {
        Choice[] choices;
        string goalText = "";
        if (decision)
            choices = new[] {
                new Choice { label = GrowLabel, feedback = StoryText.Get("GuidedMissions.plant_fresh_grass_on_brown", "Plant fresh grass on brown patches, then watch it grow.") },
                new Choice { label = NatureLabel, feedback = StoryText.Get("GuidedMissions.let_the_grass_grow_back", "Let the grass grow back by itself. Watch what happens!") } };
        else
        {
            // Nothing to choose: the goals go in the text and the card's button says "Let's explore!" (ShowShumin).
            foreach (var o in objectives) goalText += $"\n•  {o.label}";
            choices = new Choice[0];
        }
        return new GuidedEvent { id = e.id, title = e.title, text = $"{e.text}\n\n<b>{challenge}</b>{goalText}", choices = choices };
    }

    /// <summary>Called every frame from Update; true while a mission is running (nothing else happens).</summary>
    bool UpdateMission()
    {
        // Demo / test key: M starts the next mission now (BS01 -> BS02 -> BS03-F), whatever the day (M3 presentation).
        if (mission == null && !showing && !missionCardOpen && !ScreenFlow.JournalOpen
            && Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
        {
            string lib = BlueSheepStory ? "BS" : "SL";   // only this story's missions
            foreach (var e in events)
                if (e.mission != null && e.id.StartsWith(lib) && !resolved.Contains(e.id)) { Show(e); break; }
        }
        if (mission == null && pendingPlant != null && !showing && !missionCardOpen) StartPendingPlanting();
        if (mission == null) return false;
        if (!missionTracker.activeSelf) return true;
        foreach (var o in objectives)
            if (!o.done && o.poll != null && o.poll()) { o.done = true; lastFound = o.feedback; RefreshTracker(); }   // a card is up: its buttons drive the flow

        bool allFound = !missionPlanting && AllObjectivesDone();
        if (allFound)
        {
            // Holiday feedback: no extra button; the tracker shows the last "Done!" line for a moment, then the completion card.
            trackerSkip.SetActive(false);
            if (completeAt < 0f) completeAt = Time.unscaledTime + 1.5f;
            if (Time.unscaledTime >= completeAt) { completeAt = -1f; missionTracker.SetActive(false); CompleteMission(missionCompletion); }
            return true;
        }
        trackerSkip.SetActive(Time.unscaledTime - missionStartedAt > MissionSkipAfterSeconds);
        FitTracker();
        // 28 Nov visual check: the tracker covered the left edge of the Animal Inspection panel (right side):
        // slide it left while that panel is open.
        var trt = (RectTransform)missionTracker.transform;
        float wantX = SimHud.InspectionOpen ? -260f : 0f;
        if (!Mathf.Approximately(trt.anchoredPosition.x, wantX)) trt.anchoredPosition = new Vector2(wantX, trt.anchoredPosition.y);

        var cam = Camera.main;
        var pointer = Pointer.current;
        if (cam == null || pointer == null || !pointer.press.wasPressedThisFrame || PointerOverUI.IsOver()) return true;
        Vector2 tap = pointer.position.ReadValue();

        if (missionPlanting)
        {
            var p = NearestPlantable(cam, tap);
            if (p == null) return true;
            p.Restore(PlantAmount);
            PlantSparkle(p.transform.position);
            missionPlanted++;
            GrassPlanted++;
            RefreshTracker();
            if (missionPlanted >= MissionPlantsNeeded)
            {
                missionPlanting = false;
                missionTracker.SetActive(false);
                GuidedEffects.Add(GuidedEffects.Kind.PlantRegen, 1.5f, 5);
                CompleteMission(StoryText.Get("GuidedMissions.you_ve_helped_more_grass", "You've helped more grass grow! Let's see how Miloy and his herd use it.\n<size=80%>Grass grows back 50% faster for 5 days.</size>"));
            }
            return true;
        }

        foreach (var o in objectives)
        {
            if (o.done) continue;
            var at = o.tryTap(tap, cam);
            if (at == null) continue;
            o.done = true;
            PlantSparkle(at.Value);
            lastFound = o.feedback;   // shown in the tracker as text (Shumin's VO script has no mission lines: no voice)
            RefreshTracker();
            break;
        }
        // Everything found: the completion card follows after a short moment (top of UpdateMission).
        return true;
    }

    void SkipMission()
    {
        missionPlanting = false;
        missionTracker.SetActive(false);
        CompleteMission(missionCompletion ?? StoryText.Get("GuidedMissions.let_s_keep_watching_the", "Let's keep watching the highlands!"));
    }

    void CompleteMission(string text)
    {
        doneTitle.text = mission != null ? StoryText.Format("GuidedMissions.title_complete", "{0}: complete!", mission.title) : StoryText.Get("GuidedMissions.mission_complete", "Mission complete!");
        string found = "";
        foreach (var o in objectives) if (o.done) found += $"\n- {o.feedback}";
        doneText.text = text + (found.Length > 0 ? $"\n<size=80%>{found}</size>" : "");
        missionDone.SetActive(true);
        Mascot.Hide();   // the card is read, not voiced (same as the mission card); the HUD mascot would sit under its dim layer
    }

    void CloseMission()
    {
        missionDone.SetActive(false);
        eventCardGo.SetActive(false);
        missionTracker.SetActive(false);
        missionPlanting = false;
        if (mission != null) resolved.Add(mission.id);
        mission = null;
        objectives.Clear();
        missionCompletion = null;
        showing = false;
        PopupOpen = false;
        quietUntil = Time.unscaledTime + QuietSecondsBetweenEvents;
        if (speed != null) speed.Play();
    }

    void HideMissionUI()
    {
        if (eventCardGo != null) eventCardGo.SetActive(false);
        if (missionTracker != null) missionTracker.SetActive(false);
        if (missionDone != null) missionDone.SetActive(false);
        mission = null;
    }

    bool AllObjectivesDone()
    {
        foreach (var o in objectives) if (!o.done) return false;
        return true;
    }

    // 28 Nov visual check: no empty band under the goals when the tracker has no buttons (Back / Skip).
    float trackerFullHeight;
    void FitTracker()
    {
        var rt = (RectTransform)missionTracker.transform;
        bool buttons = (trackerBack != null && trackerBack.activeSelf) || (trackerSkip != null && trackerSkip.activeSelf);
        if (trackerFullHeight <= 0f) trackerFullHeight = rt.sizeDelta.y;   // the prefab's height (designer-set), 330 by default
        float h = buttons ? trackerFullHeight : trackerFullHeight - 100f;
        var lr = trackerList.rectTransform;
        lr.offsetMin = new Vector2(lr.offsetMin.x, buttons ? 110f : 20f);   // the goal list uses the space the buttons would take
        var tr = trackerTitle.rectTransform;
        tr.offsetMin = new Vector2(tr.offsetMin.x, h - 70f);   // title keeps its 52 px line under an 18 px top margin
        if (!Mathf.Approximately(rt.sizeDelta.y, h)) rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
    }

    void RefreshTracker()
    {
        FitTracker();
        trackerTitle.text = mission != null ? mission.title : "";
        if (missionPlanting)
        {
            trackerList.text = StoryText.Format("GuidedMissions.tap_the_grass_to_plant", "Tap the grass to plant new grass:  <b>{0} / {1}</b>", missionPlanted, MissionPlantsNeeded);
            return;
        }
        string s = "";
        foreach (var o in objectives) s += (o.done ? $"<color=#2E8B57><b>Done!</b></color>  <s>{o.label}</s>" : $"-  {o.label}") + "\n";
        if (!string.IsNullOrEmpty(lastFound)) s += $"<color=#2E8B57><i>{lastFound}</i></color>";   // the doc's narrative feedback for the last find
        trackerList.text = s.TrimEnd();
    }

    // ---------- Finding what was tapped ----------

    static float TapLimit => MissionTapRadiusPx * Screen.height / 1200f;

    static bool Near(Camera cam, Vector2 tap, Vector3 world)
    {
        Vector3 sp = cam.WorldToScreenPoint(world);
        return sp.z > 0f && Vector2.Distance(tap, sp) < TapLimit;
    }

    static Vector3? NearestAnimal(Camera cam, Vector2 tap, bool predator)
    {
        foreach (var a in AnimalBrain.All)
            if (a != null && !a.IsCaught && a.IsPredatorSpecies == predator && a.gameObject.activeInHierarchy && Near(cam, tap, a.transform.position))
                return a.transform.position;
        return null;
    }

    static bool AnyAlive(bool predator)
    {
        foreach (var a in AnimalBrain.All)
            if (a != null && !a.IsCaught && a.IsPredatorSpecies == predator && a.gameObject.activeInHierarchy) return true;
        return false;
    }

    static Vector3? NearestPatch(Camera cam, Vector2 tap, bool water)
    {
        foreach (var p in ResourcePatch.All)
            if (p != null && p.IsWater == water && (water || p.Amount > p.MaxAmount * 0.1f) && Near(cam, tap, p.transform.position))
                return p.transform.position;
        return null;
    }

    static ResourcePatch NearestPlantable(Camera cam, Vector2 tap)
    {
        float limit = TapLimit;
        ResourcePatch best = null;
        foreach (var p in ResourcePatch.All)
        {
            if (p == null || p.IsWater || GrassFire.IsBurning(p)) continue;
            Vector3 sp = cam.WorldToScreenPoint(p.transform.position);
            if (sp.z <= 0f) continue;
            float d = Vector2.Distance(tap, sp);
            if (d < limit) { limit = d; best = p; }
        }
        return best;
    }

    // ---------- UI (code-built, styled like Shumin's cards) ----------

    void BuildEventMissionUI(Transform root)
    {
        var ink = new Color(0.12f, 0.16f, 0.2f);
        var body = new Color(0.2f, 0.24f, 0.28f);
        var green = new Color(0.3f, 0.62f, 0.38f);
        var blue = new Color(0.28f, 0.5f, 0.75f);
        var grey = new Color(0.55f, 0.55f, 0.55f);

        // Mission card: what is happening, the challenge, and how to start.
        eventCardGo = Dim(root, "Mission");
        var card = Box(eventCardGo.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1200f, 740f)   /* clear of the Ecosystem Overview */, new Color(0.97f, 0.97f, 0.95f, 1f));
        eventCardTitle = Label(card.transform, "", 56f, ink, 60f, 40f, 620f, TextAlignmentOptions.Top);
        missionText = Label(card.transform, "", 34f, body, 70f, 140f, 190f, TextAlignmentOptions.Top);
        missionGoBtn = ButtonGo(card.transform, "Let's go!", new Vector2(0f, 50f), green, BeginInvestigation);
        missionGrowBtn = ButtonGo(card.transform, StoryText.Get("GuidedMissions.grow_more_grass", "Grow More Grass"), new Vector2(-230f, 50f), green, ChooseGrowGrass, 420f);
        missionNatureBtn = ButtonGo(card.transform, StoryText.Get("GuidedMissions.let_nature_grow", "Let Nature Grow"), new Vector2(230f, 50f), blue, ChooseLetNatureGrow, 420f);
        ScreenFlow.StyleLikeShumin(card, null);
        eventCardGo.SetActive(false);

        // Holiday: tracker and completion card are prefabs designers can edit (Resources/UI/...), see UiPrefab.
        missionTracker = UiPrefab.LoadOrBuild(TrackerPrefab, root, BuildMissionTracker);
        trackerTitle = UiPrefab.Part<TextMeshProUGUI>(missionTracker, "TrackerTitle");
        trackerList = UiPrefab.Part<TextMeshProUGUI>(missionTracker, "TrackerList");
        trackerBack = UiPrefab.OnClick(missionTracker, "BackButton", BackToChoices);
        trackerSkip = UiPrefab.OnClick(missionTracker, "SkipButton", SkipMission);
        missionTracker.SetActive(false);
        trackerSkip.SetActive(false);

        missionDone = UiPrefab.LoadOrBuild(DonePrefab, root, BuildMissionDone);
        doneTitle = UiPrefab.Part<TextMeshProUGUI>(missionDone, "DoneTitle");
        doneText = UiPrefab.Part<TextMeshProUGUI>(missionDone, "DoneText");
        UiPrefab.OnClick(missionDone, "ContinueButton", CloseMission);
        missionDone.SetActive(false);
    }

    public const string TrackerPrefab = "UI/MissionTracker", DonePrefab = "UI/MissionComplete";

    /// <summary>Default look of the mission tracker: a small card at the top while the player looks around and
    /// taps (no dim: the world must be tappable). Parts: TrackerTitle, TrackerList, BackButton, SkipButton.</summary>
    public static GameObject BuildMissionTracker(Transform root)
    {
        var ink = new Color(0.12f, 0.16f, 0.2f);
        var body = new Color(0.2f, 0.24f, 0.28f);
        var grey = new Color(0.55f, 0.55f, 0.55f);
        var go = Box(root, "MissionTracker", new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(860f, 330f), new Color(0.97f, 0.97f, 0.95f, 0.95f), new Vector2(0.5f, 1f));
        Label(go.transform, "", 38f, ink, 30f, 18f, 260f, TextAlignmentOptions.Top).name = "TrackerTitle";
        Label(go.transform, "", 28f, body, 40f, 80f, 110f, TextAlignmentOptions.TopLeft).name = "TrackerList";
        ButtonGo(go.transform, StoryText.Get("GuidedMissions.back_to_choices", "Back to choices"), new Vector2(-200f, 14f), grey, null, 340f, 80f).name = "BackButton";
        ButtonGo(go.transform, StoryText.Get("GuidedMissions.skip", "Skip"), new Vector2(220f, 14f), grey, null, 220f, 80f).name = "SkipButton";
        ScreenFlow.StyleLikeShumin(go, null);
        return go;
    }

    /// <summary>Default look of the "Mission complete" card. Parts: DoneTitle, DoneText, ContinueButton.</summary>
    public static GameObject BuildMissionDone(Transform root)
    {
        var ink = new Color(0.12f, 0.16f, 0.2f);
        var body = new Color(0.2f, 0.24f, 0.28f);
        var green = new Color(0.3f, 0.62f, 0.38f);
        var go = Dim(root, "MissionComplete");
        var doneCard = Box(go.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 700f), new Color(0.97f, 0.97f, 0.95f, 1f));
        Label(doneCard.transform, "", 54f, ink, 60f, 40f, 580f, TextAlignmentOptions.Top).name = "DoneTitle";
        Label(doneCard.transform, "", 34f, body, 70f, 150f, 180f, TextAlignmentOptions.Top).name = "DoneText";
        ButtonGo(doneCard.transform, StoryText.Get("GuidedMissions.continue", "Continue"), new Vector2(0f, 50f), green, null).name = "ContinueButton";
        ScreenFlow.StyleLikeShumin(doneCard, null);
        return go;
    }

    static GameObject ButtonGo(Transform parent, string text, Vector2 pos, Color color, UnityEngine.Events.UnityAction onClick, float width = 330f, float height = 100f)
    {
        var b = Box(parent, text, new Vector2(0.5f, 0f), pos, new Vector2(width, height), color, new Vector2(0.5f, 0f));
        var btn = b.AddComponent<Button>();
        if (onClick != null) btn.onClick.AddListener(onClick);
        Label(b.transform, text, height * 0.36f, Color.white, 12f);
        return b;
    }
}
