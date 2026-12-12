using KSM._00.Scripts;
using UnityEngine;

// 이자: 런이 끝날 때 달린 거리의 20%를 재화로 지급 (재화 획득량 노드 적용)
// ※ 원래는 PayBack 안에 Interest 클래스가 중첩돼 있었는데, 중첩 클래스는 컴포넌트로 붙일 수가 없어서
//    PayBack 자체가 이자 기능을 하도록 꺼냄 (내용은 그대로)
public class PayBack : MonoBehaviour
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
        CarStats stats = CarStats.Current;
        float gain = stats != null ? stats.CurrencyGain : 1f; // 재화 획득량 노드
        NodeManager.Instance.AddMoney(Mathf.RoundToInt(distance * _ratio * gain));
    }
}
