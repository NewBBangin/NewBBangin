using System.Reflection;
using Hyunwoo.Sound;
using NewBBangin.RushHUD;
using sungwook;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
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

            if (_pendingBanner && !RunCountdown.IsCounting)
            {
                _pendingBanner = false;
                _hud.EnterBiome((RushBiome)(int)_location);
            }

            float kmh = Mathf.Max(0f, _car.CurrentSpeed) * MsToKmh;
            float meters = Mathf.Max(0f, _car.transform.position.z - _startZ);
            _hud.SetDrive(kmh, meters, BoostCharge(), _car.IsBoosting, _car.InputX);
        }

        private float BoostCharge()
        {
            if (_booster == null || _gaugeField == null || _gaugeMaxField == null) return 0f;
            float max = (float)_gaugeMaxField.GetValue(_booster);
            if (max <= 0f) return 0f;
            // 오버차지(MaxCharges 2)면 2(=200%)까지 넘겨서 HUD가 프레임 밖으로 늘려 그리게 한다
            return Mathf.Clamp((float)_gaugeField.GetValue(_booster) / max, 0f, Mathf.Max(1, _booster.MaxCharges));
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
