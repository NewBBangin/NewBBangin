using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class RunReward : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("gauge")] private GaugeSystem _gauge;

        [Tooltip("1m 달릴 때마다 받는 재화")]
        [SerializeField, Min(0f), FormerlySerializedAs("coinPerMeter")] private float _coinPerMeter = 1f;

        [Tooltip("오브젝트 하나 부술 때마다 받는 재화")]
        [SerializeField, Min(0f), FormerlySerializedAs("coinPerDestroyed")] private float _coinPerDestroyed = 10f;

        private Transform _car;
        private float _startZ;
        private int _destroyed;
        private bool _paid;

        private void Start()
        {
            if (_gauge == null) _gauge = FindAnyObjectByType<GaugeSystem>();
            _car = CarMovement.instance != null ? CarMovement.instance.transform : null;
            if (_gauge == null || _car == null)
            {
                enabled = false;
                return;
            }

            _startZ = _car.position.z;
            _gauge.GameOverEvent += Pay;
            ComboSystem.ObjectHit += CountDestroyed;
        }

        private void OnDestroy()
        {
            if (_gauge != null) _gauge.GameOverEvent -= Pay;
            ComboSystem.ObjectHit -= CountDestroyed;
        }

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

            float distance = Mathf.Max(0f, _car.position.z - _startZ);
            float reward = distance * _coinPerMeter * gain + _destroyed * _coinPerDestroyed * gain * combo;
            NodeManager.Instance.AddMoney(Mathf.RoundToInt(reward));
        }
    }
}
