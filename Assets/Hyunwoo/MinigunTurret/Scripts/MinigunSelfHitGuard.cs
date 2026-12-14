using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.MinigunTurret
{
    [DisallowMultipleComponent]
    public class MinigunSelfHitGuard : MonoBehaviour
    {
        private Collider[] _carColliders;
        private readonly HashSet<Bullet> _guarded = new HashSet<Bullet>();
        private readonly List<Bullet> _released = new List<Bullet>();

        private void Awake()
        {
            CarStats car = GetComponentInParent<CarStats>(true);
            Transform carRoot = car != null ? car.transform : transform.root;
            _carColliders = carRoot.GetComponentsInChildren<Collider>(true);
        }

        private void OnDisable()
        {
            _guarded.Clear();
        }

        private void LateUpdate()
        {
            _released.Clear();
            foreach (Bullet bullet in _guarded)
            {
                if (bullet == null || !bullet.gameObject.activeInHierarchy) _released.Add(bullet);
            }
            foreach (Bullet bullet in _released) _guarded.Remove(bullet);

            foreach (Bullet bullet in FindObjectsByType<Bullet>(FindObjectsSortMode.None))
            {
                if (_guarded.Add(bullet)) IgnoreCar(bullet);
            }
        }

        private void IgnoreCar(Bullet bullet)
        {
            foreach (Collider bulletCollider in bullet.GetComponentsInChildren<Collider>())
            {
                foreach (Collider carCollider in _carColliders)
                {
                    if (carCollider != null && carCollider.enabled && carCollider.gameObject.activeInHierarchy)
                        Physics.IgnoreCollision(bulletCollider, carCollider);
                }
            }
        }
    }
}
