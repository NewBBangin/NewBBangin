using UnityEngine;
using System.Collections.Generic;

namespace sungwook
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Stage/StageDataSO", order = 0)]
    public class StageDataSO : ScriptableObject
    {
        [Header("Road")]
        public Locations            location;
        public int                  chunkCount   = 3;
        public GameObject[]         chunkPrefabs;

        [Header("Desert")]
        [Range(0.1f, 1f)]
        public float                desertGrip   = 0.45f;

        [Header("Obstacles")]
        public float                spawnTime    = 1f;
        public List<ObstacleDataSO> obstacles    = new();
    }
}
