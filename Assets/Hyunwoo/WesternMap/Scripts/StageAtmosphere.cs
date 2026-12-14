using System;
using sungwook;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.WesternMap
{
    public class StageAtmosphere : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("stages")] private StageDataSO[] _stages;

        [Header("Fog")]
        [SerializeField, FormerlySerializedAs("fogColor")] private Color _fogColor = new(0.86f, 0.76f, 0.62f);
        [SerializeField, FormerlySerializedAs("fogStart")] private float _fogStart = 80f;
        [SerializeField, FormerlySerializedAs("fogEnd")] private float _fogEnd   = 800f;
        [SerializeField, Min(0.01f), FormerlySerializedAs("blendSeconds")] private float _blendSeconds = 2.5f;

        [Header("Horizon")]
        [SerializeField, FormerlySerializedAs("horizonPrefab")] private GameObject _horizonPrefab;
        [SerializeField, FormerlySerializedAs("horizonDistance")] private float      _horizonDistance = 560f;
        [SerializeField, FormerlySerializedAs("horizonSink")] private float      _horizonSink     = 140f;

        [Header("Light (1 = leave the scene's light alone)")]
        [SerializeField, Range(0f, 2f), FormerlySerializedAs("sunScale")] private float _sunScale     = 1f;
        [SerializeField, Range(0f, 2f), FormerlySerializedAs("ambientScale")] private float _ambientScale = 1f;

        private Light        _sun;
        private float        _baseSun;
        private float        _baseAmbient;
        private bool         _baseFog;
        private FogMode      _baseMode;
        private Color        _baseColor;
        private float        _baseStart;
        private float        _baseEnd;
        private ChunkManager _manager;
        private Transform    _horizon;
        private float        _weight;
        private float        _target;

        private void Awake()
        {
            _baseFog   = RenderSettings.fog;
            _baseMode  = RenderSettings.fogMode;
            _baseColor = RenderSettings.fogColor;
            _baseStart = RenderSettings.fogStartDistance;
            _baseEnd   = RenderSettings.fogEndDistance;

            _sun         = RenderSettings.sun != null ? RenderSettings.sun
                        : Array.Find(FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.type == LightType.Directional);
            _baseSun     = _sun != null ? _sun.intensity : 1f;
            _baseAmbient = RenderSettings.ambientIntensity;

            if (_horizonPrefab != null)
            {
                _horizon = Instantiate(_horizonPrefab).transform;
                _horizon.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_manager == null) Subscribe();
            if (Mathf.Approximately(_weight, _target)) return;

            _weight = Mathf.MoveTowards(_weight, _target, Time.deltaTime / _blendSeconds);
            Apply(_weight);
        }

        private void LateUpdate()
        {
            if (_horizon == null) return;

            bool show = _weight > 0.001f;
            if (_horizon.gameObject.activeSelf != show) _horizon.gameObject.SetActive(show);
            if (!show) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            _horizon.position = new Vector3(eye.x, Mathf.Lerp(-_horizonSink, 0f, _weight), eye.z + _horizonDistance);
        }

        private void OnDisable()
        {
            if (_manager != null) _manager.StageChanged -= OnStageChanged;
            _manager = null;
            _weight  = _target = 0f;
            Apply(0f);
            if (_horizon != null) _horizon.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_horizon != null) Destroy(_horizon.gameObject);
        }

        private void Subscribe()
        {
            _manager = ChunkManager.Instance;
            if (_manager == null) return;

            _manager.StageChanged += OnStageChanged;
            OnStageChanged(_manager.CurrentStage);
        }

        private void OnStageChanged(StageDataSO stage)
        {
            _target = stage != null && _stages != null && Array.IndexOf(_stages, stage) >= 0 ? 1f : 0f;
        }

        private void Apply(float w)
        {
            RenderSettings.fog              = _baseFog || w > 0f;
            RenderSettings.fogMode          = w > 0f ? FogMode.Linear : _baseMode;
            RenderSettings.fogColor         = Color.Lerp(_baseColor, _fogColor, w);
            RenderSettings.fogStartDistance = Mathf.Lerp(_baseStart, _fogStart, w);
            RenderSettings.fogEndDistance   = Mathf.Lerp(_baseEnd, _fogEnd, w);

            if (_sun != null && !Mathf.Approximately(_sunScale, 1f)) _sun.intensity = _baseSun * Mathf.Lerp(1f, _sunScale, w);
            if (!Mathf.Approximately(_ambientScale, 1f)) RenderSettings.ambientIntensity = _baseAmbient * Mathf.Lerp(1f, _ambientScale, w);
        }
    }
}
