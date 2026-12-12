using UnityEngine;

namespace SawSplashFX
{
    /// <summary>Place on the stationary GrindHitbox under a gear mount.</summary>
    [RequireComponent(typeof(BoxCollider))]
    [DisallowMultipleComponent]
    [AddComponentMenu("Saw Splash/Saw Splash Emitter")]
    public sealed class SawSplashEmitter : MonoBehaviour
    {
        [SerializeField] private ParticleSystem splash;
        [SerializeField, Range(.25f,2f)] private float size = 1f;
        private BoxCollider hitbox;

        private void Awake() => hitbox = GetComponent<BoxCollider>();

        private void OnTriggerEnter(Collider other)
        {
            if (!isActiveAndEnabled || !splash) return;
            var target = other.GetComponentInParent<SawSplashTarget>();
            if (!target || !target.TryBeginSplash()) return;
            var center = transform.TransformPoint(hitbox.center);
            var point = other.ClosestPoint(center);
            if ((point - center).sqrMagnitude < .00001f) point = other.bounds.center;
            PlayAt(point);
        }

        /// <summary>Optional direct entry point for a world-space hit event.</summary>
        public void PlayAt(Vector3 point)
        {
            if (!isActiveAndEnabled || !splash) return;
            // Work on the stationary box, independent of the spinning visual child.
            Vector3 local = transform.InverseTransformPoint(point) - hitbox.center;
            local.y = 0f;
            if (local.sqrMagnitude < .00001f) local = Vector3.forward;
            Vector3 half = hitbox.size * .5f;
            Vector3 rim = Vector3.Scale(local.normalized, new Vector3(half.x, 0f, half.z));
            Vector3 offset = transform.TransformVector(rim);
            float radius = offset.magnitude;
            if (radius < .0001f) return;
            Vector3 origin = transform.TransformPoint(hitbox.center) + offset + transform.up * (radius * .073f);
            var rotation = Quaternion.LookRotation(offset, transform.up);
            var instance = Instantiate(splash, origin, rotation);
            instance.transform.localScale *= radius * size;
            // Each one-shot prefab plays on awake and cleans up after its last particles.
        }
    }
}

