using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    [DefaultExecutionOrder(-50)]
    public class RoadSideLimit : MonoBehaviour
    {
        [Tooltip("비우면 지금 게임의 차(CarStats.Current)")]
        [SerializeField, FormerlySerializedAs("car")] private CarStats _car;

        [Tooltip("바닥 끝에서 차 몸통까지 남길 여유(m). 클수록 벽에서 일찍 멈춤")]
        [SerializeField, Min(0f), FormerlySerializedAs("edgeMargin")] private float _edgeMargin = 0.4f;

        private static readonly FieldInfo _tuningField =
            typeof(CarStats).GetField("tuning", BindingFlags.Instance | BindingFlags.NonPublic);

        private CarTuning _original;
        private CarTuning _limited;
        private Rigidbody _body;
        private float _bodyOffsetX;
        private float _bodyHalfWidth;
        private bool _ready;
        private ChunkManager _chunks;

        private void Start()
        {
            if (_car == null) _car = CarStats.Current;
            if (_car == null || _tuningField == null)
            {
                enabled = false;
                return;
            }

            _body = _car.GetComponentInParent<Rigidbody>();
            if (_body == null) _body = _car.GetComponentInChildren<Rigidbody>();
            if (_body == null)
            {
                enabled = false;
                return;
            }

            MeasureBody();

            _original = _tuningField.GetValue(_car) as CarTuning;
            _limited = Instantiate(_car.Tuning);
            _limited.name = _car.Tuning.name + " (RoadSideLimit)";
            _limited.side.useRoadLimit = false;
            _ready = true;
            Attach();
        }

        private void OnEnable()
        {
            if (_ready) Attach();
        }

        private void OnDisable()
        {
            if (_ready && _car != null) _tuningField.SetValue(_car, _original);
        }

        private void OnDestroy()
        {
            if (_limited != null) Destroy(_limited);
        }

        private void Attach()
        {
            if (_car != null) _tuningField.SetValue(_car, _limited);
        }

        private void MeasureBody()
        {
            Bounds bounds = default;
            bool found = false;

            foreach (Collider c in _body.GetComponents<Collider>())
                Encapsulate(c, ref bounds, ref found);

            if (!found)
                foreach (Collider c in _body.GetComponentsInChildren<Collider>())
                    Encapsulate(c, ref bounds, ref found);

            _bodyOffsetX = found ? bounds.center.x - _body.position.x : 0f;
            _bodyHalfWidth = found ? bounds.extents.x : 1.5f;
        }

        private static void Encapsulate(Collider c, ref Bounds bounds, ref bool found)
        {
            if (c == null || !c.enabled || c.isTrigger) return;
            if (!found) bounds = c.bounds;
            else bounds.Encapsulate(c.bounds);
            found = true;
        }

        private void FixedUpdate()
        {
            if (!_ready || _car == null) return;

            CarTuning.SideSettings side = _limited.side;
            if (_chunks == null) _chunks = FindAnyObjectByType<ChunkManager>();
            if (!TryGetFloor(_chunks, _body.position.z, out float minX, out float maxX))
                return;

            float halfWidth = (maxX - minX) * 0.5f - _bodyHalfWidth - _edgeMargin;
            side.useRoadLimit = halfWidth > 0f;
            side.roadCenterX = (minX + maxX) * 0.5f - _bodyOffsetX;
            side.roadHalfWidth = Mathf.Max(0f, halfWidth);
        }

        private static bool TryGetFloor(ChunkManager manager, float z, out float minX, out float maxX)
        {
            minX = maxX = 0f;
            if (manager == null || !manager.IsSetup) return false;

            IReadOnlyList<Chunk> chunks = manager.ActiveChunks;
            for (int i = 0; i < chunks.Count; i++)
            {
                Chunk chunk = chunks[i];
                if (chunk == null || !chunk.isActiveAndEnabled) continue;

                Bounds floor = chunk.WorldBounds;
                if (z < floor.min.z || z > floor.max.z) continue;

                minX = floor.min.x;
                maxX = floor.max.x;
                return true;
            }
            return false;
        }
    }
}
