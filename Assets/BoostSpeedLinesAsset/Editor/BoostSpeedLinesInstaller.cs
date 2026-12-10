using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BoostSpeedLines.Editor
{
    /// <summary>Authoring only: saves the particle mesh, material, prefab and explicit camera wiring.</summary>
    public static class BoostSpeedLinesInstaller
    {
        private const string Root = "Assets/BoostSpeedLines";
        private const string Generated = Root + "/Generated";
        private const string PrefabPath = Generated + "/BoostSpeedLines.prefab";

        [MenuItem("Tools/Boost Speed Lines/Attach to Selected Camera")]
        public static void AttachToCamera()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before installing Boost Speed Lines.");
                return;
            }
            Camera camera = Selection.activeGameObject != null
                ? Selection.activeGameObject.GetComponent<Camera>() : null;
            if (camera == null)
            {
                EditorUtility.DisplayDialog("Boost Speed Lines", "Select the GameObject with your Camera component, then run this menu again.", "OK");
                return;
            }
            foreach (BoostSpeedLinesEffect existing in camera.GetComponentsInChildren<BoostSpeedLinesEffect>(true))
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("Boost Speed Lines is already attached to this camera.", existing);
                return;
            }
            GameObject prefab = CreateAssets();
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, camera.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Attach Boost Speed Lines");
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            var serialized = new SerializedObject(instance.GetComponent<BoostSpeedLinesEffect>());
            serialized.FindProperty("targetCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedProperties();
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.GetComponent<BoostSpeedLinesEffect>());
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            Selection.activeGameObject = instance;
        }

        public static GameObject CreateAssets()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing != null) return existing;
            if (!AssetDatabase.IsValidFolder(Generated)) AssetDatabase.CreateFolder(Root, "Generated");
            Shader shader = Shader.Find("Boost Speed Lines/Soft Additive");
            if (shader == null) throw new System.InvalidOperationException("Import the included SpeedLineUnlit.shader first.");
            string materialPath = Generated + "/SpeedLine.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "SpeedLine" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            string meshPath = Generated + "/SpeedLineQuad.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "SpeedLineQuad" };
                mesh.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0), new Vector3(.5f,.5f,0), new Vector3(-.5f,.5f,0) };
                mesh.uv = new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            GameObject go = new GameObject("BoostSpeedLines", typeof(ParticleSystem));
            try
            {
                ParticleSystem ps = go.GetComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.simulationSpeed = 0f;
                main.startSpeed = 0f;
                main.startSize3D = true;
                main.startRotation3D = true;
                main.maxParticles = 48;
                main.scalingMode = ParticleSystemScalingMode.Local;
                main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                var emission = ps.emission; emission.enabled = false;
                var shape = ps.shape; shape.enabled = false;
                ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Mesh;
                renderer.mesh = mesh;
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * 200f);
                var effect = go.AddComponent<BoostSpeedLinesEffect>();
                var serialized = new SerializedObject(effect);
                serialized.FindProperty("particles").objectReferenceValue = ps;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            }
            finally { Object.DestroyImmediate(go); AssetDatabase.SaveAssets(); }
        }
    }

    [CustomEditor(typeof(BoostSpeedLinesEffect))]
    public sealed class BoostSpeedLinesEffectEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            // Serialized scene/prefab values survive reimport. Apply only the requested look fields.
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("Apply Larger / Sharper Look"))
                {
                    serializedObject.Update();
                    serializedObject.FindProperty("lineLength").vector2Value = new Vector2(0.11f, 0.24f);
                    serializedObject.FindProperty("lineWidth").vector2Value = new Vector2(0.003f, 0.0055f);
                    Color tint = serializedObject.FindProperty("tint").colorValue;
                    tint.a = 0.8f;
                    serializedObject.FindProperty("tint").colorValue = tint;
                    serializedObject.ApplyModifiedProperties();
                }
            }
            EditorGUILayout.HelpBox("Enter Play mode to preview. Connect Feel > Events > Unity Events to PlayBoost / StopBoost, or PlayBoostForSeconds.", MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button("Preview boost (3 seconds)")) ((BoostSpeedLinesEffect)target).PlayBoostForSeconds(3f);
                if (GUILayout.Button("Stop boost")) ((BoostSpeedLinesEffect)target).StopBoost();
            }
        }
    }
}
