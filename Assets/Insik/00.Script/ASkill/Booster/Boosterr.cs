using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Shift를 한 번 누르면: rampTime초 만에 boostSpeed까지 "빡" 올라가고, boostDuration초 동안 유지.
// 끝나면 차가 최고속도까지 자연스럽게 감속함 (CarMovement 쪽 처리).
// 게이지가 꽉 차 있어야 쓸 수 있고, 쓰면 0이 됐다가 초당 rechargePerSecond만큼 다시 참.
public class Boosterr : MonoBehaviour
{
   // [SerializeField] private GameObject _boosterFire;
    [SerializeField, Min(0)] private float _booster;
    [SerializeField] private float _boosterMax;
    [SerializeField] private CarMovement _car;

    [Header("빡 부스터")]
    [SerializeField] private float _boostSpeed = 120f;//부스터 속도
    [SerializeField, Min(0.01f)] private float _rampTime = 1f;//부스터 속도까지 올라가는 시간
    [SerializeField, Min(0f)] private float _boostDuration = 3f;//부스터가 켜져 있는 총 시간 (올라가는 시간 포함)
    [SerializeField, Min(0f)] private float _rechargePerSecond = 10f;//게이지 회복량 (초당)

    private Coroutine _boostRoutine;

    public bool IsBoosting => _boostRoutine != null;

    private void Update()
    {
        if (IsBoosting) return;

        _booster = Mathf.Min(_boosterMax, _booster + _rechargePerSecond * Time.deltaTime);

        if (Keyboard.current != null && Keyboard.current.shiftKey.wasPressedThisFrame && _booster >= _boosterMax)
        {
            _boostRoutine = StartCoroutine(Boost());
        }
    }

    IEnumerator Boost()
    {
        _booster = 0;
     //   _boosterFire.SetActive(true);
        _car.StartBoost(_boostSpeed, _rampTime);

        yield return new WaitForSeconds(_boostDuration);

        _car.StopBoost();
     //   _boosterFire.SetActive(false);
        _boostRoutine = null;
    }

    private void OnDisable()
    {
        if (_boostRoutine == null) return;

        StopCoroutine(_boostRoutine);
        _boostRoutine = null;
        if (_car != null) _car.StopBoost();
    }
}
