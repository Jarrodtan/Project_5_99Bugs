// [AI-GENERATED BEGIN] Claude Code (Claude Opus 5.5, claude-opus-5-5) - reviewed by Tan Wei Leong
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dims everything except one panel, so the player looks at it (the mascot's introduction in Guided and Free).
/// The panel is lifted onto its own sorting layer above a dark full-screen backdrop that also blocks taps
/// elsewhere; Hide puts both back. Blur would cost too much on a tablet, so it is a dark tint.
/// </summary>
public static class Spotlight
{
    const int TargetOrder = 95;   // holiday: above the Guided cards (80), the HUD and the round tabs / camera buttons (92)
    static Color Dim => UiStyle.Current.spotlightDim;   // UiStyle.asset (Mascot spotlight)

    class Lifted { public Lifted card; public CanvasGroup cardGroup; public bool cardHadGroup; public bool cardWasBlocking; public Canvas canvas; public bool added; public bool overrode; public int order; public GameObject dim; public Lifted above; public CanvasGroup noTaps; public bool hadGroup; public bool wasBlocking; public float alpha; public GameObject barDim; }
    static readonly Dictionary<Transform, Lifted> lifted = new Dictionary<Transform, Lifted>();

    public static bool IsOn(Transform target) => target != null && lifted.ContainsKey(target);

    /// <param name="keepAbove">Optional panel drawn one layer above the target (the Play bar stays in front of the mascot).</param>
    /// <param name="card">Optional card the mascot talks about (chapter intro, population setup): stays bright above the
    /// dim like the Google Doc wireframes, but can't be tapped until the mascot is done.</param>
    public static void Show(Transform target, Transform keepAbove = null, Transform card = null)
    {
        if (target == null || lifted.ContainsKey(target)) return;
        var l = Lift(target, TargetOrder);
        if (card != null)
        {
            l.card = Lift(card, TargetOrder - 1);
            l.cardHadGroup = card.TryGetComponent(out l.cardGroup);
            if (!l.cardHadGroup) l.cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            l.cardWasBlocking = l.cardGroup.blocksRaycasts;
            l.cardGroup.blocksRaycasts = false;
        }
        if (keepAbove != null)
        {
            // Drawn in front of the target (the mascot stands behind the Play bar) but NOT tappable while it speaks.
            l.above = Lift(keepAbove, TargetOrder + 1);
            l.hadGroup = keepAbove.TryGetComponent(out l.noTaps);
            if (!l.hadGroup) l.noTaps = keepAbove.gameObject.AddComponent<CanvasGroup>();
            l.wasBlocking = l.noTaps.blocksRaycasts;
            l.alpha = l.noTaps.alpha;
            l.noTaps.blocksRaycasts = false;
            // Holiday: darken the bar (multiply its colours by the backdrop's 40%) instead of fading it: a faded bar
            // let the bright world through and looked washed-out white, not dimmed like the rest of the screen.
            // Tinting didn't match: buttons reset their own colours. Lay the SAME dark layer over the bar, cut to the
            // bar's own rounded shape, so it is exactly as dark as the Ecosystem Overview behind the backdrop.
            var ov = new GameObject("[Spotlight Bar Dim]", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            ov.GetComponent<LayoutElement>().ignoreLayout = true;
            var ort = (RectTransform)ov.transform;
            ort.SetParent(keepAbove, false);
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = ort.offsetMax = Vector2.zero;
            ort.SetAsLastSibling();
            var oimg = ov.GetComponent<Image>();
            if (keepAbove.TryGetComponent(out Image barImg) && barImg.sprite != null) { oimg.sprite = barImg.sprite; oimg.type = barImg.type; oimg.pixelsPerUnitMultiplier = barImg.pixelsPerUnitMultiplier; }
            oimg.color = Dim;
            oimg.raycastTarget = false;
            l.barDim = ov;
        }

        // Holiday: the backdrop is its own screen-wide canvas (it was a child of the panel's parent, which some HUD
        // layouts clipped or hid, so nothing dimmed and the HUD stayed tappable).
        var dim = new GameObject("Spotlight Dim", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
        if (target.gameObject.scene.IsValid()) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(dim, target.gameObject.scene);
        var c = dim.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = TargetOrder - 2;   // below the card (if any) and the mascot
        var img = dim.GetComponent<Image>();
        img.color = Dim;
        img.raycastTarget = true;   // taps outside the panel do nothing while it speaks
        l.dim = dim;
        lifted[target] = l;
    }

    static Lifted Lift(Transform target, int order)
    {
        var l = new Lifted();
        l.canvas = target.GetComponent<Canvas>();
        if (l.canvas == null)
        {
            l.canvas = target.gameObject.AddComponent<Canvas>();
            l.added = true;
            if (target.GetComponent<GraphicRaycaster>() == null) target.gameObject.AddComponent<GraphicRaycaster>();
        }
        l.overrode = l.canvas.overrideSorting;
        l.order = l.canvas.sortingOrder;
        l.canvas.overrideSorting = true;
        l.canvas.sortingOrder = order;
        return l;
    }

    public static void Hide(Transform target)
    {
        if (target == null || !lifted.TryGetValue(target, out var l)) return;
        lifted.Remove(target);
        if (l.dim != null) Object.Destroy(l.dim);
        if (l.noTaps != null)
        {
            if (l.barDim != null) Object.Destroy(l.barDim);
            if (l.hadGroup) { l.noTaps.blocksRaycasts = l.wasBlocking; l.noTaps.alpha = l.alpha; } else Object.Destroy(l.noTaps);
        }
        if (l.cardGroup != null) { if (l.cardHadGroup) l.cardGroup.blocksRaycasts = l.cardWasBlocking; else Object.Destroy(l.cardGroup); }
        Restore(l.card);
        Restore(l.above);
        Restore(l);
    }

    static void Restore(Lifted l)
    {
        if (l == null || l.canvas == null) return;
        if (l.added)
        {
            // Can't remove a Canvas while a GraphicRaycaster needs it in the same frame: just stop overriding.
            l.canvas.overrideSorting = false;
        }
        else
        {
            l.canvas.overrideSorting = l.overrode;
            l.canvas.sortingOrder = l.order;
        }
    }
}
// [AI-GENERATED END]
