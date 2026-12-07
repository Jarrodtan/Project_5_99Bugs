// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holiday step 8b, PDF BS10 "Protect the Meadow": a grass patch is closed to grazing for some simulated days.
/// While protected it keeps regrowing, still counts in Vegetation %, is skipped as a food target
/// (<see cref="ResourcePatch.IsEdible"/>) and shows a ring of posts. Never protects the last edible grass
/// (PDF: "Do not allow protection to remove access to all remaining edible grass").
/// </summary>
public static class GuidedProtection
{
    static readonly Dictionary<ResourcePatch, (int untilDay, GameObject marker)> active =
        new Dictionary<ResourcePatch, (int, GameObject)>();

    /// <summary>True if this patch may be protected now (grass, edible, and not the last edible patch).</summary>
    public static bool CanProtect(ResourcePatch p)
    {
        if (p == null || p.IsWater || p.IsProtected || !p.IsEdible) return false;
        foreach (var o in ResourcePatch.All)
            if (o != null && o != p && !o.IsWater && o.IsEdible) return true;   // another edible patch stays open
        return false;
    }

    public static bool Protect(ResourcePatch p, int days)
    {
        if (!CanProtect(p) || days <= 0) return false;
        p.IsProtected = true;
        active[p] = (GuidedEffects.Today + days, BuildMarker(p));
        return true;
    }

    /// <summary>For data events (effect kind "ProtectGrass"): the fullest grass patch near the focal animal.</summary>
    public static bool ProtectNearFocal(int days)
    {
        var focal = FamilyManager.MainAnimal;
        Vector3 from = focal != null && focal.Brain != null ? focal.Brain.transform.position : Vector3.zero;
        ResourcePatch best = null; float bestScore = float.MaxValue;
        foreach (var p in ResourcePatch.All)
        {
            if (!CanProtect(p)) continue;
            float score = (p.transform.position - from).sqrMagnitude / Mathf.Max(1f, p.Amount);
            if (score < bestScore) { bestScore = score; best = p; }
        }
        return best != null && Protect(best, days);
    }

    public static void NewDay(int day)
    {
        var ended = new List<ResourcePatch>();
        foreach (var kv in active) if (kv.Key == null || day >= kv.Value.untilDay) ended.Add(kv.Key);
        foreach (var p in ended) End(p);
    }

    public static void Clear()
    {
        foreach (var p in new List<ResourcePatch>(active.Keys)) End(p);
    }

    static void End(ResourcePatch p)
    {
        if (!active.TryGetValue(p, out var a)) return;
        active.Remove(p);
        if (a.marker != null) Object.Destroy(a.marker);
        if (p != null) p.IsProtected = false;
    }

    // A ring of short golden posts round the patch ("protection indicator"). No colliders: never blocks taps or animals.
    static GameObject BuildMarker(ResourcePatch p)
    {
        var root = new GameObject("[Protected Grass]");
        root.transform.position = p.transform.position;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var mat = new Material(shader) { color = new Color(0.95f, 0.75f, 0.25f) };
        var terrain = Terrain.activeTerrain;
        const int posts = 10; const float radius = 4f;
        for (int i = 0; i < posts; i++)
        {
            float a = i * Mathf.PI * 2f / posts;
            Vector3 pos = p.transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            if (terrain != null) pos.y = terrain.SampleHeight(pos) + terrain.GetPosition().y;
            var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(root.transform, true);
            post.transform.position = pos + Vector3.up * 0.5f;
            post.transform.localScale = new Vector3(0.25f, 0.5f, 0.25f);
            post.GetComponent<Renderer>().sharedMaterial = mat;
        }
        return root;
    }
}
