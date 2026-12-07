using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// One saved run for the My Runs page: mode, outcome, peaks, end counts, cases found, stars and the population lines.
/// </summary>
[System.Serializable]
public class MyRuns
{
    public string id;
    public string start;
    public string mode;
    public int ticks;
    public int days_survived;
    public string outcome;
    public int peaksheep, peakleopard, endsheep, endleopard, endtrees;
    public List<string> cases = new();   // was "casses"
    public int stars;
    public List<int> t = new(), sheep = new(), leopard = new(), trees = new();
    public List<int> days = new();
}

/// <summary>
/// The saved list of runs (runs.json).
/// </summary>
[System.Serializable]
public class RunData
{
    public List<MyRuns> runs = new();
}

/// <summary>
/// Loads and saves the last few runs in runs.json (persistent data path) for My Runs.
/// </summary>
public static class RunHist
{
    public const int keep = 10;
    static string filepath => Path.Combine(Application.persistentDataPath, "runs.json");

    public static RunData Load()
    {
        try
        {
            return File.Exists(filepath)
                ? JsonUtility.FromJson<RunData>(File.ReadAllText(filepath)) ?? new RunData()
                : new RunData();
        }
        catch { return new RunData(); }   // corrupt file: start fresh
    }

    public static void Add(MyRuns r)
    {
        var s = Load();
        s.runs.Add(r);
        while (s.runs.Count > keep) s.runs.RemoveAt(0);
        File.WriteAllText(filepath, JsonUtility.ToJson(s));
    }

    public static MyRuns previous(string currID = null)
    {
        var runs = Load().runs;
        for (int i = runs.Count - 1; i >= 0; i--)
        {
            if (runs[i].id != currID) return runs[i];
        }
        return null;   // moved outside the loop
    }
}
