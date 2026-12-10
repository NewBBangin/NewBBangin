using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "SD_New", menuName = "Sound/Sound Data")]
public class SoundData : ScriptableObject
{
    [FormerlySerializedAs("clips")]
    public AudioClip clip;

    public AudioMixerGroup mixerGroup;

    [Range(0f, 1f)] public float volume = 1f;
    [Range(0.1f, 3f)] public float minPitch = 1f;
    [Range(0.1f, 3f)] public float maxPitch = 1f;
    public bool loop = false;

    public float GetPitch() => Random.Range(minPitch, maxPitch);
}
