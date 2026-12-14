// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Invisible tap blocker over the simulation while the world is generated. Goes once HimalayaWorldBuilder.IsReady
/// (or after 30 s). The old visible "Building the Himalayas" card was off since 26 Nov and is removed.
/// </summary>
public class LoadingOverlay : MonoBehaviour
{
    const float MaxSeconds = 30f;

    HimalayaWorldBuilder builder;
    float started;

    /// <summary>True while the loading card is up (the mascot waits until it is gone).</summary>
    public static bool Active { get; private set; }

    /// <summary>The visible "Building the Himalayas" card was removed (NavMesh is pre-baked, loading is quick).</summary>
    public static bool CardShowing => false;

    void OnEnable() { Active = true; }
    void OnDestroy() { Active = false; Mascot.ShowPendingMenuLine(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnLoaded(Scene scene, LoadSceneMode _)
    {
        // Turned off 26 Nov: the NavMesh is pre-baked now, so the map loads fast enough without a card.
        // Holiday bug fix: even without the card, an invisible blocker stays on top while the map builds, so
        // nothing (Ecosystem Overview details, camera buttons, ...) can be tapped half-loaded.
        if (scene.name != ScreenFlow.Simulation) return;
        var b = FindAnyObjectByType<HimalayaWorldBuilder>();
        if (b == null || b.IsReady) return;
        var go = new GameObject("[Loading Overlay]");
        SceneManager.MoveGameObjectToScene(go, scene);   // goes away with the scene
        go.AddComponent<LoadingOverlay>().builder = b;
    }

    void Start()
    {
        // Invisible blocker only: swallows taps while the map builds, so nothing is tapped half-loaded.
        started = Time.unscaledTime;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        gameObject.AddComponent<GraphicRaycaster>();
        var block = new GameObject("Blocker", typeof(RectTransform), typeof(Image));
        block.transform.SetParent(transform, false);
        var rt = (RectTransform)block.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
        block.GetComponent<Image>().color = Color.clear;
    }

    void Update()
    {
        if (builder == null || builder.IsReady || Time.unscaledTime - started > MaxSeconds) Destroy(gameObject);
    }
}
