using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 기본 주행 보상: 런이 끝날 때(GaugeSystem.GameOverEvent) 달린 거리와 부순 오브젝트 수만큼 재화를 줌
    //  거리 보상 = 거리(m) × coinPerMeter × 재화 획득량(G 노드)
    //  파괴 보상 = 부순 수 × coinPerDestroyed × 재화 획득량 × 콤보 재화 배수(C 노드)
    // 이자(PayBack: 거리의 20%)·잭팟은 노드를 사야 붙는 추가 보상. 이게 없으면 그 노드를 사기 전엔 돈을 벌 방법이 없음
    // GaugeEmptyPanel이 GameOverEvent를 보낸 뒤에 획득액을 계산하므로 정산표 "획득 재화"에 같이 들어감
    public class RunReward : MonoBehaviour
    {
        [SerializeField] private GaugeSystem gauge;

        [Tooltip("1m 달릴 때마다 받는 재화")]
        [SerializeField, Min(0f)] private float coinPerMeter = 1f;

        [Tooltip("오브젝트 하나 부술 때마다 받는 재화")]
        [SerializeField, Min(0f)] private float coinPerDestroyed = 10f;

        private Transform _car;
        private float _startZ;
        private int _destroyed;
        private bool _paid;

        private void Start()
        {
            if (gauge == null) gauge = FindAnyObjectByType<GaugeSystem>();
            _car = CarMovement.instance != null ? CarMovement.instance.transform : null;
            if (gauge == null || _car == null)
            {
                Debug.LogWarning("RunReward: GaugeSystem이나 차를 못 찾아서 기본 주행 보상을 주지 않습니다.", this);
                enabled = false;
                return;
            }

            _startZ = _car.position.z;
            gauge.GameOverEvent += Pay;
            ComboSystem.ObjectHit += CountDestroyed;
        }

        private void OnDestroy()
        {
            if (gauge != null) gauge.GameOverEvent -= Pay;
            ComboSystem.ObjectHit -= CountDestroyed;
        }

        // ComboSystem은 오브젝트 하나당 한 번만 ObjectHit을 보냄
        private void CountDestroyed(GameObject target)
        {
            if (!_paid) _destroyed++;
        }

        private void Pay()
        {
            if (_paid || _car == null || NodeManager.Instance == null) return;
            _paid = true;

            CarStats stats = CarStats.Current;
            float gain = stats != null ? stats.CurrencyGain : 1f;
            float combo = stats != null ? stats.ComboCurrencyMultiplier : 1f;

            float distance = Mathf.Max(0f, _car.position.z - _startZ); // 차는 +Z로만 달림
            float reward = distance * coinPerMeter * gain + _destroyed * coinPerDestroyed * gain * combo;
            NodeManager.Instance.AddMoney(Mathf.RoundToInt(reward));
        }
    }
}
