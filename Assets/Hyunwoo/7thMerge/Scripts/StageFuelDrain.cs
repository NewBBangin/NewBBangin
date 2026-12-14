using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class StageFuelDrain : MonoBehaviour
    {
        private const string BonusName = "스테이지 연료 소모";

        [Tooltip("스테이지를 하나 넘어갈 때마다 늘어나는 연료 소모량(%). 25 → 두 번째 스테이지 1.25배, 세 번째 1.5배 …")]
        [SerializeField, Min(0f), FormerlySerializedAs("percentPerStage")] private float _percentPerStage = 25f;

        [Tooltip("최대 몇 %까지 늘어날지. 0 = 제한 없음 (200 → 최대 3배)")]
        [SerializeField, Min(0f), FormerlySerializedAs("maxPercent")] private float _maxPercent = 200f;

        private ChunkManager _chunkManager;
        private StageDataSO _lastStage;
        private int _stagesPassed = -1;

        private CarStats _appliedStats;
        private float _appliedPercent = -1f;

        public int StagesPassed => _stagesPassed;

        public float CurrentPercent
        {
            get
            {
                float percent = Mathf.Max(0, _stagesPassed) * _percentPerStage;
                return _maxPercent > 0f ? Mathf.Min(percent, _maxPercent) : percent;
            }
        }

        private void Update()
        {
            if (_chunkManager == null) Subscribe();
            Apply();
        }

        private void OnDisable()
        {
            if (_chunkManager != null) _chunkManager.StageChanged -= OnStageChanged;
            _chunkManager = null;
            if (_appliedStats != null) _appliedStats.RemoveBonus(BonusName);
            _appliedStats = null;
            _appliedPercent = -1f;
        }

        private void Subscribe()
        {
            _chunkManager = ChunkManager.Instance;
            if (_chunkManager == null) return;

            _chunkManager.StageChanged += OnStageChanged;
            OnStageChanged(_chunkManager.CurrentStage);
        }

        private void OnStageChanged(StageDataSO stage)
        {
            if (stage == null || stage == _lastStage) return;

            _lastStage = stage;
            _stagesPassed++;
        }

        private void Apply()
        {
            CarStats stats = CarStats.Current;
            if (stats == null) return;

            float percent = CurrentPercent;
            if (stats == _appliedStats && Mathf.Approximately(percent, _appliedPercent)) return;

            if (percent > 0f) stats.SetBonus(BonusName, CarStat.FuelConsumption, percent: percent);
            else stats.RemoveBonus(BonusName);

            _appliedStats = stats;
            _appliedPercent = percent;
        }
    }
}
