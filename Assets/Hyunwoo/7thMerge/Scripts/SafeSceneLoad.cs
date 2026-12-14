using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo._7thMerge
{
    public static class SafeSceneLoad
    {
        public static bool TryGetBuildIndex(string scene, out int buildIndex)
        {
            buildIndex = -1;
            if (string.IsNullOrWhiteSpace(scene))
            {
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

            return false;
        }

        public static bool IsValidBuildIndex(int buildIndex)
        {
            return buildIndex >= 0 && buildIndex < SceneManager.sceneCountInBuildSettings;
        }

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
                return false;
            }

            SceneManager.LoadScene(buildIndex);
            return true;
        }
    }
}
