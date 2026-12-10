using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SkillTreeRevealRing : MaskableGraphic
{
    public static SkillTreeRevealRing Create(RectTransform parent)
    {
        GameObject ringObject = new GameObject("Reveal Ring", typeof(RectTransform));
        ringObject.SetActive(false);
        ringObject.layer = parent.gameObject.layer;

        RectTransform rect = (RectTransform)ringObject.transform;
        rect.SetParent(parent, false);
        rect.SetAsFirstSibling();
        Vector2 center = new Vector2(0.5f, 0.5f);
        rect.anchorMin = center;
        rect.anchorMax = center;
        rect.pivot = center;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        SkillTreeRevealRing ring = ringObject.AddComponent<SkillTreeRevealRing>();
        ring.raycastTarget = false;
        ring.color = new Color32(119, 151, 179, 255);
        return ring;
    }

    public void SetRadius(float radius, float opacity)
    {
        float diameter = 2f * Mathf.Max(0f, radius);
        rectTransform.sizeDelta = new Vector2(diameter, diameter);

        Color ringColor = color;
        ringColor.a = Mathf.Clamp01(opacity);
        color = ringColor;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float radius = rectTransform.rect.width * 0.5f;
        if (radius <= 0f || color.a <= 0f || canvas == null) return;

        Canvas root = canvas.rootCanvas;
        float zoom = Mathf.Abs(rectTransform.lossyScale.x / root.transform.lossyScale.x);
        float pixelsPerUnit = Mathf.Max(zoom * root.scaleFactor, 0.001f);
        float radiusInPixels = radius * pixelsPerUnit;
        int segments = Mathf.CeilToInt(4f * Mathf.Sqrt(radiusInPixels));
        segments = Mathf.Clamp(segments, 24, 384);

        AddRingVertices(mesh, segments, radius, 1f / pixelsPerUnit);
        ConnectRingVertices(mesh, segments);
    }

    private void AddRingVertices(VertexHelper mesh, int segments, float radius, float pixel)
    {
        Color32 stroke = color;
        Color32 transparent = new Color32(stroke.r, stroke.g, stroke.b, 0);
        float innerEdge = Mathf.Max(0f, radius - 3.5f * pixel);
        float innerStroke = Mathf.Max(0f, radius - 2.5f * pixel);
        float outerStroke = Mathf.Max(0f, radius - pixel);

        for (int i = 0; i < segments; i++)
        {
            float angle = 2f * Mathf.PI * i / segments;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(direction * innerEdge, transparent, Vector2.zero);
            mesh.AddVert(direction * innerStroke, stroke, Vector2.zero);
            mesh.AddVert(direction * outerStroke, stroke, Vector2.zero);
            mesh.AddVert(direction * radius, transparent, Vector2.zero);
        }
    }

    private void ConnectRingVertices(VertexHelper mesh, int segments)
    {
        for (int segment = 0; segment < segments; segment++)
        {
            int current = segment * 4;
            int next = ((segment + 1) % segments) * 4;
            for (int band = 0; band < 3; band++)
            {
                int a = current + band;
                int b = next + band;
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
