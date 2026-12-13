using System.Collections.Generic;
using sungwook;
using UnityEngine;
using UnityEngine.InputSystem;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Standalone Stages")]
    public List<StageDataSO> stages;
    [SerializeField]
    private bool             enableDebugStageKey = true;

    [Header("Initial Chunks")]
    [SerializeField, Min(0.1f)]
    private float initialSpawnSeconds = 4f;
    [SerializeField, Min(0f)]
    private float startClearance      = 15f;

    [Header("Obstacle Placement")]
    [SerializeField]
    private float edgePadding = 0.5f;
    [SerializeField]
    private float spawnHeigh  = 1f;

    private ChunkManager chunkManager;
    private StageDataSO  standaloneStage;
    private StageDataSO  lastSpawnStage;
    private int          currentIndex = -1;
    private float        timer;
    private bool         initialSpawnDone;

    private void Awake()
    {
        chunkManager = ChunkManager.Instance;
        AdvanceStandaloneStage();
    }

    private void LateUpdate()
    {
        if (!chunkManager.UsesStages &&
            enableDebugStageKey &&
            Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            AdvanceStandaloneStage();
        }

        if (!chunkManager.TryGetFrontChunk(out Chunk chunk))
            return;

        StageDataSO stage = chunk.Stage != null ? chunk.Stage : standaloneStage;
        if (stage == null)
            return;

        if (!initialSpawnDone)
        {
            SpawnInitialObstacles(chunk);
            initialSpawnDone = true;
        }

        if (lastSpawnStage != stage)
        {
            lastSpawnStage = stage;
            timer = 0f;
        }

        timer += Time.deltaTime;
        if (timer >= stage.SpawnInterval)
        {
            SpawnObstacle(chunk, stage);
            timer = 0f;
        }
    }

    private void SpawnInitialObstacles(Chunk front)
    {
        float startZ = chunkManager.PlayerTransform.position.z + startClearance;

        foreach (Chunk chunk in chunkManager.ActiveChunks)
        {
            StageDataSO stage = chunk.Stage != null ? chunk.Stage : standaloneStage;
            Bounds road = chunk.WorldBounds;
            float length = road.max.z - Mathf.Max(road.min.z, startZ);

            if (stage == null || length <= 0f)
                continue;

            float seconds = initialSpawnSeconds * length / road.size.z;
            int count = chunk == front
                ? 1
                : Mathf.Max(1, Mathf.RoundToInt(seconds / stage.SpawnInterval));

            for (int i = 0; i < count; i++)
            {
                SpawnObstacle(chunk, stage, startZ);
            }
        }
    }

    private void AdvanceStandaloneStage()
    {
        if (stages == null || chunkManager.UsesStages)
            return;

        for (int i = currentIndex + 1; i < stages.Count; i++)
        {
            if (stages[i] == null)
                continue;

            currentIndex = i;
            standaloneStage = stages[i];
            timer = 0f;
            return;
        }
    }

    private void SpawnObstacle(Chunk chunk, StageDataSO stage, float minimumZ = float.NegativeInfinity)
    {
        if (stage.obstacles == null)
            return;

        GameObject prefab = GetRandomObstaclePrefab(stage);
        if (prefab == null ||
            !chunk.TryGetRandomSpawnPosition(
                edgePadding,
                spawnHeigh,
                out Vector3 position,
                minimumZ))
            return;

        GameObject obstacle = Instantiate(prefab, position, Quaternion.identity);
        chunk.RegisterSpawnedObject(obstacle);
    }

    private static GameObject GetRandomObstaclePrefab(StageDataSO stage)
    {
        GameObject selected = null;
        int validCount = 0;

        foreach (ObstacleDataSO data in stage.obstacles)
        {
            if (data == null || data.obstaclePrefab == null)
                continue;

            validCount++;
            if (Random.Range(0, validCount) == 0)
            {
                selected = data.obstaclePrefab;
            }
        }

        return selected;
    }
}
