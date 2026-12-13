using TMPro;
using UnityEngine;

namespace Hyunwoo.HitFX
{
    /// <summary>
    /// 콤보 텍스트(ComboSystem.comboText)에 붙여서 타격감을 준다. ComboSystem(Insik 폴더)은 그대로 두고
    /// ComboCount 변화를 보고 반응한다.
    ///  - 콤보가 오를 때마다: 크게 튀었다가 탄성 있게 돌아오는 펀치 스케일, 기울기 흔들림, 위치 흔들림, 흰색 플래시
    ///  - 콤보 단계(10/20/30...)마다 색이 바뀌고, 단계를 넘는 순간은 더 크게 터짐
    ///  - 텍스트를 "12 COMBO!" 형태(숫자 크게)로 다시 씀
    /// 시간은 unscaled라 히트스톱(timeScale 0)에서도 움직인다.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class ComboPunchUI : MonoBehaviour
    {
        [Header("텍스트")]
        [SerializeField] private bool reformatText = true;
        [SerializeField] private string label = "COMBO!";
        [SerializeField, Range(0.2f, 1f)] private float labelSize = 0.45f;

        [Header("펀치 스케일")]
        [Tooltip("맞을 때 커지는 양 (0.6 = 1.6배까지)")]
        [SerializeField, Min(0f)] private float punch = 0.6f;
        [Tooltip("콤보 1당 펀치가 더 커지는 양 (최대 maxExtraPunch)")]
        [SerializeField, Min(0f)] private float punchPerCombo = 0.015f;
        [SerializeField, Min(0f)] private float maxExtraPunch = 0.45f;
        [Tooltip("콤보 수에 따라 평소 크기도 조금씩 커짐 (최대 maxGrow)")]
        [SerializeField, Min(0f)] private float growPerCombo = 0.01f;
        [SerializeField, Min(0f)] private float maxGrow = 0.3f;
        [SerializeField, Min(1f)] private float frequency = 22f;
        [SerializeField, Min(0.1f)] private float damping = 9f;

        [Header("흔들림")]
        [SerializeField, Min(0f)] private float tiltDegrees = 12f;
        [SerializeField] private float baseTilt = 4f;
        [SerializeField, Min(0f)] private float shakePixels = 16f;
        [SerializeField, Min(0.01f)] private float shakeTime = 0.22f;

        [Header("색")]
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField, Min(0f)] private float flashTime = 0.07f;
        [Tooltip("콤보 단계별 색 (0~9, 10~19, 20~29, 30~39, 40+)")]
        [SerializeField] private Color[] tierColors =
        {
            new Color(1f, 0.93f, 0.35f),  // 노랑
            new Color(1f, 0.62f, 0.12f),  // 주황
            new Color(1f, 0.25f, 0.22f),  // 빨강
            new Color(1f, 0.30f, 0.85f),  // 핑크
            new Color(0.35f, 0.95f, 1f),  // 하늘
        };
        [SerializeField, Min(1)] private int comboPerTier = 10;
        [Tooltip("단계를 넘는 순간 펀치/흔들림 배율")]
        [SerializeField, Min(1f)] private float tierUpBoost = 1.8f;

        private TMP_Text text;
        private RectTransform rect;
        private Vector2 basePos;
        private Vector3 baseScale;
        private bool cached;

        private int lastCount;
        private float hitTime = -10f;
        private float strength = 1f;
        private float tiltSign = 1f;

        private void Awake() => Cache();

        private void Cache()
        {
            if (cached) return;
            text = GetComponent<TMP_Text>();
            rect = (RectTransform)transform;
            basePos = rect.anchoredPosition;
            baseScale = rect.localScale;
            cached = true;
        }

        private void OnEnable()
        {
            Cache();
            lastCount = 0;
            hitTime = -10f;
            ResetPose();
        }

        private void OnDisable()
        {
            if (cached) ResetPose();
        }

        private void ResetPose()
        {
            rect.anchoredPosition = basePos;
            rect.localScale = baseScale;
            rect.localRotation = Quaternion.Euler(0f, 0f, baseTilt);
        }

        private void LateUpdate()
        {
            int count = ComboSystem.Instance != null ? ComboSystem.Instance.ComboCount : 0;
            if (count != lastCount)
            {
                if (count > lastCount) OnComboUp(count);
                lastCount = count;
            }

            Animate(count);
        }

        private void OnComboUp(int count)
        {
            bool tierUp = count > 1 && count % comboPerTier == 0;
            strength = tierUp ? tierUpBoost : 1f;
            tiltSign = Random.value < 0.5f ? -1f : 1f;
            hitTime = Time.unscaledTime;

            if (reformatText)
                text.SetText($"{count}<size={labelSize * 100f:0}%> {label}</size>");
        }

        private void Animate(int count)
        {
            float t = Time.unscaledTime - hitTime;
            float decay = Mathf.Exp(-damping * t);
            float wave = Mathf.Cos(frequency * t);

            // 펀치: 크게 튀었다가 살짝 작아지며 돌아옴
            float extra = Mathf.Min(maxExtraPunch, count * punchPerCombo);
            float grow = Mathf.Min(maxGrow, count * growPerCombo);
            float scale = 1f + grow + (punch + extra) * strength * decay * wave;
            rect.localScale = baseScale * Mathf.Max(0.2f, scale);

            // 기울기: 맞을 때마다 랜덤 방향으로 꺾였다가 기본 기울기로
            float tilt = baseTilt + tiltSign * tiltDegrees * strength * decay * Mathf.Cos(frequency * 0.7f * t);
            rect.localRotation = Quaternion.Euler(0f, 0f, tilt);

            // 위치 흔들림
            float shake = Mathf.Clamp01(1f - t / shakeTime);
            rect.anchoredPosition = basePos + Random.insideUnitCircle * (shakePixels * strength * shake * shake);

            // 색: 맞은 순간 흰색 플래시 → 단계 색
            Color tier = tierColors.Length > 0
                ? tierColors[Mathf.Clamp(count / comboPerTier, 0, tierColors.Length - 1)]
                : Color.white;
            text.color = t < flashTime ? flashColor : Color.Lerp(flashColor, tier, Mathf.Clamp01((t - flashTime) / 0.08f));
        }
    }
}
