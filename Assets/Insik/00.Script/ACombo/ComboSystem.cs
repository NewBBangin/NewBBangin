using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;


public class ComboSystem : MonoBehaviour
{
    public static ComboSystem Instance { get; private set; }
    
    [SerializeField] private GaugeSystem gauge;
    [SerializeField] private TextMeshProUGUI comboText;
    [SerializeField, Min(0)] private int _comboCount = 0;
    public int ComboCount => _comboCount;
    private Coroutine _waitCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        comboText.gameObject.SetActive(false);    
    }

    public void ComboUp()
    {
        comboText.gameObject.SetActive(true);
        ++_comboCount;
        //gauge.GaugeRecover(_comboCount / 10);
        comboText.SetText($"Combo: {_comboCount}!!!!!");

        if(_waitCoroutine != null)
        {
            StopCoroutine(_waitCoroutine);
        }
        
        // 나중에 조절하기
        // _waitCoroutine = StartCoroutine(Wait(0.3f + 0.7f / (1f + Mathf.Exp(0.8f * (_comboCount - 15f)))));
        _waitCoroutine = StartCoroutine(Wait(0.9f));
        
    }

    IEnumerator Wait(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        _comboCount = 0;
        comboText.gameObject.SetActive(false);
        _waitCoroutine = null;
    }
}
