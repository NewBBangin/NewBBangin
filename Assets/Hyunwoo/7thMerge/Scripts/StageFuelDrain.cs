using sungwook;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 스테이지를 넘어갈수록 연료(게이지)가 더 빨리 줄어들게 함
    //  첫 스테이지 = 그대로, 다음 스테이지로 넘어갈 때마다 연료 소모량 +percentPerStage%
    //  (City → Western → Market → Subway 다음에 다시 City로 돌아와도 계속 올라감. maxPercent에서 멈춤)
    // GaugeSystem(Insik 폴더)은 그대로 두고, CarStats 보너스로 연료 소모량을 올림
    //  → GaugeSystem이 매 프레임 읽는 CarStats.GetMultiplier(FuelConsumption)에 곱해짐 (연료 소모량 노드 감소분과도 곱해짐)
    public class StageFuelDrain : MonoBehaviour
    {
        private const string BonusName = "스테이지 연료 소모";

        [Tooltip("스테이지를 하나 넘어갈 때마다 늘어나는 연료 소모량(%). 25 → 두 번째 스테이지 1.25배, 세 번째 1.5배 …")]
        [SerializeField, Min(0f)] private float percentPerStage = 25f;

        [Tooltip("최대 몇 %까지 늘어날지. 0 = 제한 없음 (200 → 최대 3배)")]
        [SerializeField, Min(0f)] private float maxPercent = 200f;

        private ChunkManager _chunkManager;
        private StageDataSO _lastStage;
        private int _stagesPassed = -1; // 첫 스테이지에 들어오면 0

        private CarStats _appliedStats;
        private float _appliedPercent = -1f;

        // 지금 몇 번째 스테이지인지 (0 = 첫 스테이지). 아직 스테이지 정보가 없으면 -1
        public int StagesPassed => _stagesPassed;

        public float CurrentPercent
        {
            get
            {
                float percent = Mathf.Max(0, _stagesPassed) * percentPerStage;
                return maxPercent > 0f ? Mathf.Min(percent, maxPercent) : percent;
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
            // null은 ChunkManager가 꺼질 때 들어옴 → 무시
            if (stage == null || stage == _lastStage) return;

            _lastStage = stage;
            _stagesPassed++;
        }

        // 값이 바뀌었거나 차가 바뀌었을 때만 보너스를 다시 넣음 (SetBonus는 부를 때마다 OnStatsChanged를 보냄)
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
