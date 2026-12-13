using System;
using KSM._00.Scripts; 
using UnityEngine;

namespace CHO.Script.CarSpacialNode
{
    public class ComboSpeedUp : MonoBehaviour
    {
        private const string BonusName = "20폭주";

        [SerializeField] private int _needCombo = 20;
        [SerializeField] private float _speedUp = 30f; // 기획: 인게임 속도 +30

        private bool _isOn;
        
        private void Start()
        {
            bool bought = VehicleStats.Instance != null && VehicleStats.Instance.Rampage20Unlocked;//언락 확인
            if (!bought) enabled = false;//언락이면 꺼지게
        }

        private void Update()
        {
            CarStats stats = CarStats.Current;
            if (stats == null || ComboSystem.Instance == null) return;

            bool shouldOn = ComboSystem.Instance.ComboCount >= _needCombo;
            if (shouldOn == _isOn) return; // 켜짐/꺼짐이 바뀔 때만 처리

            _isOn = shouldOn;
            if (_isOn) stats.SetBonus(BonusName, CarStat.MaxSpeed, add: _speedUp); // 최고속도 +30 (최고속도 상한 위로도 더해짐)
            else stats.RemoveBonus(BonusName);// 원래대로
        }

        private void OnDisable()
        {
            if (_isOn && CarStats.Current != null) CarStats.Current.RemoveBonus(BonusName);
            _isOn = false;
        }
    }
}