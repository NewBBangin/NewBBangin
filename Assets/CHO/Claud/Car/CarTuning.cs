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

    [Tooltip("부스터 (Shift, Boosterr)")]
    public BoosterSettings booster = new BoosterSettings();

    [Tooltip("연료 게이지 (GaugeSystem이 씬에 있는 게이지 수치에 '이 값 대비 업그레이드 배율'을 곱해서 씀)")]
    public FuelSettings fuel = new FuelSettings();

    [Tooltip("재화 (잭팟·이자 노드가 지급량에 곱해서 씀)")]
    public CurrencySettings currency = new CurrencySettings();

    [Tooltip("특수 능력 (TNT·톱날·미니건). 각 기능이 '이 값 대비 업그레이드 배율'을 곱해서 씀")]
    public SpecialSettings special = new SpecialSettings();

    [Serializable]
    public class MovementSettings
    {
        [Header("속도")]
        [Tooltip("[업글] 최고속도. W를 꾹 누르면 이 속도까지 올라감")]
        public float maxSpeed = 74.9f;

        [Tooltip("노드 업그레이드를 아무리 해도 이 속도는 못 넘음 (20폭주 같은 버프는 이 위로 더해짐)")]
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
    public class BoosterSettings
    {
        [Tooltip("[업글] 부스터 속도")]
        public float boostSpeed = 120f;

        [Tooltip("[업글] 부스터가 켜져 있는 시간(초). 올라가는 시간 포함")]
        public float duration = 3f;

        [Tooltip("[업글] 부스터 게이지 상승량 (초당). 게이지가 꽉 차야 쓸 수 있음")]
        public float gaugeGain = 10f;

        [Tooltip("부스터 속도까지 올라가는 시간(초)")]
        public float rampTime = 1f;
    }

    [Serializable]
    public class FuelSettings
    {
        [Tooltip("[업글] 최대 연료")]
        public float capacity = 100f;

        [Tooltip("[업글] 연료 소비량 (초당)")]
        public float consumption = 1f;

        [Tooltip("[업글] 연료 회복 배율. 1 = 그대로, 1.2 = 20% 더 회복")]
        public float recovery = 1f;
    }

    [Serializable]
    public class CurrencySettings
    {
        [Tooltip("[업글] 재화 획득 배율. 1 = 그대로, 1.1 = 10% 더 획득")]
        public float gain = 1f;

        [Tooltip("[업글] 콤보 재화 배수. 1 = 그대로")]
        public float comboMultiplier = 1f;
    }

    [Serializable]
    public class SpecialSettings
    {
        [Tooltip("[업글] TNT 피해량 기본값. 노드로 오른 비율만큼 폭발 힘이 커짐 (100 → 200 이면 폭발 힘 2배)")]
        public float tntDamage = 100f;

        [Tooltip("[업글] 톱날 크기 배율. 1 = 그대로, 1.2 = 20% 크게")]
        public float sawSize = 1f;

        [Tooltip("[업글] 미니건 발사속도 배율. 1 = 그대로, 2 = 두 배 빠르게")]
        public float minigunFireRate = 1f;
    }
}
