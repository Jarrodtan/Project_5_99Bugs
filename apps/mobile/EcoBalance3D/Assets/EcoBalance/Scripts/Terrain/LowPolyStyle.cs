// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;

/// <summary>
/// Holiday step 13 (M3 feedback 30 Nov: "make it low poly"). One asset holding the world's colours, so
/// UX/GD (and Nomitha, to match her models) can restyle the ground without code.
/// Create: right-click Assets/EcoBalance/Resources > Create > EcoBalance > Low Poly Style (name it LowPolyStyle).
/// No asset = the defaults below. Read by <see cref="LowPolyLook"/>.
/// Fog stays with WeatherVisualController (it already changes fog for rain / snow / heat).
/// </summary>
[CreateAssetMenu(menuName = "EcoBalance/Low Poly Style", fileName = "LowPolyStyle")]
public class LowPolyStyle : ScriptableObject
{
    [Tooltip("Off: keep the realistic textures (to compare before / after).")]
    public bool useLowPoly = true;

    [Header("Terrain colours (flat, no photo textures)")]
    public Color valleyGrass = new Color(0.55f, 0.74f, 0.36f);
    public Color rock = new Color(0.58f, 0.55f, 0.52f);
    public Color snow = new Color(0.95f, 0.96f, 0.98f);
    [Tooltip("Colour for any extra terrain layer after grass / rock / snow.")]
    public Color slopeGrass = new Color(0.66f, 0.72f, 0.40f);
    [Tooltip("Winter: how much the valley grass turns snowy (0 = stays green, 1 = white).")]
    [Range(0f, 1f)] public float winterSnowDrop = 0.45f;

    [Header("Water (meshes named River / Water)")]
    public Color water = new Color(0.36f, 0.68f, 0.85f, 0.9f);

    static LowPolyStyle current;
    static bool loaded;

    /// <summary>Resources/LowPolyStyle if it exists, else the defaults above.</summary>
    public static LowPolyStyle Current
    {
        get
        {
            if (current != null) return current;
            if (!loaded)
            {
                loaded = true;
                current = Resources.Load<LowPolyStyle>("LowPolyStyle");
                if (current == null) current = CreateInstance<LowPolyStyle>();
            }
            return current;
        }
    }
}
