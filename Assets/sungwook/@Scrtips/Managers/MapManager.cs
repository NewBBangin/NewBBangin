using System.Linq;
using UnityEngine;

public class MapManager : Singleton<MapManager>
{
    [Header("References")]
    public Transform playerTransform;
    public Transform cameraTransform;
    public GameObject[] chunkPrefabs = System.Array.Empty<GameObject>();

    [Header("Settings")]
    public int poolSize = 10;
    public int visibleChunks = 4;
    public int chunksBehindPlayer = 1;
    
    public bool IsInitialized => ChunkManager.Instance != null && ChunkManager.Instance.IsInitialized;
    
    public Chunk FrontChunk => IsInitialized ? ChunkManager.Instance.FrontChunk : null;

    private void Start()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (IsInitialized) return;

        if (playerTransform == null)
        {
            //sungwook.CarMovement car = FindAnyObjectByType<sungwook.CarMovement>();
            CarMovement car = FindAnyObjectByType<CarMovement>();
            if (car != null)
            {
                playerTransform = car.transform;
            }
        }

        Transform target = playerTransform != null ? playerTransform : cameraTransform;
        
        GameObject[] validPrefabs = chunkPrefabs?.Where(prefab => prefab != null).Distinct().ToArray() ?? System.Array.Empty<GameObject>();
        ChunkManager.Instance.Initialize(validPrefabs, target, poolSize, visibleChunks, chunksBehindPlayer, transform.position);
    }
}
