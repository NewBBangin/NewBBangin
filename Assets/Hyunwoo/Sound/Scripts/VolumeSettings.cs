using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Hyunwoo.Sound
{
    public enum VolumeChannel { Master, Bgm, Sfx }

    public static class VolumeSettings
    {
        private const float MinDb = -80f;

        private static readonly Dictionary<string, float> _s_baseDb = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _s_baseDb.Clear();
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

        private static float BaseDb(AudioMixer mixer, string param)
        {
            if (_s_baseDb.TryGetValue(param, out float db)) return db;

            mixer.ClearFloat(param);
            if (!mixer.GetFloat(param, out db)) db = 0f;
            _s_baseDb[param] = db;
            return db;
        }
    }
}
