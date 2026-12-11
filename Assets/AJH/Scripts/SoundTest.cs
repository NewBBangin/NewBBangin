using UnityEngine;
using UnityEngine.InputSystem;

public class SoundTest : MonoBehaviour
{
    [SerializeField] private SoundData sfx;
    [SerializeField] private SoundData bgm;
    [SerializeField] private SoundData ui;

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.spaceKey.wasPressedThisFrame) AudioManager.Instance.PlaySFX(sfx);
        if (kb.bKey.wasPressedThisFrame)     AudioManager.Instance.PlayBGM(bgm);
        if (kb.nKey.wasPressedThisFrame)     AudioManager.Instance.StopBGM();
        if (kb.uKey.wasPressedThisFrame)     AudioManager.Instance.PlayUI(ui);
    }
}
