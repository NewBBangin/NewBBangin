using UnityEngine;

namespace BoostSpeedLines
{
    /// <summary>Camera-attached, center-safe speed streaks rendered by a real ParticleSystem.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Effects/Boost Speed Lines")]
    public sealed class BoostSpeedLinesEffect : MonoBehaviour
    {
        [Header("Scene references (set by Tools > Boost Speed Lines)")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private ParticleSystem particles;

        [Header("Look")]
        [Tooltip("0 = invisible, 1 = full strength. 0.65 is a restrained starting point.")]
        [Range(0f, 1f)] [SerializeField] private float intensity = 0.65f;
        [ColorUsage(false)] [SerializeField] private Color tint = new Color(0.73f, 0.91f, 1f, 0.8f);
        [Tooltip("Particles per second at full strength.")]
        [Range(8f, 100f)] [SerializeField] private float emissionRate = 52f;
        [Tooltip("The central fraction of screen width AND height kept free of streaks.")]
        [Range(0.55f, 0.90f)] [SerializeField] private float clearCenter = 0.70f;
        [Tooltip("Line length as a fraction of screen height.")]
        [SerializeField] private Vector2 lineLength = new Vector2(0.11f, 0.24f);
        [Tooltip("Line width as a fraction of screen height.")]
        [SerializeField] private Vector2 lineWidth = new Vector2(0.003f, 0.0055f);
        [SerializeField] private Vector2 lifetime = new Vector2(0.22f, 0.38f);

        [Header("Transitions")]
        [Min(0.01f)] [SerializeField] private float fadeIn = 0.12f;
        [Min(0.01f)] [SerializeField] private float fadeOut = 0.24f;
        [Tooltip("Off: pause/hit-stop also freezes the streaks. On: effect continues in real time.")]
        [SerializeField] private bool useUnscaledTime;

        private const int Capacity = 48;
        private readonly Streak[] streaks = new Streak[Capacity];
        private readonly ParticleSystem.Particle[] output = new ParticleSystem.Particle[Capacity];
        private readonly System.Random random = new System.Random(87191);
        private int count;
        private float visibility;
        private float emissionRemainder;
        private float stopAfter = -1f;
        private bool boosting;

        private struct Streak
        {
            public Vector2 direction;
            public float radius, age, duration, length, width, opacity;
        }

        private void Awake()
        {
            if (targetCamera == null || particles == null)
            {
                Debug.LogError("Boost Speed Lines: assign Target Camera and Particles in the Inspector.", this);
                enabled = false;
                return;
            }
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnEnable()
        {
            if (particles == null || targetCamera == null) return;
            particles.Play(false);
            particles.Pause(false);
        }

        private void LateUpdate()
        {
            Tick(useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime);
        }

        /// <summary>Start/maintain a boost. Repeated calls do not restart the fade or burst particles.</summary>
        public void PlayBoost()
        {
            boosting = true;
            stopAfter = -1f;
        }

        /// <summary>Useful for a fixed-length boost or a Feel Unity Events feedback.</summary>
        public void PlayBoostForSeconds(float seconds)
        {
            if (seconds <= 0f) { StopBoost(); return; }
            PlayBoost();
            stopAfter = seconds;
        }

        /// <summary>Stop spawning and smoothly fade the remaining streaks.</summary>
        public void StopBoost()
        {
            boosting = false;
            stopAfter = -1f;
            emissionRemainder = 0f;
        }

        /// <summary>Set visual strength without modifying camera FOV or vehicle movement.</summary>
        public void SetIntensity(float value) { intensity = Mathf.Clamp01(value); }

        private void OnDisable()
        {
            boosting = false;
            stopAfter = -1f;
            visibility = emissionRemainder = 0f;
            count = 0;
            if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // Also exercised by the editor-side behavioral checks; no extra public testing API.
        private void Tick(float deltaTime)
        {
            if (targetCamera == null || particles == null || deltaTime <= 0f) return;
            float dt = Mathf.Max(0f, deltaTime);
            if (boosting && stopAfter >= 0f)
            {
                stopAfter -= dt;
                if (stopAfter <= 0f) StopBoost();
            }
            visibility = Mathf.MoveTowards(visibility, boosting ? 1f : 0f,
                dt / Mathf.Max(0.01f, boosting ? fadeIn : fadeOut));

            for (int i = count - 1; i >= 0; i--)
            {
                streaks[i].age += dt;
                if (streaks[i].age >= streaks[i].duration)
                    streaks[i] = streaks[--count];
            }

            if (boosting && intensity > 0f)
            {
                // Limit catch-up emissions after a long frame; avoid a full-screen burst.
                emissionRemainder += Mathf.Min(dt, 0.05f) * emissionRate * intensity * visibility;
                int emit = Mathf.Min(4, Mathf.FloorToInt(emissionRemainder));
                emissionRemainder -= Mathf.Floor(emissionRemainder);
                for (int i = 0; i < emit && count < Capacity; i++) Spawn();
            }

            if (visibility <= 0f) count = 0;
            if (count == 0)
            {
                particles.Clear(false);
                return;
            }

            // Viewport-relative placement means a Feel FOV kick cannot drag streaks into the center.
            float depth = Mathf.Min(targetCamera.farClipPlane * 0.9f,
                Mathf.Max(1.0f, targetCamera.nearClipPlane + 0.5f));
            Vector3 origin = targetCamera.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, depth));
            float fullHeight = Vector3.Distance(
                targetCamera.ViewportToWorldPoint(new Vector3(0.5f, 0f, depth)),
                targetCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, depth)));
            for (int i = 0; i < count; i++)
            {
                Streak s = streaks[i];
                float life = Mathf.Clamp01(s.age / s.duration);
                float radius = s.radius + 0.38f * life * life;
                Vector3 tail = targetCamera.ViewportToWorldPoint(new Vector3(
                    0.5f + 0.5f * s.direction.x * radius,
                    0.5f + 0.5f * s.direction.y * radius, depth));
                Vector3 direction = (tail - origin).normalized;
                float length = s.length * fullHeight * Mathf.Lerp(0.55f, 1.15f, life);
                Vector3 center = tail + direction * (length * 0.5f);
                Vector3 localDirection = transform.InverseTransformDirection(direction);
                float envelope = Mathf.SmoothStep(0f, 1f, life / 0.12f)
                    * (1f - Mathf.SmoothStep(0f, 1f, (life - 0.65f) / 0.35f));
                Color color = tint;
                color.a = tint.a * s.opacity * visibility * intensity * envelope;
                output[i] = new ParticleSystem.Particle
                {
                    position = transform.InverseTransformPoint(center),
                    startSize3D = new Vector3(length, s.width * fullHeight, 1f),
                    rotation3D = new Vector3(0f, 0f, Mathf.Atan2(localDirection.y, localDirection.x) * Mathf.Rad2Deg),
                    startColor = color,
                    startLifetime = 10f,
                    remainingLifetime = 10f,
                    randomSeed = (uint)(i + 1)
                };
            }
            particles.SetParticles(output, count);
        }

        private void Spawn()
        {
            // 70% along left/right edges; lighter top/bottom keeps road and UI readable.
            Vector2 direction;
            if (Next(0f, 1f) < 0.70f)
                direction = new Vector2(Next(0f, 1f) < .5f ? -1f : 1f, Next(-.92f, .92f));
            else
                direction = new Vector2(Next(-.92f, .92f), Next(0f, 1f) < .5f ? -1f : 1f);
            streaks[count++] = new Streak
            {
                direction = direction,
                radius = Next(Mathf.Clamp(clearCenter, .55f, .90f) + .025f,
                    Mathf.Max(.88f, Mathf.Clamp(clearCenter, .55f, .90f) + .04f)),
                duration = Next(Mathf.Max(.05f, lifetime.x), Mathf.Max(.06f, lifetime.y)),
                length = Next(Mathf.Max(.01f, lineLength.x), Mathf.Max(.01f, lineLength.y)),
                width = Next(Mathf.Max(.0005f, lineWidth.x), Mathf.Max(.0005f, lineWidth.y)),
                opacity = Next(.65f, 1f)
            };
        }

        private float Next(float min, float max)
        {
            return Mathf.Lerp(min, Mathf.Max(min, max), (float)random.NextDouble());
        }
    }
}
