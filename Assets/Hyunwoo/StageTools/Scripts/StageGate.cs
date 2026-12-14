using System.Collections.Generic;
using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.StageTools
{
    [DisallowMultipleComponent]
    public class StageGate : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("entrance")] private GameObject _entrance;
        [SerializeField, FormerlySerializedAs("exit")] private GameObject _exit;

        private Chunk _chunk;
        private int   _shownIndex = int.MinValue;
        private StageDataSO _shownStage;

        private static MapManager _map;

        private void Awake() => _chunk = GetComponent<Chunk>();

        private void OnEnable() => Refresh();

        private void LateUpdate()
        {
            if (_chunk != null && (_chunk.ChunkIndex != _shownIndex || _chunk.Stage != _shownStage)) Refresh();
        }

        private void Refresh()
        {
            if (_chunk == null) _chunk = GetComponent<Chunk>();
            if (_chunk == null) return;

            _shownIndex = _chunk.ChunkIndex;
            _shownStage = _chunk.Stage;
            if (_shownStage == null)
            {
                SetActive(_entrance, false);
                SetActive(_exit, false);
                return;
            }

            SetActive(_entrance, StageAt(_shownIndex - 1) != _shownStage);
            SetActive(_exit,     StageAt(_shownIndex + 1) != _shownStage);
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        private static readonly List<(StageDataSO stage, long end)> _sections = new();

        public static StageDataSO StageAt(int index)
        {
            if (_map == null) _map = FindAnyObjectByType<MapManager>();
            if (_map == null || _map.stages == null) return null;

            _sections.Clear();
            long cycle = 0;
            foreach (StageDataSO stage in _map.stages)
            {
                if (stage == null || stage.chunkPrefabs == null || stage.chunkPrefabs.Length == 0) continue;
                cycle += Mathf.Max(1, stage.chunkCount);
                _sections.Add((stage, cycle));
            }
            if (cycle == 0) return null;

            long offset = Mathf.Max(0, index) % cycle;
            foreach (var section in _sections)
                if (offset < section.end) return section.stage;
            return null;
        }
    }
}
