using System.Collections.Generic;
using DG.Tweening;
using KSM._00.Scripts;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeView : MonoBehaviour
{
    public RectTransform linesLayer;
    public RectTransform nodesLayer;
    public SkillNodeUI nodePrefab;
    public RectTransform linePrefab;
    public SkillTreePanZoom zoomPan;
    public GameObject a;
    public Button closeBtn;
    public Button openBtn;

    public float spacing = 140f;
    public float lineThickness = 6f;

    [Header("노드 열기 연출 · 전체 도달 시간 (초)")]
    [Tooltip("창을 연 순간부터 마지막 연결선과 노드가 완전히 나타날 때까지의 시간입니다. 0이면 즉시 표시합니다.")]
    [SerializeField, Min(0f)] private float openingRevealDuration = 0.75f;

    [Header("구매 연결선 연출")]
    [Tooltip("구매한 노드에서 새로 해금된 자식 노드까지 선이 차오르는 시간(초)입니다.")]
    [SerializeField, Min(0f)] private float purchaseLineDuration = 0.45f;

    [Header("계열 색상")]
    [SerializeField] private Color startColor = new Color32(249, 245, 233, 255);
    [SerializeField] private Color speedColor = new Color32(243, 198, 109, 255);
    [SerializeField] private Color specialColor = new Color32(244, 155, 152, 255);
    [SerializeField] private Color currencyColor = new Color32(114, 216, 189, 255);
    [SerializeField] private Color boosterColor = new Color32(181, 162, 246, 255);
    [SerializeField] private Color fuelColor = new Color32(128, 185, 244, 255);
    [SerializeField] private Color finalColor = new Color32(255, 214, 92, 255); // 종결 노드

    private const float WaveArrival = 0.66f;
    private const float WaveEnd = 0.92f;
    private const float NodeFade = 0.16f;
    private const float BranchStagger = 0.14f;

    private sealed class OpeningNode
    {
        public SkillNodeUI ui;
        public float distanceFromOrigin;
        public float startTime;
        public int remainingParents;
        public int depth;
    }

    private sealed class OpeningLine
    {
        public Image image;
        public float startTime;
        public float endTime;
    }

    private readonly Dictionary<string, SkillNodeUI> _nodeUIs = new();
    private readonly List<SkillLineUI> _lineUIs = new();
    private readonly Dictionary<string, OpeningNode> _openingNodes = new();
    private readonly List<OpeningLine> _openingLines = new();
    private string _startId;
    private SkillTreeRevealRing _ring;
    private Tween _openingTween;
    private float _waveRadius;
    private float _timelineLength;
    private bool _refreshAfterOpening;

    private void Awake()
    {
        closeBtn.onClick.AddListener(Close);
        openBtn.onClick.AddListener(Open);
    }

    private void Start()
    {
        Build();
        NodeManager.Instance.OnChanged += Refresh;
        RefreshState(false);

        if (a.activeInHierarchy)
            BeginOpeningReveal();
    }

    private void OnDisable()
    {
        StopOpening();
    }

    private void OnDestroy()
    {
        if (closeBtn != null)
            closeBtn.onClick.RemoveListener(Close);
        if (openBtn != null)
            openBtn.onClick.RemoveListener(Open);
        if (NodeManager.Instance != null)
            NodeManager.Instance.OnChanged -= Refresh;
    }

    public void Open()
    {
        if (a.activeSelf)
            return;

        a.SetActive(true);
        if (_nodeUIs.Count == 0)
            return;

        RefreshState(false);
        BeginOpeningReveal();
    }

    public void Close()
    {
        a.SetActive(false);
        StopOpening();
    }

    public void Build()
    {
        StopOpening();
        ClearView();
        _startId = null;

      
        string[,] grid = NodeManager.Instance.LayoutGrid;
        Dictionary<string, NodeData> nodes = NodeManager.Instance.Nodes;
        float centerRow = (grid.GetLength(0) - 1) / 2f;
        float centerColumn = (grid.GetLength(1) - 1) / 2f;
        Bounds treeBounds = default;

        foreach (NodeData node in nodes.Values)
        {
            SkillNodeUI nodeUI = Instantiate(nodePrefab, nodesLayer);
            nodeUI.Setup(node);

            RectTransform nodeRect = (RectTransform)nodeUI.transform;
            float x = (node.col - centerColumn) * spacing;
            float y = -(node.row - centerRow) * spacing;
            nodeRect.anchoredPosition = new Vector2(x, y);

            Vector2 nodeCenter = nodeRect.anchoredPosition + nodeRect.rect.center;
            Bounds nodeBounds = new Bounds(nodeCenter, nodeRect.rect.size);
            if (_nodeUIs.Count == 0)
                treeBounds = nodeBounds;
            else
                treeBounds.Encapsulate(nodeBounds);

            _nodeUIs[node.id] = nodeUI;
            bool isRoot = node.parents.Count == 0;
            if (isRoot && (_startId == null || node.id == "S"))
            {
                zoomPan.CenterOn(nodeRect.anchoredPosition);
                _startId = node.id;
            }
        }

        zoomPan.SetTreeBounds(treeBounds);
        BuildLines(nodes);
    }

    private void BuildLines(Dictionary<string, NodeData> nodes)
    {
        foreach (NodeData parent in nodes.Values)
        {
            foreach (string childId in parent.children)
            {
                RectTransform parentRect = (RectTransform)_nodeUIs[parent.id].transform;
                RectTransform childRect = (RectTransform)_nodeUIs[childId].transform;
                Vector2 from = parentRect.anchoredPosition;
                Vector2 to = childRect.anchoredPosition;

                RectTransform lineRect = Instantiate(linePrefab, linesLayer);
                Vector2 direction = to - from;
                lineRect.anchoredPosition = (from + to) / 2f;
                lineRect.sizeDelta = new Vector2(direction.magnitude, lineThickness);
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                lineRect.localEulerAngles = new Vector3(0f, 0f, angle);

                Image lineImage = lineRect.GetComponent<Image>();
                lineImage.raycastTarget = false;
                SkillLineUI line = new SkillLineUI
                {
                    fromId = parent.id,
                    toId = childId,
                    image = lineImage,
                    wasChildUnlocked = NodeManager.Instance.IsUnlock(childId)
                };
                _lineUIs.Add(line);
            }
        }
    }

    private void ClearView()
    {
        foreach (SkillNodeUI nodeUI in _nodeUIs.Values)
        {
            if (nodeUI == null)
                continue;

            nodeUI.gameObject.SetActive(false);
            Destroy(nodeUI.gameObject);
        }

        foreach (SkillLineUI line in _lineUIs)
        {
            if (line.image == null)
                continue;

            line.image.gameObject.SetActive(false);
            Destroy(line.image.gameObject);
        }

        _nodeUIs.Clear();
        _lineUIs.Clear();
    }

    public void Refresh()
    {
        if (_openingTween != null)
        {
            _refreshAfterOpening = true;
            return;
        }

        RefreshState(a.activeInHierarchy);
    }

    private void RefreshState(bool animateChanges)
    {
        NodeManager manager = NodeManager.Instance;
        bool showFinalNodes = manager.AllRegularNodesBought;
        foreach (SkillNodeUI nodeUI in _nodeUIs.Values)
        {
            string id = nodeUI.NodeId;
            // 종결 노드는 나머지 노드를 전부 사기 전엔 숨김 (다 사는 순간 트리 맨 위에 튀어나오며 연결선이 차오름)
            if (!showFinalNodes && manager.IsFinalNode(id))
            {
                nodeUI.gameObject.SetActive(false);
                continue;
            }

            bool isBought = manager.IsBought(id);
            bool isUnlocked = manager.IsUnlock(id);
            bool canBuy = manager.CanBuy(id);
            Color? branchColor = GetBranchColor(manager.Nodes[id].branch);
            nodeUI.ApplyState(isBought, isUnlocked, canBuy, branchColor, animateChanges);
        }

        foreach (SkillLineUI line in _lineUIs)
        {
            bool parentVisible = _nodeUIs[line.fromId].gameObject.activeSelf;
            bool childVisible = _nodeUIs[line.toId].gameObject.activeSelf;
            bool visible = parentVisible && childVisible;
            bool parentBought = manager.IsBought(line.fromId);
            bool childBought = manager.IsBought(line.toId);
            bool childUnlocked = manager.IsUnlock(line.toId);
            bool childJustUnlocked = childUnlocked && !line.wasChildUnlocked;
            line.wasChildUnlocked = childUnlocked;

            Image image = line.image;
            image.gameObject.SetActive(visible);
            if (!visible)
            {
                image.DOKill();
                continue;
            }

            bool highlighted = parentBought && (childBought || childUnlocked);
            Color targetColor = highlighted
                ? new Color(1f, 0.65f, 0.2f, 1f)
                : new Color(0.25f, 0.22f, 0.18f, 1f);

            Color? branchColor = GetBranchColor(manager.Nodes[line.toId].branch);
            if (branchColor.HasValue)
            {
                Color darkColor = new Color32(17, 24, 33, 255);
                float colorStrength = highlighted ? 0.77f : 0.35f;
                targetColor = Color.Lerp(darkColor, branchColor.Value, colorStrength);
            }

            if (!animateChanges)
            {
                image.DOKill();
                image.color = targetColor;
                image.fillAmount = 1f;
            }
            else if (parentBought && childJustUnlocked && !childBought && line.fillTween == null)
            {
                FillLine(line, targetColor, purchaseLineDuration);
            }
            else if (line.fillTween == null)
            {
                image.DOKill();
                image.fillAmount = 1f;
                image.DOColor(targetColor, 0.2f)
                    .SetUpdate(true)
                    .SetLink(image.gameObject);
            }
            else
            {
                image.color = targetColor;
            }
        }
    }

    private void FillLine(SkillLineUI line, Color color, float duration)
    {
        Image image = line.image;
        image.DOKill();
        image.color = color;
        if (duration <= 0f)
        {
            image.fillAmount = 1f;
            return;
        }

        image.fillAmount = 0f;
        line.fillTween = image.DOFillAmount(1f, duration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .SetLink(image.gameObject)
            .OnKill(() => line.fillTween = null);
    }

    private Color? GetBranchColor(NodeBranch branch)
    {
        switch (branch)
        {
            case NodeBranch.Start: return startColor;
            case NodeBranch.Speed: return speedColor;
            case NodeBranch.Special: return specialColor;
            case NodeBranch.Currency: return currencyColor;
            case NodeBranch.Booster: return boosterColor;
            case NodeBranch.Fuel: return fuelColor;
            case NodeBranch.Final: return finalColor;
            default: return null;
        }
    }

    private void BeginOpeningReveal()
    {
        StopOpening();
        if (openingRevealDuration <= 0f || _startId == null)
            return;

        RectTransform startRect = (RectTransform)_nodeUIs[_startId].transform;
        Vector2 origin = startRect.anchoredPosition;
        _waveRadius = Mathf.Max(1f, spacing * 0.7f);

        foreach (KeyValuePair<string, SkillNodeUI> entry in _nodeUIs)
        {
            SkillNodeUI nodeUI = entry.Value;
            if (!nodeUI.gameObject.activeSelf)
                continue;

            RectTransform nodeRect = (RectTransform)nodeUI.transform;
            float distance = Vector2.Distance(origin, nodeRect.anchoredPosition);
            _waveRadius = Mathf.Max(_waveRadius, distance);
            _openingNodes.Add(entry.Key, new OpeningNode { ui = nodeUI, distanceFromOrigin = distance });
            nodeUI.BeginOpening();
        }

        if (_openingNodes.Count == 0)
            return;

        foreach (KeyValuePair<string, OpeningNode> entry in _openingNodes)
        {
            OpeningNode node = entry.Value;
            if (entry.Key == _startId)
                node.startTime = 0f;
            else
                node.startTime = 0.04f + WaveArrival * node.distanceFromOrigin / _waveRadius;
        }

        ScheduleOpeningLines();
        if (_ring == null)
            _ring = SkillTreeRevealRing.Create(linesLayer);

        _ring.rectTransform.anchoredPosition = origin;
        _ring.gameObject.SetActive(true);
        SampleOpening(0f);
        _openingTween = DOVirtual.Float(0f, 1f, openingRevealDuration, SampleOpening)
            .SetEase(Ease.Linear)
            .SetUpdate(true)
            .OnComplete(FinishOpening);
    }

    private void ScheduleOpeningLines()
    {
        Dictionary<string, NodeData> nodes = NodeManager.Instance.Nodes;
        Queue<string> readyNodes = new Queue<string>();
        foreach (KeyValuePair<string, OpeningNode> entry in _openingNodes)
        {
            OpeningNode node = entry.Value;
            foreach (string parentId in nodes[entry.Key].parents)
            {
                if (_openingNodes.ContainsKey(parentId))
                    node.remainingParents++;
            }

            if (node.remainingParents == 0)
                readyNodes.Enqueue(entry.Key);
        }

        int maxDepth = 1;
        while (readyNodes.Count > 0)
        {
            string parentId = readyNodes.Dequeue();
            OpeningNode parent = _openingNodes[parentId];
            foreach (string childId in nodes[parentId].children)
            {
                if (!_openingNodes.TryGetValue(childId, out OpeningNode child))
                    continue;

                child.startTime = Mathf.Max(child.startTime, parent.startTime);
                child.depth = Mathf.Max(child.depth, parent.depth + 1);
                maxDepth = Mathf.Max(maxDepth, child.depth);

                child.remainingParents--;
                if (child.remainingParents == 0)
                    readyNodes.Enqueue(childId);
            }
        }

        _timelineLength = WaveEnd;
        foreach (OpeningNode node in _openingNodes.Values)
        {
            node.startTime += BranchStagger * node.depth / maxDepth;
            float fadeEnd = node.startTime + NodeFade;
            _timelineLength = Mathf.Max(_timelineLength, fadeEnd);
        }

        foreach (SkillLineUI line in _lineUIs)
        {
            if (!line.image.gameObject.activeSelf)
                continue;

            float parentStart = _openingNodes[line.fromId].startTime;
            float childStart = _openingNodes[line.toId].startTime;
            float lineDelay = Mathf.Clamp((childStart - parentStart) * 0.3f, 0f, 0.045f);
            float start = parentStart + lineDelay;
            float end = Mathf.Max(start, childStart) + 0.018f;
            _openingLines.Add(new OpeningLine { image = line.image, startTime = start, endTime = end });
            _timelineLength = Mathf.Max(_timelineLength, end);
        }
    }

    private void SampleOpening(float progress)
    {
        float time = progress * _timelineLength;
        if (time < WaveEnd)
        {
            float radius = _waveRadius * time / WaveArrival;
            float alpha = 1f - Mathf.InverseLerp(WaveArrival * 0.75f, WaveEnd, time);
            _ring.SetRadius(radius, alpha);
        }
        else if (_ring.gameObject.activeSelf)
        {
            _ring.gameObject.SetActive(false);
        }

        foreach (OpeningLine line in _openingLines)
        {
            float fillAmount = Mathf.InverseLerp(line.startTime, line.endTime, time);
            line.image.fillAmount = fillAmount;
        }

        foreach (OpeningNode node in _openingNodes.Values)
        {
            float fade = Mathf.Clamp01((time - node.startTime) / NodeFade);
            float easedFade = 1f - (1f - fade) * (1f - fade);
            node.ui.SetOpeningProgress(easedFade);
        }
    }

    private void StopOpening()
    {
        if (_openingTween == null)
            return;

        _openingTween.Kill();
        FinishOpening();
    }

    private void FinishOpening()
    {
        _openingTween = null;
        foreach (OpeningNode node in _openingNodes.Values)
        {
            if (node.ui != null)
                node.ui.EndOpening();
        }

        foreach (OpeningLine line in _openingLines)
        {
            if (line.image != null)
                line.image.fillAmount = 1f;
        }

        _openingNodes.Clear();
        _openingLines.Clear();
        if (_ring != null)
            _ring.gameObject.SetActive(false);

        if (_refreshAfterOpening)
        {
            _refreshAfterOpening = false;
            if (NodeManager.Instance != null)
                RefreshState(isActiveAndEnabled && a.activeInHierarchy);
        }
    }
}
