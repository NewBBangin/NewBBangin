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
    private void Start()
    {
        SetGauge(_minValue, _maxValue, 100);
    }

    private void SetGauge(int min, int max, int curVal)
    {
        gauge.fillAmount = (float)(curVal - min) / (max - min);
    }

    public void GaugeRecover(int amount)
    {
        if (_currentValue + amount > 100)
        {
            _currentValue = 100;
            return;
        }
         _currentValue += amount;
        
    }

    private void Update()
    {
        if (gauge == null|| _isEmpty) return;

        if (_currentValue <= 0)
        {
            _currentValue = 0;
            _isEmpty = true;
            SetGauge(_minValue, _maxValue, 0);
            OnEmpty?.Invoke();
            Invoke(nameof(GameOver), gameOverDelay); // 기본 0초 → 지금처럼 바로 게임오버
            return;
        }

        //_currentValue -= Time.deltaTime;
        _currentValue -= Time.deltaTime * 4;
        SetGauge(_minValue, _maxValue, (int)_currentValue);

    }
    
    private void GameOver()
    {
        GameOverEvent?.Invoke();
        SceneManager.LoadScene(2);
    }
}
