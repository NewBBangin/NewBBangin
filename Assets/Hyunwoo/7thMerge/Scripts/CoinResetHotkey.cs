#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

// 테스트용 단축키: F9를 누르면 코인을 0으로 만들고 저장함 (산 노드는 그대로).
// 씬에 따로 둘 필요 없이 플레이를 시작하면 스스로 생기고, 에디터와 Development Build에서만 동작함.
public class CoinResetHotkey : MonoBehaviour
{
    private const Key ResetKey = Key.F9;
    private const string SaveFileName = "skill-tree.json"; // NodeManager.SavePath와 같은 파일

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject go = new GameObject(nameof(CoinResetHotkey));
        go.hideFlags = HideFlags.DontSave;
        DontDestroyOnLoad(go);
        go.AddComponent<CoinResetHotkey>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !keyboard[ResetKey].wasPressedThisFrame) return;

        ResetCoin();
    }

    private static void ResetCoin()
    {
        NodeManager manager = NodeManager.Instance;
        if (manager != null)
        {
            // NodeManager가 저장 파일, 돈 텍스트, 스킬트리 UI(OnChanged)를 한 번에 갱신함
            manager.AddMoney(-manager.Coin);
            Debug.Log($"[CoinResetHotkey] 코인을 0으로 만들었습니다. (현재 {manager.Coin})");
            return;
        }

        // 이 씬에 NodeManager가 없으면 저장 파일의 coin 값만 직접 0으로 바꿈
        string path = Path.Combine(Application.persistentDataPath, SaveFileName);
        if (!File.Exists(path))
        {
            Debug.Log("[CoinResetHotkey] 저장 파일이 아직 없습니다. 바꿀 코인이 없습니다.");
            return;
        }

        string json = File.ReadAllText(path);
        string updated = Regex.Replace(json, "\"coin\"\\s*:\\s*-?\\d+", "\"coin\": 0");
        File.WriteAllText(path, updated);
        Debug.Log($"[CoinResetHotkey] 저장 파일의 코인을 0으로 만들었습니다. {path}");
    }
}
#endif
