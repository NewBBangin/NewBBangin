using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class RunCountdown : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;
        [SerializeField, FormerlySerializedAs("font")] private TMP_FontAsset _font;

        [Tooltip("카운트다운 소리에서 3 · 2 · 1 · GO! 삑 소리가 나는 시간(초). UI_Countdown.mp3 기준")]
        [SerializeField, FormerlySerializedAs("beatTimes")] private float[] _beatTimes = { 0.05f, 0.9f, 1.8f, 2.65f };
        [SerializeField, FormerlySerializedAs("labels")] private string[] _labels = { "3", "2", "1", "GO!" };
        [SerializeField, FormerlySerializedAs("colors")] private Color[] _colors =
        {
            new(1f, 0.93f, 0.35f),
            new(1f, 0.62f, 0.12f),
            new(1f, 0.25f, 0.22f),
            new(0.35f, 0.95f, 1f),
        };

        [SerializeField, Min(10f), FormerlySerializedAs("fontSize")] private float _fontSize = 260f;
        [Tooltip("GO!가 사라지기까지 (게임은 GO!에서 이미 시작)")]
        [SerializeField, Min(0f), FormerlySerializedAs("goHoldTime")] private float _goHoldTime = 0.6f;
        [SerializeField, FormerlySerializedAs("hornOnGo")] private bool _hornOnGo = true;

        private bool _frozeTime;

        public static bool IsCounting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            IsCounting = false;
        }

        private IEnumerator Start()
        {
            if (_bank == null || _beatTimes.Length == 0) yield break;

            GameAudio audio = GameAudio.Ensure(_bank);
            TMP_Text text = CreateText();

            Time.timeScale = 0f;
            _frozeTime = true;
            IsCounting = true;
            audio.PlayUi(_bank.countdown);

            float start = Time.unscaledTime;
            int count = Mathf.Min(_beatTimes.Length, _labels.Length);
            for (int i = 0; i < count; i++)
            {
                while (Time.unscaledTime - start < _beatTimes[i])
                {
                    Time.timeScale = 0f;
                    yield return null;
                }

                bool last = i == count - 1;
                if (last)
                {
                    Time.timeScale = 1f;
                    _frozeTime = false;
                    IsCounting = false;
                    if (_hornOnGo) audio.Play(_bank.horn);
                }

                if (text != null)
                {
                    text.text = _labels[i];
                    text.color = _colors.Length > 0 ? _colors[Mathf.Min(i, _colors.Length - 1)] : Color.white;
                    StartCoroutine(Pop(text.rectTransform, last ? 1.35f : 1.6f));
                }
            }

            if (text != null)
            {
                float hold = Time.unscaledTime + _goHoldTime;
                while (Time.unscaledTime < hold)
                {
                    float k = 1f - (hold - Time.unscaledTime) / Mathf.Max(0.01f, _goHoldTime);
                    text.alpha = 1f - k * k;
                    yield return null;
                }
                Destroy(text.canvas.gameObject);
            }
        }

        private void OnDestroy()
        {
            if (!_frozeTime) return;
            Time.timeScale = 1f;
            IsCounting = false;
        }

        private static IEnumerator Pop(RectTransform rect, float from)
        {
            const float duration = 0.35f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                float overshoot = 1f + 0.15f * Mathf.Sin(k * Mathf.PI);
                rect.localScale = Vector3.one * Mathf.Lerp(from, 1f, 1f - (1f - k) * (1f - k)) * overshoot;
                yield return null;
            }
            rect.localScale = Vector3.one;
        }

        private TMP_Text CreateText()
        {
            GameObject canvasObject = new GameObject("Countdown Canvas");
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject textObject = new GameObject("Countdown Text");
            textObject.transform.SetParent(canvasObject.transform, false);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) text.font = _font;
            text.fontSize = _fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(30, 20, 10, 255);
            text.text = "";

            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return text;
        }
    }
}
