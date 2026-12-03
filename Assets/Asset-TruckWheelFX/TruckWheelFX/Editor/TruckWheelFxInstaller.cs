using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TruckWheelFX.Editor
{
    public static class TruckWheelFxInstaller
    {
        [MenuItem("Tools/Truck Wheel FX/Attach to Selected Truck")]
        private static void AttachFour() => AttachSelected(4);

        [MenuItem("Tools/Truck Wheel FX/Attach to Selected Truck (6 wheels)")]
        private static void AttachSix() => AttachSelected(6);

        private static void AttachSelected(int wheelCount)
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Truck Wheel FX", "Play 모드를 종료한 뒤 설치하세요.", "확인");
                return;
            }
            GameObject truck = Selection.activeGameObject;
            if (truck == null || !truck.scene.IsValid() || EditorUtility.IsPersistent(truck))
            {
                EditorUtility.DisplayDialog("Truck Wheel FX", "Hierarchy에서 움직이는 트럭의 루트 오브젝트를 선택하세요.", "확인");
                return;
            }
            Attach(truck.transform, wheelCount);
        }

        // Editor authoring API. All objects and references exist in the saved scene before Play.
        public static TruckWheelEffects Attach(Transform truck, int fallbackWheelCount = 4)
        {
            if (truck == null) throw new ArgumentNullException(nameof(truck));
            TruckWheelEffects existing = truck.GetComponentInChildren<TruckWheelEffects>(true);
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                Debug.Log("Truck Wheel FX가 이미 연결되어 있어 기존 설정을 선택했습니다.", existing);
                return existing;
            }
            Material dustMaterial = GetMaterial("TruckDust", 0f);
            Material gritMaterial = GetMaterial("TruckGrit", 1f);
            WheelCollider[] colliders = truck.GetComponentsInChildren<WheelCollider>(true);
            int count = colliders.Length > 0 ? colliders.Length : (fallbackWheelCount == 6 ? 6 : 4);
            Bounds bounds = VehicleBounds(truck);
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Attach Truck Wheel FX");
            var root = new GameObject("TruckWheelFX");
            try
            {
            root.transform.SetParent(truck, false);
            var effect = root.AddComponent<TruckWheelEffects>();
            var serialized = new SerializedObject(effect);
            serialized.FindProperty("vehicleRoot").objectReferenceValue = truck;
            serialized.FindProperty("heading").objectReferenceValue = truck;
            serialized.FindProperty("motionBody").objectReferenceValue = truck.GetComponentInParent<Rigidbody>();
            float worldWidth = truck.TransformVector(Vector3.right * bounds.size.x).magnitude;
            serialized.FindProperty("size").floatValue = Mathf.Clamp(worldWidth / 2.3f, 0.65f, 1.6f);
            SerializedProperty wheels = serialized.FindProperty("wheels");
            wheels.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                WheelCollider collider = colliders.Length > 0 ? colliders[i] : null;
                string label = collider != null ? "Contact_" + collider.name : ContactName(i, count);
                var anchor = new GameObject(label);
                anchor.transform.SetParent(root.transform, false);
                if (collider != null)
                {
                    float radius = collider.radius * Mathf.Abs(collider.transform.lossyScale.y);
                    anchor.transform.position = collider.transform.TransformPoint(collider.center) - collider.transform.up * radius;
                }
                else anchor.transform.localPosition = ContactPosition(bounds, i, count);
                ParticleSystem dust = MakeParticles(anchor.transform, "Dust", dustMaterial, false);
                ParticleSystem grit = MakeParticles(anchor.transform, "Grit", gritMaterial, true);
                SerializedProperty wheel = wheels.GetArrayElementAtIndex(i);
                wheel.FindPropertyRelative("contactAnchor").objectReferenceValue = anchor.transform;
                wheel.FindPropertyRelative("wheelCollider").objectReferenceValue = collider;
                wheel.FindPropertyRelative("dust").objectReferenceValue = dust;
                wheel.FindPropertyRelative("grit").objectReferenceValue = grit;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // Register the complete authored hierarchy, including particle state and all references.
            Undo.RegisterCreatedObjectUndo(root, "Attach Truck Wheel FX");
            EditorSceneManager.MarkSceneDirty(truck.gameObject.scene);
            Undo.CollapseUndoOperations(undoGroup);
            Selection.activeGameObject = root;
            Debug.Log(colliders.Length > 0
                ? "Truck Wheel FX: WheelCollider 접지와 파티클을 연결했습니다. Play 모드에서 주행해 확인하세요."
                : "Truck Wheel FX: 임시 접지점을 만들었습니다. Scene 뷰에서 초록색 점을 각 타이어의 맨 아래로 옮기세요. 트럭의 앞 방향은 Heading의 파란 Z축입니다.", effect);
            return effect;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(root);
                throw;
            }
        }

        private static string AssetRoot()
        {
            foreach (string guid in AssetDatabase.FindAssets("TruckWheelEffects t:MonoScript"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                MonoScript script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script != null && script.GetClass() == typeof(TruckWheelEffects))
                    return Path.GetDirectoryName(Path.GetDirectoryName(path)).Replace('\\', '/');
            }
            throw new InvalidOperationException("TruckWheelEffects.cs 에셋을 찾지 못했습니다. 파일 묶음 전체를 Assets 아래로 복사하세요.");
        }

        private static Material GetMaterial(string name, float grit)
        {
            string root = AssetRoot();
            string generated = root + "/Generated";
            if (!AssetDatabase.IsValidFolder(generated)) AssetDatabase.CreateFolder(root, "Generated");
            string path = generated + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(root + "/Shaders/TruckDust.shader");
            if (shader == null) throw new InvalidOperationException("TruckDust.shader가 없습니다. Shaders 폴더도 함께 복사하세요.");
            material = new Material(shader) { name = name };
            material.SetFloat("_Grit", grit);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static ParticleSystem MakeParticles(Transform parent, string name, Material material, bool grit)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            ParticleSystem particles = go.GetComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.duration = 5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            main.startSpeed = 0;
            main.startSize3D = true;
            main.startLifetime = 1f;
            main.maxParticles = grit ? 16 : 48;
            main.gravityModifier = grit ? 0.6f : 0f;
            var emission = particles.emission; emission.enabled = false;
            var shape = particles.shape; shape.enabled = false;
            var size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, grit
                ? AnimationCurve.Linear(0, 1, 1, 0.65f)
                : new AnimationCurve(new Keyframe(0, 0.65f), new Keyframe(0.2f, 1f), new Keyframe(1, 1.75f)));
            var colour = particles.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                grit
                    ? new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0, 1) }
                    : new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.14f), new GradientAlphaKey(0.65f, 0.65f), new GradientAlphaKey(0, 1) });
            colour.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.minParticleSize = 0f;
            renderer.maxParticleSize = 0.2f;
            return particles;
        }

        private static Bounds VehicleBounds(Transform truck)
        {
            bool found = false;
            var bounds = new Bounds(new Vector3(0, 1.4f, 0), new Vector3(2.3f, 2.8f, 5.5f));
            foreach (Renderer renderer in truck.GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                Bounds local = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = local.center + Vector3.Scale(local.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 point = truck.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                }
            }
            return bounds;
        }

        private static Vector3 ContactPosition(Bounds bounds, int index, int count)
        {
            int axle = index / 2;
            float z = axle == 0 ? 0.77f : (count == 6 && axle == 1 ? 0.34f : 0.18f);
            return new Vector3(bounds.center.x + bounds.extents.x * (index % 2 == 0 ? -0.86f : 0.86f),
                bounds.min.y + 0.025f, Mathf.Lerp(bounds.min.z, bounds.max.z, z));
        }

        private static string ContactName(int i, int count)
        {
            string axle = i < 2 ? "Front" : (count == 6 && i < 4 ? "Middle" : "Rear");
            return "Contact_" + axle + (i % 2 == 0 ? "_L" : "_R");
        }
    }
}
