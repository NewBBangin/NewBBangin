using UnityEngine;

namespace sungwook
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class RoadPickup : MonoBehaviour
    {
        [SerializeField]
        private string itemId;

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || string.IsNullOrEmpty(itemId))
                return;

            Rigidbody vehicle = other.attachedRigidbody;
            if (vehicle == null || !vehicle.TryGetComponent(out PickupCollector collector))
                return;

            if (!collector.isActiveAndEnabled)
                return;

            gameObject.SetActive(false);
            collector.Collect(itemId);
        }
    }
}
