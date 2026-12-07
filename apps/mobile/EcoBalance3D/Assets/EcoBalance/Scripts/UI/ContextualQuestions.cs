// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Contextual Questions CQ01-CQ05 (Shu Min's research, "Contextual Questions &amp; Reflection"), Free Exploration.
/// Each question fires once per run when its condition happens. The child picks a prediction (A/B/C) and
/// gets the matching feedback; the game then watches for the first outcome that really happens and shows
/// the prediction next to it, with a reflection message. Predictions are never marked right or wrong.
/// Uses Shu Min's ContextualPanel in UI.unity by object name: PredictionPanel, ConfirmPredictionPanel,
/// EventOccuredPanel.
/// </summary>
public class ContextualQuestions : MonoBehaviour
{
    /// <summary>True while a question or reflection is on screen (the mascot and hints stay quiet).</summary>
    public static bool Showing { get; private set; }

    // ---------- The questions (text from the research doc) ----------

    class Outcome { public string reflection; public System.Func<bool> happened; }
    class Question
    {
        public string id, situation, question, learning;
        public string[] options, feedback;
        public System.Func<bool> trigger;
        public System.Action begin;      // baseline values when the prediction is submitted
        public Outcome[] outcomes;       // checked in order; the first that happens is shown
    }

    List<Question> questions;
    readonly HashSet<string> asked = new HashSet<string>();
    readonly Queue<Question> waiting = new Queue<Question>();

    // Live numbers, updated twice a second.
    int sheep, leopards, maxSheep, startSheep, lastSheep, lastLeopards;
    float runStartDay = -1f;   // Day when the chosen animals were first counted (for CQ00)
    float settleUntil;   // [AI-GENERATED] Claude Code (Claude Opus 5.5): wait for the chosen animals to spawn after Start
    float veg;
    // Since the current prediction.
    int sheepAtPrediction, sheepBirths, sheepDeaths, sheepStarved, leopardsStarved, catches;
    float vegAtPrediction, predictionDay, lowVegSinceDay = -1f;
    bool leopardGotHungry, vegWasLow;
    readonly Dictionary<AnimalBrain, bool> leopardAbove30 = new Dictionary<AnimalBrain, bool>();

    ClockService clock;
    float Day => clock != null ? clock.Day + clock.TimeOfDay01 : Time.time / Mathf.Max(1f, ClockService.DaySeconds);

    void BuildQuestions()
    {
        string[] Fb(string a, string b, string c) => new[] { a, b, c };
        bool DaysPassed(float n) => Day - predictionDay >= n;
        questions = new List<Question>
        {
            // [AI-GENERATED] Claude Code (Claude Opus 5.5): one opening question in every Free run, half a day in,
            // so each child makes at least one prediction; CQ01-05 still come when their situation happens.
            new Question {
                id = "CQ00", situation = StoryText.Get("ContextualQuestions.your_ecosystem_has_started", "Your ecosystem has started!"),
                question = StoryText.Get("ContextualQuestions.what_do_you_think_will", "What do you think will happen to the Blue Sheep over the next few days?"),
                learning = StoryText.Get("ContextualQuestions.animal_numbers_change_with_food", "Animal numbers change with food, water, births and predators. Watching over time shows the pattern."),
                options = new[] { StoryText.Get("ContextualQuestions.there_will_be_more_blue", "There will be more Blue Sheep"), StoryText.Get("ContextualQuestions.there_will_be_fewer_blue", "There will be fewer Blue Sheep"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_watch", "Interesting prediction! Let's watch the Blue Sheep herd!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see", "Interesting prediction! Let's see what happens to the Blue Sheep!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe", "Interesting prediction! Let's observe whether the herd stays the same!")),
                trigger = () => runStartDay >= 0f && Day - runStartDay >= 0.5f && sheep > 0,
                outcomes = new[] {
                    new Outcome { happened = () => DaysPassed(3f) && sheep > sheepAtPrediction, reflection = StoryText.Get("ContextualQuestions.there_are_more_blue_sheep", "There are more Blue Sheep now than when you made your prediction! How does this compare with what you thought?") },
                    new Outcome { happened = () => DaysPassed(3f) && sheep < sheepAtPrediction, reflection = StoryText.Get("ContextualQuestions.there_are_fewer_blue_sheep", "There are fewer Blue Sheep now than when you made your prediction. What do you think caused it?") },
                    new Outcome { happened = () => DaysPassed(3f), reflection = StoryText.Get("ContextualQuestions.the_blue_sheep_herd_is", "The Blue Sheep herd is about the same size as before. What might change it later?") } } },
            new Question {
                id = "CQ01", situation = StoryText.Get("ContextualQuestions.the_grass_is_running_low", "The grass is running low!"),
                question = StoryText.Get("ContextualQuestions.what_might_happen_to_the", "What might happen to the Blue Sheep if there isn't enough grass?"),
                learning = StoryText.Get("ContextualQuestions.food_scarcity_affects_herbivores_without", "Food scarcity affects herbivores: without enough grass, Blue Sheep struggle to survive."),
                options = new[] { StoryText.Get("ContextualQuestions.there_will_be_more_blue", "There will be more Blue Sheep"), StoryText.Get("ContextualQuestions.some_blue_sheep_may_starve", "Some Blue Sheep may starve"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_watch_2", "Interesting prediction! Let's watch what happens to the Blue Sheep!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see_2", "Interesting prediction! Let's see if the Blue Sheep can find enough food!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe_2", "Interesting prediction! Let's observe how the Blue Sheep respond!")),
                trigger = () => veg < 30f && sheep > 0,
                outcomes = new[] {
                    new Outcome { happened = () => sheepStarved > 0, reflection = StoryText.Get("ContextualQuestions.some_blue_sheep_couldn_t", "Some Blue Sheep couldn't find enough food and died. How does this compare with your prediction?") },
                    new Outcome { happened = () => veg >= 50f && sheep > 0, reflection = StoryText.Get("ContextualQuestions.the_grass_has_grown_back", "The grass has grown back, and some Blue Sheep survived! How does this compare with your prediction?") },
                    new Outcome { happened = () => lowVegSinceDay >= 0f && Day - lowVegSinceDay >= 3f && sheep > 0 && sheepStarved == 0, reflection = StoryText.Get("ContextualQuestions.the_grass_is_still_scarce", "The grass is still scarce, but some Blue Sheep are surviving. What do you think might happen next?") } } },
            new Question {
                id = "CQ02", situation = StoryText.Get("ContextualQuestions.there_are_a_lot_fewer", "There are a lot fewer Blue Sheep now."),
                question = StoryText.Get("ContextualQuestions.how_might_fewer_blue_sheep", "How might fewer Blue Sheep affect the Snow Leopards?"),
                learning = StoryText.Get("ContextualQuestions.predators_depend_on_prey_when", "Predators depend on prey: when prey become scarce, predators can go hungry."),
                options = new[] { StoryText.Get("ContextualQuestions.snow_leopards_may_have_less", "Snow Leopards may have less food"), StoryText.Get("ContextualQuestions.snow_leopards_will_have_more", "Snow Leopards will have more food"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_watch_3", "Interesting prediction! Let's watch whether the Snow Leopards can find enough food!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe_3", "Interesting prediction! Let's observe what happens!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see_3", "Interesting prediction! Let's see how the Snow Leopards respond!")),
                trigger = () => maxSheep > 0 && sheep <= maxSheep * 0.7f && sheep > 0 && leopards > 0,
                outcomes = new[] {
                    new Outcome { happened = () => leopardGotHungry && sheep > 0, reflection = StoryText.Get("ContextualQuestions.a_snow_leopard_is_getting", "A Snow Leopard is getting very hungry while fewer Blue Sheep are around. How does this compare with your prediction?") },
                    new Outcome { happened = () => catches > 0, reflection = StoryText.Get("ContextualQuestions.a_snow_leopard_managed_to", "A Snow Leopard managed to catch a Blue Sheep and find food! How does this compare with your prediction?") },
                    new Outcome { happened = () => DaysPassed(3f) && leopards > 0 && leopardsStarved == 0, reflection = StoryText.Get("ContextualQuestions.the_snow_leopards_are_still", "The Snow Leopards are still surviving even though there are fewer Blue Sheep. What do you think might happen next?") } } },
            new Question {
                id = "CQ03", situation = StoryText.Get("ContextualQuestions.there_are_no_snow_leopards", "There are no Snow Leopards left."),
                question = StoryText.Get("ContextualQuestions.what_might_happen_to_the_2", "What might happen to the Blue Sheep without Snow Leopards?"),
                learning = StoryText.Get("ContextualQuestions.without_predators_prey_numbers_can", "Without predators, prey numbers can grow, but food and water still limit them."),
                options = new[] { StoryText.Get("ContextualQuestions.blue_sheep_may_increase", "Blue Sheep may increase"), StoryText.Get("ContextualQuestions.blue_sheep_may_decrease", "Blue Sheep may decrease"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe_4", "Interesting prediction! Let's observe how the Blue Sheep population changes!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see", "Interesting prediction! Let's see what happens to the Blue Sheep!"),
                              StoryText.Get("ContextualQuestions.let_s_watch_whether_the", "Let's watch whether the Blue Sheep population stays the same!")),
                trigger = () => lastLeopards >= 1 && leopards == 0 && sheep > 0,
                outcomes = new[] {
                    new Outcome { happened = () => sheepBirths > 0 && sheep > sheepAtPrediction, reflection = StoryText.Get("ContextualQuestions.the_blue_sheep_population_has", "The Blue Sheep population has grown without Snow Leopards around! How does this compare with your prediction?") },
                    new Outcome { happened = () => sheepDeaths > 0 && sheep < sheepAtPrediction, reflection = StoryText.Get("ContextualQuestions.even_without_snow_leopards_the", "Even without Snow Leopards, the Blue Sheep population has decreased. What else might affect their survival?") },
                    new Outcome { happened = () => DaysPassed(5f) && sheep == sheepAtPrediction && sheepBirths == 0 && sheepDeaths == 0, reflection = StoryText.Get("ContextualQuestions.the_blue_sheep_population_same", "The Blue Sheep population has stayed the same so far. What might happen if we observe it for longer?") } } },
            new Question {
                id = "CQ04", situation = StoryText.Get("ContextualQuestions.there_are_no_blue_sheep", "There are no Blue Sheep left."),
                question = StoryText.Get("ContextualQuestions.what_might_happen_to_the_3", "What might happen to the Snow Leopards without Blue Sheep to hunt?"),
                learning = StoryText.Get("ContextualQuestions.predators_need_prey_to_survive", "Predators need prey to survive: with no prey, they cannot find food."),
                options = new[] { StoryText.Get("ContextualQuestions.snow_leopards_may_struggle_to", "Snow Leopards may struggle to survive"), StoryText.Get("ContextualQuestions.snow_leopards_will_have_more", "Snow Leopards will have more food"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe_5", "Interesting prediction! Let's observe how the Snow Leopards manage without food!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see_4", "Interesting prediction! Let's see what happens!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_watch_4", "Interesting prediction! Let's watch how the Snow Leopards respond!")),
                trigger = () => lastSheep >= 1 && sheep == 0 && leopards > 0,
                outcomes = new[] {
                    new Outcome { happened = () => leopardsStarved > 0, reflection = StoryText.Get("ContextualQuestions.a_snow_leopard_couldn_t", "A Snow Leopard couldn't find enough food and died. How does this compare with your prediction?") },
                    new Outcome { happened = () => leopardGotHungry && sheep == 0, reflection = StoryText.Get("ContextualQuestions.a_snow_leopard_is_becoming", "A Snow Leopard is becoming very hungry because there are no Blue Sheep left to hunt. What do you think might happen next?") },
                    new Outcome { happened = () => DaysPassed(3f) && leopards > 0 && leopardsStarved == 0, reflection = StoryText.Get("ContextualQuestions.the_snow_leopards_have_survived", "The Snow Leopards have survived without Blue Sheep for now. Do you think they can continue surviving without food?") } } },
            new Question {
                id = "CQ05", situation = StoryText.Get("ContextualQuestions.the_blue_sheep_herd_is_2", "The Blue Sheep herd is growing!"),
                question = StoryText.Get("ContextualQuestions.what_might_happen_to_the_4", "What might happen to the grass if there are more Blue Sheep?"),
                learning = StoryText.Get("ContextualQuestions.more_herbivores_eat_more_plants", "More herbivores eat more plants: grazing and regrowth decide how much grass is left."),
                options = new[] { StoryText.Get("ContextualQuestions.grass_may_increase", "Grass may increase"), StoryText.Get("ContextualQuestions.grass_may_decrease", "Grass may decrease"), StoryText.Get("ContextualQuestions.nothing_will_change", "Nothing will change") },
                feedback = Fb(StoryText.Get("ContextualQuestions.interesting_prediction_let_s_watch_5", "Interesting prediction! Let's watch how the grass changes as the Blue Sheep graze!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_observe_6", "Interesting prediction! Let's observe what happens to the grass!"),
                              StoryText.Get("ContextualQuestions.interesting_prediction_let_s_see_5", "Interesting prediction! Let's see whether the amount of grass stays the same!")),
                trigger = () => startSheep > 0 && sheep >= startSheep * 1.3f,
                outcomes = new[] {
                    new Outcome { happened = () => veg <= vegAtPrediction - 10f, reflection = StoryText.Get("ContextualQuestions.the_amount_of_grass_has", "The amount of grass has decreased as the Blue Sheep keep grazing. How does this compare with your prediction?") },
                    new Outcome { happened = () => veg >= vegAtPrediction + 10f, reflection = StoryText.Get("ContextualQuestions.the_grass_has_grown_even", "The grass has grown even with more Blue Sheep around! What might have helped it grow back?") },
                    new Outcome { happened = () => DaysPassed(3f) && Mathf.Abs(veg - vegAtPrediction) <= 5f, reflection = StoryText.Get("ContextualQuestions.the_amount_of_grass_has_2", "The amount of grass has stayed almost the same so far. What do you think might happen if the Blue Sheep keep grazing?") } } },
        };
    }

    // ---------- Shu Min's panels ----------

    Transform root, predictionPanel, confirmPanel, occurredPanel;
    Button confirmBtn;
    Question active, watching;
    int picked = -1;
    SimulationSpeedController speed;
    bool wasRunning;
    float nextCheck;

    /// <summary>Adds the questions to the Free Exploration HUD (does nothing if the panel isn't there).</summary>
    public static void Attach(Transform hud)
    {
        var panel = Find(hud, "ContextualPanel");
        if (panel == null) return;
        var cq = hud.gameObject.AddComponent<ContextualQuestions>();
        cq.root = panel;
    }

    void Start()
    {
        BuildQuestions();
        clock = FindFirstObjectByType<ClockService>();
        speed = FindFirstObjectByType<SimulationSpeedController>();
        predictionPanel = Find(root, "PredictionPanel");
        confirmPanel = Find(root, "ConfirmPredictionPanel");
        occurredPanel = Find(root, "EventOccuredPanel");
        root.gameObject.SetActive(false);
        OnTop(root);

        for (int i = 0; i < 3; i++)
        {
            int n = i;
            OnClick(predictionPanel, $"OptionBtn_0{i + 1}", () => Pick(n));
        }
        var cb = Find(predictionPanel, "ConfirmBtn");
        if (cb != null) confirmBtn = cb.GetComponent<Button>();
        OnClick(predictionPanel, "ConfirmBtn", Confirm);
        OnClick(confirmPanel, "GotItBtn", Close);
        OnClick(occurredPanel, "ViewJournalBtn", () => { Close(); ScreenFlow.OpenJournalOverlay(); });
        OnClick(root, "CrossBtn", Close);

        AnimalBrain.Starved += OnStarved;
        AnimalBrain.Caught += OnCaught;
        AnimalBrain.Born += OnBorn;
    }

    void OnDestroy()
    {
        AnimalBrain.Starved -= OnStarved;
        AnimalBrain.Caught -= OnCaught;
        AnimalBrain.Born -= OnBorn;
        Showing = false;
    }

    void OnStarved(AnimalBrain a) { if (a.IsPredatorSpecies) leopardsStarved++; else { sheepStarved++; sheepDeaths++; } }
    void OnCaught(AnimalBrain predator, AnimalBrain prey) { catches++; if (prey != null && !prey.IsPredatorSpecies) sheepDeaths++; }
    void OnBorn(AnimalBrain baby) { if (baby != null && !baby.IsPredatorSpecies) sheepBirths++; }

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.5f;
        // [AI-GENERATED] Claude Code (Claude Opus 5.5): behind the Free setup menu the world still has the previous
        // run's animals. Counting them made "a lot fewer Blue Sheep" fire on Day 1 (e.g. 50 before, 10 chosen).
        // Start counting only once the chosen run is on screen and its animals have spawned.
        // Holiday: also wait while loading, before Start and during the mascot intro: animals were still spawning or
        // being cleared then, so "a lot fewer Blue Sheep" popped up the moment the load finished.
        if (ConfigurationScreen.Open || SimHud.HudHidden || SimHud.Frozen || Mascot.IntroShowing) { runStartDay = -1f; maxSheep = startSheep = lastSheep = lastLeopards = 0; settleUntil = Time.unscaledTime + 2f; return; }
        if (Time.unscaledTime < settleUntil) return;
        Count();
        if (runStartDay < 0f && sheep + leopards > 0) runStartDay = Day;

        if (watching != null && !Showing && !OtherPopupOpen())   // 28 Nov: the outcome waits for the Field Journal to close (it paused the run under it)
        {
            foreach (var o in watching.outcomes)
                if (o.happened()) { ShowOutcome(watching, o); break; }
        }

        foreach (var q in questions)
            if (!asked.Contains(q.id) && q.trigger()) { asked.Add(q.id); waiting.Enqueue(q); }
        // One at a time: the next waits until the current one has been answered and its outcome shown.
        if (!Showing && watching == null && waiting.Count > 0 && !OtherPopupOpen()) Ask(waiting.Dequeue());

        lastSheep = sheep;
        lastLeopards = leopards;
    }

    void Count()
    {
        sheep = leopards = 0;
        foreach (var a in AnimalBrain.All)
        {
            if (a == null || a.IsCaught) continue;
            if (a.IsPredatorSpecies)
            {
                leopards++;
                bool above = a.curr_hunger > 30f;
                if (leopardAbove30.TryGetValue(a, out bool was) && was && !above && watching != null) leopardGotHungry = true;
                leopardAbove30[a] = above;
            }
            else sheep++;
        }
        veg = ResourcePatch.VegetationPercent();
        if (startSheep == 0 && sheep > 0) startSheep = sheep;
        maxSheep = Mathf.Max(maxSheep, sheep);
        if (veg < 30f) { if (!vegWasLow) lowVegSinceDay = Day; vegWasLow = true; }
        else { vegWasLow = false; lowVegSinceDay = -1f; }
    }

    static bool OtherPopupOpen() => ScreenFlow.JournalOpen;   // open or still loading

    // ---------- Flow: question -> prediction feedback -> (watch) -> what happened ----------

    void Ask(Question q)
    {
        active = q;
        picked = -1;
        Showing = true;
        wasRunning = speed != null && speed.IsRunning;
        if (speed != null) speed.Pause();

        SetText(predictionPanel, "TitleTxt", StoryText.Get("ContextualQuestions.lets_predict", "Let's Predict!"));
        SetText(predictionPanel, "ContextualTxt", q.situation);
        SetText(predictionPanel, "QuestionTxt", q.question);
        SetText(predictionPanel, "ExplainationTxt", StoryText.Get("ContextualQuestions.pick_what_you_think_will", "Pick what you think will happen, then press Confirm."));
        for (int i = 0; i < 3; i++)
        {
            var b = Find(predictionPanel, $"OptionBtn_0{i + 1}");
            SetText(b, "OptionTxt", q.options[i]);
            Highlight(b, false);
        }
        if (confirmBtn != null) confirmBtn.interactable = false;
        Show(predictionPanel);
    }

    void Pick(int i)
    {
        picked = i;
        for (int n = 0; n < 3; n++) Highlight(Find(predictionPanel, $"OptionBtn_0{n + 1}"), n == i);
        if (confirmBtn != null) confirmBtn.interactable = true;
    }

    void Confirm()
    {
        if (active == null || picked < 0) return;
        SetText(confirmPanel, "TitleTxt", StoryText.Get("ContextualQuestions.your_prediction", "Your Prediction"));
        SetText(confirmPanel, "YouChoseTxt", StoryText.Get("ContextualQuestions.you_chose", "You chose:"));
        SetText(confirmPanel, "PredictionChoiceTxt", active.options[picked]);
        SetText(confirmPanel, "InterestingTxt", active.feedback[picked]);
        SetText(confirmPanel, "WatchTxt", StoryText.Get("ContextualQuestions.keep_watching_the_highlands_well", "Keep watching the highlands. We'll tell you what happens!"));
        SetText(confirmPanel, "EducationalTxt", active.learning);
        Show(confirmPanel);

        // Baseline for the outcomes.
        watching = active;
        sheepAtPrediction = sheep; vegAtPrediction = veg; predictionDay = Day;
        sheepBirths = sheepDeaths = sheepStarved = leopardsStarved = catches = 0;
        leopardGotHungry = false;
        watchingPick = picked;
    }

    int watchingPick;

    void ShowOutcome(Question q, Outcome o)
    {
        Showing = true;
        wasRunning = speed != null && speed.IsRunning;
        if (speed != null) speed.Pause();
        SetText(occurredPanel, "TitleTxt", StoryText.Get("ContextualQuestions.something_happened", "Something Happened!"));
        SetText(occurredPanel, "YouChoseTxt", StoryText.Get("ContextualQuestions.you_predicted", "You predicted:"));
        SetText(occurredPanel, "PredictionChoiceTxt", q.options[watchingPick]);
        SetText(occurredPanel, "ObservedTxt", o.reflection);
        SetText(occurredPanel, "WatchTxt", StoryText.Get("ContextualQuestions.theres_no_right_or_wrong", "There's no right or wrong answer: scientists learn by predicting and watching!"));
        SetText(occurredPanel, "EducationalTxt", q.learning);
        watching = null;
        active = null;
        Show(occurredPanel);
    }

    void Show(Transform panel)
    {
        root.gameObject.SetActive(true);
        foreach (var p in new[] { predictionPanel, confirmPanel, occurredPanel })
            if (p != null) p.gameObject.SetActive(p == panel);
    }

    void Close()
    {
        root.gameObject.SetActive(false);
        Showing = false;
        if (wasRunning && speed != null) speed.Play();
        if (watching == null) active = null;   // closed with X before confirming: the question is skipped
    }

    // ---------- Helpers (names in the mock-up may carry quotes or spaces) ----------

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

    static void Highlight(Transform option, bool on)
    {
        if (option != null && option.TryGetComponent(out Image img)) img.color = on ? new Color(0.8f, 0.94f, 0.82f) : Color.white;
        if (option != null) SelectedDot.Set(option.Find("Image"), on);   // [AI-GENERATED] Claude Code (Claude Opus 5.5): dot in the circle
    }

    // Above the HUD, the season banner and the live weather line.
    static void OnTop(Transform panel)
    {
        if (panel.GetComponent<Canvas>() != null) return;
        var c = panel.gameObject.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 80;
        panel.gameObject.AddComponent<GraphicRaycaster>();
    }
}
