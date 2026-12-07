// [AI-GENERATED] Claude Code (Claude Opus 5.5, claude-opus-5-5)
using UnityEngine;
using UnityEngine.UI;

// Own file so Unity can save it inside a prefab (a component class must live in a file of the same name).
/// <summary>A round medal: gold ring and a coloured middle.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class BadgeMedalGraphic : MaskableGraphic
{
    public Color fill = Color.white, ring = Color.yellow;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r = rectTransform.rect;
        float rad = Mathf.Min(r.width, r.height) * 0.5f;
        Disc(vh, r.center, rad, ring);
        Disc(vh, r.center, rad * 0.8f, fill);
    }

    static void Disc(VertexHelper vh, Vector2 c, float radius, Color color)
    {
        const int sides = 36;
        int center = vh.currentVertCount;
        vh.AddVert(c, color, Vector2.zero);
        for (int k = 0; k <= sides; k++)
        {
            float a = k * Mathf.PI * 2f / sides;
            vh.AddVert(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, color, Vector2.zero);
            if (k > 0) vh.AddTriangle(center, center + k, center + k + 1);
        }
    }
}
