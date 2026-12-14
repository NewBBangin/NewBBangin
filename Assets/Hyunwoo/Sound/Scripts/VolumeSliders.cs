using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using UnityEngine.Serialization;

namespace Hyunwoo.Sound
{
    public class VolumeSliders : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("bank")] private SoundBank _bank;
        [SerializeField, FormerlySerializedAs("master")] private Slider _master;
        [SerializeField, FormerlySerializedAs("bgm")] private Slider _bgm;
        [SerializeField, FormerlySerializedAs("sfx")] private Slider _sfx;

        private AudioMixer _mixer;

        private void Start()
        {
            _mixer = _bank != null && _bank.bgmGroup != null ? _bank.bgmGroup.audioMixer : null;
            if (_mixer == null)
            {
                enabled = false;
                return;
            }

            VolumeSettings.ApplyAll(_mixer);
            Bind(_master, VolumeChannel.Master);
            Bind(_bgm, VolumeChannel.Bgm);
            Bind(_sfx, VolumeChannel.Sfx);
        }

        private void Bind(Slider slider, VolumeChannel channel)
        {
            if (slider == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(VolumeSettings.Get(channel));
            slider.onValueChanged.AddListener(value => VolumeSettings.Set(_mixer, channel, value));
        }

        private void OnDestroy()
        {
            PlayerPrefs.Save();
        }
    }
}
