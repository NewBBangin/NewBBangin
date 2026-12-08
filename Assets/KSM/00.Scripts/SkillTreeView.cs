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

    // All timings below share one clock. Its last endpoint maps to openingRevealDuration.
    private const float WaveArrival = 0.66f;
    private const float WaveEnd = 0.92f;
    private const float NodeFade = 0.16f;
    private const float BranchStagger = 0.14f;

    private sealed class OpeningNode
    {
        public SkillNodeUI ui;
        public float start;
        public int pendingParents;
        public int depth;
    }

    private readonly Dictionary<string, OpeningNode> _openingNodes = new();
    private readonly List<(Image image, float start, float end)> _openingLines = new();
    private SkillTreeRevealRing _ring;
    private Tween _openingTween;
    private float _waveRadius;
    private float _timelineLength;
    private string _startId;
    private bool _refreshAfterOpening;

    [Header("계열 색상")]
    [SerializeField] private Color startColor = new Color32(249, 245, 233, 255);
    [SerializeField] private Color speedColor = new Color32(243, 198, 109, 255);
    [SerializeField] private Color specialColor = new Color32(244, 155, 152, 255);
    [SerializeField] private Color currencyColor = new Color32(114, 216, 189, 255);
    [SerializeField] private Color boosterColor = new Color32(181, 162, 246, 255);
    [SerializeField] private Color fuelColor = new Color32(128, 185, 244, 255);

    private Color? GetBranchColor(NodeBranch branch)
    {
        return branch switch
        {
            NodeBranch.Start => startColor,
            NodeBranch.Speed => speedColor,
            NodeBranch.Special => specialColor,
            NodeBranch.Currency => currencyColor,
            NodeBranch.Booster => boosterColor,
            NodeBranch.Fuel => fuelColor,
            _ => null
        };
    }

    private Dictionary<string, SkillNodeUI> _nodeUIs = new();
    
    private List<SkillLineUI> _lineUIs = new();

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
        if (a.activeInHierarchy) BeginOpeningReveal();
    }

    private void OnDisable()
    {
        StopOpening();
    }

    private void OnDestroy()
    { 
        if (closeBtn != null) closeBtn.onClick.RemoveListener(Close);
        if (openBtn != null) openBtn.onClick.RemoveListener(Open);
        if(NodeManager.Instance != null)
            NodeManager.Instance.OnChanged -= Refresh;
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
        foreach (SkillNodeUI ui in _nodeUIs.Values)
        {
            string id = ui.NodeId;
            ui.ApplyState(manager.IsBought(id), manager.IsUnlock(id), manager.CanBuy(id),
                GetBranchColor(manager.Nodes[id].branch), animateChanges);
        }
        foreach (var line in _lineUIs)
        {
            bool fromVisible = _nodeUIs[line.fromId].gameObject.activeSelf;
            bool toVisible = _nodeUIs[line.toId].gameObject.activeSelf;
            bool visible = fromVisible && toVisible;

            bool justShown = visible && !line.wasVisible;
            line.wasVisible = visible;

            line.image.gameObject.SetActive(visible);
            if (!visible) continue;

            bool highlighted = manager.IsBought(line.fromId)
                               && (manager.IsBought(line.toId) || manager.IsUnlock(line.toId));

            Color target = highlighted
                ? new Color(1f, 0.65f, 0.2f, 1f)
                : new Color(0.25f, 0.22f, 0.18f, 1f);

            if (GetBranchColor(manager.Nodes[line.toId].branch) is Color childColor)
                target = Color.Lerp(new Color32(17, 24, 33, 255), childColor, highlighted ? 0.77f : 0.35f);

            line.image.DOKill(); 
            if (!animateChanges)
            {
                line.image.color = target;
                line.image.fillAmount = 1f;
            }
            else if (justShown)
            {
                line.image.color = target;
                line.image.fillAmount = 0f;
                line.image.DOFillAmount(1f, 0.25f)
                    .SetEase(Ease.OutQuad)
                    .SetUpdate(true)
                    .SetLink(line.image.gameObject);
            }
            else
            {
                line.image.fillAmount = 1f;
                line.image.DOColor(target, 0.2f)
                    .SetUpdate(true)
                    .SetLink(line.image.gameObject);
            }
        }
    }
    public void Close()
    {
        a.SetActive(false);
        StopOpening();
    }

    public void Open()
    {
        if (a.activeSelf) return;
        a.SetActive(true);
        if (_nodeUIs.Count == 0) return; // Start builds a panel opened before its first frame.
        RefreshState(false);
        BeginOpeningReveal();
    }

    private void BeginOpeningReveal()
    {
        StopOpening();
        if (openingRevealDuration <= 0f || _startId == null) return;

        Vector2 origin = ((RectTransform)_nodeUIs[_startId].transform).anchoredPosition;
        _waveRadius = Mathf.Max(1f, spacing * 0.7f);
        foreach (var entry in _nodeUIs)
        {
            SkillNodeUI ui = entry.Value;
            if (!ui.gameObject.activeSelf) continue;
            float distance = Vector2.Distance(origin, ((RectTransform)ui.transform).anchoredPosition);
            _waveRadius = Mathf.Max(_waveRadius, distance);
            _openingNodes.Add(entry.Key, new OpeningNode { ui = ui, start = distance });
            ui.BeginOpening();
        }

        if (_openingNodes.Count == 0) return;
        foreach (var entry in _openingNodes)
            entry.Value.start = entry.Key == _startId ? 0f : 0.04f + WaveArrival * entry.Value.start / _waveRadius;

        ScheduleOpeningLines();
        if (_ring == null) _ring = SkillTreeRevealRing.Create(linesLayer);
        _ring.rectTransform.anchoredPosition = origin;
        _ring.gameObject.SetActive(true);
        SampleOpening(0f);
        _openingTween = DOVirtual.Float(0f, 1f, openingRevealDuration, SampleOpening)
            .SetEase(Ease.Linear).SetUpdate(true).OnComplete(FinishOpening);
    }

    private void ScheduleOpeningLines()
    {
        var nodes = NodeManager.Instance.Nodes;
        var ready = new Queue<string>();
        foreach (var entry in _openingNodes)
        {
            foreach (string parent in nodes[entry.Key].parents)
                if (_openingNodes.ContainsKey(parent)) entry.Value.pendingParents++;
            if (entry.Value.pendingParents == 0) ready.Enqueue(entry.Key);
        }

        // A returning branch waits for the wave to reach its upstream nodes.
        int maxDepth = 1;
        while (ready.Count > 0)
        {
            string id = ready.Dequeue();
            OpeningNode parent = _openingNodes[id];
            foreach (string childId in nodes[id].children)
            {
                if (!_openingNodes.TryGetValue(childId, out OpeningNode child)) continue;
                child.start = Mathf.Max(child.start, parent.start);
                child.depth = Mathf.Max(child.depth, parent.depth + 1);
                maxDepth = Mathf.Max(maxDepth, child.depth);
                if (--child.pendingParents == 0) ready.Enqueue(childId);
            }
        }

        _timelineLength = WaveEnd;
        // Share a fixed stagger budget across levels even when the full tree is visible.
        foreach (OpeningNode node in _openingNodes.Values)
        {
            node.start += BranchStagger * node.depth / maxDepth;
            _timelineLength = Mathf.Max(_timelineLength, node.start + NodeFade);
        }
        foreach (SkillLineUI line in _lineUIs)
        {
            if (!line.image.gameObject.activeSelf) continue;
            float parentStart = _openingNodes[line.fromId].start;
            float childStart = _openingNodes[line.toId].start;
            float lead = Mathf.Clamp((childStart - parentStart) * 0.3f, 0f, 0.045f);
            float start = parentStart + lead;
            float end = Mathf.Max(start, childStart) + 0.018f;
            _openingLines.Add((line.image, start, end));
            _timelineLength = Mathf.Max(_timelineLength, end);
        }
    }

    private void SampleOpening(float progress)
    {
        float time = progress * _timelineLength;
        if (time < WaveEnd)
            _ring.SetRadius(_waveRadius * time / WaveArrival,
                1f - Mathf.InverseLerp(WaveArrival * 0.75f, WaveEnd, time));
        else if (_ring.gameObject.activeSelf)
            _ring.gameObject.SetActive(false);
        foreach (var line in _openingLines)
            line.image.fillAmount = Mathf.InverseLerp(line.start, line.end, time);
        foreach (OpeningNode node in _openingNodes.Values)
        {
            float fade = Mathf.Clamp01((time - node.start) / NodeFade);
            node.ui.SetOpeningProgress(1f - (1f - fade) * (1f - fade));
        }
    }

    private void StopOpening()
    {
        if (_openingTween == null) return;
        _openingTween.Kill();
        FinishOpening();
    }

    private void FinishOpening()
    {
        _openingTween = null;
        foreach (OpeningNode node in _openingNodes.Values)
            if (node.ui != null) node.ui.EndOpening();
        foreach (var line in _openingLines)
            if (line.image != null) line.image.fillAmount = 1f;
        _openingNodes.Clear();
        _openingLines.Clear();
        if (_ring != null) _ring.gameObject.SetActive(false);
        if (_refreshAfterOpening)
        {
            _refreshAfterOpening = false;
            if (NodeManager.Instance != null) RefreshState(false);
        }
    }

    public void Build()
    {
        StopOpening();
        ClearView();
        _startId = null;

        var grid = NodeManager.Instance.LayoutGrid;
        var nodes = NodeManager.Instance.Nodes;

        Bounds treeBounds = default;
        int rowCount = grid.GetLength(0);
        int colCount = grid.GetLength(1);
        foreach (NodeData data in nodes.Values)
        {
            SkillNodeUI ui = Instantiate(nodePrefab, nodesLayer);
            ui.Setup(data);

            RectTransform rt = (RectTransform)ui.transform;
            rt.anchoredPosition =
                GridToPos(data.row, data.col, rowCount, colCount);

            Bounds nodeBounds = new Bounds(rt.anchoredPosition + rt.rect.center, rt.rect.size);
            if (_nodeUIs.Count == 0)
                treeBounds = nodeBounds;
            else
                treeBounds.Encapsulate(nodeBounds);

            _nodeUIs[data.id] = ui;
            if (data.parents.Count == 0 && (_startId == null || data.id == "S"))
            {
                zoomPan.CenterOn(rt.anchoredPosition);
                _startId = data.id;
            }
        }
        zoomPan.SetTreeBounds(treeBounds);
        foreach (NodeData data in nodes.Values)
        {
            foreach (string childId in data.children)
            {
               RectTransform fromNode = (RectTransform)_nodeUIs[data.id].transform;

                RectTransform toNode = (RectTransform)_nodeUIs[childId].transform;

                Vector2 from = fromNode.anchoredPosition;
                Vector2 to = toNode.anchoredPosition;

                RectTransform line = CreateLine(from, to);
                Image lineImage = line.GetComponent<Image>();
                SkillLineUI lines = new();
                lines.image = lineImage;
                lines.fromId = data.id; 
                lines.toId = childId;

                _lineUIs.Add(lines);
                
            }
        }
    }

    private void ClearView()
    {
        foreach (SkillNodeUI ui in _nodeUIs.Values)
        {
            if (ui == null) continue;

            ui.gameObject.SetActive(false);
            Destroy(ui.gameObject);
        }

        foreach (var line in _lineUIs)
        {
            if (line.image == null) continue;

            line.image.gameObject.SetActive(false);
            Destroy(line.image.gameObject);
        }

        _nodeUIs.Clear();
        _lineUIs.Clear();
    }

    private Vector2 GridToPos(
        int row,
        int col,
        int rowCount,
        int colCount)
    {
        float x = (col - (colCount - 1) / 2f) * spacing;
        float y = -(row - (rowCount - 1) / 2f) * spacing;

        return new Vector2(x, y);
    }

    private RectTransform CreateLine(Vector2 a, Vector2 b)
    {
        RectTransform line = Instantiate(linePrefab, linesLayer);
        Vector2 diff = b - a;

        line.anchoredPosition = (a + b) / 2f;
        line.sizeDelta = new Vector2(diff.magnitude, lineThickness);

        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
        line.localEulerAngles = new Vector3(0f, 0f, angle);
        line.GetComponent<Image>().raycastTarget = false;

        return line;
    }
}
