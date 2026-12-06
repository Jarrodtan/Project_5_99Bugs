// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Holiday step 13: applies <see cref="LowPolyStyle"/> when the simulation scene loads. The terrain's
/// grass / rock / snow layers become flat matte colours and the water gets the style colour.
/// Nothing to add to the scene. The terrain asset on disk is never changed: the layers are swapped for
/// copies in memory and put back when the scene closes or Play stops (5 Dec lesson: without the
/// put-back the Editor showed a checkerboard terrain after Play).
/// </summary>
public static class LowPolyLook
{
    static TerrainData changed;
    static TerrainLayer[] original;
    static Texture2D grassTex;   // valley grass: turns snowy in Winter

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnLoaded;
        SceneManager.sceneLoaded += OnLoaded;
        SceneManager.sceneUnloaded -= OnUnloaded;
        SceneManager.sceneUnloaded += OnUnloaded;
        Application.quitting -= Restore;
        Application.quitting += Restore;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayMode;
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;
#endif
        OnLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

#if UNITY_EDITOR
    static void OnPlayMode(UnityEditor.PlayModeStateChange s)
    {
        if (s == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
    }
#endif

    static void OnUnloaded(Scene _) => Restore();

    static void OnLoaded(Scene scene, LoadSceneMode _)
    {
        var style = LowPolyStyle.Current;
        if (!style.useLowPoly || scene.name != ScreenFlow.Simulation) return;

        var terrain = Terrain.activeTerrain;
        if (terrain != null && terrain.terrainData != null) FlatTerrain(terrain.terrainData, style);
        TintWater(style);

        var runner = new GameObject("LowPolyLook (season)") { hideFlags = HideFlags.HideInHierarchy };
        runner.AddComponent<SeasonRunner>();
    }

    /// <summary>Layer order follows HimalayaSplatPainter: 0 grass, 1 rock, 2 snow.</summary>
    static void FlatTerrain(TerrainData td, LowPolyStyle style)
    {
        var layers = td.terrainLayers;
        if (layers == null || layers.Length == 0) return;
        Restore();
        changed = td;
        original = layers;

        var flat = new TerrainLayer[layers.Length];
        for (int i = 0; i < layers.Length; i++)
        {
            Color c = i == 0 ? style.valleyGrass : i == 1 ? style.rock : i == 2 ? style.snow : style.slopeGrass;
            var tex = Solid(c);
            if (i == 0) grassTex = tex;
            flat[i] = new TerrainLayer
            {
                name = (layers[i] != null ? layers[i].name : "Layer") + " (low poly)",
                diffuseTexture = tex,
                tileSize = new Vector2(50f, 50f),
                smoothness = 0f,
                metallic = 0f,
            };
        }
        td.terrainLayers = flat;
    }

    static void TintWater(LowPolyStyle style)
    {
        foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (mr.gameObject.name != "River" && mr.gameObject.name != "Water") continue;
            var m = mr.material;   // instance copy, the material asset stays unchanged
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", style.water);
            else if (m.HasProperty("_Color")) m.color = style.water;
        }
    }

    static Texture2D Solid(Color c)
    {
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = "LowPolyFlat", wrapMode = TextureWrapMode.Repeat };
        Fill(t, c);
        return t;
    }

    // Alpha 0: URP terrain reads diffuse alpha as smoothness, so 0 keeps the ground matte (no red sunset shine).
    static void Fill(Texture2D t, Color c)
    {
        var px = new Color[t.width * t.height];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(c.r, c.g, c.b, 0f);
        t.SetPixels(px);
        t.Apply(false, false);   // stays readable so Winter can recolour it
    }

    /// <summary>Checks the season once a second; in Winter the valley grass blends toward snow.</summary>
    class SeasonRunner : MonoBehaviour
    {
        float next; bool? winter;
        void Update()
        {
            if (Time.unscaledTime < next || grassTex == null) return;
            next = Time.unscaledTime + 1f;
            bool w = SeasonWeather.CurrentSeason == SeasonWeather.Season.Winter;
            if (winter == w) return;
            winter = w;
            var s = LowPolyStyle.Current;
            Fill(grassTex, w ? Color.Lerp(s.valleyGrass, s.snow, s.winterSnowDrop) : s.valleyGrass);
        }
    }

    /// <summary>Puts the original terrain layers back so the terrain asset is unchanged after Play.</summary>
    static void Restore()
    {
        if (changed != null && original != null) changed.terrainLayers = original;
        changed = null;
        original = null;
        grassTex = null;
    }
}
