using System;
using sungwook;
using UnityEngine;

namespace Hyunwoo.WesternMap
{
    /// <summary>
    /// While one of the listed stages is current, fades the fog to a warm, long desert haze and raises a wall of
    /// distant mesas that stays a fixed distance ahead of the camera, so the end of the straight road meets
    /// mountains instead of empty sky. On any other stage the scene's own fog comes back and the mesas sink away.
    /// Also used for the subway (dark haze, dimmer sun, no horizon); one component per stage look.
    /// </summary>
    public class StageAtmosphere : MonoBehaviour
    {
        [SerializeField] private StageDataSO[] stages;

        [Header("Fog")]
        [SerializeField] private Color fogColor = new(0.86f, 0.76f, 0.62f);
        [SerializeField] private float fogStart = 80f;
        [SerializeField] private float fogEnd   = 800f;
        [SerializeField, Min(0.01f)] private float blendSeconds = 2.5f;

        [Header("Horizon")]
        [SerializeField] private GameObject horizonPrefab;
        [SerializeField] private float      horizonDistance = 560f;
        [SerializeField] private float      horizonSink     = 140f;

        [Header("Light (1 = leave the scene's light alone)")]
        [SerializeField, Range(0f, 2f)] private float sunScale     = 1f;
        [SerializeField, Range(0f, 2f)] private float ambientScale = 1f;

        private Light        sun;
        private float        baseSun;
        private float        baseAmbient;
        private bool         baseFog;
        private FogMode      baseMode;
        private Color        baseColor;
        private float        baseStart;
        private float        baseEnd;
        private ChunkManager manager;
        private Transform    horizon;
        private float        weight;
        private float        target;

        private void Awake()
        {
            baseFog   = RenderSettings.fog;
            baseMode  = RenderSettings.fogMode;
            baseColor = RenderSettings.fogColor;
            baseStart = RenderSettings.fogStartDistance;
            baseEnd   = RenderSettings.fogEndDistance;

            sun         = RenderSettings.sun != null ? RenderSettings.sun
                        : Array.Find(FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.type == LightType.Directional);
            baseSun     = sun != null ? sun.intensity : 1f;
            baseAmbient = RenderSettings.ambientIntensity;

            if (horizonPrefab != null)
            {
                horizon = Instantiate(horizonPrefab).transform;
                horizon.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (manager == null) Subscribe();
            if (Mathf.Approximately(weight, target)) return;

            weight = Mathf.MoveTowards(weight, target, Time.deltaTime / blendSeconds);
            Apply(weight);
        }

        private void LateUpdate()
        {
            if (horizon == null) return;

            bool show = weight > 0.001f;
            if (horizon.gameObject.activeSelf != show) horizon.gameObject.SetActive(show);
            if (!show) return;

            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 eye = cam.transform.position;
            horizon.position = new Vector3(eye.x, Mathf.Lerp(-horizonSink, 0f, weight), eye.z + horizonDistance);
        }

        private void OnDisable()
        {
            if (manager != null) manager.StageChanged -= OnStageChanged;
            manager = null;
            weight  = target = 0f;
            Apply(0f);
            if (horizon != null) horizon.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (horizon != null) Destroy(horizon.gameObject);
        }

        private void Subscribe()
        {
            manager = ChunkManager.Instance;
            if (manager == null) return;

            manager.StageChanged += OnStageChanged;
            OnStageChanged(manager.CurrentStage);
        }

        private void OnStageChanged(StageDataSO stage)
        {
            target = stage != null && stages != null && Array.IndexOf(stages, stage) >= 0 ? 1f : 0f;
        }

        private void Apply(float w)
        {
            RenderSettings.fog              = baseFog || w > 0f;
            RenderSettings.fogMode          = w > 0f ? FogMode.Linear : baseMode;
            RenderSettings.fogColor         = Color.Lerp(baseColor, fogColor, w);
            RenderSettings.fogStartDistance = Mathf.Lerp(baseStart, fogStart, w);
            RenderSettings.fogEndDistance   = Mathf.Lerp(baseEnd, fogEnd, w);

            if (sun != null && !Mathf.Approximately(sunScale, 1f)) sun.intensity = baseSun * Mathf.Lerp(1f, sunScale, w);
            if (!Mathf.Approximately(ambientScale, 1f)) RenderSettings.ambientIntensity = baseAmbient * Mathf.Lerp(1f, ambientScale, w);
        }
    }
}
