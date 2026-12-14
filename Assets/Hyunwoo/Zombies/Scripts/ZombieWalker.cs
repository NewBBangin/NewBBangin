using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Zombies
{
    [RequireComponent(typeof(Rigidbody))]
    [DisallowMultipleComponent]
    public class ZombieWalker : MonoBehaviour
    {
        [Header("Model (빌더가 채움)")]
        [SerializeField, FormerlySerializedAs("body")] private SkinnedMeshRenderer _body;
        [Tooltip("스폰될 때 이 중 하나로 옷 색을 바꿈 (같은 아틀라스의 색 변형)")]
        [SerializeField, FormerlySerializedAs("skins")] private Material[] _skins;
        [SerializeField, FormerlySerializedAs("model")] private Transform _model;
        [SerializeField, FormerlySerializedAs("hips")] private Transform _hips;
        [SerializeField, FormerlySerializedAs("spine1")] private Transform _spine1;
        [SerializeField, FormerlySerializedAs("spine2")] private Transform _spine2;
        [SerializeField, FormerlySerializedAs("spine3")] private Transform _spine3;
        [SerializeField, FormerlySerializedAs("neck")] private Transform _neck;
        [SerializeField, FormerlySerializedAs("head")] private Transform _head;
        [SerializeField, FormerlySerializedAs("jaw")] private Transform _jaw;
        [SerializeField, FormerlySerializedAs("shoulderL")] private Transform _shoulderL;
        [SerializeField, FormerlySerializedAs("elbowL")] private Transform _elbowL;
        [SerializeField, FormerlySerializedAs("handL")] private Transform _handL;
        [SerializeField, FormerlySerializedAs("shoulderR")] private Transform _shoulderR;
        [SerializeField, FormerlySerializedAs("elbowR")] private Transform _elbowR;
        [SerializeField, FormerlySerializedAs("handR")] private Transform _handR;
        [SerializeField, FormerlySerializedAs("upperLegL")] private Transform _upperLegL;
        [SerializeField, FormerlySerializedAs("lowerLegL")] private Transform _lowerLegL;
        [SerializeField, FormerlySerializedAs("ankleL")] private Transform _ankleL;
        [SerializeField, FormerlySerializedAs("ballL")] private Transform _ballL;
        [SerializeField, FormerlySerializedAs("upperLegR")] private Transform _upperLegR;
        [SerializeField, FormerlySerializedAs("lowerLegR")] private Transform _lowerLegR;
        [SerializeField, FormerlySerializedAs("ankleR")] private Transform _ankleR;
        [SerializeField, FormerlySerializedAs("ballR")] private Transform _ballR;

        [Header("Walk")]
        [Tooltip("걷는 속도 범위 (m/s, 사람 크기 기준)")]
        [SerializeField, FormerlySerializedAs("walkSpeed")] private Vector2 _walkSpeed = new(0.35f, 0.75f);
        [Tooltip("제자리에서 흔들거리기만 하는 좀비 비율")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("idleChance")] private float _idleChance = 0.2f;
        [Tooltip("도로를 가로질러 걷는 좀비 비율 (나머지는 차 쪽으로 걸어옴)")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("crossChance")] private float _crossChance = 0.25f;
        [SerializeField, Range(0f, 90f), FormerlySerializedAs("headingSpread")] private float _headingSpread = 35f;
        [Tooltip("걸음 한 주기(두 발)에 나아가는 거리 (m, 사람 크기 기준)")]
        [SerializeField, Min(0.1f), FormerlySerializedAs("strideLength")] private float _strideLength = 0.9f;
        [Tooltip("도로 가장자리에서 이만큼(m) 안쪽으로 돌아섬")]
        [SerializeField, Min(0f), FormerlySerializedAs("edgeMargin")] private float _edgeMargin = 3f;
        [Tooltip("무리(Horde) 안의 좀비: 다 같이 차 쪽으로 걸어옴")]
        [SerializeField, FormerlySerializedAs("inHorde")] private bool _inHorde;

        [Header("Hit")]
        [Tooltip("걷는 속도와 이만큼(m/s) 넘게 달라지면 뭔가에 맞은 것으로 봄")]
        [SerializeField, Min(1f), FormerlySerializedAs("hitSpeedChange")] private float _hitSpeedChange = 5f;
        [SerializeField, Min(0.1f), FormerlySerializedAs("flailTime")] private float _flailTime = 1.4f;
        [SerializeField, FormerlySerializedAs("hitBlood")] private GameObject _hitBlood;
        [SerializeField, FormerlySerializedAs("grindBlood")] private GameObject _grindBlood;
        [Tooltip("피 이펙트 크기 (좀비 Scale에 곱함)")]
        [SerializeField, Min(0.05f), FormerlySerializedAs("bloodScale")] private float _bloodScale = 1f;

        private Rigidbody _rb;
        private BreakableObject _breakable;
        private Chunk _chunk;
        private Transform[] _posed;
        private Quaternion[] _rest;
        private Vector3 _hipsRest;

        private bool _alive = true;
        private bool _moving;
        private bool _bledGrind;
        private float _deathTime;
        private Vector3 _heading = Vector3.back;
        private Vector3 _commanded;
        private float _speed, _phase, _phaseRate, _seed;
        private float _hunch, _lean, _headTilt;
        private bool _reachL, _reachR;
        private float _legAmpL = 1f, _legAmpR = 1f;

        public bool IsAlive => _alive;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _breakable = GetComponent<BreakableObject>();

            _posed = new[]
            {
                _hips, _spine1, _spine2, _spine3, _neck, _head, _jaw,
                _shoulderL, _elbowL, _shoulderR, _elbowR,
                _upperLegL, _lowerLegL, _ankleL, _upperLegR, _lowerLegR, _ankleR,
            };
            _rest = new Quaternion[_posed.Length];
            for (int i = 0; i < _posed.Length; i++)
                if (_posed[i] != null) _rest[i] = _posed[i].localRotation;
            if (_hips != null) _hipsRest = _hips.localPosition;
        }

        private void OnEnable()  => ComboSystem.ObjectHit += OnObjectHit;
        private void OnDisable() => ComboSystem.ObjectHit -= OnObjectHit;

        private void Start()
        {
            _chunk = GetComponentInParent<Chunk>();
            _seed = Random.value * 100f;

            if (_body != null && _skins != null && _skins.Length > 0)
            {
                Material skin = _skins[Random.Range(0, _skins.Length)];
                if (skin != null) _body.sharedMaterial = skin;
            }

            _moving = _inHorde || Random.value >= _idleChance;
            float yaw = 180f + Random.Range(-_headingSpread, _headingSpread) * (_inHorde ? 0.4f : 1f);
            if (_moving && !_inHorde && Random.value < _crossChance)
                yaw = (Random.value < 0.5f ? 90f : -90f) + Random.Range(-25f, 25f);
            _heading = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            _rb.rotation = transform.rotation = Quaternion.LookRotation(_heading);

            float unitSpeed = Random.Range(_walkSpeed.x, _walkSpeed.y);
            _speed     = unitSpeed * transform.lossyScale.y;
            _phaseRate = 2f * Mathf.PI * unitSpeed / _strideLength;
            _phase     = Random.value * 2f * Mathf.PI;

            _hunch    = Random.Range(12f, 30f);
            _lean     = Random.Range(-8f, 8f);
            _headTilt = Random.Range(-24f, 24f);
            _reachL   = Random.value > 0.2f;
            _reachR   = Random.value > 0.2f;
            if (!_reachL && !_reachR) _reachR = true;
            if (Random.value < 0.4f)
            {
                if (Random.value < 0.5f) _legAmpL = 0.45f; else _legAmpR = 0.45f;
            }
        }

        private void Update()
        {
            if (_alive && _moving) _phase += _phaseRate * Time.deltaTime;

            if (!_bledGrind && _breakable != null && _breakable.IsGrinding)
            {
                _bledGrind = true;
                if (_alive) Die(_rb.linearVelocity);
            }
        }

        private void FixedUpdate()
        {
            if (!_alive) return;

            Vector3 v = _rb.linearVelocity;
            Vector3 flat = new(v.x, 0f, v.z);
            if ((flat - _commanded).sqrMagnitude > _hitSpeedChange * _hitSpeedChange || v.y > _hitSpeedChange)
            {
                Die(flat);
                return;
            }

            if (_moving)
            {
                SteerOnRoad();
                _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, Quaternion.LookRotation(_heading), 90f * Time.fixedDeltaTime));
            }
            _commanded = _moving ? _heading * _speed : Vector3.zero;
            _rb.linearVelocity = new Vector3(_commanded.x, v.y, _commanded.z);
        }

        private void SteerOnRoad()
        {
            if (_chunk == null) return;
            Bounds road = _chunk.WorldBounds;
            float x = _rb.position.x;
            if (x < road.min.x + _edgeMargin && _heading.x < 0f) _heading.x = -_heading.x;
            else if (x > road.max.x - _edgeMargin && _heading.x > 0f) _heading.x = -_heading.x;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_alive || !collision.gameObject.CompareTag("Car")) return;
            Vector3 away = transform.position - collision.transform.position;
            away.y = 0f;
            Die(away);
        }

        private void OnObjectHit(GameObject target)
        {
            if (_alive && target == gameObject) Die(_rb.linearVelocity);
        }

        private void Die(Vector3 away)
        {
            _alive = false;
            _deathTime = Time.time;
            _rb.constraints = RigidbodyConstraints.None;
            _rb.maxAngularVelocity = 20f;
            _rb.AddTorque(Random.onUnitSphere * Random.Range(5f, 10f), ForceMode.VelocityChange);

            bool grinding = _breakable != null && _breakable.IsGrinding;
            Bleed(grinding ? _grindBlood : _hitBlood, grinding ? 1.4f : 1f, away);
        }

        private void Bleed(GameObject prefab, float size, Vector3 away)
        {
            if (prefab == null) return;
            Vector3 at = _spine2 != null ? _spine2.position : transform.position + Vector3.up * transform.lossyScale.y;
            Vector3 dir = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
            GameObject fx = Instantiate(prefab, at, Quaternion.LookRotation(dir));
            fx.transform.localScale = prefab.transform.localScale * (transform.lossyScale.y * _bloodScale * size);
            Destroy(fx, 3f);
        }

        #region Procedural pose
        private void LateUpdate()
        {
            if (_posed == null || _model == null) return;
            if (_alive && _body != null && !_body.isVisible) return;

            for (int i = 0; i < _posed.Length; i++)
                if (_posed[i] != null) _posed[i].localRotation = _rest[i];
            if (_hips != null) _hips.localPosition = _hipsRest;

            float t = Time.time + _seed;
            if (_alive) PoseWalk(t);
            else PoseDead(t);
        }

        private void PoseWalk(float t)
        {
            Vector3 F = _model.forward, U = _model.up, R = _model.right;
            float walk = _moving ? 1f : 0f;
            float s = Mathf.Sin(_phase);

            if (_hips != null)
            {
                _hips.localPosition = _hipsRest + Vector3.down * (Mathf.Abs(s) * 0.035f * walk);
                Turn(_hips, F, s * 5f * walk + Mathf.Sin(t * 0.9f) * 3f);
                Turn(_hips, U, s * 6f * walk);
            }
            Turn(_spine1, R, _hunch * 0.3f + Mathf.Sin(t * 1.3f) * 2f);
            Turn(_spine2, R, _hunch * 0.35f);
            Turn(_spine2, F, _lean - s * 4f * walk);
            Turn(_spine3, R, _hunch * 0.35f);
            Turn(_neck, R, -_hunch * 0.55f);
            Turn(_head, F, _headTilt + Mathf.Sin(t * 1.7f) * 6f);
            Turn(_head, R, 8f + Mathf.Sin(t * 2.3f) * 4f);
            Turn(_jaw, R, 10f + Mathf.Sin(t * 3.1f) * 8f);

            Arm(_shoulderL, _elbowL, _handL, -1f, _reachL, t, 0f, walk);
            Arm(_shoulderR, _elbowR, _handR, 1f, _reachR, t, 1.9f, walk);

            Leg(_upperLegL, _lowerLegL, _ankleL, _ballL, -1f, _phase, _legAmpL * walk);
            Leg(_upperLegR, _lowerLegR, _ankleR, _ballR, 1f, _phase + Mathf.PI, _legAmpR * walk);
        }

        private void Arm(Transform shoulder, Transform elbow, Transform hand, float side, bool reach, float t, float ph, float walk)
        {
            if (shoulder == null || elbow == null || hand == null) return;
            Vector3 F = _model.forward, U = _model.up, S = _model.right * side;
            Vector3 upper, fore;
            if (reach)
            {
                float sway = Mathf.Sin(t * 1.9f + ph) * 0.12f;
                upper = F + U * (-0.15f + sway) + S * (0.2f + Mathf.Sin(t * 1.3f + ph) * 0.06f);
                fore  = F + U * (-0.3f + sway * 1.5f) + S * 0.02f;
            }
            else
            {
                float swing = -Mathf.Sin(_phase + (side < 0f ? 0f : Mathf.PI)) * 0.3f * walk;
                upper = -U + S * 0.18f + F * (0.1f + swing);
                fore  = -U + S * 0.05f + F * (0.3f + swing);
            }
            Aim(shoulder, elbow, upper);
            Aim(elbow, hand, fore);
        }

        private void Leg(Transform upper, Transform lower, Transform ankle, Transform ball, float side, float ph, float amp)
        {
            if (upper == null || lower == null || ankle == null) return;
            Vector3 F = _model.forward, U = _model.up, R = _model.right;
            float swing = Mathf.Sin(ph) * 24f * amp;
            float knee  = Mathf.Max(0f, Mathf.Cos(ph)) * 38f * amp + 4f;
            Vector3 down = -U + R * (side * 0.06f);
            Aim(upper, lower, Quaternion.AngleAxis(-swing, R) * down);
            Aim(lower, ankle, Quaternion.AngleAxis(-swing + knee, R) * down);
            if (ball != null) Aim(ankle, ball, F - U * 0.6f);
        }

        private void PoseDead(float t)
        {
            Vector3 F = _model.forward, U = _model.up, R = _model.right;
            float f = 1f - Mathf.Clamp01((Time.time - _deathTime) / _flailTime);
            float w = t * 14f;

            Turn(_spine1, R, -10f);
            Turn(_spine2, R, -15f + Mathf.Sin(w * 0.7f) * 15f * f);
            Turn(_neck, R, -20f);
            Turn(_head, F, _headTilt * 1.5f);
            Turn(_jaw, R, 25f);

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float a = w + i * 1.7f;
                Vector3 S = R * side;
                if (i == 0) Flail(_shoulderL, _elbowL, _handL);
                else Flail(_shoulderR, _elbowR, _handR);

                float kick = Mathf.Sin(a * 1.2f) * 55f * f;
                Vector3 down = -U + S * 0.45f;
                Transform up = i == 0 ? _upperLegL : _upperLegR, low = i == 0 ? _lowerLegL : _lowerLegR, ank = i == 0 ? _ankleL : _ankleR;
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

        private static void Turn(Transform bone, Vector3 axis, float angle)
        {
            if (bone != null) bone.rotation = Quaternion.AngleAxis(angle, axis) * bone.rotation;
        }

        private static void Aim(Transform bone, Transform child, Vector3 dir)
        {
            Vector3 cur = child.position - bone.position;
            if (cur.sqrMagnitude < 1e-8f || dir.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(cur, dir) * bone.rotation;
        }
        #endregion
    }
}
