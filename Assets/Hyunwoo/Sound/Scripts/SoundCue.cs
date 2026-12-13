using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hyunwoo.Sound
{
    // 소리 하나: 클립(여러 개면 랜덤) + 볼륨 + 피치 + 연타 방지 쿨타임
    // SoundBank 안에 들어가 있고, GameAudio.Play(cue)로 재생
    [Serializable]
    public class SoundCue
    {
        [Tooltip("여러 개 넣으면 재생할 때마다 랜덤 (같은 클립이 연속으로 안 나오게 고름)")]
        public AudioClip[] clips = Array.Empty<AudioClip>();

        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.1f, 3f)] public float pitch = 1f;

        [Tooltip("재생할 때마다 피치를 ±이만큼 랜덤 (0.1 = ±10%)")]
        [Range(0f, 0.5f)] public float pitchJitter = 0f;

        [Tooltip("이 시간(초, 실제 시간) 안에 또 울리면 무시. 한 프레임에 여러 개가 맞아도 소리가 겹쳐 터지지 않게")]
        [Min(0f)] public float cooldown = 0f;

        [Tooltip("0보다 크면 이 시간(초)만 재생하고 짧게 페이드아웃 (긴 클립의 앞부분만 쓸 때. 예: 미니건 연사)")]
        [Min(0f)] public float maxLength = 0f;

        [NonSerialized] private int _lastIndex = -1;

        public bool HasClip
        {
            get
            {
                if (clips == null) return false;
                foreach (AudioClip clip in clips)
                    if (clip != null) return true;
                return false;
            }
        }

        // 첫 번째 클립 (루프 소리처럼 하나만 쓰는 곳)
        public AudioClip First
        {
            get
            {
                if (clips == null) return null;
                foreach (AudioClip clip in clips)
                    if (clip != null) return clip;
                return null;
            }
        }

        public AudioClip Pick()
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int index = Random.Range(0, clips.Length);
            if (index == _lastIndex) index = (index + 1) % clips.Length;
            for (int i = 0; i < clips.Length && clips[index] == null; i++) index = (index + 1) % clips.Length;

            _lastIndex = index;
            return clips[index];
        }

        public float PickPitch()
        {
            return pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
        }
    }
}
