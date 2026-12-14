#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;

public class CoinResetHotkey : MonoBehaviour
{
    private const Key ResetKey = Key.F9;
    private const string SaveFileName = "skill-tree.json";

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
            manager.AddMoney(-manager.Coin);
            return;
        }

        string path = Path.Combine(Application.persistentDataPath, SaveFileName);
        if (!File.Exists(path))
        {
            return;
        }

        string json = File.ReadAllText(path);
        string updated = Regex.Replace(json, "\"coin\"\\s*:\\s*-?\\d+", "\"coin\": 0");
        File.WriteAllText(path, updated);
    }
}
#endif
