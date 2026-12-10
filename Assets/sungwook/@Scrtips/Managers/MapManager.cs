using System.Linq;
using UnityEngine;

public class MapManager : Singleton<MapManager>
{
    [Header("References")]
    public Transform           playerTransform;
    public Transform           cameraTransform;
    public GameObject[]        chunkPrefabs       = System.Array.Empty<GameObject>();
   
    [Header("Settings")]   
    public int                 poolSize           = 10;
    public int                 visibleChunks      = 4;
    public int                 chunksBehindPlayer = 1;
       
    public bool                IsSetup => ChunkManager.Instance != null && ChunkManager.Instance.IsSetup;
    
    public Chunk               FrontChunk => IsSetup ? ChunkManager.Instance.FrontChunk : null;

    private void Start()
    {
        Setup();
    }

    public void Setup()
    {
        if (IsSetup)
        {
            return;
        }

        if (playerTransform == null)
        {
            sungwook.CarMovement car = FindAnyObjectByType<sungwook.CarMovement>();
            
            if (car != null)
            {
                playerTransform = car.targetParent != null ? car.targetParent : car.transform;
            }
        }

        Transform target = playerTransform != null ? playerTransform : cameraTransform;
        
        GameObject[] validPrefabs = chunkPrefabs?.Where(prefab => prefab != null).Distinct().ToArray() ?? System.Array.Empty<GameObject>();
        ChunkManager.Instance.Setup(validPrefabs, target, poolSize, visibleChunks, chunksBehindPlayer, transform.position);
    }
}