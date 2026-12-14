using Unity.Cinemachine;
using UnityEngine;

namespace Hyunwoo.HyperSpeedFX
{
    // 초고속일 때 시네머신 카메라를 아주 잘게 떨리게 함 (HyperSpeedFX.Intensity만큼) → 차가 속도를 겨우 버티는 느낌
    // CarCameraFX(CHO)가 정하는 vcam.Lens 값은 건드리지 않고, 시네머신이 최종 화면을 만들 때만 더해서
    // 효과가 꺼지면 원래 위치·각도로 그대로 돌아옴
    [AddComponentMenu("Cinemachine/Hyper Speed Lens (Hyunwoo)")]
    public class HyperSpeedLens : CinemachineExtension
    {
        [Tooltip("위치 떨림 (m)")]
        [SerializeField] private float shakePosition = 0.04f;
        [Tooltip("회전 떨림 (도)")]
        [SerializeField] private float shakeAngle = 0.25f;
        [Tooltip("떨림 빠르기")]
        [SerializeField] private float shakeFrequency = 18f;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize) return;
            float k = HyperSpeedFX.Intensity;
            if (k <= 0.001f) return;

            float t = Time.time * shakeFrequency;
            float nx = (Mathf.PerlinNoise(t, 0.13f) - 0.5f) * 2f;
            float ny = (Mathf.PerlinNoise(0.71f, t) - 0.5f) * 2f;
            float nz = (Mathf.PerlinNoise(t * 0.7f, 5.3f) - 0.5f) * 2f;
            Quaternion rot = state.GetFinalOrientation();
            state.PositionCorrection += rot * new Vector3(nx, ny, 0f) * (shakePosition * k);
            state.OrientationCorrection *= Quaternion.Euler(ny * shakeAngle * k, nx * shakeAngle * 0.5f * k, nz * shakeAngle * k);
        }
    }
}
