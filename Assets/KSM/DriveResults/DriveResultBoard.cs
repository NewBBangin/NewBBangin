using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using static DriveResultView;

internal sealed class DriveResultBoard
{
    private const float Impact = 0.655f;
    private readonly float[] _rowY = { 107f, 177f, 247f, 317f, 397f };
    private readonly float[] _start = { 0.03f, 0.28f, 0.57f, 0.87f, 1.71f };
    private readonly float[] _stop = { 0.76f, 1.08f, 1.37f, 1.7f, 2.85f };
    private readonly float[] _right = { 237f, 236f, 199f, 236f, 233f };

    private readonly RectTransform _panel;
    private readonly RectTransform[] _chains = new RectTransform[2];
    private readonly RawImage[] _pulses = new RawImage[5];
    private readonly DriveResultNumber[] _numbers = new DriveResultNumber[5];
    private readonly RawImage[] _sparks = new RawImage[18];
    private readonly Text _mode;
    private readonly Font _dynamicFont;
    private readonly RectTransform _coin;
    private readonly RawImage _won;

    internal DriveResultBoard(RectTransform stage, Font modeFont)
    {
        _panel = CreateRect(stage, "Hanging Board", 646, 464);
        _panel.pivot = new Vector2(0.5f, 1f);
        Texture chain = Load("Chain");
        Texture pin = Load("Pin");
        Texture digits = Load("Digits");
        Texture pulse = Load("Pulse");

        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            RectTransform wire = Picture(_panel, "Chain", chain, 36, 454, 244 * side, -1).rectTransform;
            wire.pivot = new Vector2(0.5f, 0f);
            _chains[i] = wire;
        }

        Picture(_panel, "Board", Load("Board"), 654, 498, 0, 245);
        Picture(_panel, "Left Pin", pin, 44, 56, -243, 4);
        Picture(_panel, "Right Pin", pin, 44, 56, 243, 4);

        RectTransform modeRect = CreateRect(_panel, "Mode", 130, 31);
        modeRect.anchoredPosition = new Vector2(239f, -49f);
        _mode = modeRect.gameObject.AddComponent<Text>();
        if (modeFont == null)
        {
            _dynamicFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "Arial" }, 22);
            modeFont = _dynamicFont;
        }
        _mode.font = modeFont;
        _mode.fontStyle = FontStyle.Bold;
        _mode.resizeTextForBestFit = true;
        _mode.resizeTextMinSize = 10;
        _mode.resizeTextMaxSize = 22;
        _mode.alignment = TextAnchor.MiddleCenter;
        _mode.supportRichText = false;
        _mode.raycastTarget = false;
        _mode.color = new Color32(206, 182, 142, 255);

        for (int i = 0; i < _numbers.Length; i++)
        {
            _pulses[i] = Picture(_panel, "Highlight", pulse, 600, i == 4 ? 82 : 61, 0, _rowY[i]);
        }

        _coin = Picture(_panel, "Bolt", Load("Bolt"), 52, 52, 0, _rowY[4]).rectTransform;
        _won = Picture(_panel, "Won", Load("Won"), 48, 50, 262, _rowY[4] + 3f);

        for (int i = 0; i < _numbers.Length; i++)
        {
            RectTransform row = CreateRect(_panel, "Value " + i, 310, i == 4 ? 64 : 54);
            row.pivot = new Vector2(1f, 0.5f);
            row.anchoredPosition = new Vector2(_right[i], -_rowY[i]);
            _numbers[i] = row.gameObject.AddComponent<DriveResultNumber>();
            _numbers[i].Setup(digits, _start[i], _stop[i], i == 4);
        }

        for (int i = 0; i < _sparks.Length; i++)
        {
            _sparks[i] = Picture(_panel, "Spark", Texture2D.whiteTexture, 3 + i % 5, 2, 0, 0);
        }
    }

    internal void SetRecords(float time, float distance, float speed, int destroyed, int earnings, string mode)
    {
        _mode.text = string.IsNullOrWhiteSpace(mode) ? "" : mode.Trim();
        _numbers[0].SetValue(Format(time, "N1"));
        _numbers[1].SetValue(Format(distance, "N0"));
        _numbers[2].SetValue(Format(speed, "N0"));
        _numbers[3].SetValue(Mathf.Max(0, destroyed).ToString("N0", CultureInfo.InvariantCulture));
        _numbers[4].SetValue(Mathf.Max(0, earnings).ToString("N0", CultureInfo.InvariantCulture));
        _coin.anchoredPosition = new Vector2(_right[4] - _numbers[4].DisplayWidth - 38f, -_rowY[4]);
    }

    private string Format(float value, string format)
    {
        if (value <= 0f || float.IsNaN(value) || float.IsInfinity(value)) value = 0f;
        return value.ToString(format, CultureInfo.InvariantCulture);
    }

    internal void Animate(float time, float canvasHeight)
    {
        Drop(time, canvasHeight);
        Sparks(time - Impact);

        float t = time - 0.88f;
        for (int i = 0; i < _numbers.Length; i++)
        {
            _numbers[i].SetTime(t);
            float pulse = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - _stop[i] + 0.05f) / 0.33f));
            _pulses[i].color = new Color(1f, 1f, 1f, Mathf.Max(0f, pulse) * (i == 4 ? 0.34f : 0.12f));
        }

        float bump = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 2.81f) / 0.22f));
        _coin.localScale = Vector3.one * (1f + 0.17f * bump);
        _coin.localEulerAngles = new Vector3(0, 0, 22f * Mathf.Pow(1f - Mathf.Clamp01((t - 1.75f) / 0.5f), 3f));
        float fadeOut = Mathf.SmoothStep(0f, 1f, (t - 1.88f) / 0.20f);
        float fadeIn = Mathf.SmoothStep(0f, 1f, (t - 2.79f) / 0.14f);
        _won.color = new Color(1, 1, 1, 1f - fadeOut * (1f - fadeIn));
    }

    private void Drop(float time, float height)
    {
        float extra = Mathf.Max(0f, (height - 720f) * 0.5f);
        float v = time - Impact;
        float x = 0f;
        float y = 112f;
        float roll = 0f;
        float tilt = 0f;
        float scale = 1f;

        if (v < 0f)
        {
            float p = Mathf.InverseLerp(0.026f, Impact, time);
            x = 8f * Mathf.Sin(Mathf.PI * p);
            y = Mathf.Lerp(-508f - extra, 149f, Mathf.Pow(p, 1.82f));
            roll = -0.043f * Mathf.Sin(p * Mathf.PI * 1.42f) - 0.024f;
            scale = 0.964f + 0.036f * p;
            tilt = -0.129f * Mathf.Sin(p * Mathf.PI);
        }
        else if (v < 1.65f)
        {
            float shake = 10f * Mathf.Exp(-14f * v) * Mathf.Sin(66f * v);
            x = -0.35f * shake;
            y += 37f * Mathf.Exp(-6.8f * v) * Mathf.Cos(18f * v) + shake;
            roll = 0.024f * Mathf.Sin(14f * v + 0.81f) * Mathf.Exp(-4.6f * v);
            tilt = 0.048f * Mathf.Sin(15f * v) * Mathf.Exp(-5.2f * v);
        }

        _panel.anchoredPosition = new Vector2(x, -y);
        _panel.localEulerAngles = new Vector3(0, 0, -roll * Mathf.Rad2Deg);
        _panel.localScale = new Vector3(scale, scale * Mathf.Cos(tilt), 1f);

        for (int i = 0; i < 2; i++)
        {
            int side = i == 0 ? -1 : 1;
            float sway = Mathf.Sin(18f * Mathf.Max(0f, v) + side * 0.32f) * Mathf.Clamp01(1f - v * 1.25f);
            _chains[i].localEulerAngles = new Vector3(0, 0, -5.27f * side + 1.7f * sway);
            _chains[i].localScale = new Vector3(1f, Mathf.Max(1f, (extra + 200f) / 445f), 1f);
        }
    }

    private void Sparks(float age)
    {
        for (int i = 0; i < _sparks.Length; i++)
        {
            RawImage spark = _sparks[i];
            float life = 0.2f + (i * 7 % 17) * 0.022f;
            spark.enabled = age >= 0f && age < life;
            if (!spark.enabled) continue;

            int side = i % 2 == 0 ? 1 : -1;
            float x = side * (243f + age * (95f + i * 13f));
            float y = 14f + age * (i * 61 % 225 - 158f) + 520f * age * age;
            spark.rectTransform.anchoredPosition = new Vector2(x, -y);
            spark.rectTransform.localEulerAngles = new Vector3(0, 0, side * (45f - age * 270f));
            spark.color = new Color(1f, 0.8f, 0.55f, 0.85f * (1f - age / life));
        }
    }

    internal void Dispose()
    {
        if (_dynamicFont != null) Object.Destroy(_dynamicFont);
    }
}
