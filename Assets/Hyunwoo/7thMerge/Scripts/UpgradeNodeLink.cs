using System;
using Hyunwoo.Scripts.Skill;
using KSM._00.Scripts;
using UnityEngine;

namespace Hyunwoo._7thMerge
{
    // KSMScene(스킬트리)에서 산 노드를 이 게임 씬에 적용
    //  ① 게임 씬을 바로 플레이해도 저장된 노드가 적용되게 NodeManager / VehicleStats를 만들어 둠
    //     (스킬트리를 거쳐 왔으면 이미 살아있는 걸 그대로 씀)
    //  ② 능력 해금 노드(톱날·TNT·미니건)를 안 샀으면 그 스킬을 SkillManager에 안 넣고 오브젝트도 끔
    // 수치 노드(속도·부스터·연료·재화·TNT 피해량·톱날 크기·미니건 발사속도)는 CarStats → 각 기능 스크립트가 알아서 읽음
    // 특수 노드(20폭주·슬링샷·잭팟 등)는 차 밑 SpecialNodes 오브젝트의 컴포넌트들이 각자 해금 여부를 확인함
    [DefaultExecutionOrder(-1000)] // 다른 스크립트의 Awake/Start보다 먼저 (SkillManager.Start 전에 스킬을 넣어야 함)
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
        [SerializeField] private TextAsset layoutCsv;
        [SerializeField] private TextAsset nodesCsv;

        [Header("능력 해금 노드")]
        [SerializeField] private SkillManager skillManager;
        [SerializeField] private UnlockSkill[] unlockSkills;

        private void Awake()
        {
            EnsureUpgradeSystem();

            foreach (UnlockSkill unlockSkill in unlockSkills)
            {
                bool unlocked = VehicleStats.Instance != null && VehicleStats.Instance.IsSkillUnlocked(unlockSkill.unlock);

                foreach (GameObject obj in unlockSkill.objects)
                {
                    if (obj != null) obj.SetActive(unlocked);
                }

                if (unlocked && unlockSkill.skill != null && skillManager != null)
                {
                    skillManager.AddSkill(unlockSkill.skill); // SkillManager.Start에서 Init, 매 프레임 Run
                }
            }
        }

        private void EnsureUpgradeSystem()
        {
            if (NodeManager.Instance == null)
            {
                if (layoutCsv == null || nodesCsv == null)
                {
                    Debug.LogWarning("UpgradeNodeLink: 노드 CSV가 비어 있어서 업그레이드 없이 시작합니다.", this);
                    return;
                }

                // NodeManager는 Awake에서 바로 CSV를 읽으므로, 꺼둔 채로 붙여서 CSV를 넣은 다음 켬
                GameObject managerObject = new GameObject("NodeManager");
                managerObject.SetActive(false);
                NodeManager manager = managerObject.AddComponent<NodeManager>();
                manager.layoutCsv = layoutCsv;
                manager.nodesCsv = nodesCsv;
                managerObject.SetActive(true); // Awake: CSV 읽기 + 저장된 노드 불러오기 + DontDestroyOnLoad
            }

            if (VehicleStats.Instance == null)
            {
                new GameObject("VehicleStats").AddComponent<VehicleStats>(); // Awake: DontDestroyOnLoad + 능력치 계산
            }
        }
    }
}
