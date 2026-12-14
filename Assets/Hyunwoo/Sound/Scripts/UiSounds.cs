using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class UiSounds : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;
        [SerializeField, Min(0.1f), FormerlySerializedAs("scanInterval")] private float _scanInterval = 0.5f;

        private float _nextScan;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }
            GameAudio.Ensure(_bank);
            Scan();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextScan) Scan();
        }

        private void Scan()
        {
            _nextScan = Time.unscaledTime + _scanInterval;

            foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.GetComponent<UiButtonSound>() != null) continue;
                if (button.GetComponent<SkillNodeUI>() != null) continue;
                button.gameObject.AddComponent<UiButtonSound>();
            }
        }
    }
}
