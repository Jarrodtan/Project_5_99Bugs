// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5)
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runs the three daily missions (<see cref="GuidedAchievements"/>) inside a Guided story:
///   - a tracker card lists the current mission's steps and ticks them off as the child does them;
///   - the Mission 1 and 2 decisions are ordinary Guided events (Shu Min's event + feedback cards), worded for the
///     chosen story (Miloy's herd or Snowy's family);
///   - Mission 2's badge card shows what happened after the survival choice (catches, populations);
///   - after Day 3 a question asks how one species affects another (a wrong answer gets a hint, never a "fail");
///   - a finished mission pops its medal with confetti and unlocks the achievement for good.
/// Missions never block the story: a step missed on its day can still be done later.
/// </summary>
public partial class GuidedChallenge
{
    readonly Dictionary<string, string> chosenLabels = new Dictionary<string, string>();

    struct DayStart { public int sheep, leopards; public float grass; }
    readonly Dictionary<int, DayStart> dayStarts = new Dictionary<int, DayStart>();
    readonly Dictionary<int, int> catchesByDay = new Dictionary<int, int>();

    /// <summary>Badges first unlocked in this run (the ending screen pops them).</summary>
    readonly List<string> newBadges = new List<string>();
    string[] newBadgesThisRun => newBadges.ToArray();

    bool missionCardOpen;
    List<GuidedEvent> missionEvents;

    // Holiday 3c (PDF: "a minimum observation interval should separate consecutive major events, regardless of
    // simulation speed"): mission cards use the same gap as every other card. That gap is already a share of a
    // game day (QuietGapSeconds), so at 8x it is short and a mission still belongs to its day.
    bool MissionGapOver => EventGapOver;

    static bool SnowyStory => FamilyManager.SelectedStory == FamilyStory.SnowLeopard;

    // ---------- Mission decisions (shown through the normal event cards) ----------

    List<GuidedEvent> MissionEvents()
    {
        Choice Nature(string feedback) => new Choice { label = StoryText.Get("GuidedDailyMissions.let_nature_take_its_course", "Let nature take its course"), feedback = feedback, apply = () => { } };
        string name = FocalName;
        if (SnowyStory)
            return new List<GuidedEvent>
            {
                new GuidedEvent {
                    id = GuidedAchievements.ResourceDecision, title = StoryText.Get("GuidedDailyMissions.mission_find_what_you_need", "Mission 1: Find What You Need"),
                    text = StoryText.Format("GuidedDailyMissions.and_her_family_walked_far", "{0} and her family walked far today and they are tired, hungry and thirsty. Every animal needs food and water to survive. What should the family do first?", name),
                    eligible = () => Day >= 1 && Leopards > 0,
                    choices = new[] {
                        new Choice { label = StoryText.Get("GuidedDailyMissions.go_to_the_stream_for", "Go to the stream for a drink"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_get_thirsty", "The Snow Leopards get thirsty 25% more slowly today. Tap one to watch its Hydration."),
                                     apply = () => GuidedEffects.Add(GuidedEffects.Kind.LeopardThirst, GameTuning.Current.effectSlower, 1) },
                        new Choice { label = StoryText.Get("GuidedDailyMissions.rest_in_the_shade_to", "Rest in the shade to save energy"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_get_hungry", "The Snow Leopards get hungry 25% more slowly today. Tap one to watch its Fullness."),
                                     apply = () => GuidedEffects.Add(GuidedEffects.Kind.LeopardHunger, GameTuning.Current.effectSlower, 1) },
                        Nature(StoryText.Get("GuidedDailyMissions.the_family_will_look_for", "The family will look for food and water on its own. Watch where they go!")) } },
                new GuidedEvent {
                    id = GuidedAchievements.SafetyDecision, title = StoryText.Get("GuidedDailyMissions.mission_stay_safe_stay_strong", "Mission 2: Stay Safe, Stay Strong"),
                    text = StoryText.Format("GuidedDailyMissions.s_mother_has_spotted_a", "{0}'s mother has spotted a herd of Blue Sheep. Hunting is hard and risky, but the family needs food to stay strong. What should they do?", name),
                    eligible = () => Day >= 2 && Sheep > 0 && Leopards > 0,
                    choices = new[] {
                        new Choice { label = StoryText.Get("GuidedDailyMissions.help_mother_hunt", "Help Mother hunt"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_catch_prey", "The Snow Leopards catch prey more often today."),
                                     apply = () => GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, GameTuning.Current.effectHunt, 1) },
                        new Choice { label = StoryText.Get("GuidedDailyMissions.stay_hidden_and_wait", "Stay hidden and wait"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_save_energy", "The Snow Leopards save energy today, and the herd escapes more often."),
                                     apply = () => { GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, -GameTuning.Current.effectHunt, 1); GuidedEffects.Add(GuidedEffects.Kind.LeopardHunger, GameTuning.Current.effectRestHunger, 1); } },
                        Nature(StoryText.Get("GuidedDailyMissions.the_hunters_and_the_herd", "The hunters and the herd are on their own today. Watch what happens!")) } },
            };
        return new List<GuidedEvent>
        {
            new GuidedEvent {
                id = GuidedAchievements.ResourceDecision, title = StoryText.Get("GuidedDailyMissions.mission_find_what_you_need", "Mission 1: Find What You Need"),
                text = StoryText.Format("GuidedDailyMissions.s_herd_is_getting_hungry", "{0}'s herd is getting hungry and thirsty. Every animal needs food and water to survive. Where should the herd go first?", name),
                eligible = () => Day >= 1 && Sheep > 0,
                choices = new[] {
                    new Choice { label = StoryText.Get("GuidedDailyMissions.lead_them_to_fresh_grass", "Lead them to fresh grass"), feedback = StoryText.Get("GuidedDailyMissions.the_blue_sheep_get_hungry", "The Blue Sheep get hungry 25% more slowly today. Tap one to watch its Fullness."),
                                 apply = () => GuidedEffects.Add(GuidedEffects.Kind.SheepHunger, GameTuning.Current.effectSlower, 1) },
                    new Choice { label = StoryText.Get("GuidedDailyMissions.lead_them_to_the_stream", "Lead them to the stream"), feedback = StoryText.Get("GuidedDailyMissions.the_blue_sheep_get_thirsty", "The Blue Sheep get thirsty 25% more slowly today. Tap one to watch its Hydration."),
                                 apply = () => GuidedEffects.Add(GuidedEffects.Kind.SheepThirst, GameTuning.Current.effectSlower, 1) },
                    Nature(StoryText.Get("GuidedDailyMissions.the_herd_will_look_for", "The herd will look for food and water on its own. Watch where they go!")) } },
            new GuidedEvent {
                id = GuidedAchievements.SafetyDecision, title = StoryText.Get("GuidedDailyMissions.mission_stay_safe_stay_strong", "Mission 2: Stay Safe, Stay Strong"),
                text = StoryText.Format("GuidedDailyMissions.a_snow_leopard_is_watching", "A Snow Leopard is watching {0}'s herd from the rocks. It needs food for its family, and the Blue Sheep need to stay safe. What should we do?", name),
                eligible = () => Day >= 2 && Sheep > 0 && Leopards > 0,
                choices = new[] {
                    new Choice { label = StoryText.Get("GuidedDailyMissions.help_the_herd_stay_alert", "Help the herd stay alert"), feedback = StoryText.Get("GuidedDailyMissions.the_blue_sheep_escape_more", "The Blue Sheep escape more often today."),
                                 apply = () => GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, -GameTuning.Current.effectHunt, 1) },
                    new Choice { label = StoryText.Get("GuidedDailyMissions.help_the_snow_leopard_hunt", "Help the Snow Leopard hunt"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_catch_prey", "The Snow Leopards catch prey more often today."),
                                 apply = () => GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, GameTuning.Current.effectHunt, 1) },
                    Nature(StoryText.Get("GuidedDailyMissions.the_herd_and_the_hunter", "The herd and the hunter are on their own today. Watch what happens!")) } },
        };
    }

    // ---------- Per-frame ----------

    void OnEnable() => AnimalBrain.Caught += OnCaught;
    void OnDisable() => AnimalBrain.Caught -= OnCaught;

    void OnCaught(AnimalBrain hunter, AnimalBrain prey)
    {
        if (finished) return;
        catchesByDay.TryGetValue(Day, out int n);
        catchesByDay[Day] = n + 1;
    }

    /// <summary>Ticks off steps the player or the clock completed. Cheap; called every frame of the run.</summary>
    void TrackMissionSteps(int day)
    {
        if (!dayStarts.ContainsKey(day)) dayStarts[day] = new DayStart { sheep = Sheep, leopards = Leopards, grass = Vegetation };
        foreach (var m in GuidedAchievements.All)
            if (day > m.day) resolved.Add(GuidedAchievements.DayDone(m.day));
        if (!resolved.Contains(GuidedAchievements.InspectStep))
        {
            var info = AnimalInfoUI.Instance;
            if (info != null && info.SelectedAnimal != null) resolved.Add(GuidedAchievements.InspectStep);
        }
        UpdateTracker(day);
    }

    /// <summary>Opens a mission card or decision when one is due. True when one is open or just opened.</summary>
    bool UpdateMissionCards()
    {
        if (missionCardOpen) return true;
        if (showing || chapterOpen) return false;

        foreach (var m in GuidedAchievements.All)
            if (GuidedAchievements.IsComplete(m, resolved) && !resolved.Contains(GuidedAchievements.Celebrated(m.id)))
            {
                ShowMissionComplete(m);
                return true;
            }
        if (GuidedAchievements.QuestionReady(resolved)) { ShowBalanceQuestion(); return true; }

        if (!MissionGapOver) return false;
        foreach (var e in missionEvents)
            if (!resolved.Contains(e.id) && e.eligible()) { Notify(e); return true; }   // 3c-2b: announced first
        return false;
    }

    // ---------- Tracker ----------

    GameObject trackerBox;
    TextMeshProUGUI trackerText;
    RectTransform trackerMedal;
    int trackerKey = -1;

    // A mission whose decision can't come up any more (its animals are gone for good) can't be finished in this
    // run: the tracker skips it rather than ask for something impossible.
    bool MissionBlocked(GuidedAchievements.Mission m)
    {
        foreach (var e in missionEvents)
            if (!resolved.Contains(e.id) && !e.eligible() && Day > m.day)
                foreach (var s in m.steps)
                    if (s.id == e.id) return true;
        return false;
    }

    // Holiday: less clutter. The tracker folds into a round flag button on the left (HudIconTab); tap it to see the
    // mission beside it (folds back after UiStyle.tabOpenSeconds); a ticked step opens it to show the tick.
    HudIconTab dailyTrackerTab;
    string dailyTrackerFull = "";

    void ApplyTrackerText()
    {
        if (trackerText == null || trackerBox == null) return;
        trackerText.text = dailyTrackerFull;
    }

    void UpdateTracker(int day)
    {
        if (trackerBox == null) return;
        var m = introDone ? GuidedAchievements.Current(day, resolved, MissionBlocked) : null;
        bool show = m != null && !finished && !missionCardOpen && !showing && !chapterOpen && !ScreenFlow.LeaveOpen;   // 28 Nov: not behind the Leave box
        if (trackerBox.activeSelf != show) trackerBox.SetActive(show);
        if (!show) return;

        int key = ((int)m.id + 1) * 100000 + resolved.Count;
        if (key == trackerKey) return;
        bool stepTicked = trackerKey > 0 && trackerKey / 100000 == (int)m.id + 1;
        trackerKey = key;

        var sb = new System.Text.StringBuilder();
        sb.Append(StoryText.Format("GuidedDailyMissions.mission_of_day", "<size=72%><color=#8A6D3B>MISSION {0} OF {1} · DAY {2}</color></size>\n", (int)m.id + 1, GuidedAchievements.Count, m.day));
        sb.Append($"<b>{m.name}</b>");
        sb.Append("\n<size=82%>");
        foreach (var s in m.steps)
        {
            bool done = resolved.Contains(s.id);
            sb.Append(done ? $"<color=#2E7D4F>● <s>{s.text}</s></color>\n" : $"<color=#B9A27A>○</color> {s.text}\n");
        }
        sb.Append("</size>");
        dailyTrackerFull = sb.ToString();
        if (stepTicked && dailyTrackerTab != null) dailyTrackerTab.Open();   // show the tick, then fold back
        ApplyTrackerText();
        if (trackerMedal != null && trackerMedal.TryGetComponent(out BadgeMedalGraphic g)) { g.fill = GuidedAchievements.Colour(m.id); g.SetVerticesDirty(); }
        if (trackerMedal != null) SetText(trackerMedal, "Text", GuidedAchievements.Symbol(m.id));
        if (dailyTrackerTab != null) dailyTrackerTab.SetBadge(GuidedAchievements.Symbol(m.id), GuidedAchievements.Colour(m.id));   // holiday: mission number on the flag button
        if (stepTicked) StartCoroutine(EndingCelebration.PopIn((RectTransform)trackerBox.transform, 0f));   // a little bounce for each tick
    }

    // ---------- Mission cards (outcome, question, badge) ----------

    GameObject missionPanel, missionCard;
    TextMeshProUGUI missionHeader, missionTitle, missionBody;
    RectTransform missionMedal;
    Button[] missionButtons;
    TextMeshProUGUI[] missionButtonLabels;
    bool missionCardStyled;

    const float MissionButtonHeight = 95f, MissionButtonStep = 112f, MissionButtonBottom = 36f;

    void OpenMissionCard(string header, string title, string body, GuidedAchievements.Mission medal, params (string label, UnityEngine.Events.UnityAction onClick)[] buttons)
    {
        missionCardOpen = true;
        HideSideUiNow();   // 28 Nov: no tracker / weather box at the card's edge on its first frame
        PopupOpen = true;
        if (speed != null) speed.Pause();
        Mascot.Hide();
        if (!missionCardStyled) {   // always Shu Min's card look (rect, slightly rounded), like her event card
            ScreenFlow.StyleLikeShumin(missionCard, null); missionCardStyled = true; }
        missionHeader.text = header;
        missionTitle.text = title;
        missionBody.text = body;
        SetMissionButtons(buttons);
        if (trackerBox != null) trackerBox.SetActive(false);
        missionMedal.gameObject.SetActive(medal != null);
        float top = medal != null ? 335f : 180f;
        missionBody.rectTransform.offsetMax = new Vector2(missionBody.rectTransform.offsetMax.x, -top);
        if (medal != null)
        {
            foreach (Transform c in missionMedal) Destroy(c.gameObject);
            var chip = EndingCelebration.BadgeChip(missionMedal, medal, true, 1.25f);
            var crt = (RectTransform)chip.transform;
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f); crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(330f, 150f);
            StartCoroutine(EndingCelebration.PopIn(crt, 0.15f));
            EndingCelebration.Sparkle(this, crt);
        }
        missionPanel.SetActive(true);
        missionPanel.transform.SetAsLastSibling();
        StartCoroutine(EndingCelebration.PopIn((RectTransform)missionCard.transform, 0f));
    }

    // Buttons stack up from the bottom of the card; the text gets whatever height is left above them.
    void SetMissionButtons((string label, UnityEngine.Events.UnityAction onClick)[] buttons)
    {
        int n = Mathf.Min(buttons.Length, missionButtons.Length);
        for (int i = 0; i < missionButtons.Length; i++)
        {
            bool has = i < n;
            missionButtons[i].gameObject.SetActive(has);
            if (!has) continue;
            missionButtonLabels[i].text = buttons[i].label;
            missionButtons[i].onClick.RemoveAllListeners();
            missionButtons[i].onClick.AddListener(buttons[i].onClick);
            ((RectTransform)missionButtons[i].transform).anchoredPosition = new Vector2(0f, MissionButtonBottom + (n - 1 - i) * MissionButtonStep);
        }
        missionBody.rectTransform.offsetMin = new Vector2(missionBody.rectTransform.offsetMin.x, MissionButtonBottom + n * MissionButtonStep + 10f);
    }

    void CloseMissionCard()
    {
        missionPanel.SetActive(false);
        missionCardOpen = false;
        PopupOpen = false;
        quietUntil = Time.unscaledTime + QuietSecondsBetweenEvents;
        if (speed != null && !finished) speed.Play();
    }

    // Survival Guardian: the badge card doubles as the Day 2 outcome ("observe the outcome of a survival decision").
    string SafetyOutcome()
    {
        var sb = new System.Text.StringBuilder();
        if (chosenLabels.TryGetValue(GuidedAchievements.SafetyDecision, out var choice)) sb.Append(StoryText.Format("GuidedDailyMissions.you_chose", "You chose: <b>{0}</b>\n", choice));
        catchesByDay.TryGetValue(2, out int caught);
        sb.Append(caught == 0 ? StoryText.Get("GuidedDailyMissions.day2_none_caught", "On Day 2 no Blue Sheep were caught.\n")
                 : caught == 1 ? StoryText.Get("GuidedDailyMissions.day2_one_caught", "On Day 2 the Snow Leopards caught 1 Blue Sheep.\n")
                 : StoryText.Format("GuidedDailyMissions.on_day_the_snow_leopards", "On Day 2 the Snow Leopards caught {0} Blue Sheep.\n", caught));
        if (dayStarts.TryGetValue(2, out var start))
            sb.Append(StoryText.Format("GuidedDailyMissions.blue_sheep_at_the_start", "Blue Sheep: {0} at the start of the day, {1} now.   Snow Leopards: {2}, now {3}.\n", start.sheep, Sheep, start.leopards, Leopards));
        sb.Append(StoryText.Get("GuidedDailyMissions.snow_leopards_must_hunt_to", "\nSnow Leopards must hunt to feed their family, and Blue Sheep must stay alert to survive. A choice that helps one animal also changes things for the other."));
        return sb.ToString();
    }

    /// <summary>The story is ending (last day, or Miloy / Snowy died) before a finished mission's badge card could
    /// show: the badge is still earned, and appears as new on the ending screen.</summary>
    void UnlockFinishedMissions()
    {
        foreach (var m in GuidedAchievements.All)
        {
            if (Day > m.day) resolved.Add(GuidedAchievements.DayDone(m.day));
            if (!GuidedAchievements.IsComplete(m, resolved) || !resolved.Add(GuidedAchievements.Celebrated(m.id))) continue;
            if (GuidedAchievements.Unlock(m.id)) newBadges.Add(m.badge);
        }
    }

    void ShowMissionComplete(GuidedAchievements.Mission m)
    {
        resolved.Add(GuidedAchievements.Celebrated(m.id));
        bool isNew = GuidedAchievements.Unlock(m.id);
        if (isNew) newBadges.Add(m.badge);
        var body = m.id == GuidedAchievements.Id.SurvivalGuardian ? SafetyOutcome() + "\n\n" : "";
        body += StoryText.Format("GuidedDailyMissions.unlock_learning", "<b>{0}</b>\n<size=80%>Learning: {1}", m.unlockText, m.objective) + (isNew ? "" : StoryText.Get("GuidedDailyMissions.you_already_have_this_badge", " · You already have this badge. Great work again!")) + "</size>";
        OpenMissionCard(StoryText.Format("GuidedDailyMissions.mission_complete", "MISSION {0} COMPLETE!", (int)m.id + 1), isNew ? StoryText.Format("GuidedDailyMissions.new_badge", "New badge: {0}!", m.badge) : m.badge, body, m, (StoryText.Get("GuidedDailyMissions.yay_continue", "Yay! Continue"), CloseMissionCard));
        EndingCelebration.Burst(missionPanel.transform, isNew ? 110 : 60);
        // 28 Nov: no voice here: Shumin's VO script has no badge / mission-complete line (the card shows the text).
    }

    // Ecosystem Guardian (Shumin's doc, Badges and Achievement): "Players must consider how their family's needs affect
    // other animals and the wider ecosystem." 29 Nov: a decision on her event card like Missions 1 and 2, not a
    // right / wrong quiz on a code-built card; each feedback says how the choice reaches another species.
    void ShowBalanceQuestion()
    {
        string name = FocalName;
        Choice[] choices;
        string text;
        if (SnowyStory)
        {
            text = StoryText.Format("GuidedDailyMissions.s_family_has_caught_enough", "{0}'s family has caught enough food for now. Snow Leopards hunt Blue Sheep, and Blue Sheep eat grass. How should the family share the valley?", name);
            choices = new[] {
                new Choice { label = StoryText.Get("GuidedDailyMissions.rest_and_let_the_herd", "Rest and let the herd recover"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_hunt_less", "The Snow Leopards hunt less today, so more Blue Sheep survive. Watch: more sheep means more grass is eaten."),
                             apply = () => { GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, -GameTuning.Current.effectHunt, 1); GuidedEffects.Add(GuidedEffects.Kind.LeopardHunger, GameTuning.Current.effectRestHunger, 1); } },
                new Choice { label = StoryText.Get("GuidedDailyMissions.keep_hunting_while_it_is", "Keep hunting while it is easy"), feedback = StoryText.Get("GuidedDailyMissions.the_snow_leopards_catch_prey_2", "The Snow Leopards catch prey more often today. Watch: fewer sheep means the grass can grow back."),
                             apply = () => GuidedEffects.Add(GuidedEffects.Kind.HuntSuccess, GameTuning.Current.effectHunt, 1) },
                new Choice { label = StoryText.Get("GuidedDailyMissions.let_nature_take_its_course", "Let nature take its course"), feedback = StoryText.Get("GuidedDailyMissions.the_family_and_the_herd", "The family and the herd are on their own today. Watch how the leopards, sheep and grass change together."), apply = () => { } } };
        }
        else
        {
            text = StoryText.Format("GuidedDailyMissions.s_herd_has_found_a", "{0}'s herd has found a meadow, but the grass is getting short. Blue Sheep eat grass, and Snow Leopards hunt Blue Sheep. What should the herd do?", name);
            choices = new[] {
                new Choice { label = StoryText.Get("GuidedDailyMissions.move_on_and_let_the", "Move on and let the meadow regrow"), feedback = StoryText.Get("GuidedDailyMissions.the_blue_sheep_graze_more", "The Blue Sheep graze more gently today, so the grass grows back faster. Watch: more grass keeps the herd strong."),
                             apply = () => { GuidedEffects.Add(GuidedEffects.Kind.Graze, GameTuning.Current.effectSlower, 1); GuidedEffects.Add(GuidedEffects.Kind.PlantRegen, GameTuning.Current.effectFaster, 1); } },
                new Choice { label = StoryText.Get("GuidedDailyMissions.eat_as_much_as_they", "Eat as much as they can"), feedback = StoryText.Get("GuidedDailyMissions.the_blue_sheep_get_hungry_2", "The Blue Sheep get hungry more slowly today, but the meadow is eaten faster. Watch what happens to the grass."),
                             apply = () => { GuidedEffects.Add(GuidedEffects.Kind.SheepHunger, GameTuning.Current.effectSlower, 1); GuidedEffects.Add(GuidedEffects.Kind.Graze, GameTuning.Current.effectFaster, 1); } },
                new Choice { label = StoryText.Get("GuidedDailyMissions.let_nature_take_its_course", "Let nature take its course"), feedback = StoryText.Get("GuidedDailyMissions.the_herd_the_hunters_and", "The herd, the hunters and the grass are on their own today. Watch how they change together."), apply = () => { } } };
        }
        Show(new GuidedEvent {
            id = GuidedAchievements.BalanceQuestion, title = StoryText.Get("GuidedDailyMissions.mission_keep_the_balance", "Mission 3: Keep the Balance"),
            text = text, eligible = () => true, choices = choices });
    }

    // ---------- UI ----------

    public const string DailyTrackerPrefab = "UI/DailyMissionTracker", DailyCardPrefab = "UI/DailyMissionCard";

    void BuildMissionUI(Transform root)
    {
        // Holiday: both are prefabs designers can edit (Resources/UI/...); see UiPrefab.
        trackerBox = UiPrefab.LoadOrBuild(DailyTrackerPrefab, root, BuildDailyTracker);
        trackerMedal = UiPrefab.Part<RectTransform>(trackerBox, "Medal");
        trackerText = UiPrefab.Part<TextMeshProUGUI>(trackerBox, "TrackerText");
        var trt = (RectTransform)trackerBox.transform;
        if (trackerBox.TryGetComponent(out Image tImg)) tImg.raycastTarget = true;   // tap to open / close
        var tBtn = UiPrefab.GetOrAdd<Button>(trackerBox);
        tBtn.transition = UnityEngine.UI.Selectable.Transition.None;
        tBtn.onClick.AddListener(() => { if (dailyTrackerTab != null) dailyTrackerTab.Close(); });   // tap the open panel: fold back
        dailyTrackerTab = HudIconTab.Create("MissionTab", "Mission", UiStyle.Current.missionTabPosition, trt);
        trackerBox.SetActive(false);

        missionPanel = UiPrefab.LoadOrBuild(DailyCardPrefab, root, BuildDailyCard);
        missionCard = UiPrefab.PartGo(missionPanel, "Card");
        missionHeader = UiPrefab.Part<TextMeshProUGUI>(missionPanel, "Header");
        missionTitle = UiPrefab.Part<TextMeshProUGUI>(missionPanel, "Title");
        missionMedal = UiPrefab.Part<RectTransform>(missionPanel, "Medal");
        missionBody = UiPrefab.Part<TextMeshProUGUI>(missionPanel, "Body");
        missionButtons = new Button[3]; missionButtonLabels = new TextMeshProUGUI[3];
        for (int i = 0; i < 3; i++)
        {
            var b = UiPrefab.PartGo(missionPanel, $"Answer {i + 1}");
            missionButtons[i] = UiPrefab.GetOrAdd<Button>(b);
            missionButtonLabels[i] = b.GetComponentInChildren<TextMeshProUGUI>(true);
        }
        missionPanel.SetActive(false);
    }

    /// <summary>Default daily mission tracker, on the left under the HUD's top boxes (the Everest temperature box
    /// ends near y 260); taps go through it to the world. Parts: Medal (with Text), TrackerText.</summary>
    public static GameObject BuildDailyTracker(Transform root)
    {
        var box = Box(root, "DailyMissionTracker", new Vector2(0f, 1f), new Vector2(24f, -285f), new Vector2(560f, 230f), new Color(0.99f, 0.96f, 0.88f, 0.95f));
        box.GetComponent<Image>().sprite = RoundedSprite.Get(); box.GetComponent<Image>().type = Image.Type.Sliced;
        box.GetComponent<Image>().raycastTarget = false;
        var edge = box.AddComponent<Outline>(); edge.effectColor = new Color(0.55f, 0.42f, 0.25f, 0.8f); edge.effectDistance = new Vector2(3f, -3f);
        var medal = new GameObject("Medal", typeof(RectTransform)).GetComponent<RectTransform>();
        medal.SetParent(box.transform, false);
        medal.anchorMin = medal.anchorMax = medal.pivot = new Vector2(1f, 1f);
        medal.anchoredPosition = new Vector2(-16f, -14f); medal.sizeDelta = new Vector2(60f, 60f);
        medal.gameObject.AddComponent<BadgeMedalGraphic>().raycastTarget = false;
        var mt = EndingCelebration.Text(medal, "1", 34f, Color.white, FontStyles.Bold);
        mt.rectTransform.anchorMin = Vector2.zero; mt.rectTransform.anchorMax = Vector2.one; mt.rectTransform.offsetMin = mt.rectTransform.offsetMax = Vector2.zero;
        var text = Label(box.transform, "", 30f, new Color(0.22f, 0.16f, 0.1f), 22f, 14f, 12f, TextAlignmentOptions.TopLeft);
        text.name = "TrackerText";
        text.rectTransform.offsetMax = new Vector2(-84f, -14f);
        text.fontSizeMin = 22f;   // readable for young children
        return box;
    }

    /// <summary>Default daily mission card. Parts: Card, Header, Title, Medal, Body, Answer 1-3 (each with a text).</summary>
    public static GameObject BuildDailyCard(Transform root)
    {
        var panel = Dim(root, "DailyMissionCard");
        var cardGo = Box(panel.transform, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1160f, 900f), new Color(0.97f, 0.97f, 0.95f, 1f));
        var card = cardGo.transform;
        Label(card, "", 30f, new Color(0.55f, 0.42f, 0.25f), 60f, 34f, 820f, TextAlignmentOptions.Top).name = "Header";
        Label(card, "", 56f, new Color(0.12f, 0.16f, 0.2f), 60f, 80f, 740f, TextAlignmentOptions.Top).name = "Title";
        var medal = new GameObject("Medal", typeof(RectTransform)).GetComponent<RectTransform>();
        medal.SetParent(card, false);
        medal.anchorMin = medal.anchorMax = medal.pivot = new Vector2(0.5f, 1f);
        medal.anchoredPosition = new Vector2(0f, -165f); medal.sizeDelta = new Vector2(340f, 155f);
        var body = Label(card, "", 34f, new Color(0.2f, 0.24f, 0.28f), 70f, 180f, 160f, TextAlignmentOptions.Top);
        body.name = "Body";
        body.fontSizeMin = 24f;
        for (int i = 0; i < 3; i++)
        {
            var b = Box(card, $"Answer {i + 1}", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(960f, MissionButtonHeight), new Color(0.3f, 0.62f, 0.38f), new Vector2(0.5f, 0f));
            b.AddComponent<Button>();
            Label(b.transform, "", 34f, Color.white, 20f);
        }
        return panel;
    }
}
