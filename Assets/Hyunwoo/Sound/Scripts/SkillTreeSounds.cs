using UnityEngine;

namespace Hyunwoo.Sound
{
    // 스킬트리(KSMScene) 노드 소리. 노드(SkillNodeUI, KSM 폴더)는 그대로 두고 실행 중에 SkillNodeSound를 붙임
    //  노드 클릭 / 업그레이드 구매 성공 / 구매 실패 / 노드 해금(다음 노드가 열림) / 스킬 장착(능력 노드) / 호버
    public class SkillTreeSounds : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField, Min(0.1f)] private float scanInterval = 0.3f;

        private float _nextScan;

        private void Start()
        {
            if (bank == null) { enabled = false; return; }
            GameAudio.Ensure(bank);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + scanInterval;

            foreach (SkillNodeUI node in FindObjectsByType<SkillNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (node.GetComponent<SkillNodeSound>() == null) node.gameObject.AddComponent<SkillNodeSound>();
        }
    }
}
