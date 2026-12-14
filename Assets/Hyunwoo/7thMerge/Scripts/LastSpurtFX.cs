using KSM._00.Scripts;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 라스트 스퍼트(LS 노드: 연료가 다 닳은 뒤 3초 동안 최고 속도로 질주) 동안
    // CHO가 만든 무지개 잔상 이펙트(CHO/Claud/FX/FX_Afterimage)를 트럭에 붙여 재생
    //  - 시작: GaugeSystem.OnEmpty (Lastsupert가 속도를 고정하는 순간과 같음)
    //  - 끝  : GaugeSystem.GameOverEvent (GaugeEmptyPanel이 정산표를 띄우기 직전에 보냄, 설정창 "런 종료"도 같음)
    // FX_Afterimage는 0.1초마다 트럭 모양 파티클을 월드에 찍어서 잔상이 뒤로 남음. 프리팹 자체는 건드리지 않음
    public class LastSpurtFX : MonoBehaviour
    {
        [SerializeField] private GaugeSystem gauge;

        [Tooltip("CHO/Claud/FX/FX_Afterimage 프리팹")]
        [SerializeField] private GameObject afterimagePrefab;

        [Tooltip("이펙트를 붙일 트럭 모델 (Car (1)/CarVisual). 프리팹의 상자 모양이 이 모델 원점 기준으로 맞춰져 있음")]
        [SerializeField] private Transform carVisual;

        private GameObject _fx;
        private ParticleSystem[] _systems;

        private void Start()
        {
            if (gauge == null) gauge = FindAnyObjectByType<GaugeSystem>();
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.LastSpurtUnlocked;
            if (!bought || gauge == null || afterimagePrefab == null || carVisual == null) return;

            // 질주가 시작되는 순간 생성하면 한 프레임 끊길 수 있어서 미리 만들어 꺼둠
            _fx = Instantiate(afterimagePrefab, carVisual);
            _fx.name = "LastSpurtFX";
            _fx.transform.localPosition = Vector3.zero;
            _fx.transform.localRotation = Quaternion.identity;
            _fx.transform.localScale = Vector3.one;
            _systems = _fx.GetComponentsInChildren<ParticleSystem>(true);
            _fx.SetActive(false);

            gauge.OnEmpty += Begin;
            gauge.GameOverEvent += End;
        }

        private void OnDestroy()
        {
            if (gauge == null) return;
            gauge.OnEmpty -= Begin;
            gauge.GameOverEvent -= End;
        }

        private void Begin()
        {
            if (_fx == null) return;
            _fx.SetActive(true); // 파티클이 Play On Awake라 켜지면 바로 재생
            foreach (ParticleSystem ps in _systems) ps.Play(false);
        }

        private void End()
        {
            if (_fx == null || !_fx.activeSelf) return;
            // 정산표가 뜨면서 timeScale이 0이 되므로, 남은 잔상이 멈춘 채 보이지 않게 바로 지움
            foreach (ParticleSystem ps in _systems) ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            _fx.SetActive(false);
        }
    }
}
