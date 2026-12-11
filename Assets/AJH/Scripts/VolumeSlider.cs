using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class VolumeSlider : MonoBehaviour
{
    [SerializeField] private VolumeType type;

    private Slider slider;

    private void Start()
    {
        slider = GetComponent<Slider>();
        slider.minValue = 0.0001f;
        slider.maxValue = 1f;

        slider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(type));

        slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnChanged(float value) => AudioManager.Instance.SetVolume(type, value);

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
    }
}
