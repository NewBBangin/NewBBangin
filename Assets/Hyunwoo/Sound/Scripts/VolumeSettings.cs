using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Hyunwoo.Sound
{
    public enum VolumeChannel { Master, Bgm, Sfx }

    // 설정창 볼륨(전체음량 · 배경음 · 효과음)을 PlayerPrefs에 저장하고 믹서(AJH/Audio/Audio.mixer)에 적용
    //  - 키·노출 파라미터 이름은 AJH AudioManager와 같음 (MasterAudio / BGMAudio / SFXAudio / UIAudio)
    //  - 값은 0~1. 1이면 믹서에 맞춰 둔 원래 크기 그대로, 0이면 무음 (믹서 스냅샷 값 기준으로 줄임)
    //  - 효과음 = 게임 효과음(SFX) + 버튼 소리(UI)
    public static class VolumeSettings
    {
        private const float MinDb = -80f;

        private static readonly Dictionary<string, float> s_baseDb = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            s_baseDb.Clear();
        }

        public static float Get(VolumeChannel channel)
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(ParamsFor(channel)[0], 1f));
        }

        public static void Set(AudioMixer mixer, VolumeChannel channel, float value)
        {
            value = Mathf.Clamp01(value);
            foreach (string param in ParamsFor(channel))
            {
                PlayerPrefs.SetFloat(param, value);
                Apply(mixer, param, value);
            }
        }

        public static void ApplyAll(AudioMixer mixer)
        {
            if (mixer == null) return;
            foreach (VolumeChannel channel in new[] { VolumeChannel.Master, VolumeChannel.Bgm, VolumeChannel.Sfx })
            {
                float value = Get(channel);
                foreach (string param in ParamsFor(channel)) Apply(mixer, param, value);
            }
        }

        private static string[] ParamsFor(VolumeChannel channel)
        {
            return channel switch
            {
                VolumeChannel.Master => new[] { "MasterAudio" },
                VolumeChannel.Bgm    => new[] { "BGMAudio" },
                _                    => new[] { "SFXAudio", "UIAudio" },
            };
        }

        private static void Apply(AudioMixer mixer, string param, float value)
        {
            if (mixer == null) return;
            float db = value <= 0.0001f ? MinDb : Mathf.Max(MinDb, BaseDb(mixer, param) + 20f * Mathf.Log10(value));
            mixer.SetFloat(param, db);
        }

        // 믹서에 맞춰 둔 원래 크기 (처음 한 번 SetFloat을 풀고 스냅샷 값을 읽어 둠)
        private static float BaseDb(AudioMixer mixer, string param)
        {
            if (s_baseDb.TryGetValue(param, out float db)) return db;

            mixer.ClearFloat(param);
            if (!mixer.GetFloat(param, out db)) db = 0f;
            s_baseDb[param] = db;
            return db;
        }
    }
}
