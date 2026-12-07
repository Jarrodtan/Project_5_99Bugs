// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;

/// <summary>
/// Temporary buffs and debuffs from Guided Exploration decisions (Shumin's research, Event &amp; Decision
/// System). The simulation multiplies its own rates by these, so nothing in the ScriptableObjects is
/// changed and everything returns to normal when an effect expires or the challenge restarts.
/// Outside Guided mode every value is 1 (or 0 for the hunt bonus), so Free Exploration is unaffected.
/// </summary>
public static class GuidedEffects
{
    public enum Kind
    {
        SheepThirst, LeopardThirst,   // hydration depletion
        SheepHunger, LeopardHunger,   // fullness depletion
        PlantRegen,                   // vegetation regeneration
        Graze,                        // vegetation eaten per bite
        HuntSuccess,                  // added to the hunt success chance (0.15 = +15 points)
        // Holiday step 8 (PDF BS03, BS06, SL events): behaviour modifiers, all multipliers (1.2 = 20% more).
        SheepDetection,               // how far Blue Sheep notice a Snow Leopard (vision range)
        LeopardDetection,             // how far Snow Leopards notice Blue Sheep
        HerdCohesion,                 // how strongly Blue Sheep keep together (above 1 = tighter herd, below 1 = spread out)
    }

    // who: null = the whole species; otherwise only these animals (holiday 8c, PDF SL02: "specifically to Mother").
    struct Effect { public Kind kind; public float value; public int untilDay; public HashSet<AnimalBrain> who; }
    static readonly List<Effect> active = new List<Effect>();
    static int today = 1;

    /// <summary>Adds an effect for a number of simulated days. Multipliers stack by multiplying; the hunt bonus adds.</summary>
    public static void Add(Kind kind, float value, int days) =>
        active.Add(new Effect { kind = kind, value = value, untilDay = today + days });

    /// <summary>Holiday 8c: an effect on chosen animals only (e.g. Mum, the cubs). Ignored if nobody is given.</summary>
    public static void AddFor(Kind kind, float value, int days, IEnumerable<AnimalBrain> animals)
    {
        var set = new HashSet<AnimalBrain>();
        if (animals != null) foreach (var a in animals) if (a != null) set.Add(a);
        if (set.Count > 0) active.Add(new Effect { kind = kind, value = value, untilDay = today + days, who = set });
    }

    /// <summary>True while a targeted effect of this kind is on this animal (Animal Information can show it).</summary>
    public static bool HasOwn(AnimalBrain a, Kind k)
    {
        foreach (var e in active) if (e.kind == k && e.who != null && e.who.Contains(a)) return true;
        return false;
    }

    /// <summary>Called by the challenge at each new day; drops expired effects.</summary>
    public static void NewDay(int day)
    {
        today = day;
        active.RemoveAll(e => day >= e.untilDay);
        GuidedProtection.NewDay(day);   // holiday 8b: protected grass ends on its day too
    }

    public static void Clear() { active.Clear(); today = 1; GuidedProtection.Clear(); }

    // [AI-GENERATED] Claude Code (Claude Opus 5.5): holiday 15, Active Effect Indicator (PDF) on the focal stats card.
    /// <summary>Short kid-friendly lines for effects that touch this animal, e.g. "Gets thirsty faster: 3 days left".</summary>
    public static List<string> Describe(AnimalBrain a)
    {
        var lines = new List<string>();
        if (a == null) return lines;
        bool pred = a.IsPredatorSpecies;
        foreach (var e in active)
        {
            if (e.who != null && !e.who.Contains(a)) continue;
            string what = Words(e.kind, e.value, pred);
            if (what == null) continue;
            int left = System.Math.Max(1, e.untilDay - today);
            string line = left == 1
                ? StoryText.Format("GuidedEffects.day_left", "{0}: 1 day left", what)
                : StoryText.Format("GuidedEffects.days_left", "{0}: {1} days left", what, left);
            if (!lines.Contains(line)) lines.Add(line);
        }
        return lines;
    }

    // Card wording lives in StoryText.json (keys "GuidedEffects.*"); the strings here are only the fallback.
    static string Words(Kind k, float v, bool pred)
    {
        bool up = v > 1f;
        switch (k)
        {
            case Kind.SheepThirst when !pred: case Kind.LeopardThirst when pred:
                return up ? StoryText.Get("GuidedEffects.thirsty_faster", "Gets thirsty faster") : StoryText.Get("GuidedEffects.thirsty_slower", "Gets thirsty slower");
            case Kind.SheepHunger when !pred: case Kind.LeopardHunger when pred:
                return up ? StoryText.Get("GuidedEffects.hungry_faster", "Gets hungry faster") : StoryText.Get("GuidedEffects.hungry_slower", "Gets hungry slower");
            case Kind.SheepDetection when !pred: case Kind.LeopardDetection when pred:
                return up ? StoryText.Get("GuidedEffects.spots_further", "Spots others from further") : StoryText.Get("GuidedEffects.spots_close", "Spots others only up close");
            case Kind.HerdCohesion when !pred:
                return up ? StoryText.Get("GuidedEffects.herd_close", "Herd stays close") : StoryText.Get("GuidedEffects.herd_spreads", "Herd spreads out");
            case Kind.PlantRegen:
                return up ? StoryText.Get("GuidedEffects.grass_faster", "Grass grows faster") : StoryText.Get("GuidedEffects.grass_slower", "Grass grows slower");
            case Kind.HuntSuccess when pred:
                return v > 0f ? StoryText.Get("GuidedEffects.hunting_easier", "Hunting is easier") : StoryText.Get("GuidedEffects.hunting_harder", "Hunting is harder");
            default: return null;
        }
    }
    public static int Today => today;

    // Species-wide effects always count; targeted ones only for the animal asked about.
    static float Product(Kind k, AnimalBrain who = null)
    {
        float m = 1f;
        foreach (var e in active)
            if (e.kind == k && (e.who == null || (who != null && e.who.Contains(who)))) m *= e.value;
        return m;
    }

    public static float Thirst(bool predator, AnimalBrain who = null) => Product(predator ? Kind.LeopardThirst : Kind.SheepThirst, who);
    public static float Hunger(bool predator, AnimalBrain who = null) => Product(predator ? Kind.LeopardHunger : Kind.SheepHunger, who);
    public static float PlantRegen => Product(Kind.PlantRegen);
    public static float Graze => Product(Kind.Graze);
    public static float Detection(bool predator, AnimalBrain who = null) => Product(predator ? Kind.LeopardDetection : Kind.SheepDetection, who);
    public static float HerdCohesion => Product(Kind.HerdCohesion);

    public static float HuntSuccessBonus
    {
        get
        {
            float b = 0f;
            foreach (var e in active) if (e.kind == Kind.HuntSuccess) b += e.value;
            return b;
        }
    }
}
