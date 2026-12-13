using UnityEditor;
using UnityEngine;

public static class DriveResultPreview
{
    [MenuItem("Tools/Drive Results/Preview")]
    private static void Preview()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("Play 모드에서 실행해 주세요.");
            return;
        }

        DriveResultManager.Instance.ShowResult(68.6f, 2184f, 172f, 1436, 28720, "일반");
    }
}
