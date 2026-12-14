using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using TMPro;
using UnityEngine;

public class NodeManager : MonoBehaviour
{
    [Serializable]
    private class NodeSaveData
    {
        public int saveVersion;
        public int coin;
        public long spentOnNodes;
        public List<string> boughtNodeIds;
    }

    private const int StartingCoin = 100;
    private const int SaveVersion = 1;
    private string SavePath => Path.Combine(Application.persistentDataPath, "skill-tree.json");

    public static NodeManager Instance;
    public TextAsset layoutCsv;
    public TextAsset nodesCsv;
    [SerializeField] private TextMeshProUGUI moneyText;

    private string[,] _layoutGrid;
    private readonly Dictionary<string, NodeData> _nodeDict = new();
    private readonly HashSet<string> _bought = new();
    private long _spentOnNodes;
    private readonly Dictionary<string, Vector2Int> _dirOffset = new()
    {
        { "U",  new Vector2Int(-1,  0) },
        { "D",  new Vector2Int( 1,  0) },
        { "L",  new Vector2Int( 0, -1) },
        { "R",  new Vector2Int( 0,  1) },
        { "UL", new Vector2Int(-1, -1) },
        { "UR", new Vector2Int(-1,  1) },
        { "DL", new Vector2Int( 1, -1) },
        { "DR", new Vector2Int( 1,  1) }
    };

    public string[,] LayoutGrid => _layoutGrid;
    public Dictionary<string, NodeData> Nodes => _nodeDict;
    public int Coin { get; private set; } = StartingCoin;
    public event Action OnChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // 스킬트리 씬에 다시 들어온 경우: 이미 살아있는 NodeManager(산 노드 기록 있음)를 계속 쓰고,
            // 이 씬의 돈 텍스트만 넘겨줌. 씬 버튼(노드 재설정 등)이 이쪽에 연결돼 있어서 지우지 않고 남겨 두고,
            // 호출은 Instance로 넘김 (지워진 대상의 OnClick은 Unity가 아예 호출하지 않음)
            Instance.SetMoneyText(moneyText);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);//씬이 바뀌어도 산 노드·코인 유지 (저장은 아직 없음)

        ParseLayout();
        ParseNodes();
        BuildLinks();
        LoadProgress();
        TextUpdate();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private List<string> SplitLines(string text)
    {
        List<string> lines = new();
        string[] rawLines = text.Split('\n');
        foreach (string rawLine in rawLines)
        {
            string line = rawLine.Trim('\r');
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
            }
        }
        return lines;
    }

    public void ParseLayout()
    {
        List<string> lines = SplitLines(layoutCsv.text);
        int rowCount = lines.Count;
        int columnCount = 0;
        string[][] rows = new string[rowCount][];

        for (int row = 0; row < rowCount; row++)
        {
            rows[row] = lines[row].Split(',');
            columnCount = Math.Max(columnCount, rows[row].Length);
        }

        _layoutGrid = new string[rowCount, columnCount];
        for (int row = 0; row < rowCount; row++)
        {
            string[] cells = rows[row];
            for (int column = 0; column < columnCount; column++)
            {
                string id = "";
                if (column < cells.Length)
                {
                    id = cells[column].Trim();
                }
                _layoutGrid[row, column] = id;

                if (id != "")
                {
                    Debug.Log($"[{row},{column}] = {id}");
                }
            }
        }
    }

    public void ParseNodes()
    {
        List<string> lines = SplitLines(nodesCsv.text);
        for (int row = 1; row < lines.Count; row++)
        {
            string[] cells = lines[row].Split(',');
            NodeData node = ReadNode(cells);
            _nodeDict.Add(node.id, node);
        }
    }

    private NodeData ReadNode(string[] cells)
    {
        NodeData node = new();
        node.id = cells[0].Trim();
        node.name = cells[1].Trim();
        node.price = int.Parse(cells[2].Trim());
        node.effect = cells[3].Trim();
        node.target = Enum.Parse<UpgradeTarget>(cells[5].Trim());
        node.method = Enum.Parse<UpgradeMethod>(cells[6].Trim());
        node.value = float.Parse(cells[7].Trim(), CultureInfo.InvariantCulture);

        if (cells.Length > 8 && !string.IsNullOrWhiteSpace(cells[8]))
        {
            string branchText = cells[8];
            bool parsed = Enum.TryParse(branchText.Trim(), true, out NodeBranch branch);
            if (parsed && Enum.IsDefined(typeof(NodeBranch), branch))
            {
                node.branch = branch;
            }
            else
            {
                Debug.LogWarning($"노드 {node.id}의 계열을 확인해주세요: {branchText}", this);
                node.branch = NodeBranch.None;
            }
        }

        Debug.Log($" 아이디 {node.id}: 타겟 {node.target} 메소드 {node.method} 값 {node.value}");
        node.directions = cells[4].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return node;
    }

    public void BuildLinks()
    {
        int rowCount = _layoutGrid.GetLength(0);
        int columnCount = _layoutGrid.GetLength(1);

        foreach (NodeData node in _nodeDict.Values)
        {
            node.parents.Clear();
            node.children.Clear();
        }

        SetNodePositions(rowCount, columnCount);
        foreach (NodeData node in _nodeDict.Values)
        {
            foreach (string direction in node.directions)
            {
                if (direction.StartsWith("@", StringComparison.Ordinal))
                {
                    LinkById(node, direction);
                }
                else
                {
                    LinkByDirection(node, direction, rowCount, columnCount);
                }
            }
        }

        foreach (NodeData node in _nodeDict.Values)
        {
            string start = node.parents.Count == 0 ? " ← 시작 노드" : "";
            Debug.Log($"{node.id} 사면 열림: [{string.Join(", ", node.children)}]{start}");
        }
    }

    private void SetNodePositions(int rowCount, int columnCount)
    {
        for (int row = 0; row < rowCount; row++)
        {
            for (int column = 0; column < columnCount; column++)
            {
                string id = _layoutGrid[row, column];
                if (_nodeDict.TryGetValue(id, out NodeData node))
                {
                    node.row = row;
                    node.col = column;
                }
            }
        }
    }

    private void LinkById(NodeData parent, string direction)
    {
        string childId = direction.Substring(1);
        if (childId == parent.id || !_nodeDict.ContainsKey(childId))
        {
            Debug.LogWarning($"노드 {parent.id}의 자식 ID를 확인해주세요: {direction}", this);
            return;
        }

        AddLink(parent, childId);
    }

    private void LinkByDirection(NodeData parent, string direction, int rowCount, int columnCount)
    {
        if (!TryGetDirectionOffset(direction, out Vector2Int offset))
        {
            Debug.LogWarning($"노드 {parent.id}의 연결방향을 확인해주세요: {direction}", this);
            return;
        }

        int childRow = parent.row + offset.x;
        int childColumn = parent.col + offset.y;
        if (childRow < 0 || childRow >= rowCount || childColumn < 0 || childColumn >= columnCount)
        {
            return;
        }

        string childId = _layoutGrid[childRow, childColumn];
        if (childId != "" && _nodeDict.ContainsKey(childId))
        {
            AddLink(parent, childId);
        }
    }

    private bool TryGetDirectionOffset(string token, out Vector2Int offset)
    {
        if (_dirOffset.TryGetValue(token, out offset))
        {
            return true;
        }

        int distanceStart = token.Length;
        while (distanceStart > 0 && char.IsDigit(token[distanceStart - 1]))
        {
            distanceStart--;
        }
        if (distanceStart == token.Length)
        {
            return false;
        }

        string direction = token.Substring(0, distanceStart);
        if (!_dirOffset.TryGetValue(direction, out Vector2Int step))
        {
            return false;
        }

        string distanceText = token.Substring(distanceStart);
        if (!int.TryParse(distanceText, out int distance) || distance <= 0)
        {
            return false;
        }

        int longestSide = Math.Max(_layoutGrid.GetLength(0), _layoutGrid.GetLength(1));
        if (distance >= longestSide)
        {
            return false;
        }

        offset = step * distance;
        return true;
    }

    private void AddLink(NodeData parent, string childId)
    {
        if (parent.children.Contains(childId))
        {
            return;
        }

        parent.children.Add(childId);
        _nodeDict[childId].parents.Add(parent.id);
    }

    public void AddMoney(int amount)
    {
        if (amount == 0) return;
        SaveProgress((long)Coin + amount, new List<string>(_bought), _spentOnNodes);
    }

    public bool TryBuy(string id)
    {
        if (!CanBuy(id))
        {
            return false;
        }

        NodeData node = _nodeDict[id];
        List<string> boughtNodeIds = new(_bought) { id };
        if (!SaveProgress(Coin - node.price, boughtNodeIds, _spentOnNodes + node.price))
        {
            return false;
        }

        Debug.Log($"{id} 노드를 {node.price} 코인에 구매했습니다. 남은 코인 {Coin}", this);
        return true;
    }

    public void ResetNodes()
    {
        // 씬에 다시 들어와 지워진 쪽에 버튼이 연결돼 있어도 살아있는 NodeManager가 초기화하도록 넘김
        if (Instance != null && Instance != this)
        {
            Instance.ResetNodes();
            return;
        }

        SaveProgress(Coin + _spentOnNodes, new List<string>(), 0);
    }

    private bool SaveProgress(long coin, List<string> boughtNodeIds, long spentOnNodes)
    {
        if (coin < int.MinValue || coin > int.MaxValue || spentOnNodes < 0)
        {
            Debug.LogWarning("처리할 코인 금액이 지원 범위를 벗어났습니다.", this);
            return false;
        }

        NodeSaveData data = new NodeSaveData
        {
            saveVersion = SaveVersion,
            coin = (int)coin,
            spentOnNodes = spentOnNodes,
            boughtNodeIds = boughtNodeIds
        };
        if (!WriteSaveFile(data)) return false;

        ApplyProgress(data);
        TextUpdate();
        OnChanged?.Invoke();
        return true;
    }

    private bool WriteSaveFile(NodeSaveData data)
    {
        string path = SavePath;
        string tempPath = path + ".tmp";

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }
        catch (Exception error)
        {
            Debug.LogError($"스킬 트리를 저장하지 못했습니다. {path}\n{error.Message}", this);
            return false;
        }

        return true;
    }

    private void LoadProgress()
    {
        string path = SavePath;
        if (!File.Exists(path)) return;

        try
        {
            NodeSaveData data = new NodeSaveData { coin = StartingCoin };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), data);
            if (data.boughtNodeIds == null)
            {
                throw new InvalidDataException("구매한 노드 ID 목록을 찾을 수 없습니다.");
            }

            bool oldSave = data.saveVersion == 0;
            if (oldSave)
            {
                data.saveVersion = SaveVersion;
                data.spentOnNodes = 0;
                foreach (string id in new HashSet<string>(data.boughtNodeIds))
                {
                    if (!string.IsNullOrEmpty(id) && _nodeDict.TryGetValue(id, out NodeData node))
                    {
                        data.spentOnNodes += Math.Max(0, node.price);
                    }
                }
            }

            if (data.spentOnNodes < 0)
            {
                throw new InvalidDataException("저장된 노드 구매 금액이 올바르지 않습니다.");
            }
            ApplyProgress(data);
            if (oldSave)
            {
                data.boughtNodeIds = new List<string>(_bought);
                WriteSaveFile(data);
            }
        }
        catch (Exception error)
        {
            Debug.LogWarning($"스킬 트리를 불러오지 못해 기본 상태로 시작합니다. {path}\n{error.Message}", this);
        }
    }

    private void ApplyProgress(NodeSaveData data)
    {
        Coin = data.coin;
        _spentOnNodes = data.spentOnNodes;
        _bought.Clear();
        foreach (string id in data.boughtNodeIds)
        {
            if (!string.IsNullOrEmpty(id) && _nodeDict.ContainsKey(id))
            {
                _bought.Add(id);
            }
        }
    }

    private void TextUpdate()
    {
        if (moneyText != null)
        {
            moneyText.SetText($"{Coin}원");
        }
    }

    // 스킬트리 씬에 다시 들어왔을 때 그 씬의 돈 텍스트로 바꿔 끼움
    public void SetMoneyText(TextMeshProUGUI text)
    {
        if (text == null) return;
        moneyText = text;
        TextUpdate();
    }

    public bool CanBuy(string id)
    {
        if (!_nodeDict.TryGetValue(id, out NodeData node))
        {
            return false;
        }
        if (IsBought(id) || !IsUnlock(id))
        {
            return false;
        }
        return node.price >= 0 && Coin >= node.price;
    }

    public bool IsBought(string id)
    {
        return _bought.Contains(id);
    }

    // 종결 노드(계열 Final)인지
    public bool IsFinalNode(string id)
    {
        return _nodeDict.TryGetValue(id, out NodeData node) && node.branch == NodeBranch.Final;
    }

    // 종결 노드를 뺀 모든 노드를 샀는지 (종결 노드가 나타나는 조건)
    public bool AllRegularNodesBought
    {
        get
        {
            foreach (NodeData node in _nodeDict.Values)
            {
                if (node.branch != NodeBranch.Final && !_bought.Contains(node.id))
                {
                    return false;
                }
            }
            return true;
        }
    }

    public bool IsUnlock(string id)
    {
        if (!_nodeDict.TryGetValue(id, out NodeData node))
        {
            return false;
        }
        // 종결 노드는 연결된 부모와 상관없이 나머지 노드를 전부 사야 열림
        if (node.branch == NodeBranch.Final)
        {
            return AllRegularNodesBought;
        }
        if (node.parents.Count == 0)
        {
            return true;
        }

        foreach (string parentId in node.parents)
        {
            if (IsBought(parentId))
            {
                return true;
            }
        }
        return false;
    }

    public float CalculateStat(UpgradeTarget target, float baseValue)
    {
        float percentBonus = GetPercentBonus(target);
        float percentFactor = 1f + percentBonus * 0.01f;
        float valueAfterAddition = baseValue + GetAddBonus(target);
        float valueAfterPercent = valueAfterAddition * percentFactor;
        return valueAfterPercent * GetMultiplier(target);
    }

    public float GetAddBonus(UpgradeTarget target)
    {
        return SumBonuses(target, UpgradeMethod.Add);
    }

    public float GetPercentBonus(UpgradeTarget target)
    {
        return SumBonuses(target, UpgradeMethod.AddPercent);
    }

    private float SumBonuses(UpgradeTarget target, UpgradeMethod method)
    {
        float total = 0f;
        foreach (string id in _bought)
        {
            NodeData node = _nodeDict[id];
            if (node.target == target && node.method == method)
            {
                total += node.value;
            }
        }
        return total;
    }

    public float GetMultiplier(UpgradeTarget target)
    {
        float multiplier = 1f;
        foreach (string id in _bought)
        {
            NodeData node = _nodeDict[id];
            if (node.target == target && node.method == UpgradeMethod.Multiply)
            {
                multiplier *= node.value;
            }
        }
        return multiplier;
    }

    public bool IsUpgradeUnlocked(UpgradeTarget target)
    {
        if (target == UpgradeTarget.None)
        {
            return false;
        }

        foreach (string id in _bought)
        {
            NodeData node = _nodeDict[id];
            if (node.target == target && node.method == UpgradeMethod.Unlock)
            {
                return true;
            }
        }
        return false;
    }
}
