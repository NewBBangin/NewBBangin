using KSM._00.Scripts;
using UnityEngine;

public class OverCharg : MonoBehaviour
{
    [SerializeField, Min(1)] private int _charges = 2; // 모아둘 수 있는 칸 수 (기획: 200% = 2칸)

    private void Start()
    {
        bool bought = VehicleStats.Instance != null && VehicleStats.Instance.OverchargeUnlocked;
        if (!bought) return; // 노드 안 샀으면 아무것도 안 함

        Boosterr booster = FindAnyObjectByType<Boosterr>();
        if (booster != null) booster.MaxCharges = _charges;
    }
}
