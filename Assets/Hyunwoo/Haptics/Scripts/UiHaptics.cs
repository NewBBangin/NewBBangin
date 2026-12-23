using UnityEngine;
using UnityEngine.UI;

namespace Hyunwoo.Haptics
{
    /// <summary>씬의 모든 Button과 스킬 노드에 UiButtonHaptics를 붙임 (나중에 생기는 버튼도 주기적으로 찾아서).</summary>
    public class UiHaptics : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float _scanInterval = 0.5f;

        private float _nextScan;

        private void Update()
        {
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + _scanInterval;

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!button.TryGetComponent(out UiButtonHaptics _)) button.gameObject.AddComponent<UiButtonHaptics>();

            foreach (SkillNodeUI node in FindObjectsByType<SkillNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!node.TryGetComponent(out UiButtonHaptics _)) node.gameObject.AddComponent<UiButtonHaptics>();
        }
    }
}
