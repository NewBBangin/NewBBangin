using UnityEngine;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class SkillTreeSounds : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;
        [SerializeField, Min(0.1f), FormerlySerializedAs("scanInterval")] private float _scanInterval = 0.3f;

        private float _nextScan;

        private void Start()
        {
            if (_bank == null) { enabled = false; return; }
            GameAudio.Ensure(_bank);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextScan) return;
            _nextScan = Time.unscaledTime + _scanInterval;

            foreach (SkillNodeUI node in FindObjectsByType<SkillNodeUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (node.GetComponent<SkillNodeSound>() == null) node.gameObject.AddComponent<SkillNodeSound>();
        }
    }
}
