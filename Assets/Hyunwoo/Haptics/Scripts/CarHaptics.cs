using System;
using System.Collections.Generic;
using Hyunwoo.Sound;
using Hyunwoo.Zombies;
using UnityEngine;

namespace Hyunwoo.Haptics
{
    /// <summary>
    /// 차 진동: 달릴 때(속도 비례 + 노면 덜덜), 방향 전환(톡 / 미끄러지며 꺾으면 더 세게 + 스키드),
    /// 부스터(시작 쾅 + 켜져 있는 동안 웅웅), 부딪힐 때(차가 직접 친 것 / 기어·TNT·미니건으로 부순 것).
    /// 팀원 코드는 안 건드리고 CarMovement 값과 ComboSystem.ObjectHit, CarCollisionRelay(Hyunwoo/Sound)만 읽음.
    /// </summary>
    public class CarHaptics : MonoBehaviour
    {
        [Header("달릴 때 (계속)")]
        [Tooltip("묵직한 모터: 최저속 → 최고속")]
        [SerializeField] private Vector2 _driveLow = new(0.03f, 0.1f);
        [Tooltip("노면 덜덜 (가벼운 모터, 최고속일 때 최대)")]
        [SerializeField, Range(0f, 1f)] private float _roadTexture = 0.06f;
        [Tooltip("노면 덜덜 빠르기: 최저속 → 최고속")]
        [SerializeField] private Vector2 _roadRate = new(5f, 16f);
        [Tooltip("3·2·1 카운트다운 동안 공회전")]
        [SerializeField, Range(0f, 1f)] private float _countdownIdle = 0.04f;

        [Header("방향 전환")]
        [Tooltip("스틱/키를 이만큼 넘기면 꺾기 시작으로 봄")]
        [SerializeField, Range(0f, 1f)] private float _steerOn = 0.4f;
        [Tooltip("이 아래로 돌아오면 꺾기 끝")]
        [SerializeField, Range(0f, 1f)] private float _steerOff = 0.2f;
        [SerializeField] private HapticPulse _steerTick = new(0.04f, 0.2f, 0.07f);
        [Tooltip("옆으로 미끄러지던 반대 방향으로 꺾을 때")]
        [SerializeField] private HapticPulse _steerFlip = new(0.2f, 0.45f, 0.13f);
        [Tooltip("옆 속도 비율이 이 이상인데 반대로 꺾으면 '방향 전환(세게)' + 스키드")]
        [SerializeField, Range(0f, 1f)] private float _flipMinSide = 0.25f;
        [SerializeField, Min(0f)] private float _steerCooldown = 0.1f;
        [Tooltip("스키드 중 (옆 속도 비율 1 기준): x = 묵직, y = 찌릿")]
        [SerializeField] private Vector2 _skid = new(0.06f, 0.28f);

        [Header("부스터")]
        [Tooltip("Shift 부스터(Boosterr) 켤 때")]
        [SerializeField] private HapticPulse _boostKick = new(0.9f, 0.7f, 0.35f);
        [Tooltip("그 밖의 부스터(이상한 부스터 노드 등)가 켜질 때")]
        [SerializeField] private HapticPulse _boostKickMinor = new(0.4f, 0.25f, 0.18f);
        [SerializeField, Min(0f)] private float _boostKickCooldown = 0.6f;
        [SerializeField, Min(0f)] private float _boostKickMinorCooldown = 1.2f;
        [Tooltip("부스터 켜져 있는 동안: x = 묵직, y = 찌릿")]
        [SerializeField] private Vector2 _boostHold = new(0.16f, 0.06f);
        [Tooltip("부스터 웅웅거림 (묵직한 모터에 더해짐)")]
        [SerializeField, Range(0f, 1f)] private float _boostThrob = 0.06f;
        [SerializeField, Min(0f)] private float _boostThrobRate = 9f;
        [SerializeField, Min(0.01f)] private float _boostFadeIn = 0.15f;
        [SerializeField, Min(0.01f)] private float _boostFadeOut = 0.3f;
        [Tooltip("부스터가 오래 이어지면 이 비율까지 줄어듦 (계속 붕붕거려 손이 저리지 않게)")]
        [SerializeField, Range(0f, 1f)] private float _boostSustain = 0.45f;
        [Tooltip("부스터 시작 후 이 시간(초)이 지나면 줄어들기 시작 → 1초 동안 sustain까지")]
        [SerializeField, Min(0f)] private float _boostSustainAfter = 0.6f;

        [Header("부딪힐 때")]
        [SerializeField] private HapticPulse _hitLight = new(0.5f, 0.35f, 0.14f);
        [SerializeField] private HapticPulse _hitHeavy = new(1f, 0.65f, 0.28f);
        [SerializeField] private HapticPulse _hitZombie = new(0.3f, 0.12f, 0.1f);
        [Tooltip("같은 프레임에 차로 여러 개 치면 하나당 더해지는 세기")]
        [SerializeField, Range(0f, 1f)] private float _hitPerExtra = 0.1f;
        [Tooltip("기어·TNT·미니건 등으로 부순 것 (차가 직접 안 닿음). 한 프레임에 여러 개면 커짐")]
        [SerializeField] private HapticPulse _hitRemote = new(0.14f, 0.12f, 0.06f);
        [SerializeField, Range(0f, 1f)] private float _remotePerExtra = 0.07f;
        [SerializeField, Range(0f, 1f)] private float _remoteMax = 0.6f;
        [Tooltip("연달아 부딪힐수록 약해지는 정도 (한동안 안 부딪히다 치면 다시 원래 세기)")]
        [SerializeField, Min(0f)] private float _hitFatigue = 0.2f;
        [Tooltip("연타로 약해져도 이 비율 아래로는 안 내려감")]
        [SerializeField, Range(0f, 1f)] private float _hitMinScale = 0.35f;
        [Tooltip("연타 누적이 빠지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _hitFatigueTime = 0.6f;
        [Tooltip("이름에 이 글자가 들어간 장애물은 강충돌 (나머지는 약충돌)")]
        [SerializeField] private string[] _heavyKeywords =
        {
            "PhoneBooth", "ConcreteBarrier", "BufferStop", "Outhouse",
            "Taxi", "PoliceCar", "Van", "VendingMachine", "Fridge", "Turnstile", "West_Safe",
        };

        private CarMovement _car;
        private CarCollisionRelay _relay;
        private readonly HashSet<int> _hitByCar = new();

        private float _smoothSpeed;
        private float _roadPhase;
        private int _steerDir;
        private float _lastSteerPulse = -999f;
        private Boosterr _mainBooster;
        private bool _wasBoosting;
        private bool _wasMainBoosting;
        private float _boostStart;
        private float _boostLevel;
        private float _lastBoostKick = -999f;

        private HapticPulse _frameCarHit;
        private int _frameCarHits;
        private int _frameRemoteHits;
        private float _hitHeat;

        private void OnEnable()
        {
            ComboSystem.ObjectHit += OnObjectHit;
        }

        private void OnDisable()
        {
            ComboSystem.ObjectHit -= OnObjectHit;
            Unhook();
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Drive, 0f, 0f);
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Skid, 0f, 0f);
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Boost, 0f, 0f);
        }

        private void Update()
        {
            HookCar();

            float dt = Time.unscaledDeltaTime;
            bool running = _car != null && _car.isActiveAndEnabled && Time.timeScale > 0f;

            if (!running)
            {
                bool idle = _car != null && RunCountdown.IsCounting;
                GamepadHaptics.SetLayer(GamepadHaptics.Layer.Drive, idle ? _countdownIdle : 0f, 0f);
                GamepadHaptics.SetLayer(GamepadHaptics.Layer.Skid, 0f, 0f);
                GamepadHaptics.SetLayer(GamepadHaptics.Layer.Boost, 0f, 0f);
                _smoothSpeed = 0f;
                _boostLevel = 0f;
                _wasBoosting = false;
                _wasMainBoosting = false;
                _steerDir = 0;
                return;
            }

            UpdateDrive(dt);
            UpdateSteer(dt);
            UpdateBoost(dt);
        }

        private void LateUpdate()
        {
            _hitHeat *= Mathf.Exp(-Time.unscaledDeltaTime / _hitFatigueTime);
            float scale = Mathf.Max(_hitMinScale, 1f / (1f + _hitFatigue * _hitHeat));

            if (_frameCarHits > 0)
            {
                float extra = _hitPerExtra * (_frameCarHits - 1);
                GamepadHaptics.Pulse(new HapticPulse(
                    (_frameCarHit.low + extra) * scale,
                    (_frameCarHit.high + extra * 0.5f) * scale,
                    _frameCarHit.duration));
            }

            if (_frameRemoteHits > 0)
            {
                float extra = _remotePerExtra * (_frameRemoteHits - 1);
                GamepadHaptics.Pulse(new HapticPulse(
                    Mathf.Min(_remoteMax, _hitRemote.low + extra) * scale,
                    Mathf.Min(_remoteMax, _hitRemote.high + extra * 0.5f) * scale,
                    _hitRemote.duration + Mathf.Min(0.15f, 0.02f * (_frameRemoteHits - 1))));
            }

            // 이번 프레임 것은 다음 충돌부터 약하게 (방금 친 건 원래 세기 그대로)
            _hitHeat += _frameCarHits + 0.3f * _frameRemoteHits;

            _frameCarHit = default;
            _frameCarHits = 0;
            _frameRemoteHits = 0;
        }

        private void UpdateDrive(float dt)
        {
            float speed = Mathf.InverseLerp(_car.MinSpeed, Mathf.Max(_car.MinSpeed + 0.01f, _car.TopSpeed), _car.CurrentSpeed);
            if (_car.IsBoosting) speed = 1f;
            _smoothSpeed = Mathf.MoveTowards(_smoothSpeed, Mathf.Clamp01(speed), dt * 2f);

            _roadPhase += dt * Mathf.Lerp(_roadRate.x, _roadRate.y, _smoothSpeed);
            float bumpLow = Mathf.PerlinNoise(_roadPhase * 0.5f, 0.31f);
            float bumpHigh = Mathf.Clamp01(Mathf.PerlinNoise(_roadPhase, 7.7f) * 1.6f - 0.4f);

            float low = Mathf.Lerp(_driveLow.x, _driveLow.y, _smoothSpeed) * (0.75f + 0.5f * bumpLow);
            float high = _roadTexture * _smoothSpeed * bumpHigh;
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Drive, low, high);
        }

        private void UpdateSteer(float dt)
        {
            float input = _car.InputX;
            float side = _car.SideRatio;
            float abs = Mathf.Abs(input);

            int dir = _steerDir;
            if (abs >= _steerOn) dir = input > 0f ? 1 : -1;
            else if (abs < _steerOff) dir = 0;

            if (dir != 0 && dir != _steerDir && Time.unscaledTime - _lastSteerPulse >= _steerCooldown)
            {
                // 아직 반대쪽으로 미끄러지는 중에 꺾었으면 '진짜 방향 전환'이라 더 세게
                bool flip = Mathf.Abs(side) >= _flipMinSide && Mathf.Sign(side) != dir;
                GamepadHaptics.Pulse(flip ? _steerFlip : _steerTick);
                _lastSteerPulse = Time.unscaledTime;
            }
            _steerDir = dir;

            // 꺾는 방향과 반대로 미끄러지는 동안 스키드 (CarSounds 스키드와 같은 기준)
            bool steering = abs > 0.1f;
            bool reversing = steering && Mathf.Abs(side) > _flipMinSide && Mathf.Sign(input) != Mathf.Sign(side);
            float skid = reversing ? Mathf.Abs(side) * Mathf.Lerp(0.5f, 1f, _smoothSpeed) : 0f;
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Skid, _skid.x * skid, _skid.y * skid);
        }

        private void UpdateBoost(float dt)
        {
            float now = Time.unscaledTime;
            bool boosting = _car.IsBoosting;
            bool mainBoosting = _mainBooster != null && _mainBooster.IsBoosting;

            // Shift 부스터는 다른 부스터 도중에 켜도 쾅
            if (mainBoosting && !_wasMainBoosting && now - _lastBoostKick >= _boostKickCooldown)
            {
                GamepadHaptics.Pulse(_boostKick);
                _lastBoostKick = now;
                _boostStart = now;
            }
            else if (boosting && !_wasBoosting)
            {
                bool main = mainBoosting || _mainBooster == null;
                if (now - _lastBoostKick >= (main ? _boostKickCooldown : _boostKickMinorCooldown))
                {
                    GamepadHaptics.Pulse(main ? _boostKick : _boostKickMinor);
                    _lastBoostKick = now;
                }
                _boostStart = now;
            }
            _wasBoosting = boosting;
            _wasMainBoosting = mainBoosting;

            _boostLevel = Mathf.MoveTowards(_boostLevel, boosting ? 1f : 0f, dt / (boosting ? _boostFadeIn : _boostFadeOut));
            float sustain = Mathf.Lerp(1f, _boostSustain, Mathf.Clamp01(now - _boostStart - _boostSustainAfter));
            float level = _boostLevel * sustain;
            float throb = _boostThrob * (0.5f + 0.5f * Mathf.Sin(now * _boostThrobRate * Mathf.PI * 2f));
            GamepadHaptics.SetLayer(GamepadHaptics.Layer.Boost, (_boostHold.x + throb) * level, _boostHold.y * level);
        }

        private void HookCar()
        {
            if (_car == CarMovement.instance) return;

            Unhook();
            _car = CarMovement.instance;
            _hitByCar.Clear();
            _hitHeat = 0f;
            if (_car == null) return;

            _mainBooster = _car.GetComponentInParent<Boosterr>();
            if (_mainBooster == null) _mainBooster = FindAnyObjectByType<Boosterr>();

            Rigidbody body = _car.GetComponentInParent<Rigidbody>();
            if (body == null) return;
            if (!body.TryGetComponent(out _relay)) _relay = body.gameObject.AddComponent<CarCollisionRelay>();
            _relay.Hit += OnCarCollision;
        }

        private void Unhook()
        {
            if (_relay != null) _relay.Hit -= OnCarCollision;
            _relay = null;
            _car = null;
            _mainBooster = null;
        }

        private void OnCarCollision(Collision collision)
        {
            if (collision.rigidbody == null) return;

            GameObject target = ObstacleRoot(collision.rigidbody.gameObject);
            if (target == null) return;
            if (_hitByCar.Count > 4000) _hitByCar.Clear();
            if (!_hitByCar.Add(target.GetInstanceID())) return;

            HapticPulse pulse = IsZombie(target) ? _hitZombie : IsHeavy(target.name) ? _hitHeavy : _hitLight;
            if (_frameCarHits == 0 || pulse.low > _frameCarHit.low) _frameCarHit = pulse;
            _frameCarHits++;
        }

        private void OnObjectHit(GameObject target)
        {
            if (target == null) return;
            // 차가 직접 친 건 OnCarCollision 쪽이 더 세게 울리고, 펄스는 센 것 하나만 쓰이니 여기서는 그냥 셈
            _frameRemoteHits++;
        }

        private bool IsHeavy(string objectName)
        {
            foreach (string keyword in _heavyKeywords)
                if (!string.IsNullOrEmpty(keyword) && objectName.Contains(keyword, StringComparison.Ordinal))
                    return true;
            return false;
        }

        private static GameObject ObstacleRoot(GameObject hit)
        {
            BreakableObject breakable = hit.GetComponentInParent<BreakableObject>();
            if (breakable != null) return breakable.gameObject;
            KillObject kill = hit.GetComponentInParent<KillObject>();
            return kill != null ? kill.gameObject : null;
        }

        private static bool IsZombie(GameObject target)
        {
            return target.GetComponentInParent<ZombieWalker>() != null || target.name.StartsWith("Zmb_", StringComparison.Ordinal);
        }
    }
}
