using UnityEngine;

namespace Hyunwoo.MinigunTurret
{
    public class MinigunBarrelSpin : MonoBehaviour
    {
        [Tooltip("최고 회전 속도 (도/초). 음수는 반대 방향입니다.")]
        public float degreesPerSecond = 900f;

        [Tooltip("최고 속도까지 걸리는 시간 (초)")]
        [Min(0f)] public float spinUpTime = 0.35f;

        private float _speed;

        private void OnEnable()
        {
            _speed = 0f;
        }

        private void Update()
        {
            _speed = spinUpTime > 0f
                ? Mathf.MoveTowards(_speed, degreesPerSecond, Mathf.Abs(degreesPerSecond) / spinUpTime * Time.deltaTime)
                : degreesPerSecond;

            transform.Rotate(0f, 0f, _speed * Time.deltaTime, Space.Self);
        }
    }
}
