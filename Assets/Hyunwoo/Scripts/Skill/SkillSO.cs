using UnityEngine;

namespace Hyunwoo.Scripts.Skill
{
    public abstract class SkillSO : ScriptableObject
    {
        public abstract void Init();
        public abstract void Run();
    }
}
