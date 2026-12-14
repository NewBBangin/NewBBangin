using System;
using UnityEngine;

namespace Hyunwoo.Sound
{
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
