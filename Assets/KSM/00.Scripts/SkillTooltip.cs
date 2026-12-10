using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTooltip : MonoBehaviour
{
    public static SkillTooltip Instance;

    public CanvasGroup group;
    public RectTransform rect;
    public TMP_Text titleText;
    public TMP_Text effectText;
    public TMP_Text priceText;
    public TMP_Text stateText;
    public float gap = 16f;

    private Canvas _canvas;

    private void Awake()
    {
        Instance = this;
        _canvas = GetComponentInParent<Canvas>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    public void Show(NodeData data, RectTransform target)
    {
        RefreshContent(data, target);
        PlayShowAnimation();
    }

    internal void RefreshContent(NodeData data, RectTransform target)
    {
        FillText(data);
        LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
        PlaceBesideNode(target);
    }

    public void Hide()
    {
        group.DOKill();
        group.DOFade(0f, 0.1f).SetUpdate(true);
    }

    private void FillText(NodeData data)
    {
        NodeManager manager = NodeManager.Instance;
        bool bought = manager.IsBought(data.id);
        bool unlocked = manager.IsUnlock(data.id);
        int missingCoins = data.price - manager.Coin;

        titleText.text = data.name;
        bool showEffect = bought || unlocked;
        effectText.text = showEffect ? data.effect : "???";

        string priceColor = "#F2C46A";
        if (!bought && missingCoins > 0)
        {
            priceColor = "#FF6B5A";
        }
        priceText.text = $"가격  <color={priceColor}>{data.price} 코인</color>";

        if (bought)
        {
            stateText.text = "구매 완료";
        }
        else if (!unlocked)
        {
            stateText.text = "잠김";
        }
        else if (missingCoins > 0)
        {
            stateText.text = $"코인 {missingCoins} 부족";
        }
        else
        {
            stateText.text = "클릭해서 구매";
        }
    }

    private void PlaceBesideNode(RectTransform target)
    {
        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);
        float scale = _canvas.scaleFactor;
        Vector2 size = rect.rect.size * scale;
        float gapInPixels = gap * scale;

        rect.pivot = new Vector2(0f, 0.5f);
        float x = corners[2].x + gapInPixels;
        if (x + size.x > Screen.width)
        {
            rect.pivot = new Vector2(1f, 0.5f);
            x = corners[0].x - gapInPixels;
        }

        float nodeCenterY = (corners[0].y + corners[1].y) / 2f;
        float halfHeight = size.y / 2f;
        float y = Mathf.Clamp(nodeCenterY, halfHeight, Screen.height - halfHeight);
        rect.position = new Vector2(x, y);
    }

    private void PlayShowAnimation()
    {
        group.DOKill();
        rect.DOKill();
        group.DOFade(1f, 0.12f).SetUpdate(true);
        rect.localScale = Vector3.one * 0.9f;
        rect.DOScale(1f, 0.15f).SetEase(Ease.OutBack).SetUpdate(true);
    }
}
