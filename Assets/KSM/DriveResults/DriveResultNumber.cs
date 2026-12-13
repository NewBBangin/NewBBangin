using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class DriveResultNumber : MaskableGraphic
{
    private Texture _atlas;
    private string _value = "";
    private bool _money;
    private float _start;
    private float _stop;
    private float _time;
    private float _width;
    private float _step;
    private float _gap;
    private float _size;
    private Color _tint;

    public override Texture mainTexture => _atlas;
    public float DisplayWidth => _width * _size;

    internal void Setup(Texture atlas, float start, float stop, bool money)
    {
        _atlas = atlas;
        _money = money;
        _start = start;
        _stop = stop;
        _step = money ? 32f : 27f;
        _gap = money ? 15f : 12f;
        raycastTarget = false;
        SetMaterialDirty();
    }

    internal void SetValue(string value)
    {
        _value = value;
        _width = 0f;
        foreach (char ch in value)
        {
            _width += IsSeparator(ch) ? _gap : _step;
        }

        float available = _money ? 245f : 284f;
        _size = Mathf.Min(1f, available / Mathf.Max(1f, _width));
        SetTime(-1f);
        SetVerticesDirty();
    }

    internal void SetTime(float time)
    {
        if (time > _stop + 0.25f && _time > _stop + 0.25f) return;
        _time = time;
        float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - _stop + 0.04f) / 0.22f));
        rectTransform.localScale = Vector3.one * (_size * (1f + pulse * (_money ? 0.048f : 0.028f)));
        float brightness = Mathf.Clamp01((time - _start + 0.06f) / 0.2f);
        _tint = Color.Lerp(new Color32(110, 108, 103, 255), new Color32(255, 254, 248, 255), brightness);
        SetVerticesDirty();
    }

    private static bool IsSeparator(char ch)
    {
        return ch == ',' || ch == '.';
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (_atlas == null || string.IsNullOrEmpty(_value)) return;

        float x = -_width;
        int count = _value.Length;
        float delay = Mathf.Min(_money ? 0.105f : 0.047f, (_stop - _start) * 0.55f / count);

        for (int i = 0; i < count; i++)
        {
            char ch = _value[i];

            if (IsSeparator(ch))
            {
                DrawGlyph(mesh, ch == ',' ? 10 : 11, x + _gap / 2f, 0f, 1f, 1f, 1f, 0f, false);
                x += _gap;
                continue;
            }

            int fromRight = count - 1 - i;
            float start = _start + Mathf.Min(0.019f * i, 0.13f);
            float stop = _stop - fromRight * delay;
            float center = x + _step / 2f;
            int digit = ch - '0';

            if (_money && fromRight < 3 && _time >= stop - 0.51f && _time < stop)
            {
                FlyIn(mesh, digit, center, stop);
            }
            else
            {
                Roll(mesh, digit, center, start, stop, _money && fromRight < 3);
            }

            x += _step;
        }
    }

    private void FlyIn(VertexHelper mesh, int digit, float x, float stop)
    {
        float p = Mathf.Clamp01((_time - stop + 0.51f) / 0.51f);
        float k = Mathf.Pow(1f - p, 1.58f);
        float y = 15f * Mathf.Sin(k * Mathf.PI) + 122f * k * k * k * k;
        float scale = 1f - 0.46f * k;
        DrawGlyph(mesh, digit, x + 193f * k, y, scale, scale,
            Mathf.SmoothStep(0f, 1f, p / 0.24f), 0.82f * k, false);
    }

    private void Roll(VertexHelper mesh, int digit, float x, float start, float stop, bool flies)
    {
        float progress = Mathf.InverseLerp(start, stop, _time);
        float remaining = 1f - progress;
        float eased = progress < 0.64f ? progress / 0.82f : 1f - remaining * remaining / 0.5904f;
        int steps = digit + (digit < 4 || _money ? 10 : 0);
        float position = eased * steps;
        int index = Mathf.FloorToInt(position);
        float fraction = position - index;
        float bounce = Mathf.Sin(Mathf.PI * Mathf.Clamp01((_time - stop) / 0.153f)) * (_money ? 3f : 2f);
        float opacity = 1f;

        if (flies && _time < stop)
        {
            opacity = 1f - Mathf.SmoothStep(0f, 1f, (_time - stop + 0.61f) / 0.1f);
        }

        for (int i = 0; i < 2; i++)
        {
            if (i == 1 && fraction == 0f) break;
            float offset = fraction - i;
            float y = -offset * (_money ? 58f : 46f) - bounce;
            float alpha = (1f - 0.63f * offset * offset) * opacity;
            DrawGlyph(mesh, (index + i) % 10, x, y, 1f, 1f - 0.27f * offset * offset, alpha, 0f, true);
        }
    }

    private void DrawGlyph(VertexHelper mesh, int digit, float x, float y, float sx, float sy,
        float opacity, float angle, bool clip)
    {
        float scale = _money ? 55f / 46f : 1f;
        float halfWidth = 24f * scale * sx;
        float halfHeight = 30f * scale * sy;
        float low = -halfHeight;
        float high = halfHeight;

        if (clip)
        {
            float limit = _money ? 30.5f : 24.5f;
            low = Mathf.Max(low, -limit - y);
            high = Mathf.Min(high, limit - y);
            if (high <= low) return;
        }

        float v0 = 0.5f + low / (2f * halfHeight);
        float v1 = 0.5f + high / (2f * halfHeight);
        float u0 = digit / 12f;
        float u1 = (digit + 1) / 12f;
        Vector2 right = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 up = new Vector2(-right.y, right.x);
        Vector2 pos = new Vector2(x,y);
        Vector2 leftEdge = pos - right * halfWidth;
        Vector2 rightEdge = pos + right * halfWidth;
        Color tint = _tint;
        tint.a = opacity;
        int n = mesh.currentVertCount;
        mesh.AddVert(leftEdge + up * low, tint, new Vector2(u0, v0));
        mesh.AddVert(leftEdge + up * high, tint, new Vector2(u0, v1));
        mesh.AddVert(rightEdge + up * high, tint, new Vector2(u1, v1));
        mesh.AddVert(rightEdge + up * low, tint, new Vector2(u1, v0));
        mesh.AddTriangle(n, n + 1, n + 2);
        mesh.AddTriangle(n + 2, n + 3, n);
    }
}
