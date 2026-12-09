using System;
using UnityEngine;

// 차에 관련된 값을 전부 모아둔 튜닝 에셋.
// - 에셋이라서 플레이 중에 값을 바꿔도 플레이를 멈춘 뒤에 그대로 남음 (조작감 맞출 때 편함)
// - Car 루트의 CarStats 인스펙터에서 이 값들이 같이 보임 → 차 하나만 클릭하면 다 조정 가능
// - [업글] 이라고 적힌 값 = 업그레이드 보너스가 더해지는 "기본값" (CarStats.SetBonus 참고)
//
// ※ 코드에서 이 에셋의 값을 직접 바꾸면 안 됨 (에셋 파일이 영구히 바뀜).
//    업그레이드·버프는 CarStats.SetBonus / SetTimedBonus 를 사용할 것.
[CreateAssetMenu(menuName = "CHO/Car Tuning", fileName = "CarTuning")]
public class CarTuning : ScriptableObject
{
    [Tooltip("앞뒤 속도 (W/S)")]
    public MovementSettings movement = new MovementSettings();

    [Tooltip("좌우 이동 (A/D)")]
    public SideSettings side = new SideSettings();

    [Tooltip("장애물 충돌")]
    public CollisionSettings collision = new CollisionSettings();

    [Tooltip("차체 기울기 연출 (CarVisualTween)")]
    public VisualSettings visual = new VisualSettings();

    [Tooltip("카메라 연출 (CarCameraFX)")]
    public CameraSettings camera = new CameraSettings();

    [Serializable]
    public class MovementSettings
    {
        [Header("속도")]
        [Tooltip("[업글] 최고속도. W를 꾹 누르면 이 속도까지 올라감")]
        public float maxSpeed = 74.9f;

        [Tooltip("업그레이드를 아무리 해도 이 속도는 못 넘음")]
        public float maxSpeedCap = 120f;

        [Tooltip("최저속도. S를 꾹 눌러도 이 아래로는 안 내려감")]
        public float minSpeed = 30f;

        [Tooltip("W/S를 안 누를 때 머무는 속도 위치. 0 = 최저속도, 1 = 최고속도, 0.5 = 중간")]
        [Range(0f, 1f)] public float cruiseRatio = 0.5f;

        [Header("가속 / 감속 (1초에 바뀌는 속도)")]
        [Tooltip("[업글] 가속력. W를 누를 때, 순항속도까지 올라갈 때 사용")]
        public float acceleration = 21f;

        [Tooltip("S를 누를 때 감속")]
        public float brake = 40f;

        [Tooltip("W를 뗐을 때 순항속도로 천천히 내려오는 감속")]
        public float coastDecel = 3f;

        [Tooltip("최고속도보다 빨라졌을 때(부스터 등) 최고속도로 돌아오는 감속")]
        public float deceleration = 30f;
    }

    [Serializable]
    public class SideSettings
    {
        [Header("좌우 이동")]
        [Tooltip("[업글] 좌우 최고속도 (핸들링)")]
        public float sideSpeed = 14.6f;

        [Tooltip("누르기 시작해서 좌우 최고속도까지 걸리는 시간(초)")]
        public float pressTime = 0.3f;

        [Tooltip("반대 방향으로 꺾을 때 걸리는 시간(초)")]
        public float turnTime = 0.34f;

        [Tooltip("손을 뗐을 때 좌우 이동이 멈추기까지 걸리는 시간(초)")]
        public float releaseTime = 0.45f;

        [Tooltip("이 값보다 작은 입력은 무시 (패드 스틱 쏠림 방지). W/S에도 같이 적용")]
        [Range(0f, 0.5f)] public float inputDeadZone = 0.1f;

        [Header("도로 밖으로 못 나가게")]
        public bool useRoadLimit = false;
        public float roadCenterX = 0f;
        public float roadHalfWidth = 8f;
    }

    [Serializable]
    public class CollisionSettings
    {
        [Tooltip("[업글] 충돌 저항. 0 = 감속 그대로, 0.5 = 절반만 감속, 1 = 감속 없음")]
        [Range(0f, 1f)] public float impactResist = 0f;

        [Tooltip("장애물 하나에 부딪힐 때 줄어드는 속도")]
        public float speedLossPerHit = 8f;

        [Tooltip("연속 충돌 무시 시간(초). 파편 여러 개가 한 번에 닿을 때 중복 감속 방지")]
        public float hitCooldown = 0.1f;
    }

    [Serializable]
    public class VisualSettings
    {
        [Header("기울기 최대 각도")]
        [Tooltip("좌우로 기울어지는 각도")]
        public float maxRoll = 8f;

        [Tooltip("꺾는 방향으로 차 머리가 돌아가는 각도")]
        public float maxYaw = 16f;

        [Tooltip("가속/감속할 때 앞뒤로 끄덕이는 각도")]
        public float maxPitch = 2.5f;

        [Header("스프링 (출렁임)")]
        [Tooltip("키 입력을 얼마나 먼저 반영할지. 클수록 누르자마자 기울어짐")]
        [Range(0f, 1f)] public float leadAmount = 0.35f;

        [Tooltip("스프링 속도. 클수록 빨리 따라옴")]
        public float frequency = 1.6f;

        [Tooltip("클수록 덜 출렁임")]
        [Range(0.1f, 1f)] public float damping = 0.8f;

        [Tooltip("반대로 꺾을 때 원래 방향으로 한 번 더 쏠리는 힘")]
        public float counterKick = 40f;

        [Tooltip("충돌할 때 앞으로 꾸벅하는 힘")]
        public float impactPitchKick = 40f;
    }

    [Serializable]
    public class CameraSettings
    {
        [Header("FOV (빨라질수록 화면이 넓어짐)")]
        [Tooltip("최저속도일 때 화각")]
        public float baseFov = 65f;

        [Tooltip("기본 최고속도(업그레이드 전)일 때 화각")]
        public float maxFov = 105f;

        [Tooltip("업그레이드·부스터로 더 빨라지면 화각이 계속 넓어지는데, 이 값 이상은 안 넓어짐")]
        public float fovLimit = 125.4f;

        [Tooltip("켜면 최저속도~최고속도 구간에 맞춰 화각이 변함. 끄면 예전 방식(속도 0 ~ fovSpeedRef)")]
        public bool fovUseSpeedRange = true;

        [Tooltip("fovUseSpeedRange를 껐을 때만 사용")]
        public float fovSpeedRef = 50f;

        [Tooltip("화각이 바뀌는 부드러움. 클수록 빨리 바뀜")]
        public float fovSmooth = 6f;

        [Header("화면 기울기 (Dutch)")]
        [Tooltip("좌우로 움직일 때 화면이 기울어지는 각도")]
        public float dutchAngle = 1.5f;
        public float dutchSmooth = 6f;

        [Header("충돌 흔들림")]
        [Tooltip("줄어든 속도 1당 흔들림 세기")]
        public float shakePerSpeedLoss = 0.1f;
        public float maxShake = 1.5f;
    }
}
