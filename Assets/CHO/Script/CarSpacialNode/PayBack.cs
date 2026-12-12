using KSM._00.Scripts;
using UnityEngine;

public class PayBack : MonoBehaviour
{
    public class Interest : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _ratio = 0.2f; // 거리의 몇 %를 줄지 (기획: 20%)

        private Transform _car;
        private GaugeSystem _gauge;
        private float _startZ;

        private void Start()
        {
            _car = CarMovement.instance != null ? CarMovement.instance.transform : null;
            _gauge = FindAnyObjectByType<GaugeSystem>();
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.InterestUnlocked;
            if (_car == null || _gauge == null || NodeManager.Instance == null || !bought) return; // 노드 안 샀으면 연결 안 함

            _startZ = _car.position.z; // 출발 위치 기억
            _gauge.GameOverEvent += Pay;  // 런 끝날 때 Pay 호출
        }

        private void OnDestroy()
        {
            if (_gauge != null) _gauge.GameOverEvent -= Pay;
        }

        private void Pay()
        {
            float distance = _car.position.z - _startZ; // 차는 앞(+Z)으로만 달림
            NodeManager.Instance.AddMoney(Mathf.RoundToInt(distance * _ratio));
        }
    }
}
