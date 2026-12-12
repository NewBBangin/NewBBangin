using UnityEngine;

namespace sungwook
{
    [CreateAssetMenu(fileName = "MapTheme", menuName = "Map/Theme")]
    public class MapThemeSO : ScriptableObject
    {
        [SerializeField]
        private RoadPickup pickupPrefab;
        [SerializeField, Min(0)]
        private int        pickupsPerChunk = 2;

        public RoadPickup PickupPrefab    => pickupPrefab;
        public int        PickupsPerChunk => pickupsPerChunk;
    }
}
