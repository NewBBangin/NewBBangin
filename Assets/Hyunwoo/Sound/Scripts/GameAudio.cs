using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace Hyunwoo.Sound
{
    public enum SoundChannel { Sfx, Ui, Bgm }

    // 소리를 실제로 내는 곳 (씬이 바뀌어도 살아있음 → 씬 이동 버튼 클릭음, BGM 크로스페이드가 안 끊김)
    //  - 효과음: 미리 만들어 둔 AudioSource 여러 개를 돌려 씀 (다 쓰고 있으면 제일 오래된 걸 뺏음)
    //  - BGM: AudioSource 2개로 크로스페이드
    // 씬에 있는 사운드 컴포넌트(StageMusic, CarSounds ...)가 GameAudio.Ensure(bank)로 만들어서 씀
    // 시간은 전부 실제 시간(unscaled) → 일시정지(timeScale 0)·정산표 화면에서도 UI 소리가 남
    [DisallowMultipleComponent]
    public class GameAudio : MonoBehaviour
    {
        private const int VoiceCount = 32;
        private const float MaxLengthFade = 0.06f;

        public static GameAudio Instance { get; private set; }

        public SoundBank Bank { get; private set; }

        private readonly List<Voice> _voices = new();
        private readonly Dictionary<SoundCue, double> _lastPlayed = new();
        private int _sceneGeneration;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _musicCurrent;
        private float _musicTarget;
        private float _musicFade = 1.5f;

        public static GameAudio Ensure(SoundBank bank)
        {
            if (Instance == null)
            {
                GameObject root = new GameObject(nameof(GameAudio));
                Instance = root.AddComponent<GameAudio>();
            }

            if (bank != null) Instance.Bank = bank;
            return Instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < VoiceCount; i++)
                _voices.Add(new Voice { source = CreateSource($"Voice {i}") });

            SceneManager.sceneLoaded += OnSceneLoaded;

            _musicA = CreateSource("Music A");
            _musicB = CreateSource("Music B");
            _musicA.loop = _musicB.loop = true;
            _musicA.priority = _musicB.priority = 0; // 소리가 많아져도 BGM은 안 잘리게
        }

        // 설정창에서 저장한 볼륨을 믹서에 적용 (설정창이 없는 씬에서 시작해도 맞게). Bank는 Ensure가 Awake 다음에 넣어 줌
        private void Start()
        {
            if (Instance == this && Bank != null && Bank.bgmGroup != null)
                VolumeSettings.ApplyAll(Bank.bgmGroup.audioMixer);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private AudioSource CreateSource(string sourceName)
        {
            GameObject go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        public AudioMixerGroup GroupFor(SoundChannel channel)
        {
            if (Bank == null) return null;
            return channel switch
            {
                SoundChannel.Bgm => Bank.bgmGroup,
                SoundChannel.Ui  => Bank.uiGroup,
                _                => Bank.sfxGroup,
            };
        }

        #region 효과음

        // 한 번 재생. 쿨타임 중이거나 클립이 없으면 null
        public AudioSource Play(SoundCue cue, float volumeScale = 1f, float pitchScale = 1f,
            SoundChannel channel = SoundChannel.Sfx)
        {
            if (cue == null || !cue.HasClip || volumeScale <= 0f) return null;

            double now = Time.realtimeSinceStartupAsDouble;
            if (cue.cooldown > 0f && _lastPlayed.TryGetValue(cue, out double last) && now - last < cue.cooldown)
                return null;

            AudioClip clip = cue.Pick();
            if (clip == null) return null;
            _lastPlayed[cue] = now;

            Voice voice = FreeVoice();
            voice.start = now;
            voice.channel = channel;
            voice.token++;

            AudioSource source = voice.source;
            source.Stop();
            source.clip = clip;
            source.outputAudioMixerGroup = GroupFor(channel);
            source.volume = Mathf.Clamp01(cue.volume * volumeScale);
            source.pitch = cue.PickPitch() * pitchScale;
            source.loop = false;
            source.Play();

            if (cue.maxLength > 0f) StartCoroutine(FadeOutRoutine(voice, voice.token, MaxLengthFade, cue.maxLength));
            return source;
        }

        public void PlayUi(SoundCue cue, float volumeScale = 1f, float pitchScale = 1f)
        {
            Play(cue, volumeScale, pitchScale, SoundChannel.Ui);
        }

        // delay초(실제 시간) 뒤에 재생. 그 사이 씬이 바뀌면 효과음은 안 냄
        public void PlayDelayed(SoundCue cue, float delay, float volumeScale = 1f, float pitchScale = 1f,
            SoundChannel channel = SoundChannel.Sfx)
        {
            if (cue == null || !cue.HasClip) return;
            if (delay <= 0f) Play(cue, volumeScale, pitchScale, channel);
            else StartCoroutine(PlayLater(cue, delay, volumeScale, pitchScale, channel, _sceneGeneration));
        }

        private IEnumerator PlayLater(SoundCue cue, float delay, float volumeScale, float pitchScale,
            SoundChannel channel, int generation)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (channel == SoundChannel.Sfx && generation != _sceneGeneration) yield break;
            Play(cue, volumeScale, pitchScale, channel);
        }

        // Play가 돌려준 소리를 time초 동안 줄이고 멈춤 (그 사이 다른 소리가 그 AudioSource를 가져갔으면 손대지 않음)
        public void FadeOut(AudioSource source, float time)
        {
            if (source == null || !source.isPlaying) return;
            foreach (Voice voice in _voices)
                if (voice.source == source) StartCoroutine(FadeOutRoutine(voice, voice.token, time, 0f));
        }

        private static IEnumerator FadeOutRoutine(Voice voice, int token, float time, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            AudioSource source = voice.source;
            float start = source.volume;
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                if (voice.token != token || !source.isPlaying) yield break; // 다른 소리가 가져감
                source.volume = start * (1f - t / time);
                yield return null;
            }

            if (voice.token == token) source.Stop();
        }

        // 쉬는 소리 → 없으면 제일 오래된 효과음을 뺏음 (UI 소리는 웬만하면 안 뺏음: 카운트다운·정산표가 안 끊기게)
        private Voice FreeVoice()
        {
            foreach (Voice voice in _voices)
                if (!voice.source.isPlaying) return voice;

            Voice oldest = null;
            foreach (Voice voice in _voices)
                if (voice.channel != SoundChannel.Ui && (oldest == null || voice.start < oldest.start)) oldest = voice;
            if (oldest != null) return oldest;

            oldest = _voices[0];
            foreach (Voice voice in _voices)
                if (voice.start < oldest.start) oldest = voice;
            return oldest;
        }

        // 씬이 바뀌면 남아 있던 효과음(폭발 꼬리 등)은 끊음. UI 소리(씬 이동 버튼 클릭음)는 그대로
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            _sceneGeneration++;
            foreach (Voice voice in _voices)
            {
                if (voice.channel != SoundChannel.Sfx || !voice.source.isPlaying) continue;
                voice.token++;
                voice.source.Stop();
            }
        }

        private sealed class Voice
        {
            public AudioSource source;
            public double start;
            public int token;
            public SoundChannel channel;
        }

        #endregion

        #region BGM

        // 지금 BGM과 다르면 크로스페이드. 같은 클립이 이미 나오고 있으면 그대로 둠
        public void PlayMusic(SoundCue cue, float fade = -1f)
        {
            if (cue == null || !cue.HasClip) return;
            if (fade < 0f) fade = Bank != null ? Bank.bgmFade : 1.5f;

            if (_musicCurrent != null && _musicCurrent.isPlaying && System.Array.IndexOf(cue.clips, _musicCurrent.clip) >= 0)
            {
                _musicTarget = cue.volume; // 볼륨만 맞춤
                return;
            }

            AudioSource next = _musicCurrent == _musicA ? _musicB : _musicA;
            next.Stop();
            next.clip = cue.Pick();
            next.outputAudioMixerGroup = GroupFor(SoundChannel.Bgm);
            next.pitch = cue.pitch;
            next.volume = 0f;
            next.Play();

            _musicCurrent = next;
            _musicTarget = cue.volume;
            _musicFade = Mathf.Max(0.01f, fade);
        }

        public void StopMusic(float fade = -1f)
        {
            if (fade < 0f) fade = Bank != null ? Bank.bgmFade : 1.5f;
            _musicCurrent = null;
            _musicFade = Mathf.Max(0.01f, fade);
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime / _musicFade;
            FadeMusic(_musicA, step);
            FadeMusic(_musicB, step);
        }

        private void FadeMusic(AudioSource source, float step)
        {
            if (!source.isPlaying) return;

            float target = source == _musicCurrent ? _musicTarget : 0f;
            source.volume = Mathf.MoveTowards(source.volume, target, step);
            if (target <= 0f && source.volume <= 0.0001f) source.Stop();
        }

        #endregion
    }

    // 계속 나는 소리(엔진·바람·부스터 ...)를 하나 맡는 AudioSource. 씬 오브젝트 밑에 만들어서 씬과 같이 사라짐
    // 매 프레임 Tick(목표 크기 0~1, 피치)를 부르면 부드럽게 따라가고, 0이 되면 멈춤
    public sealed class LoopVoice
    {
        private readonly AudioSource _source;
        private readonly SoundCue _cue;
        private float _level;

        public float Level => _level;
        public AudioSource Source => _source;

        public LoopVoice(Transform parent, string name, SoundCue cue, AudioMixerGroup group)
        {
            _cue = cue;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            _source = go.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 0f;
            _source.outputAudioMixerGroup = group;
            _source.clip = cue != null ? cue.First : null;
            _source.volume = 0f;
        }

        public void SetClip(AudioClip clip)
        {
            if (clip == null || _source.clip == clip) return;
            bool wasPlaying = _source.isPlaying;
            _source.clip = clip;
            if (wasPlaying) _source.Play();
        }

        public void Tick(float target, float pitch, float fadeIn, float fadeOut, float deltaTime)
        {
            if (_source.clip == null || _cue == null) return;

            target = Mathf.Clamp01(target);
            float time = target > _level ? fadeIn : fadeOut;
            _level = time <= 0f ? target : Mathf.MoveTowards(_level, target, deltaTime / time);

            _source.volume = _level * _cue.volume;
            _source.pitch = pitch * _cue.pitch;

            if (_level > 0.001f)
            {
                if (!_source.isPlaying)
                {
                    _source.time = Random.Range(0f, _source.clip.length * 0.9f); // 매번 같은 지점에서 시작하지 않게
                    _source.Play();
                }
            }
            else if (_source.isPlaying)
            {
                _source.Stop();
            }
        }
    }
}
