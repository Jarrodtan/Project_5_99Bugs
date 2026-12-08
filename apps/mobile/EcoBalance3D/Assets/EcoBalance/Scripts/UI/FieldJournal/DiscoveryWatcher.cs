// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Free Exploration: unlocks the six Field Journal discoveries from the design doc ("Discovery Conditions")
/// by watching what really happens in the run. The case assets in Resources/Cases have no history
/// conditions; this script decides when they unlock and hands them to <see cref="CaseDetector.UnlockFromGame"/>,
/// so the popup, the journal and the save work exactly like before.
///   OG01 grass falls from its high to 70% or lower        PP01 two successful hunts this run
///   OG02 a very hungry sheep while grass is too low to graze PP02 a very hungry leopard with no sheep left
///   OG03 grass falls to 50% or lower, then rises 20 points  PP03 a Blue Sheep is born
/// Thresholds live in GameTuning. Counters restart when the run is reset; unlocks stay (they are saved).
/// </summary>
public class DiscoveryWatcher : MonoBehaviour
{
    public CaseDetector detector;
    public PopulationHistoryRecorder recorder;

    const float CheckEverySeconds = 0.5f;

    readonly Dictionary<string, InvestigationCase> byId = new();
    float nextCheck, highestGrass, lowestGrass = float.MaxValue;
    bool grassWasLow;
    int hunts;
    PopulationHistory watched;

    public static void Attach(CaseDetector detector, PopulationHistoryRecorder recorder)
    {
        if (detector == null) return;
        var w = detector.GetComponent<DiscoveryWatcher>();
        if (w == null) w = detector.gameObject.AddComponent<DiscoveryWatcher>();
        w.detector = detector;
        w.recorder = recorder;
        w.Index();
    }

    void Index()
    {
        byId.Clear();
        if (detector == null || detector.cases == null) return;
        foreach (var c in detector.cases) if (c != null) byId[c.Key] = c;
    }

    void OnEnable()
    {
        AnimalBrain.Caught += OnCaught;
        AnimalBrain.Born += OnBorn;
        if (recorder != null) { watched = recorder.History; watched.Cleared += ResetRun; }
        ResetRun();
    }

    void OnDisable()
    {
        AnimalBrain.Caught -= OnCaught;
        AnimalBrain.Born -= OnBorn;
        if (watched != null) watched.Cleared -= ResetRun;
        watched = null;
    }

    void ResetRun()
    {
        hunts = 0;
        grassWasLow = false;
        highestGrass = 0f;
        lowestGrass = float.MaxValue;
    }

    // Not counted before Start, while frozen or while the setup screen is open (same rule as the questions).
    static bool Running => !ConfigurationScreen.Open && !SimHud.HudHidden && !SimHud.Frozen;

    void OnCaught(AnimalBrain predator, AnimalBrain prey)
    {
        if (!Running || prey == null || prey.IsPredatorSpecies) return;
        if (++hunts >= GameTuning.Current.discoveryHuntsNeeded) Unlock("PP01");
    }

    void OnBorn(AnimalBrain baby)
    {
        if (Running && baby != null && !baby.IsPredatorSpecies) Unlock("PP03");
    }

    void Update()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + CheckEverySeconds;
        if (!Running || byId.Count == 0) return;

        var t = GameTuning.Current;
        float grass = ResourcePatch.VegetationPercent();

        // OG01: a real decline from this run's high, not just a low starting value.
        highestGrass = Mathf.Max(highestGrass, grass);
        if (highestGrass > t.discoveryGrassDepleted && grass <= t.discoveryGrassDepleted) Unlock("OG01");

        // OG03: once the grass has been low, track its lowest point and watch it climb back.
        if (grass <= t.discoveryRecoveryLow) grassWasLow = true;
        if (grassWasLow)
        {
            lowestGrass = Mathf.Min(lowestGrass, grass);
            if (grass >= lowestGrass + t.discoveryRecoveryRise) Unlock("OG03");
        }

        bool grassTooLow = grass < t.discoveryMinGrazeGrass || !AnyEdibleGrass();
        bool hungrySheep = false, hungryLeopard = false;
        int sheep = 0;
        foreach (var a in AnimalBrain.All)
        {
            if (a == null || a.IsCaught || !a.gameObject.activeInHierarchy) continue;
            bool veryHungry = a.curr_hunger <= t.discoveryVeryHungry;
            if (a.IsPredatorSpecies) hungryLeopard |= veryHungry;
            else { sheep++; hungrySheep |= veryHungry; }
        }
        if (hungrySheep && grassTooLow) Unlock("OG02");    // OG02: hungry and nothing to graze
        if (hungryLeopard && sheep == 0) Unlock("PP02");   // PP02: hungry and no prey left
    }

    static bool AnyEdibleGrass()
    {
        foreach (var p in ResourcePatch.All)
            if (p != null && !p.IsWater && p.IsEdible) return true;
        return false;
    }

    void Unlock(string id)
    {
        if (byId.TryGetValue(id, out var c) && !detector.IsUnlocked(c)) detector.UnlockFromGame(c);
    }
}
// [AI-GENERATED END]
