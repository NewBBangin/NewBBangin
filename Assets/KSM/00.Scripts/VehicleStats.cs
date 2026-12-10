using UnityEngine;

namespace KSM._00.Scripts
{
    public class VehicleStats : MonoBehaviour
    {
        [Header("기본 능력치")]
        [SerializeField] private float baseSpeed = 20f;
        [SerializeField] private float baseMaxHP = 100f;
        [SerializeField] private float baseMaxEnginAmount = 250f;
        [SerializeField] private float basefortune = 1f;

        public float MaxSpeed { get; private set; }
        public float MaxHP { get; private set; }
        public float MaxFortune { get; private set; }
        public float MaxEnginAmount { get; private set; }

        private void Start()
        {
           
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
          
            if (NodeManager.Instance != null)
            {
                NodeManager.Instance.OnChanged -= RefreshStats;
            }
        }

        public void RefreshStats()
        {
            if (NodeManager.Instance == null)
            {
                return;
            }

            MaxSpeed = GetStat(UpgradeTarget.MaxSpeed, baseSpeed);
            MaxHP = GetStat(UpgradeTarget.MaxHp, baseMaxHP);
            MaxFortune = GetStat(UpgradeTarget.Fortune, basefortune);
            MaxEnginAmount = GetStat(UpgradeTarget.EnginAmount, baseMaxEnginAmount);

            Debug.Log($"최종 능력치 — 최고 속도: {MaxSpeed}, 최대 체력: {MaxHP}, 최대 엔진{MaxEnginAmount}, 최대행운{MaxFortune}", this);
        }

        public float GetStat(UpgradeTarget target, float baseValue)
        {
            NodeManager manager = NodeManager.Instance;
            if (manager == null)
            {
                return baseValue;
            }
            return manager.CalculateStat(target, baseValue);
        }

        public bool IsSkillUnlocked(UpgradeTarget target)
        {
            NodeManager manager = NodeManager.Instance;
            if (manager == null)
            {
                return false;
            }
            return manager.IsUpgradeUnlocked(target);
        }
    }
}
