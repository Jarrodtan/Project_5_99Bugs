// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;

/// <summary>
/// Holiday: game-design tuning numbers, editable without code in Assets/EcoBalance/Resources/Config/GameTuning
/// (select it, change numbers in the Inspector; works in Play too). Animal stats (food, water, health, pregnancy)
/// stay on the animal prefabs (AnimalBrain in the Inspector); look and layout are in Resources/UI/UiStyle;
/// all wording is in Resources/Guided/StoryText.json.
/// </summary>
[CreateAssetMenu(menuName = "EcoBalance/Game Tuning", fileName = "GameTuning")]
public class GameTuning : ScriptableObject
{
    public const string Path = "Config/GameTuning";

    [Header("Guided story pacing")]
    [Tooltip("real seconds of watching between two popups")]
    public float quietSecondsBetweenEvents = 12f;
    [Tooltip("...or this much of a game day if shorter (12 s at 1x; see QuietGapSeconds)")]
    public float quietDaysBetweenEvents = 0.2f;
    [Tooltip("banner stays this long (real time)")]
    public float bannerShowSeconds = 7f;
    [Tooltip("gap after a banner before the next one")]
    public float bannerQuietSeconds = 6f;
    [Tooltip("after Watch, no new banners while the player is watching")]
    public float bannerWatchSeconds = 12f;

    [Header("Missions (Chapter 1 discover steps)")]
    [Tooltip("at 1200 px screen height (animals move: a bit kinder than planting)")]
    public float missionTapRadiusPx = 110f;
    public float missionSkipAfterSeconds = 90f;
    public int missionPlantsNeeded = 3;

    [Header("Planting grass (player help)")]
    public int plantHelpsPerChapter = 3;
    [Tooltip("points of 100 added to the patch")]
    public float plantAmount = 60f;
    [Tooltip("only patches below this % can be helped")]
    public float plantLowGrass = 50f;
    [Tooltip("at 1200 px screen height")]
    public float plantTapRadiusPx = 90f;

    [Header("Grass fire")]
    [Tooltip("mid-season: days 14, 38 and 86 (Summer, Autumn, Spring)")]
    public int fireDayInChapter = 14;
    public int fireMaxFires = 5;
    public float fireSpreadRadius = 30f;
    [Tooltip("a patch burns out in half a game day")]
    public float fireBurnDays = 0.5f;
    public float fireSpreadEveryDays = 0.25f;
    [Tooltip("at 1200 px screen height; generous for small fingers")]
    public float fireTapRadiusPx = 110f;
    [Tooltip("each tap = one water spray; flames shrink a third each time")]
    public int fireSpraysToPutOut = 3;
    public float fireBurntGrowthFactor = 0.25f;
    public float fireBurnRecoverDays = 3f;

    [Header("Family ages (doc: animal age vs game days)")]
    public float ecoDaysPerSimDay = 4f;
    public float daysPerMonth = 30.4f;

    [Header("Field Journal discoveries (design doc: Discovery Conditions)")]
    [Tooltip("OG01: grass falls to this % or lower")] public float discoveryGrassDepleted = 70f;
    [Tooltip("OG02 / PP02: an animal this hungry (Fullness %) or hungrier")] public float discoveryVeryHungry = 30f;
    [Tooltip("OG02: grass below this % counts as too little to graze")] public float discoveryMinGrazeGrass = 5f;
    [Tooltip("OG03: grass first falls to this % or lower...")] public float discoveryRecoveryLow = 50f;
    [Tooltip("OG03: ...then grows back this many points above its lowest")] public float discoveryRecoveryRise = 20f;
    [Tooltip("PP01: successful hunts in one run")] public int discoveryHuntsNeeded = 2;

    [Header("HUD numbers")]
    [Tooltip("a value under this turns orange")]
    public float statsLowWarning = 30f;
    public float meterHungryAt = 50f;
    public float meterFamineAt = 80f;
    public float meterBitHungryAt = 25f;
    public int journalMaxNotes = 5;

    [Header("Thought bubbles")]
    public float thoughtNeedThreshold = 40f;
    public int thoughtMaxBubbles = 8;
    public float thoughtNearbyRadius = 25f;
    public float thoughtFamilyRadius = 30f;
    public float heartPopSeconds = 2f;

    [Header("Story starting numbers (holiday, M4 prep: prey = Blue Sheep / zebra, predator = Snow Leopard / lion)")]
    [Tooltip("Prey story (Miloy): prey animals on Day 1")] public int preyStoryStartPrey = 20;
    [Tooltip("Prey story (Miloy): predators on Day 1")] public int preyStoryStartPredators = 2;
    [Tooltip("Predator story (Snowy): prey animals on Day 1")] public int predatorStoryStartPrey = 25;
    [Tooltip("Predator story (Snowy): predators on Day 1")] public int predatorStoryStartPredators = 3;

    [Header("Animal pictures (Resources path)")]
    public string preyIcon = "AnimalIcons/BlueSheepIcon";
    public string predatorIcon = "AnimalIcons/SnowLeopardIcon";

    [Header("Decision effects (mission choices)")]
    [Tooltip("Needs drop this much as fast (0.75 = 25% slower) for 'slower' choices.")]
    public float effectSlower = 0.75f;
    [Tooltip("Grass regrowth / grazing this much faster (1.25 = 25% faster).")]
    public float effectFaster = 1.25f;
    [Tooltip("Hunt success added (+) or taken away (-).")]
    public float effectHunt = 0.15f;
    [Tooltip("Leopard hunger rate while resting.")]
    public float effectRestHunger = 0.85f;

    static GameTuning current;
    public static GameTuning Current
    {
        get
        {
            if (current == null) current = Resources.Load<GameTuning>(Path);
            if (current == null) current = CreateInstance<GameTuning>();   // defaults above
            return current;
        }
    }
}
