using UnityEngine;

// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong

/// <summary>
/// Level-of-detail (LOD) logic for the world. All tunable values are read from <see cref="LodSettings"/>.
/// <para><b>Render LOD</b> (GPU): distant objects that cover only a few pixels are rendered at lower
/// detail or culled entirely: terrain, trees, grass and animals.</para>
/// <para><b>AI LOD</b> (CPU): distant or off-screen animals update their behaviour less often.
/// Elapsed time is accumulated between updates, so simulation speed is unaffected.</para>
/// </summary>
public static class LodSetup
{
    static LodSettings Settings => LodSettings.Current;
    static bool IsMobile => Application.isMobilePlatform;

    public static float TreeCull => Settings.treeCull;
    public static float GrassCull => Settings.grassCull;
    public static float AnimalCull => Settings.animalCull;

    /// <summary>
    /// Applies terrain LOD: pixel error controls mesh simplification at distance, and beyond the
    /// basemap distance the terrain is shaded with a single pre-baked texture.
    /// </summary>
    public static void ApplyTerrain(Terrain terrain)
    {
        if (terrain == null) return;
        terrain.heightmapPixelError = IsMobile ? Settings.terrainPixelErrorTablet : Settings.terrainPixelError;
        terrain.basemapDistance = IsMobile ? Settings.basemapDistanceTablet : Settings.basemapDistance;
        terrain.drawInstanced = true;   // GPU instancing for terrain patches reduces draw calls.
        terrain.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        terrain.treeDistance = 0f;          // Trees are placed as GameObjects, not terrain tree instances.
        terrain.detailObjectDistance = 0f;  // Grass is placed as GameObjects, not terrain detail layers.
    }

    /// <summary>
    /// Adds a single-level <see cref="LODGroup"/> covering all child renderers. The object is culled once its
    /// on-screen height falls below <paramref name="cullFraction"/> of the screen height.
    /// Has no effect if the object already has an LODGroup or has no renderers.
    /// </summary>
    public static void AddCull(GameObject go, float cullFraction)
    {
        if (go == null || go.GetComponent<LODGroup>() != null) return;
        var renderers = go.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;
        if (IsMobile) cullFraction *= Settings.tabletCullScale;
        var group = go.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(cullFraction, renderers) });
        group.fadeMode = LODFadeMode.None;
        group.RecalculateBounds();
    }

    // Camera position is cached once per frame and shared by all animals.
    static int cachedCameraFrame = -1;
    static Vector3 cachedCameraPosition;
    static bool hasCamera;

    /// <summary>
    /// Returns the AI update interval in frames (1 = every frame). Urgent states such as hunting,
    /// fleeing or being caught always update every frame to keep interactions accurate.
    /// </summary>
    /// <param name="position">World position of the animal.</param>
    /// <param name="visible">True if any of the animal's renderers is currently visible.</param>
    /// <param name="urgent">True if the animal is in a time-critical state.</param>
    public static int AnimalThinkEvery(Vector3 position, bool visible, bool urgent)
    {
        // Intervals are capped at 4 because AnimalBrain staggers animals across 4 frame slots.
        if (urgent) return 1;
        if (!visible) return Mathf.Clamp(Settings.animalOffscreenEvery, 1, 4);

        if (cachedCameraFrame != Time.frameCount)
        {
            cachedCameraFrame = Time.frameCount;
            var cam = Camera.main;
            hasCamera = cam != null;
            if (hasCamera) cachedCameraPosition = cam.transform.position;
        }
        if (!hasCamera) return 1;

        float near = IsMobile ? Settings.animalNearMetresTablet : Settings.animalNearMetres;
        bool isFar = (position - cachedCameraPosition).sqrMagnitude > near * near;
        return isFar ? Mathf.Clamp(Settings.animalFarEvery, 1, 4) : 1;
    }
}
// [AI-GENERATED END]
