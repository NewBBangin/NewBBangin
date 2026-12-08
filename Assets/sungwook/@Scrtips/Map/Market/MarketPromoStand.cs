using UnityEngine;

namespace sungwook
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class MarketPromoStand : MonoBehaviour
    {
        [SerializeField] private Transform tippingFrame;
        [SerializeField] private Rigidbody[] products;
        [SerializeField, Min(0.05f)] private float tipDuration = 0.45f;
        [SerializeField, Min(0.5f)] private float scatterDuration = 1.8f;

        public bool HasFallen { get; private set; }

        private BoxCollider hitZone;
        private Quaternion upright;
        private Vector3[] stockedPositions;
        private Quaternion[] stockedRotations;
        private Collider[] productColliders;
        private float elapsed;
        private bool settled;

        private void Awake()
        {
            hitZone = GetComponent<BoxCollider>();
            upright = tippingFrame.localRotation;
            stockedPositions = new Vector3[products.Length];
            stockedRotations = new Quaternion[products.Length];
            productColliders = new Collider[products.Length];
            for (int i = 0; i < products.Length; i++)
            {
                Transform item = products[i].transform;
                products[i].maxLinearVelocity = 9f;
                stockedPositions[i] = item.localPosition;
                stockedRotations[i] = item.localRotation;
                productColliders[i] = item.GetComponent<BoxCollider>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            Rigidbody vehicle = other.attachedRigidbody;
            if (HasFallen || vehicle == null || !vehicle.TryGetComponent<CarMovement>(out _)) return;

            HasFallen = true;
            hitZone.enabled = false;
            for (int i = 0; i < products.Length; i++)
            {
                Rigidbody item = products[i];
                float side = stockedPositions[i].x < 0f ? -1f : 1f;
                productColliders[i].enabled = true;
                item.isKinematic = false;
                item.useGravity = true;
                item.linearVelocity = transform.TransformDirection(new Vector3(side * (2.4f + i * 0.22f), 3f + i * 0.25f, 4.3f + i * 0.45f));
                item.angularVelocity = transform.TransformDirection(new Vector3(3f, side * 2f, side * 4f));
            }
        }

        private void FixedUpdate()
        {
            if (!HasFallen || settled) return;
            elapsed += Time.fixedDeltaTime;
            float tilt = Mathf.SmoothStep(0f, 86f, elapsed / tipDuration);
            tippingFrame.localRotation = upright * Quaternion.Euler(tilt, 0f, 0f);
            if (elapsed < Mathf.Max(tipDuration, scatterDuration)) return;

            foreach (Rigidbody item in products) PutToRest(item);
            settled = true;
        }

        private static void PutToRest(Rigidbody item)
        {
            if (!item.isKinematic)
            {
                item.linearVelocity = Vector3.zero;
                item.angularVelocity = Vector3.zero;
                item.isKinematic = true;
            }
            item.useGravity = false;
        }

        private void OnDisable()
        {
            if (hitZone == null) return;
            HasFallen = false;
            settled = false;
            elapsed = 0f;
            hitZone.enabled = true;
            tippingFrame.localRotation = upright;
            for (int i = 0; i < products.Length; i++)
            {
                Rigidbody item = products[i];
                PutToRest(item);
                productColliders[i].enabled = false;
                item.transform.SetLocalPositionAndRotation(stockedPositions[i], stockedRotations[i]);
            }
        }
    }
}
