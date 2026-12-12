using System.Collections.Generic;
using Hyunwoo.Scripts.Skill;
using UnityEngine;

namespace Hyunwoo.MakeSkill
{
    [CreateAssetMenu(fileName = "GearSkill", menuName = "SO/Hyunwoo/GearSkill")]
    public class GearSkill : SkillSO
    {
        public bool skillEnable;

        private GameObject _gear;

        // 톱날 크기 노드: 톱날(GearRotor)과 그 히트박스(GearGrinder)를 가로·세로(X·Z)로 키움
        private readonly List<Transform> _blades = new();
        private readonly List<Vector3> _bladeScales = new();
        private float _appliedSize;

        public override void Init()
        {
            _gear = GameObject.Find("CarGearPair");

            if (_gear == null)
            {
                Debug.LogError("gear is null");
                return;
            }

            _blades.Clear();
            _bladeScales.Clear();
            foreach (GearRotor rotor in _gear.GetComponentsInChildren<GearRotor>(true)) AddBlade(rotor.transform);
            foreach (GearGrinder grinder in _gear.GetComponentsInChildren<GearGrinder>(true)) AddBlade(grinder.transform);
            _appliedSize = 1f;
        }

        public override void Run()
        {
            if (!_gear) return;

            _gear.SetActive(skillEnable);
            ApplySawSize();
        }

        private void AddBlade(Transform blade)
        {
            _blades.Add(blade);
            _bladeScales.Add(blade.localScale);
        }

        private void ApplySawSize()
        {
            CarStats stats = CarStats.Current;
            float size = stats != null ? stats.GetMultiplier(CarStat.SawSize) : 1f;
            if (Mathf.Approximately(size, _appliedSize)) return;

            _appliedSize = size;
            for (int i = 0; i < _blades.Count; i++)
            {
                if (_blades[i] == null) continue;
                Vector3 s = _bladeScales[i];
                _blades[i].localScale = new Vector3(s.x * size, s.y, s.z * size);
            }
        }
    }
}
