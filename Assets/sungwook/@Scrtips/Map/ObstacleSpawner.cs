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

    [Header("Front Chunk Spawning")]
    [SerializeField]
    private float            edgePadding         = 0.5f;
    [SerializeField]
    private float            spawnHeigh          = 1f;
    [HideInInspector]
    public List<GameObject>  obstacles           = new();

    private ChunkManager     chunkManager;
    private StageDataSO      standaloneStage;
    private StageDataSO      lastSpawnStage;
    private int              currentIndex        = -1;
    private float            timer;

    public StageDataSO CurrentStage => chunkManager != null && chunkManager.UsesStages
        ? chunkManager.CurrentStage
        : standaloneStage;

    private void Awake()
    {
        obstacles ??= new List<GameObject>();
        chunkManager = ChunkManager.Instance;
        ChangeNextStage(null);
    }

    private void LateUpdate()
    {
        obstacles.RemoveAll(obstacle => obstacle == null);

        if (!chunkManager.UsesStages && enableDebugStageKey && Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            ChangeNextStage(CurrentStage);
        }

        if (!TryGetSpawnTarget(out Chunk chunk, out StageDataSO stage)) return;

        if (lastSpawnStage != stage)
        {
            lastSpawnStage = stage;
            timer = 0f;
        }

        timer += Time.deltaTime;
        if (timer >= Mathf.Max(0.1f, stage.spawnTime))
        {
            SpawnObstacle(chunk, stage);
            timer = 0f;
        }
    }

    public void ChangeNextStage(StageDataSO currentStage)
    {
        if (stages == null || chunkManager.UsesStages) return;

        for (int i = currentIndex + 1; i < stages.Count; i++)
        {
            if (stages[i] == null) continue;

            currentIndex = i;
            standaloneStage = stages[i];
            timer = 0f;
            return;
        }
    }

    private bool TryGetSpawnTarget(out Chunk chunk, out StageDataSO stage)
    {
        stage = null;
        if (!chunkManager.TryGetFrontChunk(out chunk)) return false;

        stage = chunkManager.UsesStages ? chunk.Stage : standaloneStage;
        return stage != null;
    }

    public void SpawnObstacle()
    {
        if (TryGetSpawnTarget(out Chunk chunk, out StageDataSO stage))
        {
            SpawnObstacle(chunk, stage);
        }
    }

    private void SpawnObstacle(Chunk chunk, StageDataSO stage)
    {
        if (stage.obstacles == null) return;

        GameObject prefab = GetRandomObstaclePrefab(stage);
        if (prefab == null || !chunk.TryGetRandomSpawnPosition(edgePadding, spawnHeigh, out Vector3 position)) return;

        GameObject obstacle = Instantiate(prefab, position, Quaternion.identity);
        obstacles.Add(obstacle);
        chunk.RegisterSpawnedObject(obstacle);
    }

    private static GameObject GetRandomObstaclePrefab(StageDataSO stage)
    {
        GameObject selected   = null;
        int        validCount = 0;

        foreach (ObstacleDataSO data in stage.obstacles)
        {
            if (data == null || data.obstaclePrefab == null) continue;

            validCount++;
            if (Random.Range(0, validCount) == 0)
            {
                selected = data.obstaclePrefab;
            }
        }

        return selected;
    }
}
