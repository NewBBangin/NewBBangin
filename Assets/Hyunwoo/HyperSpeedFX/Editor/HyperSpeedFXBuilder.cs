using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hyunwoo.HyperSpeedFX.Editor
{
    // 7thMerge 게임 씬(CarScene_Foreign)에 초고속 화면 효과를 설치
    //  - 씬 루트에 "HyperSpeedFX" 오브젝트 (HyperSpeedFX: 메인 카메라 화면 효과)
    //  - CinemachineCamera에 HyperSpeedLens (시야각·떨림)
    // 여러 번 실행해도 같은 결과. 저장은 이 씬만 함 (프로젝트 전체 SaveAssets 안 함)
    public static class HyperSpeedFXBuilder
    {
        public const string ScenePath = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        public const string ShaderPath = "Assets/Hyunwoo/HyperSpeedFX/HyperSpeedFX.shader";
        private const string ObjectName = "HyperSpeedFX";

        [MenuItem("Tools/Hyper Speed FX/Install in CarScene_Foreign")]
        public static void InstallMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string result = Install();
            Debug.Log("[HyperSpeedFX] " + result);
        }

        public static string Install()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null) return "셰이더를 찾을 수 없음: " + ShaderPath;

            Camera cam = null;
            CinemachineCamera[] vcams = null;
            HyperSpeedFX fx = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (cam == null)
                    foreach (Camera c in root.GetComponentsInChildren<Camera>(true))
                        if (c.CompareTag("MainCamera")) { cam = c; break; }
                if (fx == null) fx = root.GetComponentInChildren<HyperSpeedFX>(true);
            }
            if (cam == null) return "MainCamera 태그 카메라가 없음";

            if (fx == null)
            {
                var go = new GameObject(ObjectName);
                SceneManager.MoveGameObjectToScene(go, scene);
                fx = go.AddComponent<HyperSpeedFX>();
            }
            var so = new SerializedObject(fx);
            so.FindProperty("targetCamera").objectReferenceValue = cam;
            so.FindProperty("shader").objectReferenceValue = shader;
            so.ApplyModifiedPropertiesWithoutUndo();

            int lensCount = 0;
            vcams = Object.FindObjectsByType<CinemachineCamera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (CinemachineCamera vcam in vcams)
            {
                if (vcam.gameObject.scene != scene) continue;
                if (vcam.GetComponent<HyperSpeedLens>() == null) vcam.gameObject.AddComponent<HyperSpeedLens>();
                lensCount++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"설치 완료: {fx.name} (카메라 {cam.name}), HyperSpeedLens {lensCount}개";
        }
    }
}
