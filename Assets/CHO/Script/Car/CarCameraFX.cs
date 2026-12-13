using Unity.Cinemachine;
using UnityEngine;

public class CarCameraFX : MonoBehaviour
{
    [SerializeField] private CinemachineCamera vcam;
    [SerializeField] private CarMovement movement;
    [SerializeField] private CinemachineImpulseSource impulse;

    [Header("FOV")]
    [SerializeField] private float baseFov = 56f;
    [SerializeField] private float maxFov = 72f;//최저속도일 때 baseFov, 최고속도일 때 maxFov
    [SerializeField] private float fovSmooth = 4f;//좁아질 때 반응 속도

    [Header("FOV 속도감 (0이면 끔)")]
    [Tooltip("넓어질 때 반응 속도. fovSmooth보다 크면 확 넓어지고 천천히 돌아옴")]
    [SerializeField] private float widenSmooth = 8f;
    [Tooltip("가속하는 동안 추가로 넓어지는 화각(도)")]
    [SerializeField] private float accelKick = 5f;
    [Tooltip("이 가속도(속도/초) 이상이면 accelKick 전부 적용")]
    [SerializeField] private float accelForFullKick = 40f;
    [Tooltip("부스터 중 추가로 넓어지는 화각(도)")]
    [SerializeField] private float boostKick = 10f;
    [Tooltip("화각 최대 한계. 너무 넓으면 화면 가장자리가 휨")]
    [SerializeField] private float fovLimit = 115f;

    private float lastSpeed = -1f; // -1 = 아직 안 잼 (시작 순간 튀는 거 방지)
    private float smoothedAccel;

    [Header("Dutch")]
    [SerializeField] private float dutchAngle = 1.5f;
    [SerializeField] private float dutchSmooth = 6f;

    [Header("Shake")]
    [SerializeField] private float shakePerSpeedLoss = 0.1f;
    [SerializeField] private float maxShake = 1.5f;

    private void Awake()
    {
        if (movement == null) movement = GetComponentInChildren<CarMovement>();
        if (impulse == null) impulse = GetComponent<CinemachineImpulseSource>();
    }

    private void OnEnable()
    {
        if (movement != null) movement.OnImpact += Shake;
    }

    private void OnDisable()
    {
        if (movement != null) movement.OnImpact -= Shake;
    }

    private void LateUpdate()
    {
        if (vcam == null || movement == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return; // 설정창 열어서 멈췄을 때

        float speed = movement.CurrentSpeed;
        float speedT = Mathf.InverseLerp(movement.MinSpeed, movement.TopSpeed, speed);

        // 가속도: 속도가 얼마나 빨리 오르는지 (줄어드는 건 무시), 튀지 않게 부드럽게
        if (lastSpeed < 0f) lastSpeed = speed;
        float accel = Mathf.Max(0f, (speed - lastSpeed) / dt);
        lastSpeed = speed;
        smoothedAccel = Mathf.Lerp(smoothedAccel, accel, 1f - Mathf.Exp(-8f * dt));
        float accelT = accelForFullKick > 0f ? Mathf.Clamp01(smoothedAccel / accelForFullKick) : 0f;

        float targetFov = Mathf.Lerp(baseFov, maxFov, speedT)
                        + accelKick * accelT
                        + (movement.IsBoosting ? boostKick : 0f);
        targetFov = Mathf.Min(targetFov, fovLimit);

        LensSettings lens = vcam.Lens;
        float smooth = targetFov > lens.FieldOfView ? widenSmooth : fovSmooth; // 넓어질 땐 빠르게, 좁아질 땐 천천히
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, targetFov, 1f - Mathf.Exp(-smooth * dt));
        lens.Dutch = Mathf.Lerp(lens.Dutch, -movement.SideRatio * dutchAngle, 1f - Mathf.Exp(-dutchSmooth * dt));
        vcam.Lens = lens;
    }

    private void Shake(float speedLoss)
    {
        if (impulse == null) return;
        impulse.GenerateImpulse(Mathf.Min(maxShake, speedLoss * shakePerSpeedLoss));
    }
}