using UnityEngine;

namespace KSM._00.Scripts
{
    public class VehicleStats : MonoBehaviour
    {
        // 차 관련 기본값은 자동차 튜닝 에셋(CarTuning_Default)에서 쓰던 값과 맞춤
        [Header("기본 능력치")]
        [SerializeField] private float baseSpeed = 74.9f;
        [SerializeField] private float baseMaxHP = 100f;
        [SerializeField] private float baseMaxEnginAmount = 250f;
        [SerializeField] private float basefortune = 1f;

        [Header("주행")]
        [SerializeField] private float baseAcceleration = 21f;
        [SerializeField] private float baseCollisionSpeedLoss = 8f;

        [Header("재화")]
        [SerializeField] private float baseCurrencyGain = 1f;
        [SerializeField] private float baseComboCurrencyMultiplier = 1f;

        [Header("부스터")]
        [SerializeField] private float baseBoostGain = 10f;//게이지 초당 상승량
        [SerializeField] private float baseBoostSpeed = 120f;
        [SerializeField] private float baseBoostDuration = 3f;//초

        [Header("연료")]
        [SerializeField] private float baseFuelCapacity = 100f;
        [SerializeField] private float baseFuelRecovery = 1f;
        [SerializeField] private float baseFuelConsumption = 1f;

        [Header("특수 능력")]
        [SerializeField] private float baseTntDamage = 1f;
        [SerializeField] private float baseSawSize = 1f;
        [SerializeField] private float baseMinigunFireRate = 1f;

        // 씬이 바뀌어도 하나만 살아있음 (차의 CarStats가 여기서 업그레이드 값을 읽어감)
        public static VehicleStats Instance { get; private set; }

        public float MaxSpeed { get; private set; }
        public float MaxHP { get; private set; }
        public float MaxEnginAmount { get; private set; }
        public float MaxFortune { get; private set; }
        public float Acceleration { get; private set; }
        public float CollisionSpeedLoss { get; private set; }
        public float CurrencyGain { get; private set; }
        public float ComboCurrencyMultiplier { get; private set; }
        public float BoostGain { get; private set; }
        public float BoostSpeed { get; private set; }
        public float BoostDuration { get; private set; }
        public float FuelCapacity { get; private set; }
        public float FuelRecovery { get; private set; }
        public float FuelConsumption { get; private set; }
        public float TntDamage { get; private set; }
        public float SawSize { get; private set; }
        public float MinigunFireRate { get; private set; }

        public bool SpeedBranchUnlocked => IsSkillUnlocked(UpgradeTarget.SpeedBranch);
        public bool SpecialBranchUnlocked => IsSkillUnlocked(UpgradeTarget.SpecialBranch);
        public bool CurrencyBranchUnlocked => IsSkillUnlocked(UpgradeTarget.CurrencyBranch);
        public bool BoosterBranchUnlocked => IsSkillUnlocked(UpgradeTarget.BoosterBranch);
        public bool FuelBranchUnlocked => IsSkillUnlocked(UpgradeTarget.FuelBranch);

        public bool Rampage20Unlocked => IsSkillUnlocked(UpgradeTarget.Rampage20);
        public bool SlingshotUnlocked => IsSkillUnlocked(UpgradeTarget.Slingshot);
        public bool TntUnlocked => IsSkillUnlocked(UpgradeTarget.Tnt);
        public bool SawUnlocked => IsSkillUnlocked(UpgradeTarget.SawOpen);
        public bool MinigunUnlocked => IsSkillUnlocked(UpgradeTarget.Minigun);
        public bool JackpotUnlocked => IsSkillUnlocked(UpgradeTarget.Jackpot);
        public bool InterestUnlocked => IsSkillUnlocked(UpgradeTarget.Interest);
        public bool StrangeBoosterUnlocked => IsSkillUnlocked(UpgradeTarget.StrangeBooster);
        public bool OverchargeUnlocked => IsSkillUnlocked(UpgradeTarget.Overcharge);
        public bool PickpocketUnlocked => IsSkillUnlocked(UpgradeTarget.Pickpocket);
        public bool FullTankUnlocked => IsSkillUnlocked(UpgradeTarget.FullTank);
        public bool LastSpurtUnlocked => IsSkillUnlocked(UpgradeTarget.LastSpurt);
        

        private void Awake()
        {
            // 스킬트리 씬에 다시 들어오면 새로 생긴 쪽은 지우고, 원래 있던 것을 계속 씀
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            RefreshStats();
        }

        private void Start()
        {
            if (Instance != this) return;

            if (NodeManager.Instance == null)
            {
                Debug.LogError("VehicleStats가 사용할 NodeManager가 없습니다.", this);
                return;
            }

            NodeManager.Instance.OnChanged += RefreshStats;
            RefreshStats();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;

            if (NodeManager.Instance != null)
            {
                NodeManager.Instance.OnChanged -= RefreshStats;
            }
        }

        public void RefreshStats()
        {
            MaxSpeed = GetStat(UpgradeTarget.MaxSpeed, baseSpeed);
            MaxHP = GetStat(UpgradeTarget.MaxHp, baseMaxHP);
            MaxEnginAmount = GetStat(UpgradeTarget.EnginAmount, baseMaxEnginAmount);
            MaxFortune = GetStat(UpgradeTarget.Fortune, basefortune);
            Acceleration = GetStat(UpgradeTarget.Acceleration, baseAcceleration);
            CollisionSpeedLoss = GetStat(UpgradeTarget.CollisionSpeedLoss, baseCollisionSpeedLoss);

            CurrencyGain = GetStat(UpgradeTarget.CurrencyGain, baseCurrencyGain);
            ComboCurrencyMultiplier = GetStat(UpgradeTarget.ComboCurrencyMultiplier, baseComboCurrencyMultiplier);

            BoostGain = GetStat(UpgradeTarget.BoostGain, baseBoostGain);
            BoostSpeed = GetStat(UpgradeTarget.BoostSpeed, baseBoostSpeed);
            BoostDuration = GetStat(UpgradeTarget.BoostDuration, baseBoostDuration);

            FuelCapacity = GetStat(UpgradeTarget.FuelCapacity, baseFuelCapacity);
            FuelRecovery = GetStat(UpgradeTarget.FuelRecovery, baseFuelRecovery);
            FuelConsumption = GetStat(UpgradeTarget.FuelConsumption, baseFuelConsumption);

            TntDamage = GetStat(UpgradeTarget.TntDamage, baseTntDamage);
            SawSize = GetStat(UpgradeTarget.SawSize, baseSawSize);
            MinigunFireRate = GetStat(UpgradeTarget.MinigunFireRate, baseMinigunFireRate);

            if (NodeManager.Instance != null)
            {
                Debug.Log($"최종 능력치 — 최고 속도 {MaxSpeed}, 최대 체력 {MaxHP}, 최대 엔진 {MaxEnginAmount}, 행운 {MaxFortune}", this);
            }
        }

        public float GetStat(UpgradeTarget target, float baseValue)
        {
           
            if (NodeManager.Instance == null)
            {
                return baseValue;
            }
            return NodeManager.Instance.CalculateStat(target, baseValue);
        }

        public bool IsSkillUnlocked(UpgradeTarget target)
        {
            
            return NodeManager.Instance != null && NodeManager.Instance.IsUpgradeUnlocked(target);
        }
    }
}
