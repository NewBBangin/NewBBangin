using UnityEngine;
using UnityEngine.EventSystems;

namespace Hyunwoo.GamepadInput
{
    /// <summary>
    /// 스킬 노드(KSM SkillNodeUI)를 패드로 고를 때 마우스와 똑같이 동작하게 이어 줌.
    /// 패드로 선택 = 마우스 올림(커짐·툴팁·소리), A = 왼클릭(구매·소리·진동). SkillTreePad가 Selectable과 함께 붙임.
    /// </summary>
    [DisallowMultipleComponent]
    public class SkillNodePadTarget : MonoBehaviour, ISelectHandler, IDeselectHandler, ISubmitHandler
    {
        /// <summary>패드(또는 코드)로 선택돼서 올림 상태를 대신 켜 둔 중인지</summary>
        public bool PadHovered { get; private set; }

        public void OnSelect(BaseEventData eventData)
        {
            // 마우스로 눌러서 선택된 건 실제 마우스 올림이 이미 처리함
            if (eventData is PointerEventData) return;

            PadHovered = true;
            ExecuteEvents.Execute(gameObject, LeftPointer(), ExecuteEvents.pointerEnterHandler);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            if (!PadHovered) return;

            PadHovered = false;
            ExecuteEvents.Execute(gameObject, LeftPointer(), ExecuteEvents.pointerExitHandler);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            ExecuteEvents.Execute(gameObject, LeftPointer(), ExecuteEvents.pointerClickHandler);
        }

        private void OnDisable()
        {
            PadHovered = false;
        }

        private static PointerEventData LeftPointer()
        {
            return new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        }
    }
}
