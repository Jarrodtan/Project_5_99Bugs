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
        public int chapter;            // 1 Summer, 2 Autumn, 3 Winter, 4 Spring, 0 = any season
        public int fromDay;            // earliest simulated day it may appear
        public List<ChoiceDef> choices = new List<ChoiceDef>();
        public bool addNatureChoice = true;   // adds "Let nature take its course" as the last choice
    }

    [Serializable] class ChoiceDef
    {
        public string label, feedback;
        public List<EffectDef> effects = new List<EffectDef>();
    }

    [Serializable] class EffectDef
    {
        public string kind;   // a GuidedEffects.Kind name: SheepThirst, LeopardThirst, SheepHunger, LeopardHunger, PlantRegen, Graze, HuntSuccess
        public float value;   // multiplier (1.5 = 50% more), or for HuntSuccess points added (0.15 = +15)
        public int days;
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
        int added = 0;
        foreach (var d in file.events)
        {
            if (string.IsNullOrEmpty(d.id)) { Debug.LogWarning("[Guided] Events.json: an event has no id, skipped."); continue; }
            if (d.story != "any" && d.story != story) continue;

            var choices = new List<Choice>();
            foreach (var c in d.choices) choices.Add(new Choice { label = c.label, feedback = c.feedback, apply = EffectsAction(d.id, c.effects) });
            if (d.addNatureChoice)
                choices.Add(new Choice { label = "Let nature take its course", feedback = "You let nature take its course. Let's watch what happens!", apply = () => { } });

            int fromDay = d.fromDay;
            events.Add(new GuidedEvent { id = d.id, title = d.title, text = d.text, chapter = d.chapter,
                                         eligible = () => Day >= fromDay, choices = choices.ToArray() });
            added++;
        }
        Debug.Log($"[Guided] {added} event(s) loaded from Events.json for the {story} story.");
    }

    static Action EffectsAction(string eventId, List<EffectDef> effects)
    {
        var list = new List<(GuidedEffects.Kind kind, float value, int days)>();
        foreach (var e in effects)
        {
            if (Enum.TryParse(e.kind, out GuidedEffects.Kind k)) list.Add((k, e.value, e.days));
            else Debug.LogWarning($"[Guided] Events.json {eventId}: unknown effect kind '{e.kind}', ignored.");
        }
        return () => { foreach (var (k, v, d) in list) GuidedEffects.Add(k, v, d); };
    }
}
