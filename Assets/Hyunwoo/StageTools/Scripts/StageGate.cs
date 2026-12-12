using System.Collections.Generic;
using sungwook;
using UnityEngine;

namespace Hyunwoo.StageTools
{
    /// <summary>
    /// Sits on a chunk prefab next to its <see cref="Chunk"/>. Shows <see cref="entrance"/> only when the chunk
    /// before this one belongs to another stage, and <see cref="exit"/> only when the chunk after it does,
    /// so a stage gets a gate / facade where it starts and ends but not between its own chunks.
    /// The stage of a chunk index is worked out the same way ChunkStageSequence assigns it (MapManager.stages
    /// in order, each repeated chunkCount times, then the whole list loops).
    /// Built by the map builders in Assets/Hyunwoo (Western, Market); not meant to be edited by hand.
    /// </summary>
    [DisallowMultipleComponent]
    public class StageGate : MonoBehaviour
    {
        [SerializeField] private GameObject entrance;
        [SerializeField] private GameObject exit;

        private Chunk chunk;
        private int   shownIndex = int.MinValue;
        private StageDataSO shownStage;

        private static MapManager map;

        private void Awake() => chunk = GetComponent<Chunk>();

        private void OnEnable() => Refresh();

        // Chunk.Activate sets the index before enabling, so OnEnable is enough; this only catches a reuse while active.
        private void LateUpdate()
        {
            if (chunk != null && (chunk.ChunkIndex != shownIndex || chunk.Stage != shownStage)) Refresh();
        }

        private void Refresh()
        {
            if (chunk == null) chunk = GetComponent<Chunk>();
            if (chunk == null) return;

            shownIndex = chunk.ChunkIndex;
            shownStage = chunk.Stage;
            if (shownStage == null)
            {
                // not driven by stages (pool storage, sample scenes): keep the gates hidden
                SetActive(entrance, false);
                SetActive(exit, false);
                return;
            }

            SetActive(entrance, StageAt(shownIndex - 1) != shownStage);
            SetActive(exit,     StageAt(shownIndex + 1) != shownStage);
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        private static readonly List<(StageDataSO stage, long end)> sections = new();

        /// <summary>Stage that ChunkManager places at <paramref name="index"/>; null if unknown.</summary>
        public static StageDataSO StageAt(int index)
        {
            if (map == null) map = FindAnyObjectByType<MapManager>();
            if (map == null || map.stages == null) return null;

            sections.Clear();
            long cycle = 0;
            foreach (StageDataSO stage in map.stages)
            {
                if (stage == null || stage.chunkPrefabs == null || stage.chunkPrefabs.Length == 0) continue;
                cycle += Mathf.Max(1, stage.chunkCount);
                sections.Add((stage, cycle));
            }
            if (cycle == 0) return null;

            long offset = Mathf.Max(0, index) % cycle;
            foreach (var section in sections)
                if (offset < section.end) return section.stage;
            return null;
        }
    }
}
