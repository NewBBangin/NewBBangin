using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.Sound
{
    // UiSounds가 실행 중에 버튼마다 붙임: 누르면 버튼 클릭, 마우스를 올리면 버튼 호버
    // (씬 이동 버튼이어도 GameAudio는 씬이 바뀌어도 살아있어서 소리가 안 끊김)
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
