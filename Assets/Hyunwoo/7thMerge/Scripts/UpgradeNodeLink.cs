using System;
using Hyunwoo.Scripts.Skill;
using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo._7thMerge
{
    [DefaultExecutionOrder(-1000)]
    public class UpgradeNodeLink : MonoBehaviour
    {
        [Serializable]
        private class UnlockSkill
        {
            public string name;
            [Tooltip("이 노드를 사야 켜짐")]
            public UpgradeTarget unlock;
            [Tooltip("해금됐을 때만 SkillManager에 넣을 스킬 (없으면 비워둠)")]
            public SkillSO skill;
            [Tooltip("해금 안 됐으면 끌 오브젝트")]
            public GameObject[] objects;
        }

        [Header("게임 씬에서 바로 시작할 때 쓸 노드 데이터 (KSMScene의 NodeManager와 같은 CSV)")]
        [SerializeField, FormerlySerializedAs("layoutCsv")] private TextAsset _layoutCsv;
        [SerializeField, FormerlySerializedAs("nodesCsv")] private TextAsset _nodesCsv;

        [Header("능력 해금 노드")]
        [SerializeField, FormerlySerializedAs("skillManager")] private SkillManager _skillManager;
        [SerializeField, FormerlySerializedAs("unlockSkills")] private UnlockSkill[] _unlockSkills;

        private void Awake()
        {
            EnsureUpgradeSystem();

            foreach (UnlockSkill unlockSkill in _unlockSkills)
            {
                bool unlocked = VehicleStats.Instance != null && VehicleStats.Instance.IsSkillUnlocked(unlockSkill.unlock);

                foreach (GameObject obj in unlockSkill.objects)
                {
                    if (obj != null) obj.SetActive(unlocked);
                }

                if (unlocked && unlockSkill.skill != null && _skillManager != null)
                {
                    _skillManager.AddSkill(unlockSkill.skill);
                }
            }
        }

        private void EnsureUpgradeSystem()
        {
            if (NodeManager.Instance == null)
            {
                if (_layoutCsv == null || _nodesCsv == null)
                {
                    return;
                }

                GameObject managerObject = new GameObject("NodeManager");
                managerObject.SetActive(false);
                NodeManager manager = managerObject.AddComponent<NodeManager>();
                manager.layoutCsv = _layoutCsv;
                manager.nodesCsv = _nodesCsv;
                managerObject.SetActive(true);
            }

            if (VehicleStats.Instance == null)
            {
                new GameObject("VehicleStats").AddComponent<VehicleStats>();
            }
        }
    }
}
