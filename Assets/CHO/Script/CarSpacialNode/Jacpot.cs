using UnityEngine;
using KSM._00.Scripts;

namespace CHO.Script.CarSpacialNode
{
    // 잭팟: 콤보가 7의 배수(7, 14, 21...)가 될 때마다 재화 지급
    public class Jacpot : MonoBehaviour
    {
        [SerializeField] private int _everyCombo = 7; // 이 콤보의 배수마다
        [SerializeField] private int _reward = 10;    // 한 번에 줄 재화 (기획서에 수치 없음)

        private int _lastCombo; // 지난 프레임의 콤보

        private void Start()
        {
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.JackpotUnlocked;
            if (NodeManager.Instance == null || !bought) enabled = false; // 노드 안 샀으면 끔
        }

        private void Update()
        {
            if (ComboSystem.Instance == null) return;
            int combo = ComboSystem.Instance.ComboCount;

            if (combo > _lastCombo)
            {
                // 지난 프레임부터 지금까지 지나간 7의 배수 개수
                int count = combo / _everyCombo - _lastCombo / _everyCombo;
                if (count > 0) NodeManager.Instance.AddMoney(Mathf.RoundToInt(_reward * count * CurrencyUpgrade()));
            }

            _lastCombo = combo; // 콤보가 끊기면 0으로 같이 내려감
        }

        // 재화 노드: 재화 획득량 × 콤보 재화 배수 (잭팟은 콤보로 버는 재화라서 둘 다 적용)
        private static float CurrencyUpgrade()
        {
            CarStats stats = CarStats.Current;
            return stats != null ? stats.CurrencyGain * stats.ComboCurrencyMultiplier : 1f;
        }
    }
}

