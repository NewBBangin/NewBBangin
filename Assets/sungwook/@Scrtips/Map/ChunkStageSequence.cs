using System.Collections.Generic;
using sungwook;
using UnityEngine;

internal sealed class ChunkStageSequence
{
    private readonly List<GameObject> prefabs = new();
    private readonly List<(StageDataSO stage, long end, ChunkShuffleBag bag)> sections = new();

    private long cycleLength;

    public IReadOnlyList<GameObject> Prefabs => prefabs;

    public bool Configure(
        IReadOnlyList<StageDataSO> stages,
        IReadOnlyList<GameObject> fallbackPrefabs)
    {
        if (stages == null || stages.Count == 0)
            return AddStage(null, fallbackPrefabs);

        foreach (StageDataSO stage in stages)
        {
            if (stage == null || stage.chunkPrefabs == null || stage.chunkPrefabs.Length == 0)
                continue;

            if (!AddStage(stage, stage.chunkPrefabs))
            {
                return false;
            }
        }

        return sections.Count > 0;
    }

    private bool AddStage(StageDataSO stage, IReadOnlyList<GameObject> candidates)
    {
        if (candidates == null)
            return false;

        List<int> indices = new();

        foreach (GameObject prefab in candidates)
        {
            if (prefab == null)
                continue;

            int index = prefabs.IndexOf(prefab);
            if (index < 0)
            {
                index = prefabs.Count;
                prefabs.Add(prefab);
            }

            if (!indices.Contains(index))
                indices.Add(index);
        }

        if (indices.Count == 0)
            return false;

        cycleLength += stage == null ? 1 : Mathf.Max(1, stage.chunkCount);
        sections.Add((stage, cycleLength, new ChunkShuffleBag(indices.ToArray(), stage == null)));
        return true;
    }

    public int NextPrefab(int chunkIndex, out StageDataSO stage)
    {
        long offset = Mathf.Max(0, chunkIndex) % cycleLength;
        int index = 0;

        while (offset >= sections[index].end)
            index++;

        var section = sections[index];
        stage = section.stage;
        return section.bag.Next();
    }
}
