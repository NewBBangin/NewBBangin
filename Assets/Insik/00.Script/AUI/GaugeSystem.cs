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
        if (gauge == null) return;

        if(_currentValue <= 0)
        {
            Debug.Log("���� �ƺζ� ���δ� gg ");
            _currentValue = 0;
            SceneManager.LoadScene(2);
            return;
        }

        //_currentValue -= Time.deltaTime;
        _currentValue -= Time.deltaTime * 4;
        SetGauge(_minValue, _maxValue, (int)_currentValue);

    }
}
