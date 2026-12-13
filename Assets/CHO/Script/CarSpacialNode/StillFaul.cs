using KSM._00.Scripts;
using UnityEngine;

namespace CHO.Script.CarSpacialNode
{
    // 소매치기: 장애물에 부딪힐 때마다 연료(게이지) 회복
    public class StillFaul : MonoBehaviour
    {
        [SerializeField, Min(0)] private int faulValue = 2; // 한 번 부딪힐 때 회복량 (게이지는 초당 4씩 줄어듦)

        private float _realFaulValue = 0.2f;
        
        private CarMovement _car;
        private GaugeSystem _gauge;

        private void Start()
        {
            _car = CarMovement.instance;
            _gauge = FindAnyObjectByType<GaugeSystem>(); // 시작할 때 한 번만 찾기
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.PickpocketUnlocked;
            if (_car == null || _gauge == null || !bought) { enabled = false; return; } // 노드 안 샀으면 끔

            _car.OnImpact += FaulUp; // 충돌할 때마다 FaulUp 호출
        }

        private void OnDestroy()
        {
            if (_car != null) _car.OnImpact -= FaulUp;
        }

        private void FaulUp(float lostSpeed)
        {
            _gauge.GaugeRecover(_realFaulValue);
        }
    }
}