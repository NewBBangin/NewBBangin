using sungwook;
using UnityEngine;

public class MapManager : Singleton<MapManager>
{
    [Header("References")]
    public Transform     playerTransform;
    public Transform     cameraTransform;
    public StageDataSO[] stages;

    [HideInInspector]
    public GameObject[] chunkPrefabs;

    [Header("Settings")]
    public int poolSize           = 10;
    public int visibleChunks      = 4;
    public int chunksBehindPlayer = 1;

    public bool IsSetup => ChunkManager.Instance != null && ChunkManager.Instance.IsSetup;

    private void Start()
    {
        Setup();
    }

    public void Setup()
    {
        if (IsSetup)
            return;

        if (playerTransform == null)
        {
            CarMovement car = FindAnyObjectByType<CarMovement>();
            if (car != null)
            {
                playerTransform = car.transform;
            }
        }

        Transform target = playerTransform != null ? playerTransform : cameraTransform;

        ChunkManager.Instance.Setup(
            chunkPrefabs,
            target,
            poolSize,
            visibleChunks,
            chunksBehindPlayer,
            transform.position,
            stages);
    }
}
