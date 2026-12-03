using UnityEngine;

// 차 루트(Rigidbody + Collider가 있는 오브젝트)에 붙여야 충돌 이벤트를 받음
public class CarCollision : MonoBehaviour
{
   [SerializeField] private CarMovement movement;

   [Header("Impact")]
   [SerializeField] private LayerMask obstacleLayers = ~0;
   [SerializeField] private float speedLossPerHit = 8f;//감속값
   [SerializeField] private float hitCooldown = 0.1f; // 파편 여러 개가 한 번에 닿을 때 중복 감속 방지

   private float _lastHitTime = -999f;

   private void Awake()
   {
      if (movement == null) movement = GetComponentInChildren<CarMovement>();
   }

   private void OnCollisionEnter(Collision collision)
   {
      Debug.Log('l');
      HitObstacle(collision);
   }

   private void HitObstacle(Collision collision)//충돌 감속
   {
      if (movement == null) return;

      // 차가 kinematic이라 충돌 이벤트는 움직이는(Rigidbody 있는) 물체에서만 옴
      if (collision.rigidbody == null) return;
      if (collision.transform.root == transform.root) return;
      if ((obstacleLayers.value & (1 << collision.gameObject.layer)) == 0) return;
      if (Time.time - _lastHitTime < hitCooldown) return;

      _lastHitTime = Time.time;
      movement.DownSpeed(speedLossPerHit);
   }
}
