using System.Collections;
using TMPro;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // 게임 씬이 시작되면 "3 · 2 · 1 · GO!" 카운트다운 (시작 카운트다운 소리에 맞춰 숫자가 튀어나옴)
    // 카운트다운 동안 게임을 멈춰둠(timeScale 0) → GO!에서 출발 + 클랙슨 빵빵
    // 끄고 싶으면 이 컴포넌트를 끄면 됨
    public class RunCountdown : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField] private TMP_FontAsset font;

        [Tooltip("카운트다운 소리에서 3 · 2 · 1 · GO! 삑 소리가 나는 시간(초). UI_Countdown.mp3 기준")]
        [SerializeField] private float[] beatTimes = { 0.05f, 0.9f, 1.8f, 2.65f };
        [SerializeField] private string[] labels = { "3", "2", "1", "GO!" };
        [SerializeField] private Color[] colors =
        {
            new(1f, 0.93f, 0.35f),
            new(1f, 0.62f, 0.12f),
            new(1f, 0.25f, 0.22f),
            new(0.35f, 0.95f, 1f),
        };

        [SerializeField, Min(10f)] private float fontSize = 260f;
        [Tooltip("GO!가 사라지기까지 (게임은 GO!에서 이미 시작)")]
        [SerializeField, Min(0f)] private float goHoldTime = 0.6f;
        [SerializeField] private bool hornOnGo = true;

        private bool _frozeTime;

        /// <summary>카운트다운 중 (게임은 멈춰 있지만 엔진 공회전 소리는 나게 CarSounds가 봄)</summary>
        public static bool IsCounting { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            IsCounting = false;
        }

        private IEnumerator Start()
        {
            if (bank == null || beatTimes.Length == 0) yield break;

            GameAudio audio = GameAudio.Ensure(bank);
            TMP_Text text = CreateText();

            Time.timeScale = 0f;
            _frozeTime = true;
            IsCounting = true;
            audio.PlayUi(bank.countdown);

            float start = Time.unscaledTime;
            int count = Mathf.Min(beatTimes.Length, labels.Length);
            for (int i = 0; i < count; i++)
            {
                while (Time.unscaledTime - start < beatTimes[i])
                {
                    // 카운트다운 중에 설정창(ESC)을 열고 닫아도 다시 멈춰둠
                    Time.timeScale = 0f;
                    yield return null;
                }

                bool last = i == count - 1;
                if (last)
                {
                    Time.timeScale = 1f; // GO!
                    _frozeTime = false;
                    IsCounting = false;
                    if (hornOnGo) audio.Play(bank.horn);
                }

                if (text != null)
                {
                    text.text = labels[i];
                    text.color = colors.Length > 0 ? colors[Mathf.Min(i, colors.Length - 1)] : Color.white;
                    StartCoroutine(Pop(text.rectTransform, last ? 1.35f : 1.6f));
                }
            }

            if (text != null)
            {
                float hold = Time.unscaledTime + goHoldTime;
                while (Time.unscaledTime < hold)
                {
                    float k = 1f - (hold - Time.unscaledTime) / Mathf.Max(0.01f, goHoldTime);
                    text.alpha = 1f - k * k;
                    yield return null;
                }
                Destroy(text.canvas.gameObject);
            }
        }

        private void OnDestroy()
        {
            // 카운트다운 중에 씬을 나가도 다음 씬이 멈춰있지 않게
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
                float overshoot = 1f + 0.15f * Mathf.Sin(k * Mathf.PI); // 살짝 튕기며 1로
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
            if (font != null) text.font = font;
            text.fontSize = fontSize;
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
