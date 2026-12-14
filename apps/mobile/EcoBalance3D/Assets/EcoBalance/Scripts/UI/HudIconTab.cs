// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5) - to be reviewed by Tan Wei Leong
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Holiday: less clutter. A HUD panel (live weather, mission tracker) folds into one round button on the left edge,
/// the same round button and size as Shu Min's camera buttons. Tap it and the panel opens to the RIGHT of the button;
/// it folds back by itself after a few seconds (UiStyle.tabOpenSeconds) or when tapped again.
/// Editable without code: the button is the prefab Resources/UI/HudIconTab (parts: Icon), the pictures are
/// Resources/UI/Icons/&lt;name&gt;.png, positions / sizes / seconds are in Resources/UI/UiStyle.
/// The button only shows while its panel is meant to show (hidden with the rest of the side UI under cards).
/// </summary>
public class HudIconTab : MonoBehaviour
{
    public const string PrefabPath = "UI/HudIconTab";

    RectTransform panel;
    CanvasGroup group;
    GameObject canvasGo;
    bool open;
    float closeAt;

    public bool IsOpen => open;

    public static HudIconTab Create(string name, string iconName, Vector2 position, RectTransform panel)
    {
        var canvasGo = new GameObject("[" + name + "]", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        if (panel.gameObject.scene.IsValid()) SceneManager.MoveGameObjectToScene(canvasGo, panel.gameObject.scene);   // goes when that HUD goes
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 92;   // same layer as the camera buttons (above the mascot's spotlight)
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2560f, 1600f);   // as the camera buttons
        scaler.matchWidthOrHeight = 0.5f;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var go = UiPrefab.LoadOrBuild(PrefabPath, canvasGo.transform, Build);
        go.name = name;
        var style = UiStyle.Current;
        var rt = (RectTransform)go.transform;
        // Pinned to the left (or right) screen edge like the camera buttons, so wide phones keep it at the edge.
        // UiStyle positions are measured from the centre of the 2560-wide layout: +1280 turns them into "from the left edge".
        bool left = position.x < 0f;
        rt.anchorMin = rt.anchorMax = new Vector2(left ? 0f : 1f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position + new Vector2(left ? 1280f : -1280f, 0f);
        rt.sizeDelta = style.tabButtonSize;
        var icon = UiPrefab.Part<Image>(go, "Icon");
        if (icon != null)
        {
            var sp = CollapsibleWeather.LoadIcon(iconName) ?? CollapsibleWeather.LoadIcon("Mission");   // no picture yet: the flag
            if (sp != null) icon.sprite = sp;
            ((RectTransform)icon.transform).sizeDelta = style.tabIconSize;
        }

        var tab = go.AddComponent<HudIconTab>();
        tab.canvasGo = canvasGo;
        tab.panel = panel;
        tab.group = UiPrefab.GetOrAdd<CanvasGroup>(panel.gameObject);
        var btn = UiPrefab.GetOrAdd<Button>(go);
        btn.onClick.AddListener(tab.Toggle);
        tab.Apply();
        return tab;
    }

    /// <summary>Default button: Shu Min's round button (BackBtn / SettingBtn sprite) with an Icon inside.</summary>
    public static GameObject Build(Transform parent)
    {
        var b = new GameObject("HudIconTab", typeof(RectTransform), typeof(Image), typeof(Button));
        b.transform.SetParent(parent, false);
        var bg = b.GetComponent<Image>();
        bg.sprite = ScreenFlow.ShuminSprite("SettingBtn", "BackBtn");
        bg.preserveAspect = true;
        var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        icon.transform.SetParent(b.transform, false);
        var irt = (RectTransform)icon.transform;
        irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
        irt.sizeDelta = new Vector2(80f, 80f);
        var img = icon.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        return b;
    }

    TMPro.TextMeshProUGUI badgeText;
    BadgeMedalGraphic badge;

    /// <summary>A small notification medal on the button's top-right (e.g. the mission number), same medal as the
    /// mission tracker's. Pass null to hide it.</summary>
    public void SetBadge(string text, Color fill)
    {
        if (badge == null)
        {
            var go = new GameObject("Badge", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-18f, -18f);
            rt.sizeDelta = new Vector2(52f, 52f);
            badge = go.AddComponent<BadgeMedalGraphic>();
            badge.raycastTarget = false;
            var t = new GameObject("Text", typeof(RectTransform));
            t.transform.SetParent(go.transform, false);
            var trt = (RectTransform)t.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            badgeText = t.AddComponent<TMPro.TextMeshProUGUI>();
            badgeText.alignment = TMPro.TextAlignmentOptions.Center;
            badgeText.fontSize = 30f; badgeText.fontStyle = TMPro.FontStyles.Bold;
            badgeText.color = Color.white; badgeText.raycastTarget = false;
        }
        badge.gameObject.SetActive(!string.IsNullOrEmpty(text));
        badge.fill = fill; badge.SetVerticesDirty();
        badgeText.text = text;
    }

    public void Toggle() { if (open) Close(); else Open(); }

    public void Open() { open = true; closeAt = Time.unscaledTime + UiStyle.Current.tabOpenSeconds; Apply(); }

    public void Close() { open = false; Apply(); }

    void Apply()
    {
        if (group == null) return;
        group.alpha = open ? 1f : 0f;
        group.blocksRaycasts = open;   // a folded panel never eats taps
        if (open) PlaceBeside();
    }

    /// <summary>The panel's top-left corner goes just right of the button, level with its top.</summary>
    void PlaceBeside()
    {
        if (panel == null) return;
        var me = (RectTransform)transform;
        var c = new Vector3[4]; me.GetWorldCorners(c);   // overlay canvas: world = screen pixels
        float scale = me.lossyScale.x;
        var screen = new Vector2(c[2].x + UiStyle.Current.tabGap * scale, c[2].y);
        var pCanvas = panel.GetComponentInParent<Canvas>();
        Camera cam = pCanvas == null || pCanvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : pCanvas.rootCanvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)panel.parent, screen, cam, out var world)) return;
        var p = new Vector3[4]; panel.GetWorldCorners(p);
        panel.position += world - p[1];
    }

    void LateUpdate()
    {
        if (panel == null) { Destroy(canvasGo); return; }
        // The button follows the panel's own show / hide (side UI hidden under cards, no mission yet, ...).
        bool want = panel.gameObject.activeInHierarchy && !SimHud.HudHidden;   // only Back + Settings before Start / on Leave
        var cv = canvasGo.GetComponent<Canvas>();   // not SetActive: this script lives under it and would stop
        if (cv.enabled != want) cv.enabled = want;
        if (!open)
        {
            // Bug fix: other code fades / re-shows HUD panels (start of the run, after cards), which made the
            // folded panel appear. Folded means hidden, every frame; only the round button opens it.
            if (group != null && (group.alpha != 0f || group.blocksRaycasts)) { group.alpha = 0f; group.blocksRaycasts = false; }
            return;
        }
        if (group != null && group.alpha != 1f) group.alpha = 1f;
        if (Time.unscaledTime > closeAt) { Close(); return; }
        PlaceBeside();   // the panel may change size while open
    }

    void OnDestroy() { if (canvasGo != null) Destroy(canvasGo); }
}
