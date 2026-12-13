using sungwook;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Hyunwoo.Sound
{
    // 자동차 소리. CarMovement(CHO 폴더)는 그대로 두고 속도·입력 값을 읽어서 냄
    //  엔진 루프   : 항상. 속도에 따라 피치·볼륨이 올라감 (부스터 중엔 더)
    //  바람 루프   : 빠를수록 커짐
    //  스키드 루프 : 좌우로 가다가 반대로 꺾을 때 (서부 스테이지는 모래 위 미끄러짐, 손을 떼도 미끄러지는 동안 남)
    //  드리프트    : 빠르게 달리다 크게 반대로 꺾는 순간 한 번
    //  가속        : W를 누르는 순간 한 번
    //  클랙슨      : Space
    // 일시정지(timeScale 0) 중에는 루프가 꺼짐
    public class CarSounds : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;

        [Header("엔진")]
        [SerializeField] private Vector2 enginePitch = new(0.8f, 1.6f);
        [SerializeField] private Vector2 engineVolume = new(0.55f, 1f);
        [SerializeField] private float boostPitchAdd = 0.15f;

        [Header("바람")]
        [Tooltip("속도 비율(최저~최고)이 이 값 이상일 때부터 바람 소리가 들림")]
        [SerializeField, Range(0f, 1f)] private float windStart = 0.2f;

        [Header("스키드 · 드리프트")]
        [Tooltip("옆으로 가는 속도 비율이 이 이상일 때 반대로 꺾으면 스키드")]
        [SerializeField, Range(0f, 1f)] private float skidMinSide = 0.2f;
        [Tooltip("드리프트 한 번 소리: 옆 속도 비율이 이 이상에서 반대로 꺾고, 속도 비율이 driftMinSpeed 이상일 때")]
        [SerializeField, Range(0f, 1f)] private float driftMinSide = 0.6f;
        [SerializeField, Range(0f, 1f)] private float driftMinSpeed = 0.35f;
        [SerializeField, Min(0f)] private float driftCooldown = 1.2f;

        [Header("가속")]
        [Tooltip("W를 눌렀을 때 속도 비율이 이 값보다 낮을 때만 (이미 최고속이면 안 남)")]
        [SerializeField, Range(0f, 1f)] private float accelMaxSpeed = 0.85f;
        [SerializeField, Min(0f)] private float accelCooldown = 1.5f;

        [Header("클랙슨")]
        [SerializeField] private bool hornOnSpace = true;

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
            if (bank == null) { enabled = false; return; }

            _audio = GameAudio.Ensure(bank);
            _engine = new LoopVoice(transform, "Engine Loop", bank.engineLoop, bank.sfxGroup);
            _wind = new LoopVoice(transform, "Wind Loop", bank.windLoop, bank.sfxGroup);
            _skid = new LoopVoice(transform, "Skid Loop", bank.tireSkidLoop, bank.sfxGroup);
        }

        private void Update()
        {
            if (_audio == null) return;
            if (_car == null) _car = CarMovement.instance;

            float dt = Time.unscaledDeltaTime;
            // 카운트다운 중(멈춰 있음)에도 엔진 공회전·W 가속음은 남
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

            // 엔진
            float pitch = Mathf.Lerp(enginePitch.x, enginePitch.y, _smoothSpeed) + (_car.IsBoosting ? boostPitchAdd : 0f);
            _engine.Tick(Mathf.Lerp(engineVolume.x, engineVolume.y, _smoothSpeed), pitch, 0.3f, 0.3f, dt);

            // 바람
            float wind = Mathf.InverseLerp(windStart, 1f, _smoothSpeed);
            _wind.Tick(wind * wind + (_car.IsBoosting ? 0.25f : 0f), 0.9f + 0.2f * _smoothSpeed, 0.3f, 0.5f, dt);

            UpdateSkid(dt);
            UpdateAccelerate();

            if (hornOnSpace && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                _audio.Play(bank.horn);
        }

        private void UpdateSkid(float dt)
        {
            float input = _car.InputX;
            float side = _car.SideRatio;
            bool steering = Mathf.Abs(input) > 0.1f;
            bool reversing = steering && Mathf.Abs(side) > skidMinSide && Mathf.Sign(input) != Mathf.Sign(side);

            bool desert = ChunkManager.Instance != null && ChunkManager.Instance.CurrentStage != null
                          && ChunkManager.Instance.CurrentStage.location == Locations.Desert;
            _skid.SetClip(desert && bank.sandSkidLoop.HasClip ? bank.sandSkidLoop.First : bank.tireSkidLoop.First);

            // 모래 위에선 손을 떼도(미끄러지는 동안) 소리가 남
            bool sliding = desert && !steering && Mathf.Abs(side) > skidMinSide;
            float target = reversing ? Mathf.Abs(side) : sliding ? Mathf.Abs(side) * 0.7f : 0f;
            _skid.Tick(target * Mathf.Lerp(0.5f, 1f, _smoothSpeed), 0.95f + 0.1f * _smoothSpeed, 0.05f, 0.2f, dt);

            if (reversing && !_wasReversing && Mathf.Abs(side) >= driftMinSide && _smoothSpeed >= driftMinSpeed
                && Time.unscaledTime - _lastDrift > driftCooldown)
            {
                _lastDrift = Time.unscaledTime;
                _audio.Play(bank.drift);
            }
            _wasReversing = reversing;
        }

        private void UpdateAccelerate()
        {
            bool accelerating = _car.InputY > 0.5f;
            if (accelerating && !_wasAccelerating && _smoothSpeed < accelMaxSpeed
                && Time.unscaledTime - _lastAccel > accelCooldown)
            {
                _lastAccel = Time.unscaledTime;
                _audio.Play(bank.accelerate);
            }
            _wasAccelerating = accelerating;
        }
    }
}
