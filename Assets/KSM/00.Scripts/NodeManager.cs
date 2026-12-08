using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class NodeManager : MonoBehaviour
{
   public static NodeManager Instance;
   public TextAsset layoutCsv;
   public TextAsset nodesCsv;
   private string[,] _layoutGrid;
   private Dictionary<string, NodeData> _nodeDict = new();

   private HashSet<string> _bought = new();
   public string[,] LayoutGrid => _layoutGrid;
   public Dictionary<string, NodeData> Nodes => _nodeDict;
   public int Coin { get; private set; } = 100;
   [SerializeField]private TextMeshProUGUI moneyText;
   public event Action OnChanged;

   private readonly Dictionary<string, Vector2Int> _dirOffset = new()
   {
      { "U",  new Vector2Int(-1,  0) },
      { "D",  new Vector2Int( 1,  0) },
      { "L",  new Vector2Int( 0, -1) },
      { "R",  new Vector2Int( 0,  1) },
      { "UL", new Vector2Int(-1, -1) },
      { "UR", new Vector2Int(-1,  1) },
      { "DL", new Vector2Int( 1, -1) },
      { "DR", new Vector2Int( 1,  1) },
   };

   private void Awake()
   {
      if (Instance == null)
         Instance = this;
      else
      {
         Destroy(gameObject);
         return;
      }
      ParseLayout();
      ParseNodes();
      BuildLinks();
      TextUpdate();
   }

   public void AddMoney(int amount)
   {
      Coin += amount;
   }

   private void TextUpdate()
   {
      moneyText.SetText($"{Coin}원");
   }

   public bool TryBuy(string id)
   {
      if(!CanBuy(id)) return false;
      Coin -= _nodeDict[id].price;
      TextUpdate();
      _bought.Add(id);
      
      Debug.Log(id +$"노드를{_nodeDict[id].price}가격에 구매하였습니다 남은 코인 {Coin}");
      OnChanged?.Invoke();
      return true;
   }

   public bool IsBought(string id)
   {
      return _bought.Contains(id);
   }

   public bool IsUnlock(string id)
   {
      if(!_nodeDict.ContainsKey(id))   return false;
      NodeData node = _nodeDict[id];
      if (node.parents.Count == 0) return true;
      foreach (var a in node.parents)
      {
         if (IsBought(a))
         {
            return true;
         }
      }

      return false;


   }

   public bool CanBuy(string id)
   {
      if (!_nodeDict.ContainsKey(id)) return false;
      if (IsBought(id)) return false;
      if (!IsUnlock(id)) return false;
      NodeData node = _nodeDict[id];
      if(node.price > Coin) return false;
      return true;
   }


   private List<string> SplitLines(string text)
   {
      string[] rawLines = text.Split('\n');
      List<string> lines = new();

      foreach (string raw in rawLines)
      {
         string clean = raw.Trim('\r');
         if (string.IsNullOrWhiteSpace(clean)) continue;
         lines.Add(clean);
      }
      return lines;
   }

   public void ParseLayout()
   {
      List<string> lines = SplitLines(layoutCsv.text);
      int rowCount = lines.Count;
      int colCount = 0;

      foreach (string line in lines)
      {
         int count = line.Split(',').Length;
         if (count > colCount)
         {
            colCount = count;
         }
      }

      _layoutGrid = new string[rowCount, colCount];
      for (int r = 0; r < rowCount; r++)
      {
         string[] cells = lines[r].Split(',');
         for (int c = 0; c < colCount; c++)
         {
            if (c < cells.Length)
               _layoutGrid[r, c] = cells[c].Trim();
            else
            {
               _layoutGrid[r, c] = "";
            }

            if (_layoutGrid[r, c] != "")
            {
               Debug.Log($"[{r},{c}] = {_layoutGrid[r, c]}");
            }
         }
      }
   }
   public void ParseNodes()
   {
      List<string> lines = SplitLines(nodesCsv.text);

      for (int i = 1; i < lines.Count; i++)   
      {
         string[] cell = lines[i].Split(',');
         NodeData data = new();
         data.id = cell[0].Trim();
         data.name = cell[1].Trim();
         data.price = int.Parse(cell[2].Trim());
         data.effect = cell[3].Trim();
         data.target = Enum.Parse<UpgradeTarget>(cell[5].Trim());
         data.method = Enum.Parse<UpgradeMethod>(cell[6].Trim());
         data.value = float.Parse(cell[7].Trim(),System.Globalization.CultureInfo.InvariantCulture);
         if (cell.Length > 8 && !string.IsNullOrWhiteSpace(cell[8]) &&
             (!Enum.TryParse(cell[8].Trim(), true, out data.branch) || !Enum.IsDefined(typeof(NodeBranch), data.branch)))
         {
            Debug.LogWarning($"노드 {data.id}의 계열을 확인해주세요: {cell[8]}", this);
            data.branch = NodeBranch.None;
         }
         Debug.Log($" 아이디 {data.id}: 타겟 {data.target} 메소드 {data.method} 값 {data.value}");
         

         data.directions = cell[4].Split(' ', StringSplitOptions.RemoveEmptyEntries);

         _nodeDict.Add(data.id, data);
      }
   }

   public void BuildLinks()
   {
      int rowCount = _layoutGrid.GetLength(0);
      int colCount = _layoutGrid.GetLength(1);

      foreach (NodeData node in _nodeDict.Values)
      {
         node.parents.Clear();
         node.children.Clear();
      }

      for (int r = 0; r < rowCount; r++)
      {
         for (int c = 0; c < colCount; c++)
         {
            string id = _layoutGrid[r, c];
            if (!_nodeDict.ContainsKey(id))
            {
               continue;
            }

            _nodeDict[id].row = r;
            _nodeDict[id].col = c;
         }
      }

      foreach (NodeData node in _nodeDict.Values)
      {
         foreach (string dir in node.directions)
         {
            // @ID는 현재 칸에서 임의의 위치에 있는 자식으로 직접 연결
            if (dir.StartsWith("@", StringComparison.Ordinal))
            {
               string childId = dir.Substring(1);
               if (childId == node.id || !_nodeDict.ContainsKey(childId))
                  Debug.LogWarning($"노드 {node.id}의 자식 ID를 확인해주세요: {dir}", this);
               else
                  AddLink(node, childId);
               continue;
            }

            if (!TryGetDirectionOffset(dir, out Vector2Int offset))
            {
               Debug.LogWarning($"노드 {node.id}의 연결방향을 확인해주세요: {dir}", this);
               continue;
            }

            int targetRow = node.row + offset.x;
            int targetCol = node.col + offset.y;

            if (targetRow < 0 || targetRow >= rowCount || targetCol < 0 || targetCol >= colCount)
            {
               continue;
            }

            string targetId = _layoutGrid[targetRow, targetCol];
            if (targetId == "" || !_nodeDict.ContainsKey(targetId))
            {
               continue;
            }

            AddLink(node, targetId);
         }
      }

      foreach (NodeData node in _nodeDict.Values)
      {
         string start = node.parents.Count == 0 ? " ← 시작 노드" : "";
         Debug.Log($"{node.id} 사면 열림: [{string.Join(", ", node.children)}]{start}");
      }

  
   }

   // U, DR 등은 한 칸, U2, DR3 등은 해당 방향으로 지정한 칸 수만큼 이동
   private bool TryGetDirectionOffset(string token, out Vector2Int offset)
   {
      if (_dirOffset.TryGetValue(token, out offset)) return true;

      int directionLength = token.Length;
      while (directionLength > 0 && char.IsDigit(token[directionLength - 1]))
         directionLength--;

      if (directionLength == token.Length ||
          !_dirOffset.TryGetValue(token.Substring(0, directionLength), out Vector2Int step) ||
          !int.TryParse(token.Substring(directionLength), out int distance) ||
          distance <= 0 || distance >= Math.Max(_layoutGrid.GetLength(0), _layoutGrid.GetLength(1)))
         return false;

      offset = step * distance;
      return true;
   }

   private void AddLink(NodeData parent, string childId)
   {
      if (parent.children.Contains(childId)) return;
      parent.children.Add(childId);
      _nodeDict[childId].parents.Add(parent.id);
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
      foreach (var id in _bought)
      {
         NodeData data =  _nodeDict[id];
         if (data.target == target && data.method == method)
         {
            total += data.value;
         }
         
      }
   return total;

   }
   public float GetMultiplier(UpgradeTarget target)
   {
      float total = 1f;
      foreach (var id in _bought)
      {
         NodeData data =  _nodeDict[id];
         if (data.target == target && data.method == UpgradeMethod.Multiply)
         {
            total *= data.value;
         }
         
      }
       

      return total;
   }
   
   public float CalculateStat(UpgradeTarget target, float baseValue)
   {
      float percentFactor = 1f + GetPercentBonus(target) * 0.01f;
      return (baseValue + GetAddBonus(target)) * percentFactor * GetMultiplier(target);
   }

   public bool IsUpgradeUnlocked(UpgradeTarget target)
   {
      if (target == UpgradeTarget.None)
      {
         return false;
      }

      foreach (string id in _bought)
      {
         NodeData data = _nodeDict[id];

         if (data.target == target &&
             data.method == UpgradeMethod.Unlock)
         {
            return true;
         }
      }

      return false;
   }


}
