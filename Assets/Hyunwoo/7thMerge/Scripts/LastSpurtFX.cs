using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    public class LastSpurtFX : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("gauge")] private GaugeSystem _gauge;

        [Tooltip("CHO/Claud/FX/FX_Afterimage 프리팹")]
        [SerializeField, FormerlySerializedAs("afterimagePrefab")] private GameObject _afterimagePrefab;

        [Tooltip("이펙트를 붙일 트럭 모델 (Car (1)/CarVisual). 프리팹의 상자 모양이 이 모델 원점 기준으로 맞춰져 있음")]
        [SerializeField, FormerlySerializedAs("carVisual")] private Transform _carVisual;

        private GameObject _fx;
        private ParticleSystem[] _systems;

        private void Start()
        {
            if (_gauge == null) _gauge = FindAnyObjectByType<GaugeSystem>();
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.LastSpurtUnlocked;
            if (!bought || _gauge == null || _afterimagePrefab == null || _carVisual == null) return;

            _fx = Instantiate(_afterimagePrefab, _carVisual);
            _fx.name = "LastSpurtFX";
            _fx.transform.localPosition = Vector3.zero;
            _fx.transform.localRotation = Quaternion.identity;
            _fx.transform.localScale = Vector3.one;
            _systems = _fx.GetComponentsInChildren<ParticleSystem>(true);
            _fx.SetActive(false);

            _gauge.OnEmpty += Begin;
            _gauge.GameOverEvent += End;
        }

        private void OnDestroy()
        {
            if (_gauge == null) return;
            _gauge.OnEmpty -= Begin;
            _gauge.GameOverEvent -= End;
        }

        private void Begin()
        {
            if (_fx == null) return;
            _fx.SetActive(true);
            foreach (ParticleSystem ps in _systems) ps.Play(false);
        }

        private void End()
        {
            if (_fx == null || !_fx.activeSelf) return;
            foreach (ParticleSystem ps in _systems) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            _fx.SetActive(false);
        }
    }
}
