using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


public class ComboSystem : MonoBehaviour
{
    public event Action OnComboUp;
    [SerializeField] private GaugeSystem gauge;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField, Min(0)] private int _comboCount = 0;
    private Coroutine _waitCoroutine;


    private void OnEnable()
    {
        OnComboUp += ComboUp;
    }

    private void Start()
    {
        comboText.gameObject.SetActive(false);    
    }


    private void Update()
    {
        if (Keyboard.current.uKey.wasPressedThisFrame) OnComboUp?.Invoke();
    }

    private void OnDisable()
    {
        OnComboUp -= ComboUp;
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
        _waitCoroutine = StartCoroutine(Wait(0.3f + 0.7f / (1f + Mathf.Exp(0.8f * (_comboCount - 15f)))));
        
    }

    IEnumerator Wait(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        _comboCount = 0;
        comboText.gameObject.SetActive(false);
        _waitCoroutine = null;
    }
}
