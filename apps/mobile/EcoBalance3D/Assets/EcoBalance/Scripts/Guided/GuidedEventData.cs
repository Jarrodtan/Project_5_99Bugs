// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holiday step 3a: Guided choice events as DATA, so designers can change the wording, day and effects
/// without touching C#. The file is Assets/EcoBalance/Resources/Guided/Events.json; each entry becomes a
/// normal <see cref="GuidedChallenge.GuidedEvent"/> with the same popup as before (title, text, choices).
/// The code-built missions (BS01, BS02... in GuidedMissions.cs) are unchanged for now.
/// </summary>
public partial class GuidedChallenge
{
    [Serializable] class EventFile { public List<EventDef> events = new List<EventDef>(); }

    [Serializable] class EventDef
    {
        public string id, title, text;
        public string story = "any";   // "any", "BlueSheep" (Miloy) or "SnowLeopard" (Snowy)
        public int chapter;            // 1 Summer, 2 Autumn, 3 Winter, 4 Spring, 0 = work it out from fromDay
        /// <summary>Doc "Event Slots", 3 per season: "scheduled" (on fromDay), "conditional" (when the trigger
        /// is true, any day fromDay..toDay; goes first) or "flexible" (any free day fromDay..toDay).</summary>
        public string slot = "scheduled";
        public int fromDay;            // first simulated day it may appear (1-96)
        public int toDay;              // last day; 0 = scheduled: fromDay only, others: end of its season
        /// <summary>Conditional slot only: grassBelow, grassAbove, sheepBelow, sheepAbove, leopardsBelow, leopardsAbove
        /// (grass in %, animals as a count), compared with triggerValue. Empty = always true.</summary>
        public string trigger;
        public float triggerValue;
        /// <summary>PDF "Fallback Events": the id of a conditional event this one replaces. It can only appear AFTER
        /// that event's window has ended without it being shown (from the day after its toDay, for 3 days unless
        /// fromDay / toDay say otherwise). The PDF calls these e.g. BS03-F.</summary>
        public string fallbackFor;
        public List<ChoiceDef> choices = new List<ChoiceDef>();
        public bool addNatureChoice = true;   // adds "Let nature take its course" as the last choice
        /// <summary>Holiday 10/11: an investigation mission instead of choices. The card shows text + challenge + goals
        /// ("Let's explore!"); the player finds each goal in the world; completion is shown at the end.</summary>
        public string challenge, completion;
        public List<GoalDef> goals = new List<GoalDef>();
    }

    /// <summary>One thing to find. target: focal, mother, sibling, offspring (a family baby), sheep, leopard,
    /// otherSheep (not Miloy), youngSheep, grass, water, overview (open the Ecosystem Overview details).
    /// doing (animals only, optional): EatingGrass, DrinkingWater, Hunting, Fleeing... (AnimalBrain.AnimalAction);
    /// after GameTuning's mission skip time any animal of that kind counts, as the PDF allows.</summary>
    [Serializable] class GoalDef
    {
        public string target, doing, label, feedback;
    }

    [Serializable] class ChoiceDef
    {
        public string label, feedback;
        public bool plant;   // holiday 10: after the card the player plants grass (the BS02 planting) before the story goes on
        public List<EffectDef> effects = new List<EffectDef>();
    }

    [Serializable] class EffectDef
    {
        public string kind;   // a GuidedEffects.Kind name: SheepThirst, LeopardThirst, SheepHunger, LeopardHunger, PlantRegen, Graze, HuntSuccess,
                              // SheepDetection, LeopardDetection, HerdCohesion (holiday step 8),
                              // ProtectGrass (days only: closes the fullest grass patch near Miloy/Snowy to grazing)
        public float value;   // multiplier (1.5 = 50% more), or for HuntSuccess points added (0.15 = +15)
        public int days;
        /// <summary>Holiday 8c: empty = the whole species; or "focal" (Miloy/Snowy), "mother", "sibling",
        /// "offspring" (babies born in the story), "cubs" (sibling + offspring), "family" (every living member).</summary>
        public string target;
    }

    const string EventFilePath = "Guided/Events";   // Resources path, no ".json"

    /// <summary>Reads Events.json and adds its events to the list. A typo is logged and that entry skipped, never a crash.</summary>
    void AddDataEvents()
    {
        var asset = Resources.Load<TextAsset>(EventFilePath);
        if (asset == null) { Debug.LogWarning($"[Guided] No Resources/{EventFilePath}.json, no data events."); return; }

        EventFile file;
        try { file = JsonUtility.FromJson<EventFile>(asset.text); }
        catch (Exception ex) { Debug.LogError($"[Guided] Events.json is not valid JSON: {ex.Message}"); return; }
        if (file?.events == null) return;

        string story = FamilyManager.SelectedStory == FamilyStory.SnowLeopard ? "SnowLeopard" : "BlueSheep";

        // Every event's last day, so a fallback knows when its conditional event has missed its window.
        var lastDay = new Dictionary<string, int>();
        foreach (var d in file.events)
            if (!string.IsNullOrEmpty(d.id) && string.IsNullOrEmpty(d.fallbackFor)) lastDay[d.id] = WindowEnd(d);

        int added = 0;
        foreach (var d in file.events)
        {
            if (string.IsNullOrEmpty(d.id)) { Debug.LogWarning("[Guided] Events.json: an event has no id, skipped."); continue; }
            if (d.story != "any" && StoryName(d.story) != story) continue;

            var choices = new List<Choice>();
            foreach (var c in d.choices)
            {
                var fx = EffectsAction(d.id, c.effects);
                string plantTitle = c.plant ? d.title : null;
                choices.Add(new Choice { label = c.label, feedback = c.feedback, apply = plantTitle == null ? fx : () => { fx(); pendingPlant = plantTitle; } });
            }
            bool isMission = d.goals != null && d.goals.Count > 0;
            if (d.addNatureChoice && !isMission)
                choices.Add(new Choice { label = StoryText.Get("GuidedEventData.let_nature_take_its_course", "Let nature take its course"), feedback = StoryText.Get("GuidedEventData.you_let_nature_take_its", "You let nature take its course. Let's watch what happens!"), apply = () => { } });

            int from = Mathf.Clamp(d.fromDay, 1, ChallengeDays);
            string slot = string.IsNullOrEmpty(d.slot) ? "scheduled" : d.slot.ToLowerInvariant();
            string main = d.fallbackFor;
            Func<bool> mainMissed = () => true;
            if (!string.IsNullOrEmpty(main))
            {
                if (!lastDay.TryGetValue(main, out int mainEnd))
                {
                    Debug.LogWarning($"[Guided] Events.json {d.id}: fallbackFor '{main}' is not an event in the file, skipped.");
                    continue;
                }
                if (d.fromDay <= 0) from = Mathf.Min(mainEnd + 1, ChallengeDays);
                if (d.toDay <= 0) d.toDay = Mathf.Min(from + 2, ChallengeDays);
                slot = "scheduled";   // a fallback is the scheduled stand-in for the missed slot
                mainMissed = () => Day > mainEnd && !resolved.Contains(main);   // only if the real event never showed
            }
            int chapter = d.chapter > 0 ? d.chapter : ChapterForDay(from);
            int to = d.toDay > 0 ? d.toDay : slot == "scheduled" ? from : chapter * DaysPerChapter;
            if (slot != "scheduled" && slot != "conditional" && slot != "flexible")
                Debug.LogWarning($"[Guided] Events.json {d.id}: unknown slot '{d.slot}', treated as flexible.");
            var trigger = Trigger(d.id, d.trigger, d.triggerValue);

            events.Add(new GuidedEvent {
                id = d.id, title = d.title, text = d.text, chapter = chapter,
                conditionBased = slot == "conditional",   // conditional events go before the others (existing rule)
                slot = slot == "conditional" ? 1 : slot == "flexible" ? 2 : 0,   // 3c: director priority
                eligible = () => Day >= from && Day <= to && mainMissed() && trigger(),
                choices = choices.ToArray(),
                mission = isMission ? MissionFromData(d) : null });
            added++;
        }
        Debug.Log($"[Guided] {added} event(s) loaded from Events.json for the {story} story.");
    }

    int WindowEnd(EventDef d)
    {
        int from = Mathf.Clamp(d.fromDay, 1, ChallengeDays);
        string slot = string.IsNullOrEmpty(d.slot) ? "scheduled" : d.slot.ToLowerInvariant();
        int chapter = d.chapter > 0 ? d.chapter : ChapterForDay(from);
        return d.toDay > 0 ? d.toDay : slot == "scheduled" ? from : chapter * DaysPerChapter;
    }

    /// <summary>Living family animals for an effect target name (see EffectDef.target).</summary>
    static List<AnimalBrain> FamilyTargets(string target)
    {
        var list = new List<AnimalBrain>();
        foreach (var m in FamilyManager.Members)
        {
            if (m == null || !m.IsAlive) continue;
            bool want = target switch
            {
                "focal" => m.Role == FamilyRole.Main,
                "mother" => m.Role == FamilyRole.Mother,
                "sibling" => m.Role == FamilyRole.Sibling,
                "offspring" => m.Role == FamilyRole.Offspring,
                "cubs" => m.Role == FamilyRole.Sibling || m.Role == FamilyRole.Offspring,
                "family" => true,
                _ => false,
            };
            if (want) list.Add(m.Brain);
        }
        if (list.Count == 0 && target != "focal" && target != "mother" && target != "sibling" && target != "offspring" && target != "cubs" && target != "family")
            Debug.LogWarning($"[Guided] Events.json: unknown effect target '{target}'.");
        return list;
    }

    /// <summary>Holiday (M4 prep): Events.json may say prey / predator instead of sheep / leopard, so the same
    /// words work for a savannah story (zebra / lion). E.g. preyBelow = sheepBelow, PredatorHunger = LeopardHunger,
    /// story "prey" = BlueSheep, goal target "predator" = leopard, "otherPrey" = otherSheep.</summary>
    static string Role(string s)
    {
        if (string.IsNullOrEmpty(s)) return s ?? "";
        return s.Replace("Prey", "Sheep").Replace("prey", "sheep").Replace("Predators", "Leopards").Replace("predators", "leopards")
                .Replace("Predator", "Leopard").Replace("predator", "leopard");
    }

    static string StoryName(string s) =>
        s == "prey" || s == "Prey" ? "BlueSheep" : s == "predator" || s == "Predator" ? "SnowLeopard" : s;

    /// <summary>The conditional slot's trigger as a check. Unknown names are logged and count as "always true".</summary>
    Func<bool> Trigger(string eventId, string name, float v)
    {
        switch (Role((name ?? "").Trim()))
        {
            case "": return () => true;
            case "grassBelow": return () => Vegetation < v;
            case "grassAbove": return () => Vegetation > v;
            case "sheepBelow": return () => Sheep < v;
            case "sheepAbove": return () => Sheep > v;
            case "leopardsBelow": return () => Leopards < v;
            case "leopardsAbove": return () => Leopards > v;
            // Holiday 10/11 (PDF triggers):
            case "sheepCaughtAbove": return () => TotalCatches() > v;                  // BS03: sheep caught so far
            case "sheepBelowStartPct": return () => Sheep <= StartSheep() * v / 100f;     // SL05: herd at or below v% of Day 1
            case "focalFullnessBelow": return () => FullnessOf(FamilyRole.Main) <= v;     // BS08
            case "familyFullnessBelow": return () => LowestFamilyFullness() <= v;        // SL02
            case "youngSheepAbove": return () => CountYoungSheep() > v;                   // BS11, SL11: lambs born
            case "focalAlive": return () => FamilyManager.MainAnimal != null;
            default:
                Debug.LogWarning($"[Guided] Events.json {eventId}: unknown trigger '{name}', treated as always true.");
                return () => true;
        }
    }

    int TotalCatches() { int n = 0; foreach (var c in catchesByDay.Values) n += c; return n; }
    int StartSheep() => dayStarts.TryGetValue(1, out var st) && st.sheep > 0 ? st.sheep : Mathf.Max(Sheep, 1);
    static float FullnessOf(FamilyRole role) { var m = FamilyManager.Get(role); return m != null && m.IsAlive ? m.Brain.curr_hunger : 999f; }
    static float LowestFamilyFullness() { float low = 999f; foreach (var m in FamilyManager.Members) if (m != null && m.IsAlive) low = Mathf.Min(low, m.Brain.curr_hunger); return low; }
    static int CountYoungSheep() { int n = 0; foreach (var a in AnimalBrain.All) if (a != null && !a.IsCaught && !a.IsPredatorSpecies && a.IsYoung) n++; return n; }

    // ---------- Holiday 10/11: investigation missions and planting from Events.json ----------

    string pendingPlant;   // a "plant": true choice was picked: start the planting tracker once the card has closed

    Action<GuidedEvent> MissionFromData(EventDef d) => e =>
    {
        objectives.Clear();
        foreach (var g in d.goals) objectives.Add(GoalObjective(g));
        missionCompletion = d.completion;
        ShowMissionCard(e, d.challenge ?? "", false);
    };

    Objective GoalObjective(GoalDef g)
    {
        string target = Role((g.target ?? "").Trim());
        var o = new Objective { label = g.label, feedback = g.feedback };
        AnimalBrain.AnimalAction want = default;
        bool needAction = !string.IsNullOrEmpty(g.doing) && Enum.TryParse(g.doing.Trim(), out want);
        bool ActionOk(AnimalBrain a) => !needAction || a.CurrentAction == want || Time.unscaledTime - missionStartedAt > MissionSkipAfterSeconds;
        switch (target)
        {
            case "focal": case "mother": case "sibling":
            {
                var m = FamilyManager.Get(target == "focal" ? FamilyRole.Main : target == "mother" ? FamilyRole.Mother : FamilyRole.Sibling);
                if (m == null || !m.IsAlive) { o.done = true; o.feedback = StoryText.Get("GuidedMissions.this_family_member_is_no", "This family member is no longer with Snowy, but the family keeps going."); break; }
                o.tryTap = (tap, cam) => m.IsAlive && ActionOk(m.Brain) && Near(cam, tap, m.Brain.transform.position) ? m.Brain.transform.position : (Vector3?)null;
                break;
            }
            case "sheep": case "leopard": case "otherSheep": case "youngSheep": case "offspring":
            {
                bool pred = target == "leopard";
                var main = FamilyManager.MainAnimal != null ? FamilyManager.MainAnimal.Brain : null;
                Func<AnimalBrain, bool> ok = a => a != null && !a.IsCaught && a.gameObject.activeInHierarchy && a.IsPredatorSpecies == pred
                    && (target != "otherSheep" || a != main) && (target != "youngSheep" || a.IsYoung)
                    && (target != "offspring" || IsOffspring(a));
                bool any = false;
                foreach (var a in AnimalBrain.All) if (ok(a)) { any = true; break; }
                if (!any) { o.done = true; break; }   // nothing like it alive: skip the goal (PDF: "skip this objective")
                o.tryTap = (tap, cam) =>
                {
                    foreach (var a in AnimalBrain.All) if (ok(a) && ActionOk(a) && Near(cam, tap, a.transform.position)) return a.transform.position;
                    return null;
                };
                break;
            }
            case "grass": case "water":
                o.tryTap = (tap, cam) => NearestPatch(cam, tap, target == "water");
                break;
            case "overview":
                o.poll = () => SimHud.OverviewDetailsOpen;
                o.tryTap = (tap, cam) => null;
                break;
            default:
                Debug.LogWarning($"[Guided] Events.json goal target '{target}' unknown, goal skipped.");
                o.done = true;
                break;
        }
        return o;
    }

    static bool IsOffspring(AnimalBrain a)
    {
        foreach (var m in FamilyManager.Members) if (m != null && m.Role == FamilyRole.Offspring && m.Brain == a) return true;
        return false;
    }

    void StartPendingPlanting()
    {
        mission = new GuidedEvent { id = "PLANT-" + Day, title = pendingPlant };
        pendingPlant = null;
        objectives.Clear();
        missionPlanted = 0;
        missionCompletion = null;
        if (speed != null) speed.Play();   // planting happens in the running world, like BS02
        ChooseGrowGrass();
        trackerBack.SetActive(false);   // nothing to go back to: the choice is made
    }

    static Action EffectsAction(string eventId, List<EffectDef> effects)
    {
        var list = new List<(GuidedEffects.Kind kind, float value, int days, string target)>();
        int protectDays = 0;
        foreach (var e in effects)
        {
            if (e.kind == "ProtectGrass") { protectDays = Mathf.Max(protectDays, e.days); continue; }   // holiday 8b
            if (Enum.TryParse(Role(e.kind), out GuidedEffects.Kind k)) list.Add((k, e.value, e.days, (e.target ?? "").Trim().ToLowerInvariant()));
            else Debug.LogWarning($"[Guided] Events.json {eventId}: unknown effect kind '{e.kind}', ignored.");
        }
        return () =>
        {
            foreach (var (k, v, d, t) in list)
            {
                if (t == "") { GuidedEffects.Add(k, v, d); continue; }
                var who = FamilyTargets(t);
                if (who.Count == 0) Debug.Log($"[Guided] {eventId}: nobody alive for effect target '{t}', effect skipped.");
                GuidedEffects.AddFor(k, v, d, who);
            }
            if (protectDays > 0 && !GuidedProtection.ProtectNearFocal(protectDays))
                Debug.Log($"[Guided] {eventId}: no grass patch could be protected (none edible, or it was the last one).");
        };
    }
}
