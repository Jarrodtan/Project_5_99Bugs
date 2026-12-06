// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Holiday step 15 (M3 feedback 30 Nov: "Miloy stats always on screen"). Guided mode only.
/// Top right, under Field Journal / Ending Gallery (the left column and bottom are full).
/// Collapsed: a pill with the focal animal's Fullness, Hydration and Health (PDF names).
/// Tap: opens into a card with bars, what it is doing, and the Active Effect Indicator (PDF) lines.
/// Every box is sized by layout groups from its text, so words never overlap or spill out.
/// Hidden while any Guided card is open (GuidedChallenge calls <see cref="SetVisible"/>) and while the
/// Animal Information card is open (SimHud.RightPanelOpen).
/// </summary>
public class GuidedStatsCard : MonoBehaviour
{
    const float Low = 30f;   // a value under this turns orange
    static readonly Color Ink = new Color(0.22f, 0.16f, 0.1f);
    static readonly Color Warn = new Color(0.85f, 0.42f, 0.08f);
    // Same look as Shumin's Animal Inspection bars and Ecosystem Overview icons (leaf, water drop).
    static readonly Color FoodCol = new Color(0.24f, 0.56f, 0.42f);
    static readonly Color WaterCol = new Color(0.33f, 0.71f, 0.95f);
    static readonly Color HealthCol = new Color(0.24f, 0.56f, 0.42f);

    static GuidedStatsCard instance;
    static bool wanted;

    Canvas canvas;
    GameObject details;
    TextMeshProUGUI nameTxt, toggleTxt, actionTxt, effectsTxt;
    GameObject pillStats;
    readonly TextMeshProUGUI[] pillNums = new TextMeshProUGUI[3];
    readonly Image[] statIcons = new Image[6];   // 3 in the pill, 3 beside the bars
    Image icon;
    readonly Bar[] bars = new Bar[3];
    bool open;
    float nextRefresh;

    class Bar { public RectTransform fill; public Image fillImg; public TextMeshProUGUI value; public Color col; }

    /// <summary>Show while Guided wants the side UI (no card open). Creates the card the first time.</summary>
    public static void SetVisible(bool on)
    {
        wanted = on;
        if (on && instance == null) instance = new GameObject("Guided Stats Card").AddComponent<GuidedStatsCard>();
    }

    void Awake() => Build();

    void OnDestroy() { if (instance == this) instance = null; }

    void LateUpdate()
    {
        var main = FamilyManager.MainAnimal;
        // Steps aside while the Animal Information card (or a prediction question) is open, like Edit Terrain does.
        bool show = wanted && main != null && main.Brain != null && !SimHud.RightPanelOpen;
        if (canvas.enabled != show) canvas.enabled = show;
        if (!show || Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;
        Refresh(main);
    }

    void Refresh(FamilyMember m)
    {
        var a = m.Brain;
        float food = a.curr_hunger, water = a.curr_thirst, health = a.curr_health / Mathf.Max(1f, a.maxHealth) * 100f;
        nameTxt.text = m.DisplayName;
        if (icon.sprite == null) icon.sprite = SimHud.AnimalIcon(a.IsPredatorSpecies);
        icon.enabled = icon.sprite != null;
        for (int i = 0; i < statIcons.Length; i++)
        {
            if (statIcons[i].sprite == null) statIcons[i].sprite = StatIcon(i % 3, a.IsPredatorSpecies);
            statIcons[i].enabled = statIcons[i].sprite != null;   // no white square while a sprite is missing
        }

        float[] vals = { food, water, health };
        for (int i = 0; i < 3; i++)
        {
            pillNums[i].text = $"{Mathf.RoundToInt(vals[i])}%";
            pillNums[i].color = vals[i] < Low ? Warn : Ink;
        }
        SetBar(bars[0], food);
        SetBar(bars[1], water);
        SetBar(bars[2], health);
        actionTxt.text = SimHud.ActionWords(a);

        List<string> fx = GuidedEffects.Describe(a);
        effectsTxt.gameObject.SetActive(fx.Count > 0);
        if (fx.Count > 0) effectsTxt.text = string.Join("\n", fx);
    }

    // Fullness = leaf, Hydration = water drop (Ecosystem Overview's icons, Icons Assets_0 / _1); Health = the animal.
    static Sprite StatIcon(int stat, bool predator)
    {
        if (stat == 2) return SimHud.AnimalIcon(predator);
        string want = stat == 0 ? "Icons Assets_0" : "Icons Assets_1";
        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>()) if (sp != null && sp.name == want) return sp;
        return null;
    }

    static void SetBar(Bar b, float v)
    {
        float f = Mathf.Clamp01(v / 100f);
        b.fill.anchorMax = new Vector2(f, 1f);
        b.fillImg.color = v < Low ? Warn : b.col;
        b.value.text = $"{Mathf.RoundToInt(v)}%";
        b.value.color = v < Low ? Warn : Ink;
    }

    void Toggle()
    {
        open = !open;
        details.SetActive(open);
        pillStats.SetActive(!open);   // the bars show the numbers when open
        toggleTxt.text = open ? "-" : "+";
        nextRefresh = 0f;
    }

    // ---------- Build (code-built for now; can become a prefab for UX/GD later) ----------

    void Build()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;   // above the world tags, below cards and popups
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        var font = ScreenFlow.ShuminFont("Playpen");

        // Root box: top right, below the top buttons; grows down and to the left to fit its contents.
        var root = Box("Card", transform);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40f, -175f);
        var bg = root.AddComponent<Image>();
        var cream = ScreenFlow.ShuminSprite("SpeedBtn", "FieldJournalBtn");
        if (cream != null) { bg.sprite = cream; bg.type = Image.Type.Sliced; bg.color = Color.white; }
        else bg.color = new Color(0.98f, 0.94f, 0.84f, 0.97f);
        root.AddComponent<Button>().onClick.AddListener(Toggle);
        var v = root.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(30, 30, 20, 24);   // clear of the sliced border, so no text sits on the edge
        v.spacing = 8f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = v.childForceExpandHeight = false;
        var fit = root.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Header: icon, name, numbers (collapsed), +/-
        var head = Row("Header", root.transform, 12f);
        var iconGo = Box("Icon", head.transform);
        icon = iconGo.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        icon.enabled = false;
        Fixed(iconGo, 52f, 52f);
        nameTxt = Text("Name", head.transform, font, 30f, FontStyles.Bold);
        pillStats = Row("Numbers", head.transform, 6f);
        for (int i = 0; i < 3; i++)
        {
            statIcons[i] = IconImage(pillStats.transform, 30f);
            pillNums[i] = Text("Value", pillStats.transform, font, 22f, FontStyles.Normal);
            pillNums[i].gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;   // "100%" fits, numbers don't shift
        }
        toggleTxt = Text("Toggle", head.transform, font, 30f, FontStyles.Bold);
        toggleTxt.text = "+";

        // Details (opened)
        details = Box("Details", root.transform);
        var dv = details.AddComponent<VerticalLayoutGroup>();
        dv.spacing = 6f;
        dv.childControlWidth = dv.childControlHeight = true;
        dv.childForceExpandWidth = dv.childForceExpandHeight = false;
        actionTxt = Text("Action", details.transform, font, 22f, FontStyles.Italic);
        bars[0] = MakeBar(details.transform, font, "Fullness", FoodCol, 3);
        bars[1] = MakeBar(details.transform, font, "Hydration", WaterCol, 4);
        bars[2] = MakeBar(details.transform, font, "Health", HealthCol, 5);
        effectsTxt = Text("Effects", details.transform, font, 22f, FontStyles.Normal);
        effectsTxt.textWrappingMode = TextWrappingModes.Normal;
        effectsTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 380f;   // long effect lines wrap, never run past the box
        details.SetActive(false);
    }

    Bar MakeBar(Transform parent, TMP_FontAsset font, string label, Color col, int iconSlot)
    {
        var row = Row(label, parent, 10f);
        statIcons[iconSlot] = IconImage(row.transform, 28f);
        var l = Text("Label", row.transform, font, 22f, FontStyles.Normal);
        l.text = label;
        l.gameObject.AddComponent<LayoutElement>().preferredWidth = 120f;   // wide enough for "Hydration" at 22

        var track = Box("Track", row.transform);
        var trackImg = track.AddComponent<Image>();
        trackImg.color = new Color(0f, 0f, 0f, 0.12f);
        trackImg.raycastTarget = false;
        Fixed(track, 190f, 16f);
        var fillGo = Box("Fill", track.transform);
        var fill = (RectTransform)fillGo.transform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = col;
        fillImg.raycastTarget = false;

        var val = Text("Value", row.transform, font, 22f, FontStyles.Bold);
        val.alignment = TextAlignmentOptions.Right;
        val.gameObject.AddComponent<LayoutElement>().preferredWidth = 66f;   // "100%" fits
        return new Bar { fill = fill, fillImg = fillImg, value = val, col = col };
    }

    static Image IconImage(Transform parent, float size)
    {
        var go = Box("Icon", parent);
        var img = go.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = false;   // turned on once its sprite is found (Refresh)
        Fixed(go, size, size);
        return img;
    }

    static GameObject Box(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static GameObject Row(string name, Transform parent, float spacing)
    {
        var go = Box(name, parent);
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        return go;
    }

    static void Fixed(GameObject go, float w, float h)
    {
        var le = go.AddComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = w;
        le.minHeight = le.preferredHeight = h;
    }

    static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style)
    {
        var go = Box(name, parent);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.fontStyle = style;
        t.color = Ink;
        t.textWrappingMode = TextWrappingModes.NoWrap;   // single-line labels; the layout sizes the box to the text
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }
}
