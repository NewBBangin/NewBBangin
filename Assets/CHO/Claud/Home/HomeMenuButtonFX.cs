using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// 홈 메뉴 글자 버튼: 마우스를 올리면(또는 키보드로 선택하면)
// 글자색이 바뀌고 오른쪽으로 살짝 밀림. 버튼 오브젝트에 붙임.
public class HomeMenuButtonFX : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color normalColor = new Color32(0xEE, 0xE4, 0xD0, 0xFF);
    [SerializeField] private Color hoverColor = new Color32(0xE9, 0xAD, 0x45, 0xFF);
    [Tooltip("선택됐을 때 오른쪽으로 밀리는 거리 (0이면 안 밀림)")]
    [SerializeField] private float slide = 18f;
    [Tooltip("반응 속도")]
    [SerializeField] private float smooth = 14f;

    private RectTransform labelRect;
    private Vector2 basePos;
    private bool selected;
    private float k; // 0 = 보통, 1 = 선택

    private void Awake()
    {
        if (!label) label = GetComponentInChildren<TMP_Text>();
        if (!label)
        {
            enabled = false;
            return;
        }

        labelRect = label.rectTransform;
        basePos = labelRect.anchoredPosition;
        Apply();
    }

    private void OnDisable()
    {
        selected = false;
        k = 0f;
        if (label) Apply();
    }

    // 마우스를 올리면 그 버튼을 선택 상태로 → 하이라이트가 항상 하나만 켜짐
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) => selected = false;

    private void Update()
    {
        float target = selected ? 1f : 0f;
        // 설정창 열어서 timeScale이 0이어도 움직이게 unscaled 사용
        k = Mathf.Lerp(k, target, 1f - Mathf.Exp(-smooth * Time.unscaledDeltaTime));
        Apply();
    }

    private void Apply()
    {
        labelRect.anchoredPosition = basePos + Vector2.right * (slide * k);
        label.color = Color.Lerp(normalColor, hoverColor, k);
    }
}
