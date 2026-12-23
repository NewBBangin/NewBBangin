using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.Sound
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class UiButtonSound : MonoBehaviour, IPointerEnterHandler, ISelectHandler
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
            PlayHover();
        }

        // 게임패드·방향키로 옮겨 왔을 때도 마우스 올림과 같은 소리
        public void OnSelect(BaseEventData eventData)
        {
            if (eventData is AxisEventData) PlayHover();
        }

        private void PlayHover()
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
