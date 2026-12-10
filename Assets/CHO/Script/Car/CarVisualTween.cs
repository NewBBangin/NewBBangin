using UnityEngine;

// 차체 기울기 연출 (좌우 롤/요, 가감속 피치, 충돌 꾸벅).
// 값은 CarTuning의 visual 항목에서 읽어옴 (Car 루트의 CarStats 인스펙터에서 조정)
public class CarVisualTween : MonoBehaviour
{
    [SerializeField] private CarMovement movement;

    private float roll, rollVel;
    private float yaw, yawVel;
    private float pitch, pitchVel;
    private float lastInputSign;
    private Quaternion baseRotation;

    private void Awake()
    {
        if (movement == null) movement = GetComponentInParent<CarMovement>();
        if (movement == null)
        {
            Rigidbody car = GetComponentInParent<Rigidbody>();
            if (car != null) movement = car.GetComponentInChildren<CarMovement>();
        }

        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        if (movement != null) movement.OnImpact += OnImpact;
    }

    private void OnDisable()
    {
        if (movement != null) movement.OnImpact -= OnImpact;
    }

    private void OnImpact(float speedLoss)
    {
        if (speedLoss > 0f) pitchVel -= movement.Stats.Tuning.visual.impactPitchKick;
    }

    private void Update()
    {
        if (movement == null) return;

        CarTuning.VisualSettings v = movement.Stats.Tuning.visual;
        float dt = Time.deltaTime;
        float input = Mathf.Clamp(movement.InputX, -1f, 1f);
        float ratio = movement.SideRatio;

        float source = Mathf.Lerp(ratio, input, v.leadAmount);

        // 반대로 꺾을 때 원래 방향으로 한 번 더 쏠림
        float inputSign = Mathf.Abs(input) > 0.1f ? Mathf.Sign(input) : 0f;
        if (inputSign != 0f && lastInputSign != 0f && inputSign != lastInputSign && Mathf.Abs(ratio) > 0.3f)
        {
            rollVel += -Mathf.Sign(ratio) * v.counterKick;
        }
        if (inputSign != 0f) lastInputSign = inputSign;

        Spring(ref roll, ref rollVel, -source * v.maxRoll, dt, v);
        Spring(ref yaw, ref yawVel, source * v.maxYaw, dt, v);

        float accelT = Mathf.Clamp(movement.ForwardAccel / Mathf.Max(movement.Acceleration, 1f), -1f, 1f);
        Spring(ref pitch, ref pitchVel, accelT * v.maxPitch, dt, v);

        transform.localRotation = baseRotation * Quaternion.Euler(-pitch, yaw, roll);
    }

    private static void Spring(ref float value, ref float velocity, float target, float dt, CarTuning.VisualSettings v)
    {
        float omega = 2f * Mathf.PI * v.frequency;
        float f = 1f + 2f * dt * v.damping * omega;
        float oo = omega * omega;
        float hoo = dt * oo;
        float hhoo = dt * hoo;
        float detInv = 1f / (f + hhoo);

        float detX = f * value + dt * velocity + hhoo * target;
        float detV = velocity + hoo * (target - value);

        value = detX * detInv;
        velocity = detV * detInv;
    }
}
