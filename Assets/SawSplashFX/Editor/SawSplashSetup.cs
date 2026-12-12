using UnityEditor;
using UnityEngine;

namespace SawSplashFX.Editor
{
    public static class SawSplashSetup
    {
        const string ApplyMenu = "Tools/Saw Splash/Bind Selected CarGearPair";
        const string Folder = "Assets/SawSplashFX/Prefabs/";

        [MenuItem(ApplyMenu)]
        static void BindSelection()
        {
            var root = Selection.activeTransform;
            if (!root || EditorUtility.IsPersistent(root) || !root.gameObject.scene.IsValid() || Application.isPlaying)
            {
                Debug.LogWarning("편집 모드의 Hierarchy에서 CarGearPair를 선택하세요. 프리팹은 Prefab Mode로 열 수 있습니다.");
                return;
            }
            Bind(root);
        }

        public static bool Bind(Transform root)
        {
            var left = root.Find("Left Gear Mount/GrindHitbox");
            var right = root.Find("Right Gear Mount/GrindHitbox");
            if (!Ready(left) || !Ready(right))
            {
                Debug.LogWarning("양쪽 Gear Mount 아래에 GrindHitbox와 트리거 Box Collider가 있는지 확인하세요.", root);
                return false;
            }
            var ccw = Load("SawSplash_CCW");
            var cw = Load("SawSplash_CW");
            if (!ccw || !cw)
            {
                Debug.LogError("Assets/SawSplashFX/Prefabs에서 두 프리팹을 찾을 수 없습니다.", root);
                return false;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Bind Saw Splash");
            Assign(left,ccw);
            Assign(right,cw);
            Undo.CollapseUndoOperations(group);
            Debug.Log("양쪽 톱날에 이펙트를 연결했습니다. 좀비 루트에 Saw Splash Target을 추가하세요.", root);
            return true;
        }

        static bool Ready(Transform item) => item && item.TryGetComponent<BoxCollider>(out var box) && box.isTrigger;

        static ParticleSystem Load(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            return go ? go.GetComponent<ParticleSystem>() : null;
        }

        static void Assign(Transform target, ParticleSystem prefab)
        {
            if (!target.TryGetComponent<SawSplashEmitter>(out var emitter))
                emitter = Undo.AddComponent<SawSplashEmitter>(target.gameObject);
            using var data = new SerializedObject(emitter);
            var prop = data.FindProperty("splash");
            if (prop.objectReferenceValue == prefab) return;
            if (prop.objectReferenceValue)
            {
                Debug.LogWarning("이미 지정한 Splash 프리팹을 유지했습니다.", emitter);
                return;
            }
            prop.objectReferenceValue = prefab;
            data.ApplyModifiedProperties();
        }
    }
}

