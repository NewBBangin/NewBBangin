using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public enum VolumeType { Master, BGM, SFX, UI }

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioMixerGroup bgmGroup;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup uiGroup;

    [SerializeField] private int poolSize = 10;

    private AudioSource bgmSource;
    private readonly List<AudioSource> pool = new();
    private int nextIndex;

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        foreach (var source in pool) source.Stop();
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

        bgmSource = CreateSource("BGM Source");
        bgmSource.loop = true;

        for (int i = 0; i < poolSize; i++)
            pool.Add(CreateSource($"SFX Source {i}"));
    }

    private void Start()
    {
        foreach (VolumeType type in System.Enum.GetValues(typeof(VolumeType)))
            ApplyVolume(type, GetVolume(type));
    }

    private AudioSource CreateSource(string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        return source;
    }

    public void PlayBGM(SoundData data)
    {
        if (data == null || data.clip == null) return;

        if (bgmSource.clip == data.clip && bgmSource.isPlaying) return;

        Setup(bgmSource, data, bgmGroup);
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void StopBGM() => bgmSource.Stop();

    public AudioSource PlaySFX(SoundData data) => PlayFromPool(data, sfxGroup, null);

    public AudioSource PlaySFX(SoundData data, Vector3 position) => PlayFromPool(data, sfxGroup, position);

    public AudioSource PlayUI(SoundData data) => PlayFromPool(data, uiGroup, null);

    public void Stop(AudioSource source)
    {
        if (source != null) source.Stop();
    }

    private AudioSource PlayFromPool(SoundData data, AudioMixerGroup defaultGroup, Vector3? position)
    {
        if (data == null || data.clip == null) return null;

        AudioSource source = GetFreeSource();
        Setup(source, data, defaultGroup);

        if (position.HasValue)
        {
            source.transform.position = position.Value;
            source.spatialBlend = 1f;
        }
        else
        {
            source.transform.localPosition = Vector3.zero;
            source.spatialBlend = 0f;
        }

        source.Play();
        return source;
    }

    private AudioSource GetFreeSource()
    {
        foreach (var s in pool)
            if (!s.isPlaying) return s;

        for (int i = 0; i < pool.Count; i++)
        {
            var s = pool[nextIndex];
            nextIndex = (nextIndex + 1) % pool.Count;
            if (!s.loop) return s;
        }

        var fallback = pool[nextIndex];
        nextIndex = (nextIndex + 1) % pool.Count;
        return fallback;
    }

    private void Setup(AudioSource source, SoundData data, AudioMixerGroup defaultGroup)
    {
        source.clip = data.clip;
        source.outputAudioMixerGroup = data.mixerGroup != null ? data.mixerGroup : defaultGroup;
        source.volume = data.volume;
        source.pitch = data.GetPitch();
        source.loop = data.loop;
    }

    public void SetMasterVolume(float value) => SetVolume(VolumeType.Master, value);
    public void SetBGMVolume(float value)    => SetVolume(VolumeType.BGM, value);
    public void SetSFXVolume(float value)    => SetVolume(VolumeType.SFX, value);
    public void SetUIVolume(float value)     => SetVolume(VolumeType.UI, value);

    public void SetVolume(VolumeType type, float value)
    {
        ApplyVolume(type, value);
        PlayerPrefs.SetFloat(GetParamName(type), value);
    }

    public float GetVolume(VolumeType type) => PlayerPrefs.GetFloat(GetParamName(type), 1f);

    private void ApplyVolume(VolumeType type, float value)
    {
        value = Mathf.Clamp(value, 0.0001f, 1f);
        mixer.SetFloat(GetParamName(type), Mathf.Log10(value) * 20f);
    }

    private string GetParamName(VolumeType type) => type switch
    {
        VolumeType.Master => "MasterAudio",
        VolumeType.BGM    => "BGMAudio",
        VolumeType.SFX    => "SFXAudio",
        VolumeType.UI     => "UIAudio",
        _ => ""
    };

    private void OnApplicationQuit() => PlayerPrefs.Save();
}
