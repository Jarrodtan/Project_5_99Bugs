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
///
/// DESIGNERS: the look lives in the prefab Assets/EcoBalance/Resources/UI/GuidedStatsCard.prefab. Open it, move,
/// resize, recolour, change fonts / sprites / padding, save. Keep the object NAMES (Card, Name, Toggle, Details,
/// FullnessFill, ...) because the script finds parts by name. Bar colours are read from each Fill's colour.
/// No prefab = the script builds the default look below. Menu EcoBalance > Content > Regenerate UI Prefabs (re)creates it.
/// </summary>
public class GuidedStatsCard : MonoBehaviour
{
    static float Low => GameTuning.Current.statsLowWarning;   // holiday: tune in Resources/Config/GameTuning
    public const string PrefabPath = "UI/GuidedStatsCard";   // under Resources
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
    RectTransform toggleArrow;   // Ecosystem Overview's arrow (Icons Assets_9): points down when closed, up when open
    GameObject pillStats;
    readonly TextMeshProUGUI[] pillNums = new TextMeshProUGUI[3];
    readonly Color[] pillInk = new Color[3];   // the prefab's own text colours, used when not low
    readonly Image[] statIcons = new Image[6];   // 3 in the pill, 3 beside the bars
    Image icon;
    readonly Bar[] bars = new Bar[3];
    bool open;
    float closeAt;   // holiday: closes by itself like the weather and mission tabs, to keep the sim clear
    static float OpenSeconds => UiStyle.Current.tabOpenSeconds;
    float nextRefresh;

    class Bar { public RectTransform fill; public Image fillImg; public TextMeshProUGUI value; public Color col, ink; }
    static readonly string[] StatNames = { "Fullness", "Hydration", "Health" };

    /// <summary>Show while Guided wants the side UI (no card open). Creates the card the first time.</summary>
    public static void SetVisible(bool on)
    {
        wanted = on;
        if (on && instance == null) instance = new GameObject("Guided Stats Card").AddComponent<GuidedStatsCard>();
    }

    void Awake()
    {
        MakeCanvas();
        var prefab = Resources.Load<GameObject>(PrefabPath);
        var root = prefab != null ? Instantiate(prefab, transform, false) : BuildDefault(transform);
        root.name = "Card";
        Bind(root.transform);
    }

    void OnDestroy() { if (instance == this) instance = null; }

    void LateUpdate()
    {
        var main = FamilyManager.MainAnimal;
        // Steps aside while the Animal Information card (or a prediction question) is open, like Edit Terrain does.
        bool show = wanted && main != null && main.Brain != null && !SimHud.RightPanelOpen && !SimHud.HudHidden;
        if (canvas.enabled != show) canvas.enabled = show;
        if (open && Time.unscaledTime > closeAt) Toggle();
        if (!show || Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;
        Refresh(main);
    }

    // Every part is optional: a designer can delete one from the prefab (e.g. the action line) without errors.
    void Refresh(FamilyMember m)
    {
        var a = m.Brain;
        float food = a.curr_hunger, water = a.curr_thirst, health = a.curr_health / Mathf.Max(1f, a.maxHealth) * 100f;
        if (nameTxt != null) nameTxt.text = m.DisplayName;
        if (icon != null)
        {
            if (icon.sprite == null) icon.sprite = SimHud.AnimalIcon(a.IsPredatorSpecies);
            icon.enabled = icon.sprite != null;
        }
        for (int i = 0; i < statIcons.Length; i++)
        {
            var img = statIcons[i];
            if (img == null) continue;
            // Placeholders (Resources/UI/Icons, swap the PNGs to restyle): heart = Health; meat = a leopard's Fullness.
            if (i % 3 == 2 && (img.sprite == null || !iconPicked[i])) img.sprite = Placeholder("Heart") ?? img.sprite;
            if (i % 3 == 0 && a.IsPredatorSpecies && !iconPicked[i]) img.sprite = Placeholder("Meat") ?? img.sprite;
            iconPicked[i] = true;
            if (img.sprite == null) img.sprite = StatIcon(i % 3, a.IsPredatorSpecies);
            img.enabled = img.sprite != null;   // no white square while a sprite is missing
        }

        float[] vals = { food, water, health };
        for (int i = 0; i < 3; i++)
        {
            if (pillNums[i] != null)
            {
                pillNums[i].text = $"{Mathf.RoundToInt(vals[i])}%";
                pillNums[i].color = vals[i] < Low ? Warn : pillInk[i];
            }
            SetBar(bars[i], vals[i]);
        }
        if (actionTxt != null) actionTxt.text = SimHud.ActionWords(a);

        if (effectsTxt != null)
        {
            List<string> fx = GuidedEffects.Describe(a);
            effectsTxt.gameObject.SetActive(fx.Count > 0);
            if (fx.Count > 0) effectsTxt.text = string.Join("\n", fx);
        }
    }

    // Fullness = leaf, Hydration = water drop (Ecosystem Overview's icons, Icons Assets_0 / _1); Health = the animal.
    // Holiday: the same arrow as Ecosystem Overview instead of + / -. A designer can put their own Image named
    // "ToggleArrow" in the prefab; otherwise one is made next to the old Toggle text, which is then hidden.
    static RectTransform ToggleArrow(Transform existing, TextMeshProUGUI toggle)
    {
        if (existing != null) { existing.localRotation = Quaternion.Euler(0f, 0f, 180f); return (RectTransform)existing; }
        if (toggle == null) return null;
        Sprite arrow = null;
        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>()) if (sp != null && sp.name == "Icons Assets_9") { arrow = sp; break; }
        if (arrow == null) return null;
        var go = new GameObject("ToggleArrow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(toggle.transform.parent, false);
        go.transform.SetSiblingIndex(toggle.transform.GetSiblingIndex() + 1);
        var img = go.GetComponent<Image>(); img.sprite = arrow; img.preserveAspect = true; img.raycastTarget = false;
        img.color = toggle.color;
        var le = go.GetComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = 26f;
        go.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);   // closed: points down (the card opens downward)
        // Keep the arrow at the right edge whether open or closed: the header fills the card's width and a
        // stretchy gap sits before the arrow (it used to follow the name when the numbers hid).
        var gap = new GameObject("ArrowGap", typeof(RectTransform), typeof(LayoutElement));
        gap.transform.SetParent(toggle.transform.parent, false);
        gap.transform.SetSiblingIndex(go.transform.GetSiblingIndex());
        gap.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var header = toggle.transform.parent;
        if (header.parent != null && header.parent.TryGetComponent(out VerticalLayoutGroup v)) v.childForceExpandWidth = true;
        if (header.TryGetComponent(out HorizontalLayoutGroup h)) h.childForceExpandWidth = false;
        return (RectTransform)go.transform;
    }

    readonly bool[] iconPicked = new bool[6];

    static Sprite Placeholder(string name)
    {
        var all = Resources.LoadAll<Sprite>("UI/Icons/" + name);
        if (all != null && all.Length > 0) return all[0];
        // A PNG dropped in without "Sprite" import still works: make the sprite here.
        var tex = Resources.Load<Texture2D>("UI/Icons/" + name);
        return tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f) : null;
    }

    static Sprite StatIcon(int stat, bool predator)
    {
        if (stat == 2) return SimHud.AnimalIcon(predator);
        string want = stat == 0 ? "Icons Assets_0" : "Icons Assets_1";
        foreach (var sp in Resources.FindObjectsOfTypeAll<Sprite>()) if (sp != null && sp.name == want) return sp;
        return null;
    }

    static void SetBar(Bar b, float v)
    {
        if (b == null || b.fill == null) return;
        float f = Mathf.Clamp01(v / 100f);
        b.fill.anchorMax = new Vector2(f, 1f);
        b.fillImg.color = v < Low ? Warn : b.col;
        if (b.value == null) return;
        b.value.text = $"{Mathf.RoundToInt(v)}%";
        b.value.color = v < Low ? Warn : b.ink;
    }

    void Toggle()
    {
        open = !open;
        closeAt = Time.unscaledTime + OpenSeconds;
        if (details != null) details.SetActive(open);
        if (pillStats != null) pillStats.SetActive(!open);   // the bars show the numbers when open
        if (toggleTxt != null) toggleTxt.text = open ? "-" : "+";
        if (toggleArrow != null) toggleArrow.localRotation = Quaternion.Euler(0f, 0f, open ? 0f : 180f);
        nextRefresh = 0f;
    }

    void MakeCanvas()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;   // above the world tags, below cards and popups
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1200);
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
    }

    // ---------- Bind: find the parts by name (works for the prefab and the default build) ----------

    void Bind(Transform root)
    {
        T Get<T>(string n) where T : Component { var t = Find(root, n); return t != null ? t.GetComponent<T>() : null; }
        icon = Get<Image>("AnimalIcon");
        nameTxt = Get<TextMeshProUGUI>("Name");
        toggleTxt = Get<TextMeshProUGUI>("Toggle");
        toggleArrow = ToggleArrow(Find(root, "ToggleArrow"), toggleTxt);
        if (toggleArrow != null && toggleTxt != null) toggleTxt.gameObject.SetActive(false);
        actionTxt = Get<TextMeshProUGUI>("Action");
        effectsTxt = Get<TextMeshProUGUI>("Effects");
        pillStats = Find(root, "Numbers")?.gameObject;
        details = Find(root, "Details")?.gameObject;
        for (int i = 0; i < 3; i++)
        {
            string n = StatNames[i];
            pillNums[i] = Get<TextMeshProUGUI>(n + "PillValue");
            pillInk[i] = pillNums[i] != null ? pillNums[i].color : Ink;
            statIcons[i] = Get<Image>(n + "PillIcon");
            statIcons[i + 3] = Get<Image>(n + "Icon");
            var fillImg = Get<Image>(n + "Fill");
            bars[i] = new Bar { fill = fillImg != null ? fillImg.rectTransform : null, fillImg = fillImg,
                                value = Get<TextMeshProUGUI>(n + "Value"), col = fillImg != null ? fillImg.color : Color.green };
            bars[i].ink = bars[i].value != null ? bars[i].value.color : Ink;
        }
        var btn = UiPrefab.GetOrAdd<Button>(root.gameObject);
        btn.onClick.AddListener(Toggle);
        if (details != null) details.SetActive(false);
    }

    static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { var f = Find(c, name); if (f != null) return f; }
        return null;
    }

    // ---------- Default look (also what "Regenerate UI Prefabs" saves as the prefab) ----------

    public static GameObject BuildDefault(Transform parent)
    {
        var font = ScreenFlow.ShuminFont("Playpen");

        // Root box: top right, below the top buttons; grows down and to the left to fit its contents.
        var root = Box("Card", parent);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-40f, -175f);
        var bg = root.AddComponent<Image>();
        var cream = ScreenFlow.ShuminSprite("SpeedBtn", "FieldJournalBtn");
        if (cream != null) { bg.sprite = cream; bg.type = Image.Type.Sliced; bg.color = Color.white; }
        else bg.color = new Color(0.98f, 0.94f, 0.84f, 0.97f);
        root.AddComponent<Button>();
        var v = root.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(30, 30, 20, 24);   // clear of the sliced border, so no text sits on the edge
        v.spacing = 8f;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = v.childForceExpandHeight = false;
        var fit = root.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Header: icon, name, numbers (collapsed), +/-
        var head = Row("Header", root.transform, 12f);
        IconImage("AnimalIcon", head.transform, 52f);
        Text("Name", head.transform, font, 30f, FontStyles.Bold).text = GuidedChallenge.FocalName;
        var pill = Row("Numbers", head.transform, 6f);
        for (int i = 0; i < 3; i++)
        {
            IconImage(StatNames[i] + "PillIcon", pill.transform, 30f);
            var t = Text(StatNames[i] + "PillValue", pill.transform, font, 22f, FontStyles.Normal);
            t.text = "100%";
            t.gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;   // "100%" fits, numbers don't shift
        }
        Text("Toggle", head.transform, font, 30f, FontStyles.Bold).text = "+";

        // Details (opened)
        var details = Box("Details", root.transform);
        var dv = details.AddComponent<VerticalLayoutGroup>();
        dv.spacing = 6f;
        dv.childControlWidth = dv.childControlHeight = true;
        dv.childForceExpandWidth = dv.childForceExpandHeight = false;
        Text("Action", details.transform, font, 22f, FontStyles.Italic).text = StoryText.Get("GuidedStatsCard.exploring", "Exploring");
        MakeBar(details.transform, font, 0, FoodCol);
        MakeBar(details.transform, font, 1, WaterCol);
        MakeBar(details.transform, font, 2, HealthCol);
        var fx = Text("Effects", details.transform, font, 22f, FontStyles.Normal);
        fx.text = StoryText.Get("GuidedStatsCard.gets_thirsty_faster_days_left", "Gets thirsty faster: 3 days left");
        fx.textWrappingMode = TextWrappingModes.Normal;
        fx.gameObject.AddComponent<LayoutElement>().preferredWidth = 380f;   // long effect lines wrap, never run past the box
        return root;
    }

    static void MakeBar(Transform parent, TMP_FontAsset font, int stat, Color col)
    {
        string label = StatNames[stat];
        var row = Row(label + "Row", parent, 10f);
        IconImage(label + "Icon", row.transform, 28f);
        var l = Text(label + "Label", row.transform, font, 22f, FontStyles.Normal);
        l.text = label;
        l.gameObject.AddComponent<LayoutElement>().preferredWidth = 120f;   // wide enough for "Hydration" at 22

        var track = Box(label + "Track", row.transform);
        var trackImg = track.AddComponent<Image>();
        trackImg.color = new Color(0f, 0f, 0f, 0.12f);
        trackImg.raycastTarget = false;
        Fixed(track, 190f, 16f);
        var fillGo = Box(label + "Fill", track.transform);
        var fill = (RectTransform)fillGo.transform;
        fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        var fillImg = fillGo.AddComponent<Image>();
        fillImg.color = col;
        fillImg.raycastTarget = false;

        var val = Text(label + "Value", row.transform, font, 22f, FontStyles.Bold);
        val.text = "100%";
        val.alignment = TextAlignmentOptions.Right;
        val.gameObject.AddComponent<LayoutElement>().preferredWidth = 66f;   // "100%" fits
    }

    static Image IconImage(string name, Transform parent, float size)
    {
        var go = Box(name, parent);
        var img = go.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.enabled = false;   // turned on once its sprite is found (Refresh); a prefab can set it directly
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
