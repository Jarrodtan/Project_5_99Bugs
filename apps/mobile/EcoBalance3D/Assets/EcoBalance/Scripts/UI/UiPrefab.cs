// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Holiday: one pattern for every code-built panel, so UX/GD can restyle it without code.
/// A panel loads its prefab from Resources (e.g. "UI/MissionTracker") if it exists, else the script builds the
/// default look. Scripts then find the parts they fill by NAME, so designers can move / resize / recolour
/// anything but should keep the names. Menu EcoBalance > Content > Regenerate UI Prefabs saves the defaults as prefabs.
/// </summary>
public static class UiPrefab
{
    /// <summary>Instantiates Resources/<paramref name="path"/> under the parent, or builds the default.</summary>
    public static GameObject LoadOrBuild(string path, Transform parent, Func<Transform, GameObject> buildDefault)
    {
        var prefab = Resources.Load<GameObject>(path);
        if (prefab == null) return buildDefault(parent);
        var go = UnityEngine.Object.Instantiate(prefab, parent, false);
        go.name = prefab.name;
        return go;
    }

    public static Transform Find(Transform t, string name)
    {
        if (t == null) return null;
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
        return null;
    }

    public static T Part<T>(GameObject root, string name) where T : Component
    {
        var t = Find(root != null ? root.transform : null, name);
        return t != null ? t.GetComponentInChildren<T>(true) : null;
    }

    public static GameObject PartGo(GameObject root, string name) => Find(root != null ? root.transform : null, name)?.gameObject;

    /// <summary>Hooks a button found by name (prefab buttons carry no code listeners).</summary>
    public static GameObject OnClick(GameObject root, string name, UnityAction action)
    {
        var go = PartGo(root, name);
        if (go == null) return null;
        var b = UiPrefab.GetOrAdd<Button>(go);
        b.onClick.AddListener(action);
        return go;
    }

    /// <summary>The component on <paramref name="go"/>, added if missing. Use this, not GetComponent() ?? AddComponent():
    /// in the Editor a missing component is a "fake null" that ?? does not see, so nothing gets added.</summary>
    public static T GetOrAdd<T>(GameObject go) where T : Component
        => go.TryGetComponent(out T c) ? c : go.AddComponent<T>();
}
