using UnityEngine;

// 차 루트(Rigidbody + Collider가 있는 오브젝트)에 붙여야 충돌 이벤트를 받음
// 감속값은 CarStats.CollisionSpeedLoss(업그레이드 포함), 쿨타임은 CarTuning의 collision 항목에서 읽어옴
public class CarCollision : MonoBehaviour
{
   [SerializeField] private CarMovement movement;

   [Tooltip("감속시킬 장애물 레이어")]
   [SerializeField] private LayerMask obstacleLayers = ~0;

   private float _lastHitTime = -999f;

   private void Awake()
   {
      if (movement == null) movement = GetComponentInChildren<CarMovement>();
   }

   private void OnCollisionEnter(Collision collision)
   {
      HitObstacle(collision);
   }

   private void HitObstacle(Collision collision)//충돌 감속
   {
      if (movement == null) return;

      // 차가 kinematic이라 충돌 이벤트는 움직이는(Rigidbody 있는) 물체에서만 옴
      if (collision.rigidbody == null) return;
      if (collision.transform.root == transform.root) return;
      if ((obstacleLayers.value & (1 << collision.gameObject.layer)) == 0) return;

      CarTuning.CollisionSettings settings = movement.Stats.Tuning.collision;
      if (Time.time - _lastHitTime < settings.hitCooldown) return;

      _lastHitTime = Time.time;
      //movement.DownSpeed(settings.speedLossPerHit);
      movement.DownSpeed(movement.Stats.CollisionSpeedLoss / 3);//감속량: VehicleStats(노드 업글 포함), 없으면 튜닝 에셋 speedLossPerHit
   }
}
