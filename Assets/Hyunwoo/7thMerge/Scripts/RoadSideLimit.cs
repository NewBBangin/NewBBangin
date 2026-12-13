using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 차가 양옆 벽(건물·선반·승강장 ...)을 뚫고 나가지 않게 좌우 이동 범위를 막음
    //  - CarMovement(CHO)에 원래 있는 "도로 밖으로 못 나가게"(useRoadLimit) 기능을 이 씬에서만 켬
    //    (벽에 닿으면 좌우 속도가 0이 돼서 반대로 꺾을 때 바로 빠져나옴)
    //  - 튜닝 에셋(CarTuning_Default)은 다른 씬의 차도 같이 쓰므로 직접 고치지 않음.
    //    플레이할 때 복사본을 만들어 이 씬의 차에만 끼움 (이 컴포넌트를 끄면 원래 에셋으로 돌아감)
    //  - 도로 폭은 지금 차가 달리는 청크의 바닥(Chunk.WorldBounds)에서 읽음 → 스테이지마다 폭이 달라도 맞춰짐
    //  - 차 몸통 폭·중심은 차 루트 콜라이더에서 읽음 (차 피벗이 몸통 중심과 2m쯤 옆으로 어긋나 있음)
    [DefaultExecutionOrder(-50)] // CarMovement.FixedUpdate보다 먼저 범위를 갱신
    public class RoadSideLimit : MonoBehaviour
    {
        [Tooltip("비우면 지금 게임의 차(CarStats.Current)")]
        [SerializeField] private CarStats car;

        [Tooltip("바닥 끝에서 차 몸통까지 남길 여유(m). 클수록 벽에서 일찍 멈춤")]
        [SerializeField, Min(0f)] private float edgeMargin = 0.4f;

        private static readonly FieldInfo TuningField =
            typeof(CarStats).GetField("tuning", BindingFlags.Instance | BindingFlags.NonPublic);

        private CarTuning _original;   // CarStats에 원래 들어있던 값 (null이면 Resources 기본 에셋 사용)
        private CarTuning _limited;    // 이 씬 전용 복사본 (useRoadLimit 켬)
        private Rigidbody _body;
        private float _bodyOffsetX;    // 몸통 중심 X - 리지드바디 X
        private float _bodyHalfWidth;
        private bool _ready;
        private ChunkManager _chunks; // ChunkManager.Instance는 없으면 새로 만들어 버려서 직접 찾아 둠

        private void Start()
        {
            if (car == null) car = CarStats.Current;
            if (car == null || TuningField == null)
            {
                Debug.LogWarning("RoadSideLimit: 차(CarStats)나 튜닝 필드를 못 찾아서 좌우 이동 제한을 쓰지 않습니다.", this);
                enabled = false;
                return;
            }

            _body = car.GetComponentInParent<Rigidbody>();
            if (_body == null) _body = car.GetComponentInChildren<Rigidbody>();
            if (_body == null)
            {
                Debug.LogWarning("RoadSideLimit: 차의 Rigidbody가 없어서 좌우 이동 제한을 쓰지 않습니다.", this);
                enabled = false;
                return;
            }

            MeasureBody();

            _original = TuningField.GetValue(car) as CarTuning;
            _limited = Instantiate(car.Tuning);
            _limited.name = car.Tuning.name + " (RoadSideLimit)";
            _limited.side.useRoadLimit = false; // 바닥을 찾기 전까지는 막지 않음
            _ready = true;
            Attach();
        }

        private void OnEnable()
        {
            if (_ready) Attach();
        }

        private void OnDisable()
        {
            if (_ready && car != null) TuningField.SetValue(car, _original);
        }

        private void OnDestroy()
        {
            if (_limited != null) Destroy(_limited);
        }

        private void Attach()
        {
            if (car != null) TuningField.SetValue(car, _limited);
        }

        // 차 몸통 = 리지드바디에 붙은 (트리거가 아닌) 콜라이더. 없으면 자식의 트리거 아닌 콜라이더 전부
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
            if (!_ready || car == null) return;

            CarTuning.SideSettings side = _limited.side;
            if (_chunks == null) _chunks = FindAnyObjectByType<ChunkManager>();
            if (!TryGetFloor(_chunks, _body.position.z, out float minX, out float maxX))
                return; // 청크가 아직 없거나 사이에 걸치면 지난 값 유지

            float halfWidth = (maxX - minX) * 0.5f - _bodyHalfWidth - edgeMargin;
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
