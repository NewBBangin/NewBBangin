using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.StageObstacles
{
    [DisallowMultipleComponent]
    public class ObstacleSpacing : MonoBehaviour
    {
        [Tooltip("장애물 가장자리끼리 최소 이만큼(m) 떨어지게 함 (XZ 평면)")]
        [SerializeField, Min(0f), FormerlySerializedAs("minGap")] private float _minGap = 7f;
        [Tooltip("앞뒤(Z) 방향 간격은 이 배율만큼 더 넓게 봄: 같은 줄에 연달아 놓여 직진만으로 줄줄이 맞는 것 방지")]
        [SerializeField, Min(1f), FormerlySerializedAs("forwardStretch")] private float _forwardStretch = 2f;
        [SerializeField, Min(1), FormerlySerializedAs("tries")] private int _tries = 14;
        [Tooltip("플레이어 앞 이 거리(m) 안으로는 옮기지 않음")]
        [SerializeField, Min(0f), FormerlySerializedAs("playerClearance")] private float _playerClearance = 30f;
        [Tooltip("도로 가장자리에서 띄울 거리(m)")]
        [SerializeField, Min(0f), FormerlySerializedAs("edgePadding")] private float _edgePadding = 1.6f;

        private static readonly List<ObstacleSpacing> _active = new();

        private float _radius;
        private bool _settled;

        private void OnEnable()  => _active.Add(this);
        private void OnDisable() => _active.Remove(this);

        private void Start()
        {
            _radius = FootprintRadius();
            Chunk chunk = GetComponentInParent<Chunk>();
            if (chunk == null) { _settled = true; return; }

            if (IsFree(transform.position)) { _settled = true; return; }

            Bounds road = chunk.WorldBounds;
            float pad = _edgePadding + _radius;
            float minX = road.min.x + pad, maxX = road.max.x - pad;
            float minZ = road.min.z + pad, maxZ = road.max.z - pad;

            Transform player = ChunkManager.Instance != null ? ChunkManager.Instance.PlayerTransform : null;
            if (player != null) minZ = Mathf.Max(minZ, player.position.z + _playerClearance);

            if (minX <= maxX && minZ <= maxZ)
            {
                for (int i = 0; i < _tries; i++)
                {
                    Vector3 p = new Vector3(Random.Range(minX, maxX), transform.position.y, Random.Range(minZ, maxZ));
                    if (!IsFree(p)) continue;

                    Move(p);
                    _settled = true;
                    return;
                }
            }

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
            foreach (ObstacleSpacing other in _active)
            {
                if (other == this || !other._settled) continue;

                Vector3 d = other.transform.position - p;
                d.z /= _forwardStretch;
                float need = _radius + other._radius + _minGap;
                if (d.x * d.x + d.z * d.z < need * need) return false;
            }
            return true;
        }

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
