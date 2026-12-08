using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SkillNodeUI : MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("UI 연결")]
    public Image background;
    public TMP_Text label;
    public GameObject glow;

    // 배경과 강조 테두리를 담는 자식 오브젝트
    [SerializeField] private RectTransform shapeRoot;

    [Header("노드 크기")]
    [Min(1f)]
    [SerializeField] private float normalSize = 90f;

    [Min(1f)]
    [SerializeField] private float unlockSize = 105f;

    [Header("색상")]
    public Color purchasedColor =
        new Color(0.18f, 0.24f, 0.32f, 1f);

    [Header("연출")]
    public float popDelay = 0.25f;
    public float popDuration = 0.35f;
    public float punchDuration = 0.3f;

    public string NodeId { get; private set; }

    private NodeData _data;
    private RectTransform _rect;

    private bool _wasVisible;
    private bool _wasBought;
    private bool _wasGlowing;

    private Color _baseColor;
    private CanvasGroup _openingGroup;
    private float _restingAlpha;
    private bool _restingRaycasts;

    public void BeginOpening()
    {
        transform.DOKill();
        background.DOKill();
        background.color = _baseColor;
        if (_openingGroup == null && !TryGetComponent(out _openingGroup))
            _openingGroup = gameObject.AddComponent<CanvasGroup>();
        _restingAlpha = _openingGroup.alpha;
        _restingRaycasts = _openingGroup.blocksRaycasts;
        _openingGroup.blocksRaycasts = false;
        SetOpeningProgress(0f);
    }

    public void SetOpeningProgress(float progress)
    {
        _openingGroup.alpha = _restingAlpha * progress;
        transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, progress);
    }

    public void EndOpening()
    {
        SetOpeningProgress(1f);
        _openingGroup.blocksRaycasts = _restingRaycasts;
    }

    public void Setup(NodeData data)
    {
        _data = data;
        _rect = (RectTransform)transform;

        NodeId = data.id;
        label.text = data.id;
        gameObject.name = "Node_" + data.id;

        _wasVisible = false;
        _wasBought = false;
        _wasGlowing = false;

        transform.localScale = Vector3.one;
        SetGlow(false);

        ApplyShape();
    }

    private void ApplyShape()
    {
        if (shapeRoot == null || shapeRoot == _rect)
        {
            Debug.LogError(
                "Shape Root에는 노드 본체가 아닌 자식 Shape를 연결해주세요.",
                this
            );
            return;
        }

        bool isUnlockNode =
            _data.method == UpgradeMethod.Unlock;

        float size = isUnlockNode ? unlockSize : normalSize;
        float angle = isUnlockNode ? 45f : 0f;
        shapeRoot.anchorMin = new Vector2(0.5f, 0.5f);
        shapeRoot.anchorMax = new Vector2(0.5f, 0.5f);
        shapeRoot.pivot = new Vector2(0.5f, 0.5f);
        shapeRoot.anchoredPosition = Vector2.zero;
        shapeRoot.localScale = Vector3.one;

        shapeRoot.sizeDelta = new Vector2(size, size);
        shapeRoot.localRotation = Quaternion.Euler(0f, 0f, angle);
        float boundsSize = isUnlockNode
            ? size * Mathf.Sqrt(2f)
            : size;

        _rect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            boundsSize
        );

        _rect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            boundsSize
        );
    }

    public void ApplyState(bool bought, bool unlocked, bool canBuy, Color? branchColor = null,
        bool animateChanges = true)
    {
        bool visible = bought || unlocked;
        bool glowing = visible && !bought && canBuy;

        bool justShown = visible && !_wasVisible;
        bool justBought = bought && !_wasBought;
        bool glowChanged = glowing != _wasGlowing;

        _wasVisible = visible;
        _wasBought = bought;
        _wasGlowing = glowing;

        if (glowChanged)
        {
            SetGlow(glowing);
        }

        gameObject.SetActive(visible);

        if (!visible) return;

        if (branchColor is Color color)
        {
            float strength = bought ? 0.92f : (canBuy ? 0.72f : 0.37f);
            _baseColor = Color.Lerp(new Color32(17, 24, 33, 255), color, strength);
            Color linear = _baseColor.linear;
            float luminance = 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
            label.color = luminance > 0.18f ? Color.black : Color.white;
        }
        else if (bought)
        {
            _baseColor = purchasedColor;
            label.color = new Color(0.75f, 0.58f, 0.32f, 1f);
        }
        else
        {
            _baseColor = new Color(0.08f, 0.07f, 0.08f, 1f);

            label.color = canBuy
                ? Color.white
                : new Color(0.3f, 0.3f, 0.3f, 1f);
        }

        if (animateChanges && justBought)
        {
            PlayPunch();
        }
        else if (animateChanges && justShown)
        {
            PlayPopIn();
        }
        else
        {
            background.color = _baseColor;
        }
    }

    private void PlayPopIn()
    {
        transform.DOKill();
        background.DOKill();

        background.color = _baseColor;
        transform.localScale = Vector3.zero;

        transform.DOScale(1f, popDuration)
            .SetDelay(popDelay)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void PlayPunch()
    {
        transform.DOKill(true);
        background.DOKill();

        transform.localScale = Vector3.one;

        transform.DOPunchScale(
                Vector3.one * 0.25f,
                punchDuration,
                6,
                0.5f
            )
            .SetUpdate(true)
            .SetLink(gameObject);

        background.color = Color.white;

        background.DOColor(_baseColor, punchDuration)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void SetGlow(bool on)
    {
        if (glow == null) return;

        glow.transform.DOKill();
        glow.SetActive(on);

        if (!on) return;

        glow.transform.localScale = Vector3.one;

        glow.transform.DOScale(1.08f, 0.6f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(glow);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (eventData.dragging) return;
        if (NodeManager.Instance == null) return;

        NodeManager.Instance.TryBuy(NodeId);
        ShowTooltip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (SkillTooltip.Instance != null)
        {
            SkillTooltip.Instance.Hide();
        }
    }

    private void ShowTooltip()
    {
        if (SkillTooltip.Instance == null || _data == null)
            return;

        SkillTooltip.Instance.Show(_data, _rect);
    }

    private void OnDestroy()
    {
        transform.DOKill();

        if (background != null)
        {
            background.DOKill();
        }

        if (glow != null)
        {
            glow.transform.DOKill();
        }
    }
}
