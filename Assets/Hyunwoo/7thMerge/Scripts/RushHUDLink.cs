using System.Reflection;
using Hyunwoo.Sound;
using NewBBangin.RushHUD;
using sungwook;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // 주행 HUD(RushDriveHUD, Hyunwoo/RushHUD)에 실제 주행 값을 넣어 줌
    //  속도   = CarMovement.CurrentSpeed(m/s) × 3.6 → km/h
    //  거리   = 출발 지점부터 달린 Z 거리 (RunReward와 같은 기준)
    //  부스터 = Boosterr 게이지 충전량(꽉 차면 100%) / 부스터 사용 중이면 불꽃 연출
    //  바이옴 = ChunkManager.StageChanged → 도시 / 서부 / 마트 / 지하철 배너
    // Boosterr(Insik)는 게이지 값을 공개하지 않아서 고치지 않고 private 필드를 읽기만 함
    [RequireComponent(typeof(RushDriveHUD))]
    public class RushHUDLink : MonoBehaviour
    {
        private const float MsToKmh = 3.6f;

        private RushDriveHUD _hud;
        private CarMovement _car;
        private Boosterr _booster;
        private ChunkManager _manager;
        private FieldInfo _gaugeField;
        private FieldInfo _gaugeMaxField;
        private float _startZ;
        private Locations _location = Locations.End;
        private bool _pendingBanner;

        private void Awake()
        {
            _hud = GetComponent<RushDriveHUD>();
        }

        private void Start()
        {
            _car = CarMovement.instance != null ? CarMovement.instance : FindAnyObjectByType<CarMovement>();
            if (_car == null)
            {
                Debug.LogWarning("RushHUDLink: 차(CarMovement)를 못 찾아서 주행 HUD를 연결하지 않습니다.", this);
                enabled = false;
                return;
            }

            _booster = _car.GetComponentInChildren<Boosterr>();
            if (_booster == null) _booster = FindAnyObjectByType<Boosterr>();
            if (_booster != null)
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                _gaugeField = typeof(Boosterr).GetField("_booster", flags);
                _gaugeMaxField = typeof(Boosterr).GetField("_boosterMax", flags);
            }

            _startZ = _car.transform.position.z;
            _hud.ResetRun();
        }

        private void OnDisable()
        {
            if (_manager != null) _manager.StageChanged -= OnStageChanged;
            _manager = null;
        }

        private void Update()
        {
            if (_manager == null) Subscribe();

            // 첫 바이옴 배너는 카운트다운(3·2·1·GO)과 겹치지 않게 출발한 뒤에 띄움
            if (_pendingBanner && !RunCountdown.IsCounting)
            {
                _pendingBanner = false;
                _hud.EnterBiome((RushBiome)(int)_location); // Locations와 RushBiome 순서가 같음 (도시·서부·마트·지하철)
            }

            float kmh = Mathf.Max(0f, _car.CurrentSpeed) * MsToKmh;
            float meters = Mathf.Max(0f, _car.transform.position.z - _startZ); // 차는 +Z로만 달림
            _hud.SetDrive(kmh, meters, BoostCharge(), _car.IsBoosting, _car.InputX);
        }

        private float BoostCharge()
        {
            if (_booster == null || _gaugeField == null || _gaugeMaxField == null) return 0f;
            float max = (float)_gaugeMaxField.GetValue(_booster);
            if (max <= 0f) return 0f;
            return Mathf.Clamp01((float)_gaugeField.GetValue(_booster) / max);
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
            if (stage == null || stage.location == _location || stage.location == Locations.End) return;

            _location = stage.location;
            _pendingBanner = true;
        }
    }
}
