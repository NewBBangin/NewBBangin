using UnityEngine;
using System.Collections.Generic;

namespace sungwook
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Stage/StageDataSO", order = 0)]
    public class StageDataSO : ScriptableObject
    {
        [Header("Road")]
        public Locations            location;
        [Min(1)]
        public int                  chunkCount   = 3;
        public GameObject[]         chunkPrefabs;

        [Header("Desert")]
        [Range(0.1f, 1f)]
        public float                desertGrip   = 0.45f;

        [Header("Obstacles")]
        [Min(0.1f)]
        public float                spawnTime    = 1f;
        public List<ObstacleDataSO> obstacles    = new();

        public float SpawnInterval => Mathf.Max(0.1f, spawnTime);
    }
}
