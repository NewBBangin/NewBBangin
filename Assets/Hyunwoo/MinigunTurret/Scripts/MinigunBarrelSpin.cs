using UnityEngine;

namespace Hyunwoo.MinigunTurret
{
    /// <summary>
    /// 미니건 총열 묶음을 자기 Z축(총구 방향)으로 회전시킵니다.
    /// 켜질 때마다 0에서 시작해 spinUpTime 동안 최고 속도까지 올라갑니다.
    /// </summary>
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
