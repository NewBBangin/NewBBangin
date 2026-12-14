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
    [SerializeField] private Image border;
    [SerializeField] private Image icon;
    [SerializeField] private Image purchasedMark;

    [System.Serializable]
    private struct IconEntry
    {
        public UpgradeTarget target;
        public Sprite sprite;
    }

    [Header("효과별 아이콘")]
    [SerializeField] private Sprite defaultIcon;
    [SerializeField] private IconEntry[] icons = System.Array.Empty<IconEntry>();
    [SerializeField] private RectTransform shapeRoot;

    [Header("노드 크기")]
    [Min(1f)]
    [SerializeField] private float normalSize = 90f;
    [Min(1f)]
    [SerializeField] private float unlockSize = 105f;
    [Min(1f)]
    [SerializeField] private float finalSize = 130f; // 종결 노드 (마름모, 가장 크게)

    [Header("색상")]
    public Color purchasedColor = new Color(0.18f, 0.24f, 0.32f, 1f);
    [Range(0f, 1f)] [SerializeField] private float unpurchasedBrightness = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float unpurchasedAlpha = 0.78f;
    [Range(0f, 1f)] [SerializeField] private float lockedBrightness = 0.40f;
    [Range(0f, 1f)] [SerializeField] private float lockedAlpha = 0.32f;

    [Header("연출")]
    public float popDelay = 0.25f;
    public float popDuration = 0.35f;
    public float punchDuration = 0.3f;
    [Min(1f)] [SerializeField] private float hoverScale = 1.05f;
    [Min(0f)] [SerializeField] private float hoverDuration = 0.12f;

    public string NodeId { get; private set; }

    private NodeData _data;
    private RectTransform _rect;
    private bool _wasUnlockedOrBought;
    private bool _wasBought;
    private bool _wasGlowing;
    private bool _isOpening;
    private static SkillNodeUI _tooltipOwner;
    private Tween _hoverTween;
    private Tween _motionTween;
    private float _hoverScale = 1f;
    private Vector3 _animationScale = Vector3.one;

    private Color _baseColor;
    private Image _glowImage;
    private CanvasGroup _openingGroup;
    private float _restingAlpha;
    private bool _restingRaycasts;

    public void Setup(NodeData data)
    {
        _data = data;
        _rect = (RectTransform)transform;
        NodeId = data.id;
        BindIcon(data);
        gameObject.name = "Node_" + data.id;

        _wasUnlockedOrBought = false;
        _wasBought = false;
        _wasGlowing = false;

        _motionTween?.Kill();
        ResetHover();
        SetAnimationScale(Vector3.one);
        _glowImage = glow != null ? glow.GetComponent<Image>() : null;
        if (purchasedMark != null)
        {
            purchasedMark.enabled = false;
        }
        SetGlow(false);
        ApplyShape();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        bool isLeftClick = eventData.button == PointerEventData.InputButton.Left;
        if (!isLeftClick || eventData.dragging)
        {
            return;
        }

        NodeManager manager = NodeManager.Instance;
        if (manager == null)
        {
            return;
        }

        manager.TryBuy(NodeId);
        ShowTooltip();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isActiveAndEnabled || _isOpening)
        {
            return;
        }

        AnimateHover(hoverScale);
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isActiveAndEnabled && !_isOpening)
        {
            AnimateHover(1f);
        }
        HideOwnedTooltip();
    }

    private void ShowTooltip()
    {
        SkillTooltip tooltip = SkillTooltip.Instance;
        if (tooltip == null || _data == null)
        {
            return;
        }

        _tooltipOwner = this;
        tooltip.Show(_data, _rect);
    }

    private void HideOwnedTooltip(bool immediately = false)
    {
        if (_tooltipOwner != this)
        {
            return;
        }

        _tooltipOwner = null;
        SkillTooltip tooltip = SkillTooltip.Instance;
        if (tooltip != null)
        {
            tooltip.Hide();
            if (immediately && tooltip.group != null)
            {
                tooltip.group.DOComplete();
            }
        }
    }

    public void ApplyState(
        bool bought,
        bool unlocked,
        bool canBuy,
        Color? branchColor = null,
        bool animateChanges = true)
    {
        bool unlockedOrBought = unlocked || bought;
        bool showPurchaseGlow = unlocked && !bought && canBuy;
        bool becameUnlocked = unlockedOrBought && !_wasUnlockedOrBought;
        bool becameBought = bought && !_wasBought;
        bool glowChanged = showPurchaseGlow != _wasGlowing;

        _wasUnlockedOrBought = unlockedOrBought;
        _wasBought = bought;
        _wasGlowing = showPurchaseGlow;

        if (glowChanged)
        {
            SetGlow(showPurchaseGlow);
        }
        gameObject.SetActive(true);

        Color stateTint = GetStateTint(bought, unlocked);
        bool usesIconStyle = border != null || icon != null || purchasedMark != null;
        if (usesIconStyle)
        {
            ApplyIconColors(branchColor, stateTint);
        }
        else
        {
            ApplyLabelColors(branchColor, stateTint);
        }

        if (animateChanges && becameBought)
        {
            PlayPunch();
        }
        else if (animateChanges && becameUnlocked)
        {
            PlayPopIn();
        }
        else
        {
            background.DOKill();
            background.color = _baseColor;
        }
        if (_tooltipOwner == this && SkillTooltip.Instance != null)
        {
            SkillTooltip.Instance.RefreshContent(_data, _rect);
        }
    }

    public void BeginOpening()
    {
        if (_isOpening)
        {
            EndOpening();
        }
        _isOpening = true;
        ResetHover();
        _motionTween?.Kill();
        background.DOKill();
        background.color = _baseColor;

        if (_openingGroup == null && !TryGetComponent(out _openingGroup))
        {
            _openingGroup = gameObject.AddComponent<CanvasGroup>();
        }

        _restingAlpha = _openingGroup.alpha;
        _restingRaycasts = _openingGroup.blocksRaycasts;
        _openingGroup.blocksRaycasts = false;
        SetOpeningProgress(0f);
    }

    public void SetOpeningProgress(float progress)
    {
        if (!_isOpening)
        {
            return;
        }
        float alpha = _restingAlpha * progress;
        float scale = Mathf.Lerp(0.7f, 1f, progress);
        _openingGroup.alpha = alpha;
        SetAnimationScale(Vector3.one * scale);
    }

    public void EndOpening()
    {
        if (!_isOpening)
        {
            return;
        }
        SetOpeningProgress(1f);
        _openingGroup.blocksRaycasts = _restingRaycasts;
        _isOpening = false;
    }

    private void BindIcon(NodeData data)
    {
        bool showIcon = false;
        if (icon != null)
        {
            Sprite selected = FindIcon(data.target);
            icon.sprite = selected;
            showIcon = selected != null;
            icon.enabled = showIcon;
        }

        if (label != null)
        {
            label.text = data.id;
            label.enabled = !showIcon;
        }
    }

    private Sprite FindIcon(UpgradeTarget target)
    {
        if (icons != null)
        {
            foreach (IconEntry entry in icons)
            {
                if (entry.target == target && entry.sprite != null)
                {
                    return entry.sprite;
                }
            }
        }
        return defaultIcon;
    }

    private void ApplyShape()
    {
        if (shapeRoot == null || shapeRoot == _rect)
        {
            Debug.LogError("Shape Root에는 노드 본체가 아닌 자식 Shape를 연결해주세요.", this);
            return;
        }

        bool isFinalNode = _data.branch == NodeBranch.Final;
        bool isUnlockNode = _data.method == UpgradeMethod.Unlock || isFinalNode; // 마름모 모양
        float sideLength = isFinalNode ? finalSize : isUnlockNode ? unlockSize : normalSize;
        float angle = isUnlockNode ? 45f : 0f;
        Vector2 center = new Vector2(0.5f, 0.5f);
        shapeRoot.anchorMin = center;
        shapeRoot.anchorMax = center;
        shapeRoot.pivot = center;
        shapeRoot.anchoredPosition = Vector2.zero;
        shapeRoot.localScale = Vector3.one;
        shapeRoot.sizeDelta = new Vector2(sideLength, sideLength);
        shapeRoot.localRotation = Quaternion.Euler(0f, 0f, angle);

        float boundsSize = isUnlockNode ? sideLength * Mathf.Sqrt(2f) : sideLength;
        _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, boundsSize);
        _rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, boundsSize);
    }

    private Color GetStateTint(bool bought, bool unlocked)
    {
        if (bought)
        {
            return Color.white;
        }

        float brightness = unlocked ? unpurchasedBrightness : lockedBrightness;
        float alpha = unlocked ? unpurchasedAlpha : lockedAlpha;
        return new Color(brightness, brightness, brightness, alpha);
    }

    private void ApplyIconColors(Color? branchColor, Color stateTint)
    {
        Color dark = new Color32(15, 23, 38, 255);
        Color ivory = new Color32(252, 239, 211, 255);
        Color accent = branchColor ?? new Color32(219, 198, 151, 255);
        _baseColor = Color.Lerp(dark, accent, 0.035f) * stateTint;
        Color outline = accent * stateTint;
        Color symbol = ivory * stateTint;

        if (border != null)
        {
            border.color = outline;
        }
        if (icon != null)
        {
            icon.color = symbol;
        }
        if (label != null)
        {
            label.color = symbol;
        }
        if (_glowImage != null)
        {
            Color glowColor = new Color(accent.r, accent.g, accent.b, 0.55f);
            _glowImage.color = glowColor * stateTint;
        }
    }

    private void ApplyLabelColors(Color? branchColor, Color stateTint)
    {
        Color backgroundColor = purchasedColor;
        Color textColor = new Color(0.75f, 0.58f, 0.32f, 1f);
        if (branchColor is Color accent)
        {
            Color dark = new Color32(17, 24, 33, 255);
            backgroundColor = Color.Lerp(dark, accent, 0.92f);
            Color linear = backgroundColor.linear;
            float luminance = 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
            textColor = luminance > 0.18f ? Color.black : Color.white;
        }

        _baseColor = backgroundColor * stateTint;
        if (label != null)
        {
            label.color = textColor * stateTint;
        }
    }

    private void AnimateHover(float targetScale)
    {
        _hoverTween?.Kill();
        if (hoverDuration <= 0f || Mathf.Approximately(_hoverScale, targetScale))
        {
            SetHoverScale(targetScale);
            return;
        }

        _hoverTween = DOTween.To(() => _hoverScale, SetHoverScale, targetScale, hoverDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetRecyclable(false)
            .SetLink(gameObject);
    }

    private void SetHoverScale(float scale)
    {
        _hoverScale = scale;
        transform.localScale = _animationScale * _hoverScale;
    }

    private void SetAnimationScale(Vector3 scale)
    {
        _animationScale = scale;
        transform.localScale = _animationScale * _hoverScale;
    }

    private void ResetHover()
    {
        _hoverTween?.Kill();
        _hoverTween = null;
        SetHoverScale(1f);
        HideOwnedTooltip(true);
    }

    private void PlayPopIn()
    {
        _motionTween?.Kill();
        background.DOKill();
        background.color = _baseColor;
        SetAnimationScale(Vector3.one * 0.9f);

        _motionTween = DOTween.To(() => _animationScale, SetAnimationScale, Vector3.one, popDuration)
            .SetDelay(popDelay)
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetRecyclable(false)
            .SetLink(gameObject);
    }

    private void PlayPunch()
    {
        _motionTween?.Kill(true);
        background.DOKill();
        SetAnimationScale(Vector3.one);

        Vector3 punchScale = Vector3.one * 0.25f;
        _motionTween = DOTween.Punch(() => _animationScale, SetAnimationScale, punchScale, punchDuration, 6, 0.5f)
            .SetUpdate(true)
            .SetRecyclable(false)
            .SetLink(gameObject);

        background.color = Color.white;
        background.DOColor(_baseColor, punchDuration)
            .SetUpdate(true)
            .SetLink(gameObject);
    }

    private void SetGlow(bool on)
    {
        if (glow == null)
        {
            return;
        }

        glow.transform.DOKill();
        glow.SetActive(on);
        if (!on)
        {
            return;
        }

        glow.transform.localScale = Vector3.one;
        glow.transform.DOScale(1.08f, 0.6f)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetLink(glow);
    }

    private void OnDisable()
    {
        ResetHover();
        _motionTween?.Kill();
        _motionTween = null;
        SetAnimationScale(Vector3.one);
        if (_isOpening)
        {
            EndOpening();
        }
        if (background != null)
        {
            background.DOKill();
            background.color = _baseColor;
        }
    }

    private void OnDestroy()
    {
        if (glow != null)
        {
            glow.transform.DOKill();
        }
    }
}
