using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GaugeSystem : MonoBehaviour
{
    [SerializeField] private Image gauge;
    [SerializeField, Min(0)] private int _minValue = 0;
    [SerializeField, Min(0)] private int _maxValue = 100;
    [SerializeField, Min(0)] private float  _currentValue = 100;

    public event Action OnEmpty;                   // ← 추가: 게이지가 0이 된 순간 한 번 알려줌
    [HideInInspector] public float gameOverDelay;  // ← 추가: 0이 된 뒤 게임오버까지 기다릴 시간 (라스트 스퍼트가 3초로 바꿈)
    private bool _isEmpty;               

    public event Action GameOverEvent;

    // 연료 노드 업그레이드 (CarStats 기본값 대비 배율. 차나 업그레이드가 없으면 1 → 원래 수치 그대로)
    //  최대 연료 → _maxValue에 곱함 / 연료 소모량 → 초당 감소량에 곱함 / 연료 회복량 → GaugeRecover 양에 곱함
    private static float FuelUpgrade(CarStat stat)
    {
        CarStats stats = CarStats.Current;
        return stats != null ? stats.GetMultiplier(stat) : 1f;
    }

    private float MaxFuel => _maxValue * FuelUpgrade(CarStat.FuelCapacity);
    private int MaxGauge => Mathf.Max(_minValue + 1, Mathf.RoundToInt(MaxFuel));

    private void Start()
    {
        _currentValue *= FuelUpgrade(CarStat.FuelCapacity); // 최대 연료가 늘어난 만큼 시작 연료도 같이
        SetGauge(_minValue, MaxGauge, (int)_currentValue);
    }

    private void SetGauge(int min, int max, int curVal)
    {
        gauge.fillAmount = (float)(curVal - min) / (max - min);
    }

    public void GaugeRecover(float amount)
    {
        // 최대치에서 잘라줌 (예전엔 100으로 고정돼 있어서 최대치가 250이어도 100까지만 찼음)
        _currentValue = Mathf.Min(_currentValue + amount * FuelUpgrade(CarStat.FuelRecovery), MaxFuel);
    }

    private void Update()
    {
        if (gauge == null|| _isEmpty) return;

        if (_currentValue <= 0)
        {
            _currentValue = 0;
            _isEmpty = true;
            SetGauge(_minValue, MaxGauge, 0);
            OnEmpty?.Invoke();
            Invoke(nameof(GameOver), gameOverDelay); // 기본 0초 → 지금처럼 바로 게임오버
            return;
        }

        //_currentValue -= Time.deltaTime;
        _currentValue -= Time.deltaTime * 4 * FuelUpgrade(CarStat.FuelConsumption);
        SetGauge(_minValue, MaxGauge, (int)_currentValue);

    }
    
    private void GameOver()
    {
        GameOverEvent?.Invoke();
        // ← 수정: 빌드 세팅에 6번 씬이 없으면 에러 대신 지금 씬을 다시 시작 (지금 씬도 빌드 세팅에 없으면 경고만)
        int target = 6 < SceneManager.sceneCountInBuildSettings ? 6 : SceneManager.GetActiveScene().buildIndex;
        if (target >= 0) SceneManager.LoadScene(target);
        else Debug.LogWarning("[GaugeSystem] 게임오버 후 이동할 씬이 빌드 세팅에 없어서 이동하지 않습니다.");
    }
}
