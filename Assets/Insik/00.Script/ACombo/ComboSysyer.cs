using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


public class ComboSysyer : MonoBehaviour
{
    public event Action OncomboUp;
    [SerializeField] private GaugeSystem gauge;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField, Min(0)] private int _comboCount = 0;
    private Coroutine _waitCoroutine;


    private void OnEnable()
    {
        OncomboUp += ComboUp;
    }

    private void Start()
    {
        comboText.gameObject.SetActive(false);    
    }


    private void OnDisable()
    {
        OncomboUp -= ComboUp;
    }

    private void ComboUp()
    {
        comboText.gameObject.SetActive(true);
        ++_comboCount;
        gauge.GaugeRecover(_comboCount / 10);
        comboText.SetText($"Combo: {_comboCount}!!!!!");

        if(_waitCoroutine != null)
        {
            StopCoroutine(_waitCoroutine);
        }
        _waitCoroutine = StartCoroutine(Wait(0.5f + 1f / (_comboCount + 1f)));
        
    }

    IEnumerator Wait(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        _comboCount = 0;
        comboText.gameObject.SetActive(false);
        _waitCoroutine = null;
    }
}
