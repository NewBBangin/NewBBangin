using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : Singleton<ChunkManager>
{
    #region Fields
    [SerializeField]
    private Transform                playerTransform;
    public  bool                     IsSetup { get; private set; }
    
    private float                    chunkLength;
    public  float                    ChunkLength      => chunkLength;
    
    private readonly List<Chunk>     activeChunks     = new();
    public  IReadOnlyList<Chunk>     ActiveChunks     => activeChunks;
    
    private ChunkVariantPool         pool;
    private ChunkShuffleBag          order;
    private int                      visibleCount;
    private int                      behindCount;
    private int                      firstChunkIndex  = int.MinValue;
    private float                    chunkStartOffset;
    private Vector3                  origin;
    private Transform                poolRoot;
    public Chunk                     FrontChunk
    {
        get
        {
            TryGetFrontChunk(out Chunk chunk);
            return chunk;
        }
    }
    #endregion
    
    public bool Setup(IReadOnlyList<GameObject> prefabs, Transform player, int poolSize, int visibleChunks, int chunksBehindPlayer, Vector3 mapOrigin)
    {
        if (IsSetup)
        {
            return true;
        }
        if (player != null)
        {
            playerTransform = player;
        }

        List<GameObject> types  = new List<GameObject>(prefabs?.Count ?? 0);
        Bounds reference        = default;
        
        foreach (GameObject prefab in prefabs ?? System.Array.Empty<GameObject>())
        {
            if (prefab == null || types.Contains(prefab))
            {
                continue;
            }
            if (!Chunk.TryMeasurePrefab(prefab, out Bounds bounds))
            {
                return false;
            }
            if (types.Count == 0)
            {
                reference = bounds;
            }
            else if (!FitsSameRoad(reference, bounds))
            {
                return false;
            }
            types.Add(prefab);
        }
        
        if (types.Count == 0)           return false;
        if (playerTransform == null) return false;

        visibleCount     = Mathf.Max(1, visibleChunks);
        behindCount      = Mathf.Clamp(chunksBehindPlayer, 0, visibleCount - 1);
        origin           = mapOrigin;
        chunkLength      = reference.size.z;
        chunkStartOffset = reference.min.z;
        poolRoot         = new GameObject("Chunk Pool").transform;
        poolRoot.gameObject.SetActive(isActiveAndEnabled);
        pool             = new ChunkVariantPool(types, poolRoot);
        
        if (!pool.Prewarm(Mathf.Max(0, poolSize)))
        {
            return StopPool();
        }

        order     = new ChunkShuffleBag(types.Count);
        IsSetup   = true;
        RefreshChunks();
        return IsSetup;
    }

    private static bool FitsSameRoad(Bounds first, Bounds next)
    {
        const float tolerance = 0.01f;
        return Mathf.Abs(first.min.z - next.min.z) <= tolerance && Mathf.Abs(first.max.z - next.max.z) <= tolerance &&
               Mathf.Abs(first.min.x - next.min.x) <= tolerance && Mathf.Abs(first.max.x - next.max.x) <= tolerance && 
               Mathf.Abs(first.max.y - next.max.y) <= tolerance;
    }

    private bool StopPool()
    {
        IsSetup = false;
        activeChunks.Clear();
        firstChunkIndex = int.MinValue;
        poolRoot.gameObject.SetActive(false);
        Destroy(poolRoot.gameObject);
        poolRoot = null;
        pool = null;
        order = null;
        
        return false;
    }

    private void Update()
    {
        RefreshChunks();
    }

    public void RefreshChunks()
    {
        if (!IsSetup || playerTransform == null)
        {
            return;
        }

        int playerChunkIndex = Mathf.FloorToInt((playerTransform.position.z - origin.z - chunkStartOffset) / chunkLength);
        int desiredFirst = playerChunkIndex - behindCount;
        
        if (firstChunkIndex == desiredFirst)
        {
            return;
        }
        
        int desiredLast = desiredFirst + visibleCount - 1;

        for (int i = activeChunks.Count - 1; i >= 0; i--)
        {
            Chunk chunk = activeChunks[i];
            if (chunk.ChunkIndex >= desiredFirst && chunk.ChunkIndex <= desiredLast) continue;

            pool.Return(chunk);
            activeChunks.RemoveAt(i);
        }

        for (int index = desiredFirst; index <= desiredLast; index++)
        {
            bool alreadyActive = false;
            foreach (Chunk chunk in activeChunks)
            {
                if (chunk.ChunkIndex != index) continue;
                alreadyActive = true;
                break;
            }
            if (alreadyActive) continue;

            Chunk next = pool.Rent(order.Next());
            if (next == null)
            {
                StopPool();
                return;
            }
            next.Activate(index, origin + Vector3.forward * (index * chunkLength));
            activeChunks.Add(next);
        }

        activeChunks.Sort((left, right) => left.ChunkIndex.CompareTo(right.ChunkIndex));
        firstChunkIndex = desiredFirst;
    }

    public bool TryGetFrontChunk(out Chunk chunk)
    {
        chunk = null;
        if (!IsSetup || !isActiveAndEnabled) return false;
        
        for (int i = activeChunks.Count - 1; i >= 0; i--)
        {
            if (!activeChunks[i].gameObject.activeInHierarchy)
            {
                continue;
            }
            
            chunk = activeChunks[i];
            return true;
        }
        return false;
    }

    private void OnEnable()
    {
        if (poolRoot != null) poolRoot.gameObject.SetActive(true);
    }

    private void OnDisable()
    {
        if (poolRoot != null) poolRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (poolRoot != null) Destroy(poolRoot.gameObject);
    }
}