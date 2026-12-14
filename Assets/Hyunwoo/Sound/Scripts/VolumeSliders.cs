using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace Hyunwoo.Sound
{
    // 설정창(CHO SettingUI)의 전체음량 · 배경음 · 효과음 슬라이더를 VolumeSettings에 연결
    // SettingUI처럼 항상 켜져 있는 Canvas에 붙음 (Tools > Sound (사운드) 빌더가 붙여 줌)
    public class VolumeSliders : MonoBehaviour
    {
        [SerializeField] private SoundBank bank;
        [SerializeField] private Slider master;
        [SerializeField] private Slider bgm;
        [SerializeField] private Slider sfx;

        private AudioMixer _mixer;

        private void Start()
        {
            _mixer = bank != null && bank.bgmGroup != null ? bank.bgmGroup.audioMixer : null;
            if (_mixer == null)
            {
                enabled = false;
                return;
            }

            VolumeSettings.ApplyAll(_mixer);
            Bind(master, VolumeChannel.Master);
            Bind(bgm, VolumeChannel.Bgm);
            Bind(sfx, VolumeChannel.Sfx);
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
            PlayerPrefs.Save(); // 씬을 넘어갈 때 바로 저장 (게임이 비정상 종료돼도 남게)
        }
    }
}
