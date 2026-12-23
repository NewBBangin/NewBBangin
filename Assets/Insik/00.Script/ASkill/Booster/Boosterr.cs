using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Shift를 한 번 누르면: rampTime초 만에 부스터 속도까지 "빡" 올라가고, 지속시간 동안 유지.
// 끝나면 차가 최고속도까지 자연스럽게 감속함 (CarMovement 쪽 처리).
// 게이지가 꽉 차 있어야 쓸 수 있고, 쓰면 0이 됐다가 초당 게이지 상승량만큼 다시 참.
// 부스터 속도·지속시간·게이지 상승량·rampTime은 CarTuning의 booster 항목 (업그레이드는 CarStats로)
public class Boosterr : MonoBehaviour
{
   // [SerializeField] private GameObject _boosterFire;
    [SerializeField, Min(0)] private float _booster;
    [SerializeField] private float _boosterMax;
    [SerializeField] private CarMovement _car;

    private Coroutine _boostRoutine;
    private Controls _controls; // 부스터 키: Controls의 Player/Sprint (키보드 Shift, 게임패드 LT·RT)

    public bool IsBoosting => _boostRoutine != null;
    public int MaxCharges { get; set; } = 1;

    private void Update()
    {
        if (IsBoosting) return;

        _booster = Mathf.Min(_boosterMax * MaxCharges, _booster + _car.Stats.BoostGain * Time.deltaTime);

        if (BoostPressed() && _booster >= _boosterMax && Time.timeScale > 0f) // 설정창(일시정지) 중엔 안 켜짐
        {
            _boostRoutine = StartCoroutine(Boost());
        }
    }

    private bool BoostPressed()
    {
        if (Keyboard.current != null && Keyboard.current.shiftKey.wasPressedThisFrame) return true;
        return _controls != null && _controls.Player.Sprint.WasPressedThisFrame();
    }

    private void OnEnable()
    {
        _controls ??= new Controls();
        _controls.Player.Sprint.Enable();
    }

    private void OnDestroy()
    {
        _controls?.Dispose();
        _controls = null;
    }

    IEnumerator Boost()
    {
        CarStats stats = _car.Stats;

        _booster -= _boosterMax; 
     //   _boosterFire.SetActive(true);
        _car.StartBoost(stats.BoostSpeed, stats.Tuning.booster.rampTime);

        yield return new WaitForSeconds(stats.BoostDuration);

        _car.StopBoost();
     //   _boosterFire.SetActive(false);
        _boostRoutine = null;
    }

    private void OnDisable()
    {
        _controls?.Player.Sprint.Disable();

        if (_boostRoutine == null) return;

        StopCoroutine(_boostRoutine);
        _boostRoutine = null;
        if (_car != null) _car.StopBoost();
    }
}
