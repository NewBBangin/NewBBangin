using System;
using System.Collections.Generic;
using KSM._00.Scripts;
using UnityEngine;

// 차의 "업그레이드 되는 값"을 한 곳에서 관리하는 곳. Car 루트에 붙임.
// (속도·가속·핸들링·충돌 + 부스터·연료·재화 + TNT·톱날·미니건. 목록은 CarStat 참고)
//
//   최종값 = (업그레이드 값 + 더하기 합계) × (1 + 퍼센트 합계 / 100)  → 그 다음 범위 제한
//   - 업그레이드 값: 씬에 KSM의 VehicleStats가 있으면 그 값(노드 업그레이드 포함),
//                    없으면 CarTuning 에셋의 [업글] 기본값
//   - 보너스: SetBonus / SetTimedBonus 로 넣음 (20폭주 같은 일시적인 버프용. 튜닝 에셋은 절대 안 건드림)
//
// 사용 예)
//   CarStats.Current.SetBonus("엔진강화", CarStat.MaxSpeed, add: 5f);               // 최고속도 +5 (계속 유지)
//   CarStats.Current.SetBonus("엔진강화", CarStat.MaxSpeed, add: 10f);              // 같은 이름이면 덮어씀 → +10
//   CarStats.Current.SetBonus("터보", CarStat.Acceleration, percent: 20f);          // 가속력 +20%
//   CarStats.Current.SetTimedBonus("부스터", CarStat.MaxSpeed, 3f, percent: 30f);   // 3초 동안 최고속도 +30%
//   CarStats.Current.RemoveBonus("엔진강화");                                        // 그 이름의 보너스 전부 제거
//   float speed = CarStats.Current.MaxSpeed;                                          // 최종값 읽기
[DisallowMultipleComponent]
public class CarStats : MonoBehaviour
{
    // 튜닝 에셋을 안 넣었을 때 Resources 폴더에서 찾는 이름 (다른 씬의 차도 같은 값을 쓰게)
    public const string DefaultTuningName = "CarTuning_Default";

    [Tooltip("차의 모든 값이 들어있는 튜닝 에셋. 비워두면 Resources의 CarTuning_Default를 사용")]
    [SerializeField] private CarTuning tuning;

    [Tooltip("인스펙터에서 직접 넣어보는 보너스 (업그레이드 테스트용).\n플레이 중에 넣으면 멈출 때 사라지고, 플레이 전에 넣으면 프리팹에 저장되니 주의")]
    [SerializeField] private List<CarStatBonus> testBonuses = new List<CarStatBonus>();

    private readonly List<CarStatBonus> bonuses = new List<CarStatBonus>();
    private CarTuning fallbackTuning;

    // 보너스가 추가/변경/삭제될 때 (UI 갱신 등에 사용)
    public event Action OnStatsChanged;

    // 지금 게임에 있는 차의 CarStats
    public static CarStats Current => CarMovement.instance != null ? CarMovement.instance.Stats : null;

    public CarTuning Tuning
    {
        get
        {
            if (tuning != null) return tuning;
            if (fallbackTuning == null)
            {
                fallbackTuning = Resources.Load<CarTuning>(DefaultTuningName);
                if (fallbackTuning == null)
                {
                    fallbackTuning = ScriptableObject.CreateInstance<CarTuning>();
                    Debug.LogWarning($"CarStats: '{DefaultTuningName}' 튜닝 에셋을 못 찾아서 코드 기본값을 사용합니다.", this);
                }
            }
            return fallbackTuning;
        }
    }

    // 업그레이드(노드) 최종값을 계산해 주는 KSM의 VehicleStats (씬이 바뀌어도 하나만 살아있음).
    // 아직 없으면(스킬트리에 한 번도 안 가봤으면) null → 튜닝 에셋 값 사용
    public VehicleStats Vehicle => Application.isPlaying ? VehicleStats.Instance : null;//VehicleStats 값은 플레이 중에만 계산됨

    // ── 최종값 (업그레이드 포함) ─────────────────────────
    public float MaxSpeed => Get(CarStat.MaxSpeed);
    public float Acceleration => Get(CarStat.Acceleration);
    public float SideSpeed => Get(CarStat.SideSpeed);
    public float ImpactResist => Get(CarStat.ImpactResist);

    public float BoostGain => Get(CarStat.BoostGain);
    public float BoostSpeed => Get(CarStat.BoostSpeed);
    public float BoostDuration => Get(CarStat.BoostDuration);

    public float FuelCapacity => Get(CarStat.FuelCapacity);
    public float FuelConsumption => Get(CarStat.FuelConsumption);
    public float FuelRecovery => Get(CarStat.FuelRecovery);

    public float CurrencyGain => Get(CarStat.CurrencyGain);
    public float ComboCurrencyMultiplier => Get(CarStat.ComboCurrencyMultiplier);

    public float CollisionSpeedLoss => Get(CarStat.CollisionSpeedLoss);

    public float TntDamage => Get(CarStat.TntDamage);
    public float SawSize => Get(CarStat.SawSize);
    public float MinigunFireRate => Get(CarStat.MinigunFireRate);

    public IReadOnlyList<CarStatBonus> Bonuses => bonuses;

    // 기본값(튜닝 에셋) 대비 몇 배인지. 업그레이드·보너스가 없으면 1.
    // 씬/프리팹에 이미 들어있는 수치(게이지 최대치, 폭발 힘, 발사 간격 등)에 곱해서 쓰는 곳에서 사용
    public float GetMultiplier(CarStat stat)
    {
        float baseValue = GetBase(stat);
        return baseValue > 0f ? Get(stat) / baseValue : 1f;
    }

    public float Get(CarStat stat)
    {
        float add = 0f;
        float percent = 0f;
        float now = Time.time;
        Sum(bonuses, stat, now, ref add, ref percent);
        Sum(testBonuses, stat, now, ref add, ref percent);

        float upgraded = GetUpgraded(stat);
        // 최고속도 상한(maxSpeedCap)은 노드 업그레이드까지만 막음 → 20폭주 같은 버프는 상한 위로 더해짐
        if (stat == CarStat.MaxSpeed) upgraded = Mathf.Min(upgraded, Tuning.movement.maxSpeedCap);

        float value = (upgraded + add) * Mathf.Max(0f, 1f + percent / 100f);
        return Limit(stat, value);
    }

    // 노드 업그레이드까지 들어간 값: VehicleStats가 있으면 그 값, 없으면 튜닝 에셋 기본값
    public float GetUpgraded(CarStat stat)
    {
        VehicleStats v = Vehicle;
        if (v == null) return GetBase(stat);

        switch (stat)
        {
            case CarStat.MaxSpeed: return v.MaxSpeed;
            case CarStat.Acceleration: return v.Acceleration;
            case CarStat.CollisionSpeedLoss: return v.CollisionSpeedLoss;
            case CarStat.BoostGain: return v.BoostGain;
            case CarStat.BoostSpeed: return v.BoostSpeed;
            case CarStat.BoostDuration: return v.BoostDuration;
            case CarStat.FuelCapacity: return v.FuelCapacity;
            case CarStat.FuelConsumption: return v.FuelConsumption;
            case CarStat.FuelRecovery: return v.FuelRecovery;
            case CarStat.CurrencyGain: return v.CurrencyGain;
            case CarStat.ComboCurrencyMultiplier: return v.ComboCurrencyMultiplier;
            // 특수 능력은 VehicleStats의 기본값(전부 1)이 아니라 튜닝 에셋 기본값에 노드를 적용
            // (TNT1 노드가 "+25"라서 기본값이 1이면 26배가 돼버림)
            case CarStat.TntDamage: return v.GetStat(UpgradeTarget.TntDamage, GetBase(stat));
            case CarStat.SawSize: return v.GetStat(UpgradeTarget.SawSize, GetBase(stat));
            case CarStat.MinigunFireRate: return v.GetStat(UpgradeTarget.MinigunFireRate, GetBase(stat));
            default: return GetBase(stat);//SideSpeed, ImpactResist는 업글 노드가 없어서 튜닝 에셋 값 그대로
        }
    }

    // 업그레이드 전 기본값 (튜닝 에셋 값)
    public float GetBase(CarStat stat)
    {
        CarTuning t = Tuning;
        switch (stat)
        {
            case CarStat.MaxSpeed: return t.movement.maxSpeed;
            case CarStat.Acceleration: return t.movement.acceleration;
            case CarStat.SideSpeed: return t.side.sideSpeed;
            case CarStat.ImpactResist: return t.collision.impactResist;
            case CarStat.BoostGain: return t.booster.gaugeGain;
            case CarStat.BoostSpeed: return t.booster.boostSpeed;
            case CarStat.BoostDuration: return t.booster.duration;
            case CarStat.FuelCapacity: return t.fuel.capacity;
            case CarStat.FuelConsumption: return t.fuel.consumption;
            case CarStat.FuelRecovery: return t.fuel.recovery;
            case CarStat.CurrencyGain: return t.currency.gain;
            case CarStat.ComboCurrencyMultiplier: return t.currency.comboMultiplier;
            case CarStat.CollisionSpeedLoss: return t.collision.speedLossPerHit;
            case CarStat.TntDamage: return t.special.tntDamage;
            case CarStat.SawSize: return t.special.sawSize;
            case CarStat.MinigunFireRate: return t.special.minigunFireRate;
            default: return 0f;
        }
    }

    private float Limit(CarStat stat, float value)
    {
        CarTuning t = Tuning;
        switch (stat)
        {
            case CarStat.MaxSpeed: return Mathf.Max(t.movement.minSpeed, value);//상한은 Get에서 업그레이드 값에만 적용
            case CarStat.Acceleration: return Mathf.Max(0.01f, value);
            case CarStat.SideSpeed: return Mathf.Max(0f, value);
            case CarStat.ImpactResist: return Mathf.Clamp01(value);
            case CarStat.FuelCapacity: return Mathf.Max(1f, value);
            default: return Mathf.Max(0f, value);//부스터·연료·재화 값은 음수가 되지 않게
        }
    }

    // ── 보너스 넣기 / 빼기 ─────────────────────────────
    // 이 차가 있는 동안 계속 유지되는 보너스 (씬이 바뀌어 차가 새로 생기면 사라짐). 같은 source + stat 이 있으면 덮어씀
    // ※ 노드 업그레이드는 여기 말고 VehicleStats에서 자동으로 들어옴
    public void SetBonus(string source, CarStat stat, float add = 0f, float percent = 0f)
    {
        SetBonusInternal(source, stat, add, percent, 0f);
    }

    // duration초 동안만 유지되는 보너스 (부스터, 아이템 등). 다시 부르면 시간이 새로 시작됨
    public void SetTimedBonus(string source, CarStat stat, float duration, float add = 0f, float percent = 0f)
    {
        if (duration <= 0f)
        {
            RemoveBonus(source, stat);
            return;
        }
        SetBonusInternal(source, stat, add, percent, Time.time + duration);
    }

    public void RemoveBonus(string source)
    {
        if (bonuses.RemoveAll(b => b.source == source) > 0) OnStatsChanged?.Invoke();
    }

    public void RemoveBonus(string source, CarStat stat)
    {
        if (bonuses.RemoveAll(b => b.source == source && b.stat == stat) > 0) OnStatsChanged?.Invoke();
    }

    public bool HasBonus(string source)
    {
        float now = Time.time;
        return bonuses.Exists(b => b.source == source && !b.IsExpired(now));
    }

    public void ClearBonuses()
    {
        if (bonuses.Count == 0) return;
        bonuses.Clear();
        OnStatsChanged?.Invoke();
    }

    private void SetBonusInternal(string source, CarStat stat, float add, float percent, float expireAt)
    {
        CarStatBonus bonus = bonuses.Find(b => b.source == source && b.stat == stat);
        if (bonus == null)
        {
            bonus = new CarStatBonus { source = source, stat = stat };
            bonuses.Add(bonus);
        }
        bonus.add = add;
        bonus.percent = percent;
        bonus.expireAt = expireAt;
        OnStatsChanged?.Invoke();
    }

    private static void Sum(List<CarStatBonus> list, CarStat stat, float now, ref float add, ref float percent)
    {
        for (int i = 0; i < list.Count; i++)
        {
            CarStatBonus b = list[i];
            if (b == null || b.stat != stat || b.IsExpired(now)) continue;
            add += b.add;
            percent += b.percent;
        }
    }

    private void Update()
    {
        if (bonuses.Count == 0) return;

        // 시간이 끝난 보너스 정리
        float now = Time.time;
        if (bonuses.RemoveAll(b => b.IsExpired(now)) > 0) OnStatsChanged?.Invoke();
    }

    private void OnValidate()
    {
        if (Application.isPlaying) OnStatsChanged?.Invoke();
    }

    // 차 부품(CarMovement 등)이 자기 차의 CarStats를 찾을 때 사용. 없으면 차 루트에 자동으로 붙임
    public static CarStats For(Component from)
    {
        CarStats stats = from.GetComponentInParent<CarStats>(true);
        if (stats == null)
        {
            stats = from.transform.root.gameObject.AddComponent<CarStats>();
            Debug.LogWarning("CarStats없음, 알아서 붙힘");
        }
        return stats;
    }
}
