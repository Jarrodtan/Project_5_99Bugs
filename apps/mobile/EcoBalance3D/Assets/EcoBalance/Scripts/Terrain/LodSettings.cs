using UnityEngine;

// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
/// <summary>
/// Designer-tunable LOD values, stored in <c>ScriptableObjects/Resources/LodSettings.asset</c> and applied by
/// <see cref="LodSetup"/>. Fields suffixed "Tablet" apply on mobile devices; the others apply in the Editor and on desktop.
/// Falls back to the default values below if the asset is missing.
/// </summary>
[CreateAssetMenu(menuName = "EcoBalance/LOD Settings", fileName = "LodSettings")]
public class LodSettings : ScriptableObject
{
    const string Path = "LodSettings";

    [Header("Terrain")]
    [Tooltip("Maximum on-screen error in pixels before terrain mesh is simplified. Higher values reduce triangle count. Unity default: 5.")]
    public float terrainPixelError = 5f;
    public float terrainPixelErrorTablet = 8f;
    [Tooltip("Distance in metres beyond which terrain is shaded with a single pre-baked texture.")]
    public float basemapDistance = 300f;
    public float basemapDistanceTablet = 150f;

    [Header("Render culling (fraction of screen height below which objects are not rendered)")]
    [Range(0f, 0.2f)] public float treeCull = 0.015f;
    [Range(0f, 0.2f)] public float grassCull = 0.03f;
    [Range(0f, 0.2f)] public float animalCull = 0.008f;
    [Tooltip("Multiplier applied to the cull values above on mobile devices. Values above 1 cull objects earlier.")]
    public float tabletCullScale = 1.5f;

    [Header("AI update rate")]
    [Tooltip("Animals within this distance (metres) of the camera update every frame.")]
    public float animalNearMetres = 60f;
    public float animalNearMetresTablet = 45f;
    [Tooltip("Update interval in frames for visible animals beyond the near distance.")]
    [Min(1)] public int animalFarEvery = 2;
    [Tooltip("Update interval in frames for animals that are off screen or culled. Maximum 4.")]
    [Range(1, 4)] public int animalOffscreenEvery = 4;

    static LodSettings current;
    public static LodSettings Current
    {
        get
        {
            if (current == null) current = Resources.Load<LodSettings>(Path);
            if (current == null) current = CreateInstance<LodSettings>();   // Fallback: default field values.
            return current;
        }
    }
}
// [AI-GENERATED END]
