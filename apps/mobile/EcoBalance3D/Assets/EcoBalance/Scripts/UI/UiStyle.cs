// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;

/// <summary>
/// Holiday: look settings for UI that is created while the game runs (one name tag per animal, the live weather
/// line Shumin's HUD already has), so it can't simply be a prefab. UX/GD edit
/// Assets/EcoBalance/Resources/UI/UiStyle.asset in the Inspector; no asset = the defaults below.
/// Panels and cards are prefabs instead (Resources/UI, see <see cref="UiPrefab"/>).
/// </summary>
[CreateAssetMenu(menuName = "EcoBalance/UI Style", fileName = "UiStyle")]
public class UiStyle : ScriptableObject
{
    [Header("Family name tags (Miloy / Mum / Sister)")]
    public float tagFontSize = 30f;
    [Tooltip("Background of the main animal's tag (others use Tag Background).")]
    public Color mainTagColor = new Color(1f, 0.82f, 0.25f, 0.95f);
    public Color mainTagText = new Color(0.12f, 0.1f, 0.05f);
    public Color tagColor = Color.white;
    public Color tagBackground = new Color(0.08f, 0.1f, 0.14f, 0.7f);
    [Tooltip("Screen pixels (at 1920x1200) between the top of the animal and its tag.")]
    public float tagGap = 18f;

    [Header("Main animal ring (on the ground)")]
    public Color ringColor = new Color(1f, 0.82f, 0.25f, 0.9f);
    [Tooltip("Ring size compared with the animal's footprint.")]
    public float ringScale = 1.4f;
    public float ringMinRadius = 0.6f;

    [Header("Live weather line (top left)")]
    [Tooltip("Position from the top-left corner of the HUD.")]
    public Vector2 weatherPosition = new Vector2(48f, -215f);
    [Tooltip("Holiday: Free setup mascot's Got It button size (Guided's is the HUD mascot's Next button)")]
    public Vector2 gotItButtonSize = new Vector2(220f, 70f);
    [Tooltip("Holiday: gap between the Got It button and the bubble's bottom edge")]
    public Vector2 gotItOffset = new Vector2(10f, -8f);
    [Tooltip("Text size compared with the HUD's own size (smaller than the title box: secondary info).")]
    [Range(0.4f, 1.5f)] public float weatherTextScale = 0.8f;
    public Color weatherText = new Color(0.22f, 0.16f, 0.1f);
    [Tooltip("Extra space around the text inside the cream box.")]
    public Vector2 weatherPadding = new Vector2(60f, 28f);

    [Header("Mascot spotlight (intro dims the rest of the screen)")]
    [Tooltip("Dark layer over the screen (and over the Play bar) while the mascot's intro talks.")]
    public Color spotlightDim = new Color(0f, 0f, 0f, 0.6f);
    [Tooltip("Free: seconds after the HUD shows before the mascot's intro pops in.")]
    public float freeIntroDelay = 0.3f;


    [Header("Left round tabs (weather, mission): same round button as Shu Min's camera buttons")]
    [Tooltip("Centre of the round button, from the middle of a 2560x1600 screen (camera buttons sit at x -1173.8).")]
    public Vector2 weatherTabPosition = new Vector2(-1173.8f, 480f);
    public Vector2 missionTabPosition = new Vector2(-1173.8f, 320f);
    public Vector2 checklistTabPosition = new Vector2(-1173.8f, 320f);   // Free only, so it shares the mission slot
    public Vector2 tabButtonSize = new Vector2(135f, 144f);
    public Vector2 tabIconSize = new Vector2(80f, 80f);
    [Tooltip("Space between the round button and the panel that opens beside it.")]
    public float tabGap = 16f;
    [Tooltip("An opened panel folds back by itself after this many seconds.")]
    public float tabOpenSeconds = 8f;

    [Header("Free mode: Edit Terrain panel (right side)")]
    public Color terrainPanel = new Color(0.97f, 0.94f, 0.87f, 0.97f);
    public Color terrainButton = new Color(0.9f, 0.85f, 0.74f, 1f);
    [Tooltip("The brush that is picked right now.")]
    public Color terrainActiveButton = new Color(0.2f, 0.52f, 0.38f, 1f);
    public Color terrainText = new Color(0.24f, 0.17f, 0.1f, 1f);
    public Color terrainEdge = new Color(0.45f, 0.32f, 0.18f, 0.8f);
    [Tooltip("1 = normal size; smaller if it covers too much on a tablet.")]
    [Range(0.6f, 1.4f)] public float terrainPanelScale = 1f;

    [Header("Button shapes for boxes built in code (Sound, Leave, pop-ups): same look in every scene")]
    [Tooltip("Green rounded button, e.g. Start / Done.")] public Sprite greenButton;
    [Tooltip("Red rounded button, e.g. Quit / Leave.")] public Sprite redButton;
    [Tooltip("Cream rounded button and panel, e.g. Field Journal.")] public Sprite creamButton;
    [Tooltip("Small round button, e.g. Settings / Back.")] public Sprite roundButton;

    [Header("Confetti (happy endings, badges) and snow (sad endings)")]
    [Tooltip("Confetti piece colours, used in turn.")]
    public Color[] confettiColors =
    {
        new Color32(0xFF, 0xC8, 0x3D, 0xFF), new Color32(0x4C, 0xC9, 0x7A, 0xFF), new Color32(0x3D, 0xA5, 0xFF, 0xFF),
        new Color32(0xFF, 0x6B, 0x8B, 0xFF), new Color32(0xB2, 0x7B, 0xFF, 0xFF), new Color32(0xFF, 0x8F, 0x3D, 0xFF),
    };
    [Tooltip("1 = as many pieces as the game asks for; 0.5 = half, 2 = double.")]
    [Range(0f, 3f)] public float confettiAmount = 1f;
    public Vector2 confettiSize = new Vector2(14f, 26f);
    [Tooltip("Launch speed range of the two corner cannons.")]
    public Vector2 confettiSpeed = new Vector2(900f, 1500f);
    public float confettiSeconds = 4.5f;
    public int snowCount = 60;
    public Vector2 snowSize = new Vector2(12f, 24f);
    public Vector2 snowFallSpeed = new Vector2(60f, 120f);
    public float snowSeconds = 7f;
    public Color snowColorA = new Color(0.55f, 0.74f, 0.93f, 0.85f);
    public Color snowColorB = new Color(0.8f, 0.9f, 1f, 0.95f);

    [Header("Field Journal graph (Observations, My Runs)")]
    [Tooltip("Animal lines, in species order (sheep, leopard, ...).")]
    public Color[] graphAnimalColors =
    {
        new Color32(0x2F, 0x6D, 0xB5, 0xFF), new Color32(0xD9, 0x82, 0x2B, 0xFF),
        new Color32(0x8E, 0x5B, 0xB5, 0xFF), new Color32(0xC8, 0x46, 0x3D, 0xFF),
    };
    [Tooltip("Food and water lines (grass, water, ...).")]
    public Color[] graphResourceColors =
    {
        new Color32(0x3E, 0x9B, 0x4F, 0xFF), new Color32(0x2A, 0xA3, 0xB8, 0xFF), new Color32(0x9A, 0x7B, 0x4F, 0xFF),
    };
    public float graphLineThickness = 6f;
    public float graphDotRadius = 11f;
    [Range(0f, 1f)] public float graphFillAlpha = 0.16f;
    public Color graphGridColor = new Color(0.12f, 0.16f, 0.2f, 0.12f);
    public float graphLabelSize = 30f;

    public const string Path = "UI/UiStyle";   // under Resources
    static UiStyle current;

    public static UiStyle Current
    {
        get
        {
            if (current == null) current = Resources.Load<UiStyle>(Path);
            if (current == null) current = CreateInstance<UiStyle>();   // defaults above
            return current;
        }
    }
}
