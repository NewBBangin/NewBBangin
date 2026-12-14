using BoostSpeedLines;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(BoostSpeedLinesEffect))]
public class SpeedLinesDriver : MonoBehaviour
{
    [SerializeField, FormerlySerializedAs("effect")] private BoostSpeedLinesEffect _effect;
    [SerializeField, FormerlySerializedAs("movement")] private CarMovement _movement;

    [Header("켜지는 속도 (최저~최고속도 사이 비율)")]
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("startRatio")] private float _startRatio = 0.8f;
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("stopRatio")] private float _stopRatio = 0.7f;

    [Header("세기")]
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("minIntensity")] private float _minIntensity = 0.45f;
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("maxIntensity")] private float _maxIntensity = 1f;
    [SerializeField, FormerlySerializedAs("alwaysOnWhileBoosting")] private bool _alwaysOnWhileBoosting = true;

    private bool _playing;

    private void Reset() => _effect = GetComponent<BoostSpeedLinesEffect>();

    private void Awake()
    {
        if (_effect == null) _effect = GetComponent<BoostSpeedLinesEffect>();
    }

    private void Update()
    {
        CarMovement car = _movement != null ? _movement : CarMovement.instance;
        if (car == null || _effect == null) { SetPlaying(false); return; }

        float ratio = Mathf.InverseLerp(car.MinSpeed, car.TopSpeed, car.CurrentSpeed);
        bool boosting = _alwaysOnWhileBoosting && car.IsBoosting;
        bool want = boosting || ratio >= (_playing ? _stopRatio : _startRatio);

        if (want)
        {
            float t = boosting ? 1f : Mathf.InverseLerp(_stopRatio, 1f, ratio);
            _effect.SetIntensity(Mathf.Lerp(_minIntensity, _maxIntensity, t));
        }
        SetPlaying(want);
    }

    private void SetPlaying(bool on)
    {
        if (on == _playing) return;
        _playing = on;
        if (on) _effect.PlayBoost();
        else _effect.StopBoost();
    }

    private void OnDisable() => _playing = false;
}
