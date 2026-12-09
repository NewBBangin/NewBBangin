using Unity.Cinemachine;
using UnityEngine;

// 속도에 따른 FOV, 좌우 이동 화면 기울기, 충돌 흔들림.
// 값은 CarTuning의 camera 항목에서 읽어옴 (Car 루트의 CarStats 인스펙터에서 조정)
public class CarCameraFX : MonoBehaviour
{
    [SerializeField] private CinemachineCamera vcam;
    [SerializeField] private CarMovement movement;
    [SerializeField] private CinemachineImpulseSource impulse;

    private CarTuning.CameraSettings Cam => movement.Stats.Tuning.camera;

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
        CarTuning.CameraSettings cam = Cam;

        LensSettings lens = vcam.Lens;
        lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, GetTargetFov(cam), 1f - Mathf.Exp(-cam.fovSmooth * dt));
        lens.Dutch = Mathf.Lerp(lens.Dutch, -movement.SideRatio * cam.dutchAngle, 1f - Mathf.Exp(-cam.dutchSmooth * dt));
        vcam.Lens = lens;
    }

    private float GetTargetFov(CarTuning.CameraSettings cam)
    {
        if (!cam.fovUseSpeedRange)
            return Mathf.Lerp(cam.baseFov, cam.maxFov, Mathf.Clamp01(movement.CurrentSpeed / Mathf.Max(0.01f, cam.fovSpeedRef)));

        //최저속도 = baseFov, 기본 최고속도(업그레이드 전) = maxFov
        //업그레이드·부스터로 더 빠르면 같은 비율로 더 넓어지다가 fovLimit에서 멈춤
        float refMax = movement.Stats.GetBase(CarStat.MaxSpeed);
        float range = Mathf.Max(0.01f, refMax - movement.MinSpeed);
        float t = Mathf.Max(0f, (movement.CurrentSpeed - movement.MinSpeed) / range);
        return Mathf.Min(Mathf.LerpUnclamped(cam.baseFov, cam.maxFov, t), Mathf.Max(cam.fovLimit, cam.maxFov));
    }

    private void Shake(float speedLoss)
    {
        if (impulse == null) return;
        CarTuning.CameraSettings cam = Cam;
        impulse.GenerateImpulse(Mathf.Min(cam.maxShake, speedLoss * cam.shakePerSpeedLoss));
    }
}
