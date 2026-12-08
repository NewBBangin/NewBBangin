using sungwook;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;

public class ObstacleSpawner : MonoBehaviour
{
    [Header("Stage Data")]
    public List<StageDataSO>    stages;
    public StageDataSO          CurrentStage { get; private set; }
   
    [HideInInspector]   
    public List<GameObject>     obstacles = new();

    [Header("Front Chunk Spawning")]
    [SerializeField]        
    private float               edgePadding         = 0.5f;
    [SerializeField]         
    private float               spawnHeigh          = 1f;
    [SerializeField]        
    private bool                enableDebugStageKey = true;

    private int                 currentIndex        = -1;
    private float               timer;

    private void Awake()
    {
        obstacles ??= new List<GameObject>();
        ChangeNextStage(null);
    }

    private void LateUpdate()
    {
        obstacles.RemoveAll(obstacle => obstacle is null);

        if (enableDebugStageKey && Keyboard.current is not null && Keyboard.current.tKey.wasPressedThisFrame)
        {
            ChangeNextStage(CurrentStage);
        }

        if (CurrentStage is null)
        {
            return;
        }

        timer += Time.deltaTime;

        if (timer >= Mathf.Max(0.1f, CurrentStage.spawnTime))
        {
            SpawnObstacle();
            timer = 0f;
        }
    }

    public void ChangeNextStage(StageDataSO currentStage)
    {
        if (stages is null) return;

        for (int i = currentIndex + 1; i < stages.Count; i++)
        {
            if (stages[i] is null)
            {
                continue;
            }

            currentIndex = i;
            CurrentStage = stages[i];
            timer = 0f;
            return;
        }
    }

    public void SpawnObstacle()
    {
        if (CurrentStage is null || CurrentStage.obstacles is null)
        {
            return;
        }

        if (!ChunkManager.Instance.TryGetFrontChunk(out Chunk frontChunk)) return;

        GameObject prefab = GetRandomObstaclePrefab();
        if (prefab is null || !frontChunk.TryGetRandomSpawnPosition(edgePadding, spawnHeigh, out Vector3 position))
        {
            return;
        }

        GameObject obstacle = Instantiate(prefab, position, Quaternion.identity);
        obstacles.Add(obstacle);
        frontChunk.RegisterSpawnedObject(obstacle);
    }

    private GameObject GetRandomObstaclePrefab()
    {
        GameObject selected   = null;
        int        validCount = 0;

        foreach (var data in CurrentStage.obstacles)
        {
            if (data is null || data.obstaclePrefab is null)
            {
                continue;
            }

            validCount++;
            
            if (Random.Range(0, validCount) == 0)
            {
                selected = data.obstaclePrefab;
            }
        }

        return selected;
    }
}
