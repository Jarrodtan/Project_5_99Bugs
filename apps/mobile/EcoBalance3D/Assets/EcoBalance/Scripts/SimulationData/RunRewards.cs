using UnityEngine;

/// <summary>
/// Stars for a run on My Runs: 1 for lasting a season (24 days), +1 if both species survived, +1 for all 96 days.
/// </summary>
public static class RunRewards
{
    public const int SeasonDays = 24;    // 1 star: lasted a season (holiday: 4 seasons x 24 days)
    public const int FullRunDays = 96;   // 3 stars: finished the whole Guided story (96 days)

    public static int Stars(MyRuns r)
    {
        if (r.days_survived < SeasonDays) return 0;

        int stars = 1;
        if (r.outcome == "BothSurvived" && r.endsheep >= 2 && r.endleopard >= 2) stars++;
        if (r.days_survived >= FullRunDays) stars++;
        return stars;
    }
}
