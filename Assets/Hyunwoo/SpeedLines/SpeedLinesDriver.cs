using BoostSpeedLines;
using UnityEngine;

// GGW 속도선(BoostSpeedLinesEffect)을 차 속도에 맞춰 켜고 끈다.
// 최고속도 근처이거나 부스터 중이면 화면 가장자리 속도선이 나오고, 느려지면 서서히 사라짐.
[RequireComponent(typeof(BoostSpeedLinesEffect))]
public class SpeedLinesDriver : MonoBehaviour
{
    [SerializeField] private BoostSpeedLinesEffect effect;
    [SerializeField] private CarMovement movement; // 비워두면 CarMovement.instance 사용

    [Header("켜지는 속도 (최저~최고속도 사이 비율)")]
    [Range(0f, 1f)] [SerializeField] private float startRatio = 0.8f;
    [Range(0f, 1f)] [SerializeField] private float stopRatio = 0.7f; // 깜빡임 방지용 여유

    [Header("세기")]
    [Range(0f, 1f)] [SerializeField] private float minIntensity = 0.45f;
    [Range(0f, 1f)] [SerializeField] private float maxIntensity = 1f;
    [SerializeField] private bool alwaysOnWhileBoosting = true;

    private bool playing;

    private void Reset() => effect = GetComponent<BoostSpeedLinesEffect>();

    private void Awake()
    {
        if (effect == null) effect = GetComponent<BoostSpeedLinesEffect>();
    }

    private void Update()
    {
        CarMovement car = movement != null ? movement : CarMovement.instance;
        if (car == null || effect == null) { SetPlaying(false); return; }

        float ratio = Mathf.InverseLerp(car.MinSpeed, car.TopSpeed, car.CurrentSpeed);
        bool boosting = alwaysOnWhileBoosting && car.IsBoosting;
        bool want = boosting || ratio >= (playing ? stopRatio : startRatio);

        if (want)
        {
            float t = boosting ? 1f : Mathf.InverseLerp(stopRatio, 1f, ratio);
            effect.SetIntensity(Mathf.Lerp(minIntensity, maxIntensity, t));
        }
        SetPlaying(want);
    }

    private void SetPlaying(bool on)
    {
        if (on == playing) return;
        playing = on;
        if (on) effect.PlayBoost();
        else effect.StopBoost();
    }

    private void OnDisable() => playing = false;
}
