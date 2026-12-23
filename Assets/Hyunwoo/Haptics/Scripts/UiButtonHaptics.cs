using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hyunwoo.Haptics
{
    /// <summary>
    /// 버튼 진동: 게임패드로 버튼을 옮겨 다닐 때 톡, 누르면 탁.
    /// 처음 씬이 열리며 자동 선택될 때나 마우스 클릭으로 선택될 때는 '옮겨 다님'으로 안 침 (방향 입력으로 바뀐 것만).
    /// </summary>
    [DisallowMultipleComponent]
    public class UiButtonHaptics : MonoBehaviour, ISelectHandler, IPointerClickHandler
    {
        private Button _button;
        private Selectable _selectable;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _selectable = GetComponent<Selectable>();
            if (_button != null) _button.onClick.AddListener(OnButtonClick);
        }

        private void OnDestroy()
        {
            if (_button != null) _button.onClick.RemoveListener(OnButtonClick);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (eventData is not AxisEventData) return;
            if (_selectable != null && !_selectable.IsInteractable()) return;
            GamepadHaptics.UiSelect();
        }

        // Button은 onClick(마우스·패드 Submit 둘 다)으로, Button이 없는 스킬 노드는 클릭으로
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button != null) return;
            if (eventData.button != PointerEventData.InputButton.Left || eventData.dragging) return;
            GamepadHaptics.UiClick();
        }

        private void OnButtonClick()
        {
            GamepadHaptics.UiClick();
        }
    }
}
