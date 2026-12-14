using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Scripts.Skill
{
    public class SkillManager : MonoBehaviour
    {
        public static SkillManager Instance { get; private set; }

        [SerializeField, FormerlySerializedAs("skillList")] private List<SkillSO> _skillList;

        public void AddSkill(SkillSO skill)
        {
            _skillList.Add(skill);
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _skillList.ForEach(skill => skill.Init());
        }

        private void Update()
        {
            _skillList.ForEach(skill => skill.Run());
        }
    }
}
