using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.HitFX
{
    [RequireComponent(typeof(TMP_Text))]
    [DisallowMultipleComponent]
    public class ComboPunchUI : MonoBehaviour
    {
        [Header("텍스트")]
        [SerializeField, FormerlySerializedAs("reformatText")] private bool _reformatText = true;
        [SerializeField, FormerlySerializedAs("label")] private string _label = "COMBO!";
        [SerializeField, Range(0.2f, 1f), FormerlySerializedAs("labelSize")] private float _labelSize = 0.45f;

        [Header("펀치 스케일")]
        [Tooltip("맞을 때 커지는 양 (0.6 = 1.6배까지)")]
        [SerializeField, Min(0f), FormerlySerializedAs("punch")] private float _punch = 0.6f;
        [Tooltip("콤보 1당 펀치가 더 커지는 양 (최대 maxExtraPunch)")]
        [SerializeField, Min(0f), FormerlySerializedAs("punchPerCombo")] private float _punchPerCombo = 0.015f;
        [SerializeField, Min(0f), FormerlySerializedAs("maxExtraPunch")] private float _maxExtraPunch = 0.45f;
        [Tooltip("콤보 수에 따라 평소 크기도 조금씩 커짐 (최대 maxGrow)")]
        [SerializeField, Min(0f), FormerlySerializedAs("growPerCombo")] private float _growPerCombo = 0.01f;
        [SerializeField, Min(0f), FormerlySerializedAs("maxGrow")] private float _maxGrow = 0.3f;
        [SerializeField, Min(1f), FormerlySerializedAs("frequency")] private float _frequency = 22f;
        [SerializeField, Min(0.1f), FormerlySerializedAs("damping")] private float _damping = 9f;

        [Header("흔들림")]
        [SerializeField, Min(0f), FormerlySerializedAs("tiltDegrees")] private float _tiltDegrees = 12f;
        [SerializeField, FormerlySerializedAs("baseTilt")] private float _baseTilt = 4f;
        [SerializeField, Min(0f), FormerlySerializedAs("shakePixels")] private float _shakePixels = 16f;
        [SerializeField, Min(0.01f), FormerlySerializedAs("shakeTime")] private float _shakeTime = 0.22f;

        [Header("색")]
        [SerializeField, FormerlySerializedAs("flashColor")] private Color _flashColor = Color.white;
        [SerializeField, Min(0f), FormerlySerializedAs("flashTime")] private float _flashTime = 0.07f;
        [Tooltip("콤보 단계별 색 (0~9, 10~19, 20~29, 30~39, 40+)")]
        [SerializeField, FormerlySerializedAs("tierColors")] private Color[] _tierColors =
        {
            new Color(1f, 0.93f, 0.35f),
            new Color(1f, 0.62f, 0.12f),
            new Color(1f, 0.25f, 0.22f),
            new Color(1f, 0.30f, 0.85f),
            new Color(0.35f, 0.95f, 1f),
        };
        [SerializeField, Min(1), FormerlySerializedAs("comboPerTier")] private int _comboPerTier = 10;
        [Tooltip("단계를 넘는 순간 펀치/흔들림 배율")]
        [SerializeField, Min(1f), FormerlySerializedAs("tierUpBoost")] private float _tierUpBoost = 1.8f;

        private TMP_Text _text;
        private RectTransform _rect;
        private Vector2 _basePos;
        private Vector3 _baseScale;
        private bool _cached;

        private int _lastCount;
        private float _hitTime = -10f;
        private float _strength = 1f;
        private float _tiltSign = 1f;

        private void Awake() => Cache();

        private void Cache()
        {
            if (_cached) return;
            _text = GetComponent<TMP_Text>();
            _rect = (RectTransform)transform;
            _basePos = _rect.anchoredPosition;
            _baseScale = _rect.localScale;
            _cached = true;
        }

        private void OnEnable()
        {
            Cache();
            _lastCount = 0;
            _hitTime = -10f;
            ResetPose();
        }

        private void OnDisable()
        {
            if (_cached) ResetPose();
        }

        private void ResetPose()
        {
            _rect.anchoredPosition = _basePos;
            _rect.localScale = _baseScale;
            _rect.localRotation = Quaternion.Euler(0f, 0f, _baseTilt);
        }

        private void LateUpdate()
        {
            int count = ComboSystem.Instance != null ? ComboSystem.Instance.ComboCount : 0;
            if (count != _lastCount)
            {
                if (count > _lastCount) OnComboUp(count);
                _lastCount = count;
            }

            Animate(count);
        }

        private void OnComboUp(int count)
        {
            bool tierUp = count > 1 && count % _comboPerTier == 0;
            _strength = tierUp ? _tierUpBoost : 1f;
            _tiltSign = Random.value < 0.5f ? -1f : 1f;
            _hitTime = Time.unscaledTime;

            if (_reformatText)
                _text.SetText($"{count}<size={_labelSize * 100f:0}%> {_label}</size>");
        }

        private void Animate(int count)
        {
            float t = Time.unscaledTime - _hitTime;
            float decay = Mathf.Exp(-_damping * t);
            float wave = Mathf.Cos(_frequency * t);

            float extra = Mathf.Min(_maxExtraPunch, count * _punchPerCombo);
            float grow = Mathf.Min(_maxGrow, count * _growPerCombo);
            float scale = 1f + grow + (_punch + extra) * _strength * decay * wave;
            _rect.localScale = _baseScale * Mathf.Max(0.2f, scale);

            float tilt = _baseTilt + _tiltSign * _tiltDegrees * _strength * decay * Mathf.Cos(_frequency * 0.7f * t);
            _rect.localRotation = Quaternion.Euler(0f, 0f, tilt);

            float shake = Mathf.Clamp01(1f - t / _shakeTime);
            _rect.anchoredPosition = _basePos + Random.insideUnitCircle * (_shakePixels * _strength * shake * shake);

            Color tier = _tierColors.Length > 0
                ? _tierColors[Mathf.Clamp(count / _comboPerTier, 0, _tierColors.Length - 1)]
                : Color.white;
            _text.color = t < _flashTime ? _flashColor : Color.Lerp(_flashColor, tier, Mathf.Clamp01((t - _flashTime) / 0.08f));
        }
    }
}
