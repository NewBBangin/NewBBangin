using System;
using UnityEngine;

namespace TruckWheelFX
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Effects/Truck Wheel Effects")]
    public sealed class TruckWheelEffects : MonoBehaviour
    {
        [Serializable]
        public sealed class Wheel
        {
            public Transform contactAnchor;
            [Tooltip("Optional. A connected WheelCollider provides the actual contact point and slip.")]
            public WheelCollider wheelCollider;
            public ParticleSystem dust;
            public ParticleSystem grit;
            [NonSerialized] internal Vector3 previousPosition;
            [NonSerialized] internal Vector3 filteredVelocity;
            [NonSerialized] internal float dustBudget;
            [NonSerialized] internal float gritBudget;
        }

        [Header("Connections (created by Tools > Truck Wheel FX)")]
        [SerializeField] private Transform vehicleRoot = null;
        [Tooltip("Use the transform whose blue Z arrow points toward the front of the truck.")]
        [SerializeField] private Transform heading = null;
        [Tooltip("Optional physics velocity source. Leave empty for a controller that moves Transform directly.")]
        [SerializeField] private Rigidbody motionBody = null;
        [SerializeField] private Wheel[] wheels = Array.Empty<Wheel>();

        [Header("Look")]
        [Range(0f, 1f)] [SerializeField] private float intensity = 0.65f;
        [Min(0.1f)] [SerializeField] private float size = 1f;
        [SerializeField] private Color rollingTint = new Color(0.61f, 0.59f, 0.53f, 0.28f);
        [SerializeField] private Color slidingTint = new Color(0.79f, 0.79f, 0.75f, 0.48f);
        [Range(0f, 2f)] [SerializeField] private float gritAmount = 0.55f;

        [Header("Ground contact")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [Tooltip("Fallback anchors belong at the bottom of each tire, not at its centre.")]
        [Min(0.02f)] [SerializeField] private float probeLift = 0.25f;
        [Min(0.01f)] [SerializeField] private float probeReach = 0.22f;

        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly System.Random random = new System.Random(9217);
        private Vector3 previousPosition;
        private WheelFxMotion motion;
        private float requestedDrift;
        private float requestedBrake;
        private float boost;
        private float previewRemaining;
        private float previewSlip;
        private bool hasSample;

        private void Awake()
        {
            if (vehicleRoot == null || heading == null || wheels == null || wheels.Length == 0)
            {
                Debug.LogError("Truck Wheel FX: select the truck and use Tools > Truck Wheel FX > Attach to Selected Truck.", this);
                enabled = false;
                return;
            }
            foreach (Wheel wheel in wheels)
            {
                if (wheel == null || wheel.contactAnchor == null || wheel.dust == null || wheel.grit == null)
                {
                    Debug.LogError("Truck Wheel FX: a wheel has a missing anchor or particle system. Check Connections in the Inspector.", this);
                    enabled = false;
                    return;
                }
            }
        }

        private void OnEnable() => hasSample = false;
        private void Update() => Tick(Time.deltaTime);

        /// <summary>Optional input for an arcade controller: 0 releases, 1 requests full drift smoke.</summary>
        public void SetDriftAmount(float amount) => requestedDrift = Mathf.Clamp01(amount);
        public void SetBrakeAmount(float amount) => requestedBrake = Mathf.Clamp01(amount);
        public void PlayBoost() => boost = 1f;
        public void StopBoost() => boost = 0f;

        // Designer preview: visual-only, never moves the vehicle, still requires ground contact.
        public void PreviewRolling() { previewRemaining = 3f; previewSlip = 0f; }
        public void PreviewSliding() { previewRemaining = 3f; previewSlip = 1f; }
        public void StopPreview() => previewRemaining = 0f;

        private void OnDisable()
        {
            hasSample = false;
            previewRemaining = requestedDrift = requestedBrake = boost = 0f;
            if (wheels == null) return;
            foreach (Wheel wheel in wheels)
            {
                if (wheel == null) continue;
                wheel.dustBudget = wheel.gritBudget = 0f;
                if (wheel.dust != null) wheel.dust.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (wheel.grit != null) wheel.grit.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void ResetMotion()
        {
            previousPosition = vehicleRoot.position;
            motion = default;
            foreach (Wheel wheel in wheels)
            {
                if (wheel == null || wheel.contactAnchor == null) continue;
                wheel.previousPosition = wheel.contactAnchor.position;
                wheel.filteredVelocity = Vector3.zero;
                wheel.dustBudget = wheel.gritBudget = 0f;
            }
            hasSample = true;
        }

        private void Tick(float dt)
        {
            if (vehicleRoot == null || heading == null || wheels == null || dt <= 0f) return;
            if (!hasSample || dt > 0.2f || Vector3.Distance(vehicleRoot.position, previousPosition) > Mathf.Max(5f, dt * 120f))
            {
                ResetMotion();
                return;
            }
            Vector3 up = Physics.gravity.sqrMagnitude > 0.001f ? -Physics.gravity.normalized : Vector3.up;
            bool physicsVelocity = motionBody != null && !motionBody.isKinematic;
            Vector3 velocity = physicsVelocity ? motionBody.GetPointVelocity(vehicleRoot.position)
                : (vehicleRoot.position - previousPosition) / dt;
            previousPosition = vehicleRoot.position;
            motion.Step(Vector3.ProjectOnPlane(velocity, up).magnitude, dt, !physicsVelocity);
            bool preview = previewRemaining > 0f;
            previewRemaining = Mathf.Max(0f, previewRemaining - dt);
            float wheelWeight = Mathf.Min(1f, 4f / Mathf.Max(1, wheels.Length));

            foreach (Wheel wheel in wheels)
            {
                if (wheel == null || wheel.contactAnchor == null || wheel.dust == null || wheel.grit == null) continue;
                Vector3 pointVelocity = physicsVelocity ? motionBody.GetPointVelocity(wheel.contactAnchor.position)
                    : (wheel.contactAnchor.position - wheel.previousPosition) / dt;
                wheel.previousPosition = wheel.contactAnchor.position;
                if (!physicsVelocity)
                {
                    wheel.filteredVelocity = Vector3.Lerp(wheel.filteredVelocity, pointVelocity, 1f - Mathf.Exp(-dt / 0.12f));
                    pointVelocity = wheel.filteredVelocity;
                }
                if (!TryGround(wheel, up, out Vector3 point, out Vector3 normal, out float wheelSlip))
                {
                    wheel.dustBudget = wheel.gritBudget = 0f;
                    continue;
                }
                Vector3 forward = Vector3.ProjectOnPlane(heading.forward, normal).normalized;
                if (forward.sqrMagnitude < 0.1f) forward = Vector3.ProjectOnPlane(heading.up, normal).normalized;
                if (wheel.wheelCollider != null)
                    forward = Quaternion.AngleAxis(wheel.wheelCollider.steerAngle, normal) * forward;
                Vector3 right = Vector3.Cross(normal, forward).normalized;
                if (preview) pointVelocity = forward * 12f;
                WheelFxResponse response = WheelFxResponse.Evaluate(preview ? 12f : motion.Speed,
                    Mathf.Abs(Vector3.Dot(pointVelocity, right)),
                    Mathf.Max(motion.Deceleration, requestedBrake * 9f),
                    preview ? previewSlip : Mathf.Max(requestedDrift, wheelSlip), boost, intensity);
                wheel.dustBudget += response.DustPerSecond * wheelWeight * dt;
                wheel.gritBudget += response.GritPerSecond * wheelWeight * gritAmount * dt;
                int dustCount = Mathf.Min(6, Mathf.FloorToInt(wheel.dustBudget));
                int gritCount = Mathf.Min(3, Mathf.FloorToInt(wheel.gritBudget));
                wheel.dustBudget -= dustCount;
                wheel.gritBudget -= gritCount;
                Vector3 travel = Vector3.ProjectOnPlane(pointVelocity, normal).normalized;
                if (dustCount > 0 && !wheel.dust.isPlaying) wheel.dust.Play(false);
                if (gritCount > 0 && !wheel.grit.isPlaying) wheel.grit.Play(false);
                for (int i = 0; i < dustCount; i++) EmitDust(wheel.dust, point, normal, right, travel, response.Stress);
                for (int i = 0; i < gritCount; i++) EmitGrit(wheel.grit, point, normal, right, travel);
            }
        }

        private bool TryGround(Wheel wheel, Vector3 up, out Vector3 point, out Vector3 normal, out float slip)
        {
            point = wheel.contactAnchor.position;
            normal = up;
            slip = 0f;
            if (wheel.wheelCollider != null)
            {
                if (!wheel.wheelCollider.enabled || !wheel.wheelCollider.gameObject.activeInHierarchy ||
                    !wheel.wheelCollider.GetGroundHit(out WheelHit contact)) return false;
                if ((groundLayers.value & (1 << contact.collider.gameObject.layer)) == 0) return false;
                point = contact.point;
                normal = contact.normal;
                slip = Mathf.Clamp01((Mathf.Max(Mathf.Abs(contact.sidewaysSlip), Mathf.Abs(contact.forwardSlip)) - 0.18f) / 0.65f);
                return Vector3.Dot(normal, up) > 0.25f;
            }
            int count = Physics.RaycastNonAlloc(point + up * probeLift, -up, hits,
                probeLift + probeReach, groundLayers, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(vehicleRoot) ||
                    hit.distance >= nearest || Vector3.Dot(hit.normal, up) <= 0.25f) continue;
                nearest = hit.distance;
                point = hit.point;
                normal = hit.normal;
            }
            return !float.IsPositiveInfinity(nearest);
        }

        private void EmitDust(ParticleSystem particles, Vector3 point, Vector3 normal, Vector3 right, Vector3 travel, float stress)
        {
            float width = Range(0.24f, 0.40f) * size * Mathf.Lerp(1f, 1.65f, stress);
            Color tint = Color.Lerp(rollingTint, slidingTint, stress);
            tint.a *= Range(0.8f, 1f);
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = point + normal * (0.08f * size) + right * Range(-0.07f, 0.07f) * size,
                velocity = (-travel * Range(0.12f, 0.45f) + right * Range(-0.19f, 0.19f) + normal * Range(0.15f, 0.28f)) * size,
                startSize3D = new Vector3(width * 1.2f, width * 0.8f, width),
                startLifetime = Range(0.48f, 0.70f) + stress * 0.36f,
                startColor = tint,
                rotation = Range(-180f, 180f),
                angularVelocity = Range(-22f, 22f),
                randomSeed = (uint)random.Next(1, int.MaxValue)
            }, 1);
        }

        private void EmitGrit(ParticleSystem particles, Vector3 point, Vector3 normal, Vector3 right, Vector3 travel)
        {
            float width = Range(0.015f, 0.035f) * size;
            particles.Emit(new ParticleSystem.EmitParams
            {
                position = point + normal * (0.04f * size),
                velocity = (-travel * Range(0.6f, 1.3f) + right * Range(-0.6f, 0.6f) + normal * Range(0.5f, 0.9f)) * size,
                startSize3D = new Vector3(width * 1.8f, width, width),
                startLifetime = Range(0.18f, 0.32f),
                startColor = new Color(0.52f, 0.47f, 0.36f, 0.65f),
                rotation = Range(0f, 360f),
                randomSeed = (uint)random.Next(1, int.MaxValue)
            }, 1);
        }

        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        private void OnDrawGizmosSelected()
        {
            if (wheels == null) return;
            Vector3 up = Physics.gravity.sqrMagnitude > 0.001f ? -Physics.gravity.normalized : Vector3.up;
            foreach (Wheel wheel in wheels)
            {
                if (wheel == null || wheel.contactAnchor == null) continue;
                Gizmos.color = new Color(0.3f, 1f, 0.65f, 0.9f);
                Vector3 position = wheel.contactAnchor.position;
                Gizmos.DrawWireSphere(position, 0.08f * size);
                if (wheel.wheelCollider == null)
                    Gizmos.DrawLine(position + up * probeLift, position - up * probeReach);
            }
        }
    }
}
