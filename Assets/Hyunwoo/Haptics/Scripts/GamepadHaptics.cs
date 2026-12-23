using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Hyunwoo.Haptics
{
    /// <summary>짧게 한 번 울리는 진동. low = 왼쪽 묵직한 모터, high = 오른쪽 가벼운(찌릿한) 모터.</summary>
    [Serializable]
    public struct HapticPulse
    {
        [Range(0f, 1f)] public float low;
        [Range(0f, 1f)] public float high;
        [Min(0f)] public float duration;

        public HapticPulse(float low, float high, float duration)
        {
            this.low = low;
            this.high = high;
            this.duration = duration;
        }

        public HapticPulse Scaled(float scale) => new(low * scale, high * scale, duration);
    }

    /// <summary>
    /// 게임패드 진동을 한 곳에서 섞어서 보낸다.
    /// 계속 울리는 진동(주행·스키드·부스터)은 레이어로 더하고, 짧은 진동(충돌·버튼)은 펄스로 얹는다.
    /// Assets/Hyunwoo 아래 씬이 열리면 자동으로 생기고(Resources/GamepadHaptics 프리팹이 있으면 그걸로) 씬을 넘어 유지된다.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class GamepadHaptics : MonoBehaviour
    {
        public enum Layer { Drive, Skid, Boost }

        private const string PrefabPath = "GamepadHaptics";
        private const string ScenePrefix = "Assets/Hyunwoo/";
        private const string EnabledKey = "Haptics.Enabled";
        private const int LayerCount = 3;

        [Tooltip("전체 진동 세기 배율")]
        [SerializeField, Range(0f, 2f)] private float _intensity = 1f;

        [Header("버튼")]
        [Tooltip("게임패드로 버튼 사이를 옮겨 다닐 때")]
        [SerializeField] private HapticPulse _uiSelect = new(0.05f, 0.22f, 0.06f);
        [Tooltip("버튼을 눌렀을 때")]
        [SerializeField] private HapticPulse _uiClick = new(0.3f, 0.4f, 0.1f);

        public static GamepadHaptics Instance { get; private set; }

        /// <summary>진동 켜기/끄기 (저장됨). 설정 UI에서 쓰면 됨.</summary>
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(EnabledKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(EnabledKey, value ? 1 : 0);
                _enabledCache = value;
            }
        }

        private static bool? _enabledCache;

        private struct ActivePulse
        {
            public float low;
            public float high;
            public float start;
            public float duration;
        }

        private readonly Vector2[] _layers = new Vector2[LayerCount];
        private readonly List<ActivePulse> _pulses = new();
        private Gamepad _pad;
        private Vector2 _sent;
        private bool _hasSent;

        public static void Pulse(HapticPulse pulse)
        {
            if (Instance != null) Instance.AddPulse(pulse);
        }

        public static void SetLayer(Layer layer, float low, float high)
        {
            if (Instance != null) Instance._layers[(int)layer] = new Vector2(Mathf.Clamp01(low), Mathf.Clamp01(high));
        }

        public static void UiSelect()
        {
            if (Instance != null) Instance.AddPulse(Instance._uiSelect);
        }

        public static void UiClick()
        {
            if (Instance != null) Instance.AddPulse(Instance._uiClick);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            _enabledCache = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryCreate(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryCreate(scene);
        }

        private static void TryCreate(Scene scene)
        {
            if (Instance != null) return;
            if (string.IsNullOrEmpty(scene.path) || !scene.path.StartsWith(ScenePrefix, StringComparison.Ordinal)) return;

            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            GameObject go;
            if (prefab != null)
            {
                go = Instantiate(prefab);
                go.name = prefab.name;
            }
            else
            {
                go = new GameObject("GamepadHaptics");
                go.AddComponent<GamepadHaptics>();
                go.AddComponent<CarHaptics>();
                go.AddComponent<UiHaptics>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            StopMotors();
        }

        private void OnDisable()
        {
            StopMotors();
        }

        private void OnApplicationQuit()
        {
            StopMotors();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) StopMotors();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) StopMotors();
        }

        private void AddPulse(HapticPulse pulse)
        {
            if (pulse.duration <= 0f || pulse.low <= 0f && pulse.high <= 0f) return;
            if (_pulses.Count > 32) _pulses.RemoveAt(0);

            _pulses.Add(new ActivePulse
            {
                low = Mathf.Clamp01(pulse.low),
                high = Mathf.Clamp01(pulse.high),
                start = Time.unscaledTime,
                duration = pulse.duration,
            });
        }

        private void LateUpdate()
        {
            Vector2 target = Vector2.zero;
            for (int i = 0; i < LayerCount; i++) target += _layers[i];

            // 펄스는 겹치면 가장 센 것 하나만 (세게 쌓여서 늘 최대로 붙지 않게)
            float now = Time.unscaledTime;
            Vector2 pulse = Vector2.zero;
            for (int i = _pulses.Count - 1; i >= 0; i--)
            {
                ActivePulse p = _pulses[i];
                float t = (now - p.start) / p.duration;
                if (t >= 1f)
                {
                    _pulses.RemoveAt(i);
                    continue;
                }

                // 앞 40%는 꽉 채워서(모터가 돌기 시작할 시간), 그다음 줄어듦
                float envelope = t < 0.4f ? 1f : 1f - (t - 0.4f) / 0.6f;
                pulse.x = Mathf.Max(pulse.x, p.low * envelope);
                pulse.y = Mathf.Max(pulse.y, p.high * envelope);
            }

            target = (target + pulse) * _intensity;
            target.x = Mathf.Clamp01(target.x);
            target.y = Mathf.Clamp01(target.y);

            _enabledCache ??= Enabled;
            if (!_enabledCache.Value || !Application.isFocused) target = Vector2.zero;

            Send(target);
        }

        private void Send(Vector2 target)
        {
            Gamepad pad = Gamepad.current;
            if (pad != _pad)
            {
                if (_pad != null && _pad.added) _pad.ResetHaptics();
                _pad = pad;
                _hasSent = false;
            }

            if (_pad == null) return;

            // 1/100 단위로 맞춰서 매 프레임 같은 값을 다시 보내지 않게
            target.x = Mathf.Round(target.x * 100f) / 100f;
            target.y = Mathf.Round(target.y * 100f) / 100f;
            if (_hasSent && target == _sent) return;

            _pad.SetMotorSpeeds(target.x, target.y);
            _sent = target;
            _hasSent = true;
        }

        private void StopMotors()
        {
            if (_pad != null && _pad.added) _pad.ResetHaptics();
            _sent = Vector2.zero;
            _hasSent = _pad != null;
        }
    }
}
