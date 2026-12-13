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

    // 이미 콤보를 올려준 오브젝트들 (InstanceID). 같은 오브젝트는 차 충돌/TNT/기어 등 무엇으로 맞든 딱 한 번만 집계된다.
    private readonly HashSet<int> _countedTargets = new HashSet<int>();

    /// <summary>오브젝트가 처음 맞아 콤보가 오른 순간 (인자: 맞은 대상 루트). 히트 이펙트(Hyunwoo/HitFX)가 받아서 씀.</summary>
    public static event Action<GameObject> ObjectHit;

    /// <summary>
    /// hit 오브젝트(콜라이더의 오브젝트, 자식이어도 됨)로 콤보를 올린다.
    /// 오브젝트 하나당 한 번만 오르며, 콤보 대상(BreakableObject / KillObject)이 아니면 무시한다.
    /// 콤보가 올랐으면 true.
    /// </summary>
    public bool ComboUp(GameObject hit)
    {
        GameObject target = ResolveTarget(hit);
        if (target == null) return false;
        if (!_countedTargets.Add(target.GetInstanceID())) return false;

        IncreaseCombo();
        ObjectHit?.Invoke(target);
        return true;
    }

    // 콜라이더가 자식에 붙어 있어도 콤보 대상 루트 하나로 묶는다. 파편 등 대상이 아닌 오브젝트는 null.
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
        //gauge.GaugeRecover(_comboCount / 10);
        comboText.SetText($"Combo: {_comboCount}!!!!!");

        if(_waitCoroutine != null)
        {
            StopCoroutine(_waitCoroutine);
        }
        
        // 나중에 조절하기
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
