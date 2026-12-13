using System;
using UnityEngine;

namespace Hyunwoo.Sound
{
    // ImpactSounds가 실행 중에 차 루트(Rigidbody가 있는 오브젝트)에 붙임. 차가 무엇에 부딪혔는지 알려줌
    // (CarCollision(CHO)은 감속만 하고 부딪힌 대상을 밖으로 안 알려줘서, 같은 오브젝트에서 충돌을 따로 받음)
    [DisallowMultipleComponent]
    public class CarCollisionRelay : MonoBehaviour
    {
        public event Action<Collision> Hit;

        private void OnCollisionEnter(Collision collision)
        {
            Hit?.Invoke(collision);
        }
    }
}
