using KSM._00.Scripts;
using UnityEngine;

namespace CHO.Script.CarSpacialNode
{
    // 슬링샷: S로 감속하다가 W를 누르면, 감속한 양의 50%만큼 한 번에 튀어나감
    public class Slingshot : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float _ratio = 0.5f; // 감속한 양의 몇 %로 튀어나갈지 (기획: 50%)
        [SerializeField] private float _window = 0.3f;               // S를 떼고 이 시간 안에 W를 눌러야 발사

        private CarMovement _car;
        private bool _braking;          // 지금 당기는 중인지
        private float _speedBeforeBrake;// S 누르기 시작했을 때 속도
        private float _lastBrakeTime;   // 마지막으로 S를 누르고 있던 시간

        private void Start()
        {
            _car = CarMovement.instance;
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.SlingshotUnlocked;
            if (_car == null || !bought) enabled = false; // 노드 안 샀으면 끔(모든 스킬에 다 들어가는거)
        }

        private void Update()
        {
            float y = _car.InputY;

            if (y < -0.1f) // S: 당기는 중
            {
                if (!_braking)
                {
                    _braking = true;
                    _speedBeforeBrake = _car.CurrentSpeed;
                }
                _lastBrakeTime = Time.time;
                return;
            }

            if (!_braking) return;

            if (y > 0.1f) // 감속하다가 W → 발사
            {
                float lost = _speedBeforeBrake - _car.CurrentSpeed;
                if (lost > 0f) _car.currentSpeed += lost * _ratio;
                _braking = false;
            }
            else if (Time.time - _lastBrakeTime > _window) // S 떼고 W를 안 누르면 취소
            {
                _braking = false;
            }
        }
    }
}