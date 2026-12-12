using System.Collections;
using KSM._00.Scripts;
using UnityEngine;

public class StrangeBooster : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float _chance = 0.49f; // 발동 확률 (기획: 49%)
    [SerializeField] private float _duration = 0.8f;               // 부스터 지속시간 (기획: 0.8초)
    [SerializeField] private float _rampTime = 0.2f;               // 부스터 속도까지 올라가는 시간

    private CarMovement _car;
    private Boosterr _booster;   // 원래 부스터 (Shift)
    private Coroutine _routine;

    private bool IsMainBoosting => _booster != null && _booster.IsBoosting;

    private void Start()
    {
        _car = CarMovement.instance;
        _booster = FindAnyObjectByType<Boosterr>();
        bool bought = VehicleStats.Instance != null && VehicleStats.Instance.StrangeBoosterUnlocked;
        if (_car == null || !bought) return; // 노드 안 샀으면 연결 안 함

        _car.OnImpact += OnHit; // 충돌할 때마다 OnHit 호출
    }

    private void OnDestroy()
    {
        if (_car != null) _car.OnImpact -= OnHit;
    }

    private void OnHit(float lostSpeed)
    {
        if (IsMainBoosting) return;          // Shift 부스터 쓰는 중이면 건드리지 않음
        if (Random.value >= _chance) return; // 49% 확률

        if (_routine != null) StopCoroutine(_routine); // 부스터 중에 또 터지면 0.8초 다시 시작
        _routine = StartCoroutine(Boost());
    }

    private IEnumerator Boost()
    {
        _car.StartBoost(_car.Stats.BoostSpeed, _rampTime);
        yield return new WaitForSeconds(_duration);

        if (!IsMainBoosting) _car.StopBoost(); // 그 사이 Shift 부스터를 켰으면 끄지 않음
        _routine = null;
    }
}

