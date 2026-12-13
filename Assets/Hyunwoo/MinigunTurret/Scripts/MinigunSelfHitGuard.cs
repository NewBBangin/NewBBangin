using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.MinigunTurret
{
    /// <summary>
    /// 미니건 총알이 자기 차에 부딪히지 않게 합니다. Minigun과 같은 GameObject(MiniGun)에 붙입니다.
    /// 노드를 다 찍으면 차 속도(200 이상)가 총알 속도(64)보다 빨라져서 차가 자기 총알을 계속 들이받았고,
    /// CarCollision이 그걸 충돌로 쳐서 감속 + 소매치기(StillFaul) 연료 회복이 초당 6~7번씩 일어나 연료 게이지가 줄지 않았습니다.
    /// Minigun.cs / Bullet.cs(Insik)는 고치지 않고, 새로 켜진 총알마다 차 콜라이더와의 충돌을 꺼 줍니다.
    /// (Physics.IgnoreCollision은 오브젝트를 껐다 켜면 풀려서, 총알이 풀에서 다시 나올 때마다 새로 걸어야 함)
    /// </summary>
    [DisallowMultipleComponent]
    public class MinigunSelfHitGuard : MonoBehaviour
    {
        private Collider[] _carColliders;
        private readonly HashSet<Bullet> _guarded = new HashSet<Bullet>(); // 켜진 뒤 이미 충돌을 꺼 둔 총알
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

        // Minigun은 Update에서 총알을 켜므로, 다음 물리 계산 전인 LateUpdate에서 처리
        private void LateUpdate()
        {
            // 꺼진(풀로 돌아간) 총알은 목록에서 빼 둠 → 다시 켜지면 또 걸어 줌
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
                    // 꺼져 있는 콜라이더에는 걸 수 없음 (에러가 남)
                    if (carCollider != null && carCollider.enabled && carCollider.gameObject.activeInHierarchy)
                        Physics.IgnoreCollision(bulletCollider, carCollider);
                }
            }
        }
    }
}
