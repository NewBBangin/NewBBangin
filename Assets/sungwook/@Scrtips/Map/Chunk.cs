using System.Collections.Generic;
using sungwook;
using UnityEngine;

public class Chunk : MonoBehaviour
{
    #region Fields
    [SerializeField]
    private BoxCollider                     floorCollider;
    [SerializeField]
    private MapThemeSO                      theme;
    
    public  int                             ChunkIndex { get; private set; }
    public  StageDataSO                     Stage      { get; private set; }
    private bool                            isSetup;
    private readonly List<GameObject>       spawnedObjects = new();
    private readonly List<RoadPickup>       pickups        = new();
    
    private Bounds                          localBounds;
    public  Bounds                          WorldBounds => TransformBounds(localBounds, transform.localToWorldMatrix);
    #endregion

    public bool Setup()
    {
        if (isSetup == true)
        {
            return true;
        }
        if (TryGetLocalFloorBounds(transform, floorCollider, out localBounds) == false)
        {
            return false;
        }

        isSetup = HasFloorArea(WorldBounds);
        return isSetup;
    }

    public static bool TryMeasurePrefab(GameObject prefab, out Bounds bounds)
    {
        bounds         = default;
        Chunk chunk    = prefab.GetComponent<Chunk>();
        Transform root = prefab.transform;
        
        if (!TryGetLocalFloorBounds(root, chunk != null ? chunk.floorCollider : null, out Bounds local))
        {
            return false;
        }

        bounds = TransformBounds(local, Matrix4x4.TRS(Vector3.zero, root.localRotation, root.localScale));
        return HasFloorArea(bounds);
    }

    private static bool HasFloorArea(Bounds bounds)
    {
        return bounds.size.x > 0.001f && bounds.size.z > 0.001f;
    }

    private static bool TryGetLocalFloorBounds(Transform root, BoxCollider floor, out Bounds bounds)
    {
        if (floor == null)
        {
            floor = root.GetComponent<BoxCollider>();
        }
        else
        {
            bounds = TransformBounds(new Bounds(floor.center, floor.size), root.worldToLocalMatrix * floor.transform.localToWorldMatrix);
            return true;
        }

        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        
        bounds = default;
        
        if (renderers.Length == 0)
        {
            return false;
        }
        
        bounds = TransformBounds(renderers[0].localBounds,root.worldToLocalMatrix * renderers[0].transform.localToWorldMatrix);
        
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(TransformBounds(renderers[i].localBounds,root.worldToLocalMatrix * renderers[i].transform.localToWorldMatrix));
        }
        return true;
    }

    public void Activate(int chunkIndex, Vector3 position, StageDataSO stage = null)
    {
        ChunkIndex         = chunkIndex;
        Stage              = stage;
        transform.position = position;
        PlacePickups();
        gameObject.SetActive(true);
    }

    public void Recycle()
    {
        ClearSpawnedObjects();
        Stage = null;
        gameObject.SetActive(false);
        foreach (RoadPickup pickup in pickups)
        {
            pickup.gameObject.SetActive(false);
        }
    }

    private void PlacePickups()
    {
        if (ChunkIndex < 0 || theme == null || theme.PickupPrefab == null) return;

        RoadPickup prefab  = theme.PickupPrefab;
        BoxCollider hitbox = prefab.GetComponent<BoxCollider>();
        Vector3 scale      = prefab.transform.localScale;
        Bounds footprint   = new Bounds(Vector3.Scale(hitbox.center, scale), Vector3.Scale(hitbox.size, scale));
        Bounds road        = WorldBounds;
        float minX         = road.min.x - footprint.min.x;
        float maxX         = road.max.x - footprint.max.x;
        float minZ         = road.min.z - footprint.min.z;
        float maxZ         = road.max.z - footprint.max.z;
        if (minX > maxX || minZ > maxZ) return;

        float spacing = (maxZ - minZ) / (theme.PickupsPerChunk + 1);
        for (int i = 0; i < theme.PickupsPerChunk; i++)
        {
            if (i == pickups.Count)
                pickups.Add(Instantiate(prefab, transform, true));

            float x = Random.Range(minX, maxX);
            float z = minZ + (i + 1) * spacing;
            RoadPickup pickup = pickups[i];
            pickup.transform.position = new Vector3(x, road.max.y + 1f, z);
            pickup.gameObject.SetActive(true);
        }
    }

    public bool TryGetRandomSpawnPosition(float edgePadding, float heightOffset, out Vector3 position, float minimumZ = float.NegativeInfinity)
    {
        position = default;
        if (!isSetup || !gameObject.activeInHierarchy) return false;

        Bounds bounds  = WorldBounds;
        float paddingX = Mathf.Clamp(edgePadding, 0f, bounds.extents.x);
        float paddingZ = Mathf.Clamp(edgePadding, 0f, bounds.extents.z);
        float minZ     = Mathf.Max(bounds.min.z + paddingZ, minimumZ);
        float maxZ     = bounds.max.z - paddingZ;
        if (minZ > maxZ) return false;

        position = new Vector3(Random.Range(bounds.min.x + paddingX, bounds.max.x - paddingX),
                               bounds.max.y + heightOffset, Random.Range(minZ, maxZ));
       
        return true;
    }

    public void RegisterSpawnedObject(GameObject spawnedObject)
    {
        if (spawnedObject == null)
        {
            return;
        }
        
        spawnedObject.transform.SetParent(transform, true);
        spawnedObjects.Add(spawnedObject);
    }

    private void ClearSpawnedObjects()
    {
        foreach (GameObject spawnedObject in spawnedObjects)
        {
            if (spawnedObject == null)
            {
                continue;
            }
            
            spawnedObject.SetActive(false);
            Destroy(spawnedObject);
        }
        spawnedObjects.Clear();
    }

    private void OnDestroy()
    {
        ClearSpawnedObjects();
    }

    private static Bounds TransformBounds(Bounds bounds, Matrix4x4 matrix)
    {
        Bounds result = new Bounds(matrix.MultiplyPoint3x4(bounds.min), Vector3.zero);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = new Vector3(
                        x == 0 ? bounds.min.x : bounds.max.x,
                        y == 0 ? bounds.min.y : bounds.max.y,
                        z == 0 ? bounds.min.z : bounds.max.z);
                    result.Encapsulate(matrix.MultiplyPoint3x4(corner));
                }
        
        return result;
    }
}
