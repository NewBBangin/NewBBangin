using System;
using System.Collections;
using System.Collections.Generic;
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

    private readonly HashSet<int> _countedTargets = new HashSet<int>();

    public static event Action<GameObject> ObjectHit;

    public bool ComboUp(GameObject hit)
    {
        GameObject target = ResolveTarget(hit);
        if (target == null) return false;
        if (!_countedTargets.Add(target.GetInstanceID())) return false;

        IncreaseCombo();
        ObjectHit?.Invoke(target);
        return true;
    }

    private static GameObject ResolveTarget(GameObject hit)
    {
        if (hit == null) return null;

        BreakableObject breakable = hit.GetComponentInParent<BreakableObject>();
        if (breakable != null) return breakable.gameObject;

        KillObject kill = hit.GetComponentInParent<KillObject>();
        if (kill != null) return kill.gameObject;

        return null;
    }

    [Obsolete("중복 집계 방지를 위해 ComboUp(GameObject hit)을 사용하세요.")]
    public void ComboUp()
    {
        IncreaseCombo();
    }

    private void IncreaseCombo()
    {
        comboText.gameObject.SetActive(true);
        ++_comboCount;
        comboText.SetText($"Combo: {_comboCount}!!!!!");

        if(_waitCoroutine != null)
        {
            StopCoroutine(_waitCoroutine);
        }
        
        _waitCoroutine = StartCoroutine(Wait(0.3f + 0.7f / (1f + Mathf.Exp(0.8f * (_comboCount - 15f)))));
        //_waitCoroutine = StartCoroutine(Wait(0.9f));
        
    }

    IEnumerator Wait(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        _comboCount = 0;
        comboText.gameObject.SetActive(false);
        _waitCoroutine = null;
    }
}
