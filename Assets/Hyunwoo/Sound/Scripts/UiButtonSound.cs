using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.Sound
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class UiButtonSound : MonoBehaviour, IPointerEnterHandler
    {
        private Button _button;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(OnClick);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnClick);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_button == null || !_button.IsInteractable()) return;
            GameAudio audio = GameAudio.Instance;
            if (audio != null && audio.Bank != null) audio.PlayUi(audio.Bank.buttonHover);
        }

        private void OnClick()
        {
            GameAudio audio = GameAudio.Instance;
            if (audio != null && audio.Bank != null) audio.PlayUi(audio.Bank.buttonClick);
        }
    }
}
