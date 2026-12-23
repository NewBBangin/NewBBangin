using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;

namespace Hyunwoo.SpeedCamera
{
    // 고속에서 카메라가 바닥으로 깔리던 문제 보정 + 초고속(광속 부스터) 구도
    //
    // 원인: CinemachineFollow의 위치 댐핑은 "카메라 오프셋 기준 좌표"로 걸려서
    //       차가 앞으로 달리는 만큼 카메라가 오프셋의 수직 방향(아래+뒤)으로 처짐.
    //       처짐 ≈ 속도 × 댐핑이라 999km/h(≈306m/s)에선 높이 8m → 2m까지 내려가
    //       차는 점처럼 작아지고 화면 대부분이 빈 길바닥이 됨.
    //
    // 처리 (Follow가 위치를 정한 직후 Body 단계에서):
    //   1) 앞뒤·위아래 처짐을 sagMax까지만 허용 → 평소(최고속도 432km/h까지) 구도는 거의 그대로
    //   2) 가속하는 순간엔 잠깐 더 처지게 → 부스터 켤 때 카메라가 확 밀렸다가 따라붙는 느낌
    //   3) 초고속에선 카메라를 낮추고 차에 바짝 붙여서 옆 건물·바닥이 가까이서 훅훅 지나가게
    // 좌우(핸들 꺾을 때) 댐핑은 건드리지 않음. FOV는 CarCameraFX(CHO)가 그대로 담당.
    [AddComponentMenu("Cinemachine/Speed Camera Rig (Hyunwoo)")]
    public class SpeedCameraRig : CinemachineExtension
    {
        [Header("처짐 제한 (m)")]
        [Tooltip("이만큼까지는 원래 댐핑 그대로. 최고속도(120m/s)에서 원래 처짐이 약 3.3m")]
        [SerializeField] private float sagKnee = 3f;
        [Tooltip("평소 처짐 최대치. 999km/h에서도 이 이상 안 내려감")]
        [SerializeField] private float sagMax = 4f;

        [Header("가속 킥")]
        [Tooltip("가속하는 동안 추가로 허용하는 처짐 (m)")]
        [SerializeField] private float accelSag = 2f;
        [Tooltip("이 가속도(m/s²) 이상이면 accelSag 전부 (광속 부스터 램프 ≈ 186)")]
        [SerializeField] private float accelForFull = 150f;
        [Tooltip("가속이 끝난 뒤 원래 자리로 돌아오는 시간 (초)")]
        [SerializeField] private float accelRelease = 0.7f;

        [Header("초고속 구도 (광속 부스터)")]
        [Tooltip("이 속도(m/s)부터 시작 (HyperSpeedFX와 같은 구간)")]
        [SerializeField] private float hyperStartSpeed = 180f;
        [Tooltip("이 속도(m/s)에서 전부 적용")]
        [SerializeField] private float hyperFullSpeed = 290f;
        [Tooltip("아래로 내려가는 거리 (m)")]
        [SerializeField] private float hyperDrop = 1.2f;
        [Tooltip("차 쪽으로 당기는 거리 (m)")]
        [SerializeField] private float hyperCloser = 1.5f;
        [Tooltip("고개를 드는 각도 (도). 앞길을 더 멀리 봄")]
        [SerializeField] private float hyperPitchUp = 2f;
        [SerializeField] private float hyperRise = 0.5f;
        [SerializeField] private float hyperFall = 1f;

        private bool _started;
        private float _accelT;
        private float _hyperT;

        // 0~1, 확인용
        public float HyperAmount => _hyperT;
        public float AccelAmount => _accelT;

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Body) return;

            CarMovement car = CarMovement.instance;
            Transform target = vcam.Follow;
            CinemachineCamera cam = vcam as CinemachineCamera;
            CinemachineFollow follow = cam != null ? cam.GetCinemachineComponent(CinemachineCore.Stage.Body) as CinemachineFollow : null;
            if (car == null || target == null || follow == null) return;

            UpdateAmounts(car, deltaTime);

            // Follow가 댐핑 없이 있어야 할 자리 (이 씬은 WorldSpace 바인딩)
            Quaternion frame = follow.TrackerSettings.BindingMode == BindingMode.WorldSpace
                ? Quaternion.identity : target.rotation;
            Vector3 ideal = target.position + frame * follow.FollowOffset;
            Vector3 right = frame * Vector3.right;

            // 처짐 = 실제 - 원래 자리. 좌우 성분은 그대로 두고 앞뒤·위아래만 제한
            Vector3 sag = state.RawPosition - ideal;
            Vector3 sagSide = Vector3.Dot(sag, right) * right;
            Vector3 sagPlane = sag - sagSide;

            float extra = accelSag * _accelT;
            float len = sagPlane.magnitude;
            float limited = SoftLimit(len, sagKnee + extra, sagMax + extra);
            if (len > 0.0001f) sagPlane *= limited / len;

            Vector3 fwd = frame * Vector3.forward;
            Vector3 up = frame * Vector3.up;
            Vector3 hyper = (fwd * hyperCloser - up * hyperDrop) * _hyperT;

            state.RawPosition = ideal + sagSide + sagPlane + hyper;
            // 회전은 Raw에 넣으면 vcam transform에 저장돼 매 프레임 누적되므로 보정값으로만 줌
            if (_hyperT > 0f && hyperPitchUp != 0f)
                state.OrientationCorrection *= Quaternion.Euler(-hyperPitchUp * _hyperT, 0f, 0f);
        }

        private void UpdateAmounts(CarMovement car, float deltaTime)
        {
            float speed = car.CurrentSpeed;
            float hyperTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(hyperStartSpeed, hyperFullSpeed, speed));

            if (deltaTime < 0f || !_started) // 카메라가 막 켜짐/순간이동 → 바로 맞춤
            {
                _started = true;
                _accelT = 0f;
                _hyperT = hyperTarget;
                return;
            }
            if (deltaTime <= 0f) return; // 일시정지

            // 속도는 FixedUpdate에서 바뀌므로 프레임마다 재지 않고 물리 스텝 가속도를 그대로 씀
            float accel = Mathf.Max(0f, car.ForwardAccel);
            float accelTarget = accelForFull > 0f ? Mathf.Clamp01(accel / accelForFull) : 0f;
            // 오를 땐 빠르게(약 0.1초), 내려올 땐 accelRelease에 걸쳐 천천히
            float accelTime = accelTarget > _accelT ? 0.1f : Mathf.Max(accelRelease, 0.01f);
            _accelT = Mathf.Lerp(_accelT, accelTarget, 1f - Mathf.Exp(-4f * deltaTime / accelTime));

            float hyperTime = hyperTarget > _hyperT ? hyperRise : hyperFall;
            _hyperT = Mathf.Lerp(_hyperT, hyperTarget, 1f - Mathf.Exp(-4f * deltaTime / Mathf.Max(hyperTime, 0.01f)));
        }

        // knee까지는 그대로, 넘으면 max에 부드럽게 붙음 (꺾이는 지점 없이)
        private static float SoftLimit(float len, float knee, float max)
        {
            if (len <= knee) return len;
            float room = max - knee;
            if (room <= 0.0001f) return knee;
            return knee + room * (1f - Mathf.Exp(-(len - knee) / room));
        }
    }
}
