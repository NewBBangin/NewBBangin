using System;
using UnityEngine;

// 업그레이드로 바뀌는 차 값 목록.
// 새 값을 추가하려면: ① 여기 맨 아래에 추가 (중간에 끼워 넣으면 인스펙터에 저장된 값이 밀림)
//                    ② CarStats.GetBase / Limit 에 한 줄씩 추가
public enum CarStat
{
    MaxSpeed,      // 최고속도
    Acceleration,  // 가속력
    SideSpeed,     // 좌우 최고속도 (핸들링)
    ImpactResist,  // 충돌 저항 (0~1)

    // 아래 이름은 KSM 노드(UpgradeTarget)와 같은 이름으로 맞춤
    BoostGain,                // 부스터 게이지 상승량 (초당)
    BoostSpeed,               // 부스터 속도
    BoostDuration,            // 부스터 지속시간 (초)
    FuelCapacity,             // 최대 연료
    FuelConsumption,          // 연료 소비량 (초당)
    FuelRecovery,             // 연료 회복 배율 (1 = 그대로)
    CurrencyGain,             // 재화 획득 배율 (1 = 그대로)
    ComboCurrencyMultiplier,  // 콤보 재화 배수 (1 = 그대로)
    CollisionSpeedLoss,       // 충돌 한 번에 줄어드는 속도

    // 특수 능력 (KSM 노드 TNT·SAW·MG 계열)
    TntDamage,                // TNT 피해량 (폭발 힘에 배율로 적용)
    SawSize,                  // 톱날 크기 배율 (1 = 그대로)
    MinigunFireRate,          // 미니건 발사속도 배율 (1 = 그대로)
}

// 값 하나에 붙는 보너스 한 개.
// 최종값 = (기본값 + add 합계) × (1 + percent 합계 / 100)
[Serializable]
public class CarStatBonus
{
    [Tooltip("어떤 값을 바꿀지")]
    public CarStat stat;

    [Tooltip("더하기. 예) 5 → +5")]
    public float add;

    [Tooltip("퍼센트. 예) 20 → +20%, -10 → -10%")]
    public float percent;

    [Tooltip("이 보너스를 준 곳의 이름 (나중에 이 이름으로 지움)")]
    public string source;

    // 0 이하 = 계속 유지, 0보다 크면 그 시각(Time.time)에 사라짐
    [NonSerialized] public float expireAt;

    public bool IsExpired(float now) => expireAt > 0f && now >= expireAt;
}
