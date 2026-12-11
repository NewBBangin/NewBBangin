using UnityEngine;
using System.Collections.Generic;

namespace sungwook
{
    [CreateAssetMenu(fileName = "StageDataSO", menuName = "Stage/StageDataSO", order = 0)]
    public class StageDataSO : ScriptableObject
    {
        [Header("Road")]
        public int                            chunkCount   = 3;
        public GameObject[]         chunkPrefabs = new GameObject[0];

        [Header("Obstacles")]
        public float                               spawnTime    = 1f;
        public List<ObstacleDataSO> obstacles    = new();
    }
}
