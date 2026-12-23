using sungwook;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class CarSounds : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;

        [Header("엔진")]
        [SerializeField, FormerlySerializedAs("enginePitch")] private Vector2 _enginePitch = new(0.8f, 1.6f);
        [SerializeField, FormerlySerializedAs("engineVolume")] private Vector2 _engineVolume = new(0.55f, 1f);
        [SerializeField, FormerlySerializedAs("boostPitchAdd")] private float _boostPitchAdd = 0.15f;

        [Header("바람")]
        [Tooltip("속도 비율(최저~최고)이 이 값 이상일 때부터 바람 소리가 들림")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("windStart")] private float _windStart = 0.2f;

        [Header("스키드 · 드리프트")]
        [Tooltip("옆으로 가는 속도 비율이 이 이상일 때 반대로 꺾으면 스키드")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("skidMinSide")] private float _skidMinSide = 0.2f;
        [Tooltip("드리프트 한 번 소리: 옆 속도 비율이 이 이상에서 반대로 꺾고, 속도 비율이 driftMinSpeed 이상일 때")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("driftMinSide")] private float _driftMinSide = 0.6f;
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("driftMinSpeed")] private float _driftMinSpeed = 0.35f;
        [SerializeField, Min(0f), FormerlySerializedAs("driftCooldown")] private float _driftCooldown = 1.2f;

        [Header("가속")]
        [Tooltip("W를 눌렀을 때 속도 비율이 이 값보다 낮을 때만 (이미 최고속이면 안 남)")]
        [SerializeField, Range(0f, 1f), FormerlySerializedAs("accelMaxSpeed")] private float _accelMaxSpeed = 0.85f;
        [SerializeField, Min(0f), FormerlySerializedAs("accelCooldown")] private float _accelCooldown = 1.5f;

        [Header("클랙슨")]
        [SerializeField, FormerlySerializedAs("hornOnSpace")] private bool _hornOnSpace = true;

        private GameAudio _audio;
        private CarMovement _car;
        private LoopVoice _engine;
        private LoopVoice _wind;
        private LoopVoice _skid;
        private float _smoothSpeed;
        private bool _wasReversing;
        private bool _wasAccelerating;
        private float _lastDrift = -999f;
        private float _lastAccel = -999f;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }

            _audio = GameAudio.Ensure(_bank);
            _engine = new LoopVoice(transform, "Engine Loop", _bank.engineLoop, _bank.sfxGroup);
            _wind = new LoopVoice(transform, "Wind Loop", _bank.windLoop, _bank.sfxGroup);
            _skid = new LoopVoice(transform, "Skid Loop", _bank.tireSkidLoop, _bank.sfxGroup);
        }

        private void Update()
        {
            if (_audio == null) return;
            if (_car == null) _car = CarMovement.instance;

            float dt = Time.unscaledDeltaTime;
            bool running = _car != null && _car.isActiveAndEnabled && (Time.timeScale > 0f || RunCountdown.IsCounting);

            if (!running)
            {
                _engine.Tick(0f, 1f, 0.2f, 0.25f, dt);
                _wind.Tick(0f, 1f, 0.2f, 0.25f, dt);
                _skid.Tick(0f, 1f, 0.05f, 0.15f, dt);
                return;
            }

            float speed = Mathf.InverseLerp(_car.MinSpeed, Mathf.Max(_car.MinSpeed + 0.01f, _car.TopSpeed), _car.CurrentSpeed);
            if (_car.IsBoosting) speed = Mathf.Max(speed, 1f);
            _smoothSpeed = Mathf.MoveTowards(_smoothSpeed, Mathf.Clamp01(speed), dt * 2f);

            float pitch = Mathf.Lerp(_enginePitch.x, _enginePitch.y, _smoothSpeed) + (_car.IsBoosting ? _boostPitchAdd : 0f);
            _engine.Tick(Mathf.Lerp(_engineVolume.x, _engineVolume.y, _smoothSpeed), pitch, 0.3f, 0.3f, dt);

            float wind = Mathf.InverseLerp(_windStart, 1f, _smoothSpeed);
            _wind.Tick(wind * wind + (_car.IsBoosting ? 0.25f : 0f), 0.9f + 0.2f * _smoothSpeed, 0.3f, 0.5f, dt);

            UpdateSkid(dt);
            UpdateAccelerate();

            if (_hornOnSpace && Time.timeScale > 0f && HornPressed())
                _audio.Play(_bank.horn);
        }

        // 클랙슨: 키보드 Space, 게임패드 Y
        private static bool HornPressed()
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
            return Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame;
        }

        private void UpdateSkid(float dt)
        {
            float input = _car.InputX;
            float side = _car.SideRatio;
            bool steering = Mathf.Abs(input) > 0.1f;
            bool reversing = steering && Mathf.Abs(side) > _skidMinSide && Mathf.Sign(input) != Mathf.Sign(side);

            bool desert = ChunkManager.Instance != null && ChunkManager.Instance.CurrentStage != null
                          && ChunkManager.Instance.CurrentStage.location == Locations.Desert;
            _skid.SetClip(desert && _bank.sandSkidLoop.HasClip ? _bank.sandSkidLoop.First : _bank.tireSkidLoop.First);

            bool sliding = desert && !steering && Mathf.Abs(side) > _skidMinSide;
            float target = reversing ? Mathf.Abs(side) : sliding ? Mathf.Abs(side) * 0.7f : 0f;
            _skid.Tick(target * Mathf.Lerp(0.5f, 1f, _smoothSpeed), 0.95f + 0.1f * _smoothSpeed, 0.05f, 0.2f, dt);

            if (reversing && !_wasReversing && Mathf.Abs(side) >= _driftMinSide && _smoothSpeed >= _driftMinSpeed
                && Time.unscaledTime - _lastDrift > _driftCooldown)
            {
                _lastDrift = Time.unscaledTime;
                _audio.Play(_bank.drift);
            }
            _wasReversing = reversing;
        }

        private void UpdateAccelerate()
        {
            bool accelerating = _car.InputY > 0.5f;
            if (accelerating && !_wasAccelerating && _smoothSpeed < _accelMaxSpeed
                && Time.unscaledTime - _lastAccel > _accelCooldown)
            {
                _lastAccel = Time.unscaledTime;
                _audio.Play(_bank.accelerate);
            }
            _wasAccelerating = accelerating;
        }
    }
}
