using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo._7thMerge
{
    // 씬 이동 전에 빌드 세팅(Scene List)에 그 씬이 있는지 먼저 확인
    // 목록에 없는 씬을 그대로 LoadScene하면 에러가 남 (LoadSceneAsync는 null을 돌려줘서 화면만 검게 바뀌고 끝남)
    // → 미리 찾아보고, 없으면 경고만 남기고 이동하지 않음
    // 씬은 전체 경로("Assets/.../KSMScene.unity")나 이름("KSMScene")으로 지정할 수 있음
    // 경로가 목록에 없더라도 같은 이름의 씬이 목록에 하나뿐이면 그 씬으로 이동 (씬 파일을 옮겨도 동작)
    public static class SafeSceneLoad
    {
        public static bool TryGetBuildIndex(string scene, out int buildIndex)
        {
            buildIndex = -1;
            if (string.IsNullOrWhiteSpace(scene))
            {
                Debug.LogWarning("[Scene] 이동할 씬이 지정되지 않았습니다.");
                return false;
            }

            scene = scene.Trim().Replace('\\', '/');
            string name = Path.GetFileNameWithoutExtension(scene);
            int sameName = -1;
            int sameNameCount = 0;

            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (string.Equals(path, scene, StringComparison.OrdinalIgnoreCase))
                {
                    buildIndex = i;
                    return true;
                }

                if (string.Equals(Path.GetFileNameWithoutExtension(path), name, StringComparison.OrdinalIgnoreCase))
                {
                    sameName = i;
                    sameNameCount++;
                }
            }

            if (sameNameCount == 1)
            {
                buildIndex = sameName;
                return true;
            }

            Debug.LogWarning(sameNameCount > 1
                ? $"[Scene] '{scene}': 같은 이름의 씬이 빌드 세팅에 여러 개 있습니다. 전체 경로로 지정해 주세요."
                : $"[Scene] '{scene}' 씬이 빌드 세팅(Scene List)에 없어서 이동하지 않습니다.");
            return false;
        }

        public static bool IsValidBuildIndex(int buildIndex)
        {
            return buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings;
        }

        // 바로(동기) 이동. 이동했으면 true
        public static bool Load(string scene)
        {
            if (!TryGetBuildIndex(scene, out int buildIndex)) return false;
            SceneManager.LoadScene(buildIndex);
            return true;
        }

        public static bool Load(int buildIndex)
        {
            if (!IsValidBuildIndex(buildIndex))
            {
                Debug.LogWarning($"[Scene] 빌드 인덱스 {buildIndex}번 씬이 없어서 이동하지 않습니다. " +
                                 $"(빌드 세팅 씬 {SceneManager.sceneCountInBuildSettings}개)");
                return false;
            }

            SceneManager.LoadScene(buildIndex);
            return true;
        }
    }
}
