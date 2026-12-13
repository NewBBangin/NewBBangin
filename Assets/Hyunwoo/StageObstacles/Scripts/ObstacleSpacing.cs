using System.Collections.Generic;
using UnityEngine;

namespace Hyunwoo.StageObstacles
{
    /// <summary>
    /// 장애물 프리팹 루트에 붙는다 (StageObstacleBuilder가 추가). ObstacleSpawner(sungwook)가 청크 위 랜덤 위치에 장애물을
    /// 떨어뜨리면, 스폰 직후 한 번 주변 장애물과의 간격을 검사해서 너무 붙어 있으면 같은 청크 안의 빈 자리로 옮긴다.
    /// 빈 자리를 못 찾으면 그 장애물은 지운다(뭉친 곳만 솎아냄). 장애물끼리 떨어져 있어야 그냥 직진으로는 못 맞히고
    /// 일부러 핸들을 꺾어 부딪히러 가게 된다. 청크 밖(테스트 씬 등)에 놓인 장애물은 아무것도 하지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ObstacleSpacing : MonoBehaviour
    {
        [Tooltip("장애물 가장자리끼리 최소 이만큼(m) 떨어지게 함 (XZ 평면)")]
        [SerializeField, Min(0f)] private float minGap = 7f;
        [Tooltip("앞뒤(Z) 방향 간격은 이 배율만큼 더 넓게 봄: 같은 줄에 연달아 놓여 직진만으로 줄줄이 맞는 것 방지")]
        [SerializeField, Min(1f)] private float forwardStretch = 2f;
        [SerializeField, Min(1)] private int tries = 14;
        [Tooltip("플레이어 앞 이 거리(m) 안으로는 옮기지 않음")]
        [SerializeField, Min(0f)] private float playerClearance = 30f;
        [Tooltip("도로 가장자리에서 띄울 거리(m)")]
        [SerializeField, Min(0f)] private float edgePadding = 1.6f;

        private static readonly List<ObstacleSpacing> Active = new();

        private float radius;
        private bool settled;

        private void OnEnable()  => Active.Add(this);
        private void OnDisable() => Active.Remove(this);

        private void Start()
        {
            radius = FootprintRadius();
            Chunk chunk = GetComponentInParent<Chunk>();
            if (chunk == null) { settled = true; return; }

            if (IsFree(transform.position)) { settled = true; return; }

            Bounds road = chunk.WorldBounds;
            float pad = edgePadding + radius;
            float minX = road.min.x + pad, maxX = road.max.x - pad;
            float minZ = road.min.z + pad, maxZ = road.max.z - pad;

            Transform player = ChunkManager.Instance != null ? ChunkManager.Instance.PlayerTransform : null;
            if (player != null) minZ = Mathf.Max(minZ, player.position.z + playerClearance);

            if (minX <= maxX && minZ <= maxZ)
            {
                for (int i = 0; i < tries; i++)
                {
                    Vector3 p = new Vector3(Random.Range(minX, maxX), transform.position.y, Random.Range(minZ, maxZ));
                    if (!IsFree(p)) continue;

                    Move(p);
                    settled = true;
                    return;
                }
            }

            // 자리가 없으면 뭉친 장애물을 하나 솎아낸다
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Move(Vector3 p)
        {
            if (TryGetComponent(out Rigidbody rb))
            {
                rb.position = p;
                rb.linearVelocity = Vector3.zero;
            }
            transform.position = p;
        }

        private bool IsFree(Vector3 p)
        {
            foreach (ObstacleSpacing other in Active)
            {
                if (other == this || !other.settled) continue;

                Vector3 d = other.transform.position - p;
                d.z /= forwardStretch;
                float need = radius + other.radius + minGap;
                if (d.x * d.x + d.z * d.z < need * need) return false;
            }
            return true;
        }

        // XZ 평면에서의 대략적인 반지름 (콜라이더 기준)
        private float FootprintRadius()
        {
            float r = 1f;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                Vector3 e = c.bounds.extents;
                r = Mathf.Max(r, Mathf.Max(e.x, e.z));
            }
            return r;
        }
    }
}
