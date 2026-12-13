using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.Sound
{
    // 씬의 모든 버튼에 버튼 클릭 · 버튼 호버 소리를 붙임 (버튼 스크립트·프리팹은 안 건드리고 실행 중에 UiButtonSound를 붙임)
    // 나중에 생기는 버튼(정산표 "다음" 등)도 잡히게 가끔 다시 찾음. 스킬트리 노드는 SkillTreeSounds가 따로 처리
    public class UiSounds : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField, Min(0.1f)] private float scanInterval = 0.5f;

        private float _nextScan;

        private void Start()
        {
            if (bank == null) { enabled = false; return; }
            GameAudio.Ensure(bank);
            Scan();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextScan) Scan();
        }

        private void Scan()
        {
            _nextScan = Time.unscaledTime + scanInterval;

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.GetComponent<UiButtonSound>() != null) continue;
                if (button.GetComponent<SkillNodeUI>() != null) continue;
                button.gameObject.AddComponent<UiButtonSound>();
            }
        }
    }
}
