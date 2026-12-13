using System.Collections.Generic;
using UnityEngine;

// 홈 화면 트럭 연출: 제자리에서 바퀴 굴리고 차체를 살짝 흔듦.
// 배경(HomeWorldScroller)이 뒤로 흘러가니까 트럭이 계속 달리는 것처럼 보임.
// BBangDeliveryTruck 프리팹 인스턴스 루트에 붙이면 됨.
public class HomeTruckIdle : MonoBehaviour
{
    [Header("바퀴 (0이면 안 돔)")]
    [Tooltip("바퀴 회전 속도 (도/초). 너무 빠르면 바퀴가 멈춘 것처럼 보임")]
    [SerializeField] private float wheelSpinSpeed = 540f;

    [Header("차체 흔들림 (0이면 끔)")]
    [Tooltip("위아래로 들썩이는 높이 (m)")]
    [SerializeField] private float bobHeight = 0.025f;
    [Tooltip("들썩이는 빠르기")]
    [SerializeField] private float bobSpeed = 9f;
    [Tooltip("앞뒤/좌우로 기우는 각도 (도)")]
    [SerializeField] private float tiltAngle = 0.5f;

    [Header("헤드라이트 빛번짐 (비워두면 끔)")]
    [SerializeField] private Transform[] headlightGlows;
    [Tooltip("빛 깜빡임 정도 (0이면 일정)")]
    [SerializeField] private float glowFlicker = 0.06f;

    private struct Wheel
    {
        public Transform t;
        public Vector3 basePos;
        public Quaternion baseRot;
        public Vector3 center; // 부모 기준 바퀴 중심
    }

    private readonly List<Wheel> wheels = new();
    private readonly List<Transform> bodies = new();
    private readonly List<Vector3> bodyBasePos = new();
    private readonly List<Quaternion> bodyBaseRot = new();
    private Vector3[] glowBaseScale;
    private float wheelAngle;
    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        FindWheels();
        FindBodies();

        if (headlightGlows != null)
        {
            glowBaseScale = new Vector3[headlightGlows.Length];
            for (int i = 0; i < headlightGlows.Length; i++)
                if (headlightGlows[i]) glowBaseScale[i] = headlightGlows[i].localScale;
        }
    }

    // "Front left wheel" 같은 바퀴 그룹 찾기. 그룹 원점이 (0,0,0)이라 실제 중심은 타이어 위치로 계산
    private void FindWheels()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.EndsWith(" wheel") || t.parent == null) continue;

            Renderer[] rends = t.GetComponentsInChildren<Renderer>(true);
            if (rends.Length == 0) continue;

            Bounds b = rends[0].bounds;
            foreach (Renderer r in rends)
            {
                if (r.name.Contains("tire")) { b = r.bounds; break; } // 타이어가 있으면 그게 중심
                b.Encapsulate(r.bounds);
            }

            wheels.Add(new Wheel
            {
                t = t,
                basePos = t.localPosition,
                baseRot = t.localRotation,
                center = t.parent.InverseTransformPoint(b.center),
            });
        }
    }

    // 운전석·적재함만 흔들고 차대(바퀴 포함)는 땅에 붙여 둠
    private void FindBodies()
    {
        foreach (Transform child in transform)
        {
            if (child.name.Contains("Chassis")) continue;
            bodies.Add(child);
            bodyBasePos.Add(child.localPosition);
            bodyBaseRot.Add(child.localRotation);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        float time = Time.time;

        // 바퀴: 각도를 누적해서 기준 자세에서 매번 다시 계산 (오차 쌓이지 않게)
        if (wheelSpinSpeed != 0f)
        {
            wheelAngle = Mathf.Repeat(wheelAngle + wheelSpinSpeed * dt, 360f);
            Quaternion spin = Quaternion.AngleAxis(wheelAngle, Vector3.right);
            foreach (Wheel w in wheels)
            {
                w.t.localRotation = spin * w.baseRot;
                w.t.localPosition = w.center + spin * (w.basePos - w.center);
            }
        }

        // 차체: 사인 + 노이즈로 울퉁불퉁한 길 느낌
        float bob = Mathf.Sin(time * bobSpeed) * 0.5f + (Mathf.PerlinNoise(time * bobSpeed * 0.35f, 0f) - 0.5f);
        float pitch = Mathf.Sin(time * bobSpeed * 0.5f + 1f) * tiltAngle;
        float roll = (Mathf.PerlinNoise(0f, time * bobSpeed * 0.2f) - 0.5f) * 2f * tiltAngle;
        Quaternion tilt = Quaternion.Euler(pitch, 0f, roll);

        for (int i = 0; i < bodies.Count; i++)
        {
            bodies[i].localPosition = bodyBasePos[i] + Vector3.up * (bob * bobHeight);
            bodies[i].localRotation = tilt * bodyBaseRot[i];
        }
    }

    private void LateUpdate()
    {
        if (headlightGlows == null || glowBaseScale == null) return;
        if (!cam) cam = Camera.main;

        for (int i = 0; i < headlightGlows.Length; i++)
        {
            Transform g = headlightGlows[i];
            if (!g) continue;

            if (cam) g.rotation = cam.transform.rotation; // 항상 카메라를 보게 (빌보드)
            float flicker = 1f + (Mathf.PerlinNoise(Time.time * 12f, i * 7.3f) - 0.5f) * 2f * glowFlicker;
            g.localScale = glowBaseScale[i] * flicker;
        }
    }
}
