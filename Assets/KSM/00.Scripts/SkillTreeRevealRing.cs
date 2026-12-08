using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SkillTreeRevealRing : MaskableGraphic
{
    public static SkillTreeRevealRing Create(RectTransform parent)
    {
        var ringObject = new GameObject("Reveal Ring", typeof(RectTransform));
        ringObject.SetActive(false);
        ringObject.layer = parent.gameObject.layer;
        var rect = (RectTransform)ringObject.transform;
        rect.SetParent(parent, false);
        rect.SetAsFirstSibling();
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        var ring = ringObject.AddComponent<SkillTreeRevealRing>();
        ring.raycastTarget = false;
        ring.color = new Color32(119, 151, 179, 255);
        return ring;
    }

    public void SetRadius(float radius, float opacity)
    {
        rectTransform.sizeDelta = Vector2.one * (2f * Mathf.Max(0f, radius));
        Color tint = color;
        tint.a = Mathf.Clamp01(opacity);
        color = tint;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f;
        if (radius <= 0f || color.a <= 0f || canvas == null) return;

        // Keep the visible stroke and its antialiased edges consistent while the tree zooms.
        Canvas root = canvas.rootCanvas;
        float zoom = Mathf.Abs(rectTransform.lossyScale.x / root.transform.lossyScale.x);
        float pixelsPerUnit = Mathf.Max(zoom * root.scaleFactor, 0.001f);
        float pixel = 1f / pixelsPerUnit;
        int segments = Mathf.Clamp(Mathf.CeilToInt(4f * Mathf.Sqrt(radius * pixelsPerUnit)), 24, 384);
        Color32 tint = color;
        Color32 clear = new Color32(tint.r, tint.g, tint.b, 0);
        float inner = Mathf.Max(0f, radius - 3.5f * pixel);
        float innerSolid = Mathf.Max(0f, radius - 2.5f * pixel);
        float outerSolid = Mathf.Max(0f, radius - pixel);
        for (int i = 0; i < segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            var axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(axis * inner, clear, Vector2.zero);
            mesh.AddVert(axis * innerSolid, tint, Vector2.zero);
            mesh.AddVert(axis * outerSolid, tint, Vector2.zero);
            mesh.AddVert(axis * radius, clear, Vector2.zero);
        }

        for (int i = 0; i < segments; i++)
        {
            int current = i * 4;
            int next = ((i + 1) % segments) * 4;
            for (int band = 0; band < 3; band++)
            {
                mesh.AddTriangle(current + band, next + band, current + band + 1);
                mesh.AddTriangle(current + band + 1, next + band, next + band + 1);
            }
        }
    }
}
