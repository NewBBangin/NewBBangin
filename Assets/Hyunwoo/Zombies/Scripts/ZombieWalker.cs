using UnityEngine;

namespace Hyunwoo.Zombies
{
    /// <summary>
    /// 좀비 장애물(Tools > Zombies 빌더가 만듦) 루트에 붙는다. 애니메이션 클립 없이 뼈를 코드로 돌려서
    /// 팔을 앞으로 내민 좀비 자세 + 절뚝이는 걸음을 만들고, 차(플레이어) 쪽으로 천천히 걸어온다.
    /// 차·TNT·날아온 장애물에 맞으면(갑자기 속도가 바뀌면) 회전 고정을 풀고 허우적대며 날아가고 피가 튄다.
    /// 톱날에 갈리면(BreakableObject.Grind) 피가 크게 터지고, BreakableObject가 팔다리 조각(Gibs 프리팹)을 뿌린다.
    /// 걷기 속도·보폭은 사람 크기(1배) 기준이고 프리팹 Scale만큼 커진다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class ZombieWalker : MonoBehaviour
    {
        [Header("Model (빌더가 채움)")]
        [SerializeField] private SkinnedMeshRenderer body;
        [Tooltip("스폰될 때 이 중 하나로 옷 색을 바꿈 (같은 아틀라스의 색 변형)")]
        [SerializeField] private Material[] skins;
        [SerializeField] private Transform model;
        [SerializeField] private Transform hips, spine1, spine2, spine3, neck, head, jaw;
        [SerializeField] private Transform shoulderL, elbowL, handL, shoulderR, elbowR, handR;
        [SerializeField] private Transform upperLegL, lowerLegL, ankleL, ballL, upperLegR, lowerLegR, ankleR, ballR;

        [Header("Walk")]
        [Tooltip("걷는 속도 범위 (m/s, 사람 크기 기준)")]
        [SerializeField] private Vector2 walkSpeed = new(0.35f, 0.75f);
        [Tooltip("제자리에서 흔들거리기만 하는 좀비 비율")]
        [SerializeField, Range(0f, 1f)] private float idleChance = 0.2f;
        [Tooltip("도로를 가로질러 걷는 좀비 비율 (나머지는 차 쪽으로 걸어옴)")]
        [SerializeField, Range(0f, 1f)] private float crossChance = 0.25f;
        [SerializeField, Range(0f, 90f)] private float headingSpread = 35f;
        [Tooltip("걸음 한 주기(두 발)에 나아가는 거리 (m, 사람 크기 기준)")]
        [SerializeField, Min(0.1f)] private float strideLength = 0.9f;
        [Tooltip("도로 가장자리에서 이만큼(m) 안쪽으로 돌아섬")]
        [SerializeField, Min(0f)] private float edgeMargin = 3f;
        [Tooltip("무리(Horde) 안의 좀비: 다 같이 차 쪽으로 걸어옴")]
        [SerializeField] private bool inHorde;

        [Header("Hit")]
        [Tooltip("걷는 속도와 이만큼(m/s) 넘게 달라지면 뭔가에 맞은 것으로 봄")]
        [SerializeField, Min(1f)] private float hitSpeedChange = 5f;
        [SerializeField, Min(0.1f)] private float flailTime = 1.4f;
        [SerializeField] private GameObject hitBlood;
        [SerializeField] private GameObject grindBlood;
        [Tooltip("피 이펙트 크기 (좀비 Scale에 곱함)")]
        [SerializeField, Min(0.05f)] private float bloodScale = 1f;

        private Rigidbody rb;
        private BreakableObject breakable;
        private Chunk chunk;
        private Transform[] posed;
        private Quaternion[] rest;
        private Vector3 hipsRest;

        private bool alive = true;
        private bool moving;
        private bool bledGrind;
        private float deathTime;
        private Vector3 heading = Vector3.back;
        private Vector3 commanded;
        private float speed, phase, phaseRate, seed;
        private float hunch, lean, headTilt;
        private bool reachL, reachR;
        private float legAmpL = 1f, legAmpR = 1f;

        public bool IsAlive => alive;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            breakable = GetComponent<BreakableObject>();

            posed = new[]
            {
                hips, spine1, spine2, spine3, neck, head, jaw,
                shoulderL, elbowL, shoulderR, elbowR,
                upperLegL, lowerLegL, ankleL, upperLegR, lowerLegR, ankleR,
            };
            rest = new Quaternion[posed.Length];
            for (int i = 0; i < posed.Length; i++)
                if (posed[i] != null) rest[i] = posed[i].localRotation;
            if (hips != null) hipsRest = hips.localPosition;
        }

        private void OnEnable()  => ComboSystem.ObjectHit += OnObjectHit;
        private void OnDisable() => ComboSystem.ObjectHit -= OnObjectHit;

        private void Start()
        {
            chunk = GetComponentInParent<Chunk>();
            seed = Random.value * 100f;

            if (body != null && skins != null && skins.Length > 0)
            {
                Material skin = skins[Random.Range(0, skins.Length)];
                if (skin != null) body.sharedMaterial = skin;
            }

            moving = inHorde || Random.value >= idleChance;
            float yaw = 180f + Random.Range(-headingSpread, headingSpread) * (inHorde ? 0.4f : 1f);
            if (moving && !inHorde && Random.value < crossChance)
                yaw = (Random.value < 0.5f ? 90f : -90f) + Random.Range(-25f, 25f);
            heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            rb.rotation = transform.rotation = Quaternion.LookRotation(heading);

            float unitSpeed = Random.Range(walkSpeed.x, walkSpeed.y);
            speed     = unitSpeed * transform.lossyScale.y;
            phaseRate = 2f * Mathf.PI * unitSpeed / strideLength;
            phase     = Random.value * 2f * Mathf.PI;

            hunch    = Random.Range(12f, 30f);
            lean     = Random.Range(-8f, 8f);
            headTilt = Random.Range(-24f, 24f);
            reachL   = Random.value > 0.2f;
            reachR   = Random.value > 0.2f;
            if (!reachL && !reachR) reachR = true;
            if (Random.value < 0.4f)
            {   // 한쪽 다리를 끌며 절뚝임
                if (Random.value < 0.5f) legAmpL = 0.45f; else legAmpR = 0.45f;
            }
        }

        private void Update()
        {
            if (alive && moving) phase += phaseRate * Time.deltaTime;

            // 톱날에 걸린 프레임: BreakableObject가 곧 이 오브젝트를 지우고 조각을 뿌린다
            if (!bledGrind && breakable != null && breakable.IsGrinding)
            {
                bledGrind = true;
                if (alive) Die(rb.linearVelocity);
            }
        }

        private void FixedUpdate()
        {
            if (!alive) return;

            Vector3 v = rb.linearVelocity;
            Vector3 flat = new(v.x, 0f, v.z);
            if ((flat - commanded).sqrMagnitude > hitSpeedChange * hitSpeedChange || v.y > hitSpeedChange)
            {
                Die(flat);
                return;
            }

            if (moving)
            {
                SteerOnRoad();
                rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(heading), 90f * Time.fixedDeltaTime));
            }
            commanded = moving ? heading * speed : Vector3.zero;
            rb.linearVelocity = new Vector3(commanded.x, v.y, commanded.z);
        }

        // 도로 밖으로 걸어 나가지 않게 가장자리에서 돌아선다
        private void SteerOnRoad()
        {
            if (chunk == null) return;
            Bounds road = chunk.WorldBounds;
            float x = rb.position.x;
            if (x < road.min.x + edgeMargin && heading.x < 0f) heading.x = -heading.x;
            else if (x > road.max.x - edgeMargin && heading.x > 0f) heading.x = -heading.x;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!alive || !collision.gameObject.CompareTag("Car")) return;
            Vector3 away = transform.position - collision.transform.position;
            away.y = 0f;
            Die(away);
        }

        private void OnObjectHit(GameObject target)
        {
            if (alive && target == gameObject) Die(rb.linearVelocity);
        }

        private void Die(Vector3 away)
        {
            alive = false;
            deathTime = Time.time;
            rb.constraints = RigidbodyConstraints.None;
            rb.maxAngularVelocity = 20f;
            rb.AddTorque(Random.onUnitSphere * Random.Range(5f, 10f), ForceMode.VelocityChange);

            bool grinding = breakable != null && breakable.IsGrinding;
            Bleed(grinding ? grindBlood : hitBlood, grinding ? 1.4f : 1f, away);
        }

        private void Bleed(GameObject prefab, float size, Vector3 away)
        {
            if (prefab == null) return;
            Vector3 at = spine2 != null ? spine2.position : transform.position + Vector3.up * transform.lossyScale.y;
            Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            GameObject fx = Instantiate(prefab, at, Quaternion.LookRotation(dir));
            fx.transform.localScale = prefab.transform.localScale * (transform.lossyScale.y * bloodScale * size);
            Destroy(fx, 3f);
        }

        #region Procedural pose
        private void LateUpdate()
        {
            if (posed == null || model == null) return;
            if (alive && body != null && !body.isVisible) return;

            for (int i = 0; i < posed.Length; i++)
                if (posed[i] != null) posed[i].localRotation = rest[i];
            if (hips != null) hips.localPosition = hipsRest;

            float t = Time.time + seed;
            if (alive) PoseWalk(t);
            else PoseDead(t);
        }

        private void PoseWalk(float t)
        {
            Vector3 F = model.forward, U = model.up, R = model.right;
            float walk = moving ? 1f : 0f;
            float s = Mathf.Sin(phase);

            if (hips != null)
            {
                hips.localPosition = hipsRest + Vector3.down * (Mathf.Abs(s) * 0.035f * walk);
                Turn(hips, F, s * 5f * walk + Mathf.Sin(t * 0.9f) * 3f);
                Turn(hips, U, s * 6f * walk);
            }
            Turn(spine1, R, hunch * 0.3f + Mathf.Sin(t * 1.3f) * 2f);
            Turn(spine2, R, hunch * 0.35f);
            Turn(spine2, F, lean - s * 4f * walk);
            Turn(spine3, R, hunch * 0.35f);
            Turn(neck, R, -hunch * 0.55f);
            Turn(head, F, headTilt + Mathf.Sin(t * 1.7f) * 6f);
            Turn(head, R, 8f + Mathf.Sin(t * 2.3f) * 4f);
            Turn(jaw, R, 10f + Mathf.Sin(t * 3.1f) * 8f);

            Arm(shoulderL, elbowL, handL, -1f, reachL, t, 0f, walk);
            Arm(shoulderR, elbowR, handR, 1f, reachR, t, 1.9f, walk);

            Leg(upperLegL, lowerLegL, ankleL, ballL, -1f, phase, legAmpL * walk);
            Leg(upperLegR, lowerLegR, ankleR, ballR, 1f, phase + Mathf.PI, legAmpR * walk);
        }

        // reach: 팔을 앞으로 뻗음 / 아니면 축 늘어져 걸음에 맞춰 흔들림
        private void Arm(Transform shoulder, Transform elbow, Transform hand, float side, bool reach, float t, float ph, float walk)
        {
            if (shoulder == null || elbow == null || hand == null) return;
            Vector3 F = model.forward, U = model.up, S = model.right * side;
            Vector3 upper, fore;
            if (reach)
            {
                float sway = Mathf.Sin(t * 1.9f + ph) * 0.12f;
                upper = F + U * (-0.15f + sway) + S * (0.2f + Mathf.Sin(t * 1.3f + ph) * 0.06f);
                fore  = F + U * (-0.3f + sway * 1.5f) + S * 0.02f;
            }
            else
            {
                // 팔은 같은 쪽 다리와 반대로 흔들림
                float swing = -Mathf.Sin(phase + (side < 0f ? 0f : Mathf.PI)) * 0.3f * walk;
                upper = -U + S * 0.18f + F * (0.1f + swing);
                fore  = -U + S * 0.05f + F * (0.3f + swing);
            }
            Aim(shoulder, elbow, upper);
            Aim(elbow, hand, fore);
        }

        private void Leg(Transform upper, Transform lower, Transform ankle, Transform ball, float side, float ph, float amp)
        {
            if (upper == null || lower == null || ankle == null) return;
            Vector3 F = model.forward, U = model.up, R = model.right;
            float swing = Mathf.Sin(ph) * 24f * amp;                         // + = 앞으로
            float knee  = Mathf.Max(0f, Mathf.Cos(ph)) * 38f * amp + 4f;     // 다리를 앞으로 내딛는 동안 무릎이 굽음
            Vector3 down = -U + R * (side * 0.06f);
            Aim(upper, lower, Quaternion.AngleAxis(-swing, R) * down);
            Aim(lower, ankle, Quaternion.AngleAxis(-swing + knee, R) * down);
            if (ball != null) Aim(ankle, ball, F - U * 0.6f);                 // 발바닥은 땅과 나란히
        }

        private void PoseDead(float t)
        {
            Vector3 F = model.forward, U = model.up, R = model.right;
            float f = 1f - Mathf.Clamp01((Time.time - deathTime) / flailTime);   // 허우적대다 점점 축 늘어짐
            float w = t * 14f;

            Turn(spine1, R, -10f);
            Turn(spine2, R, -15f + Mathf.Sin(w * 0.7f) * 15f * f);
            Turn(neck, R, -20f);
            Turn(head, F, headTilt * 1.5f);
            Turn(jaw, R, 25f);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float a = w + i * 1.7f;
                Vector3 S = R * side;
                if (i == 0) Flail(shoulderL, elbowL, handL);
                else Flail(shoulderR, elbowR, handR);

                float kick = Mathf.Sin(a * 1.2f) * 55f * f;
                Vector3 down = -U + S * 0.45f;
                Transform up = i == 0 ? upperLegL : upperLegR, low = i == 0 ? lowerLegL : lowerLegR, ank = i == 0 ? ankleL : ankleR;
                if (up != null && low != null && ank != null)
                {
                    Aim(up, low, Quaternion.AngleAxis(-kick - 10f, R) * down);
                    Aim(low, ank, Quaternion.AngleAxis(-kick + 25f + 20f * f, R) * down);
                }

                void Flail(Transform sh, Transform el, Transform hd)
                {
                    if (sh == null || el == null || hd == null) return;
                    Aim(sh, el, S + U * (0.5f + Mathf.Sin(a) * 0.9f * f) + F * (Mathf.Cos(a * 1.3f) * 0.8f * f));
                    Aim(el, hd, S + U * (0.8f + Mathf.Sin(a + 1f) * 0.9f * f) + F * (Mathf.Cos(a * 1.1f) * 0.6f * f));
                }
            }
        }

        // bone을 월드 축 axis 기준으로 angle도 돌림 (자식도 같이 돎)
        private static void Turn(Transform bone, Vector3 axis, float angle)
        {
            if (bone != null) bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
        }

        // bone에서 child로 향하는 뼈가 dir 방향을 보게 돌림 (뼈 축 방향을 몰라도 됨)
        private static void Aim(Transform bone, Transform child, Vector3 dir)
        {
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-8f || dir.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(cur, dir) * bone.rotation;
        }
        #endregion
    }
}
