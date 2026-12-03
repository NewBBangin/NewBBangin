using System;

namespace TruckWheelFX
{
    // Motion sampling state is kept separate from visual tuning for deterministic regression checks.
    internal struct WheelFxMotion
    {
        public float Speed { get; private set; }
        public float Deceleration { get; private set; }
        private bool initialized;
        private float stationaryTime;
        public void Step(float measuredSpeed, float dt, bool smoothSpeed)
        {
            if (dt <= 0 || float.IsNaN(measuredSpeed) || float.IsInfinity(measuredSpeed)) return;
            measuredSpeed = Math.Max(0, measuredSpeed);
            if (!initialized) { initialized = true; Speed = measuredSpeed; return; }
            float previous = Speed;
            stationaryTime = measuredSpeed < 0.05f ? stationaryTime + dt : 0f;
            Speed = smoothSpeed
                ? Speed + (measuredSpeed - Speed) * (1f - (float)Math.Exp(-dt / 0.18f))
                : measuredSpeed;
            // Keep the signed derivative until after smoothing; rectifying first amplifies fixed-step jitter.
            float signedDeceleration = (previous - Speed) / dt;
            Deceleration += (signedDeceleration - Deceleration) * (1f - (float)Math.Exp(-dt / 0.35f));
            if (smoothSpeed && stationaryTime >= 0.1f) Speed = 0f;
        }
    }

    // Independent visual response: contains no Unity object or vehicle mutation.
    internal readonly struct WheelFxResponse
    {
        public readonly float DustPerSecond;
        public readonly float GritPerSecond;
        public readonly float Stress;

        private WheelFxResponse(float dust, float grit, float stress)
        {
            DustPerSecond = dust;
            GritPerSecond = grit;
            Stress = stress;
        }

        internal static WheelFxResponse Evaluate(float speed, float lateralSpeed,
            float deceleration, float slip, float boost, float intensity)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0.65f)
                return default;
            float amount = Clamp(intensity);
            float moving = Ramp(speed, 0.65f, 3f);
            float cruise = Ramp(speed, 2f, 24f);
            float stress = Math.Max(Ramp(Math.Abs(lateralSpeed), 1.3f, 4.5f),
                Math.Max(Ramp(deceleration, 2.5f, 9f), Clamp(slip)));
            float boostAmount = Clamp(boost);
            float dust = (1.6f + 4f * cruise + 20f * stress + 3f * boostAmount) * moving * amount;
            float grit = (0.25f * cruise + 5f * stress + 0.7f * boostAmount) * moving * amount;
            return new WheelFxResponse(dust, grit, stress);
        }

        private static float Clamp(float value) => float.IsNaN(value) ? 0 : Math.Max(0, Math.Min(1, value));
        private static float Ramp(float value, float low, float high) => Clamp((value - low) / (high - low));
    }
}
