using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hyunwoo.CityMapTools
{
    /// <summary>
    /// Map1 (sungwook's CityStage chunk) leaves ~20 m with no buildings at both ends of each side,
    /// so where two chunks meet the street opens onto empty ground and the skyline looks cut off.
    /// This builds a prefab variant of Map1 in our folder that copies some of Map1's own buildings
    /// into those end gaps, and points CityStage at the variant. Map1 itself is left untouched.
    /// </summary>
    public static class CityMapFillerBuilder
    {
        private const string Map1Path      = "Assets/sungwook/@Resources/Prefabs/Map/Variants/Map1.prefab";
        private const string CityStagePath = "Assets/sungwook/@Resources/Data/StageData/CityStage.asset";
        private const string OutDir        = "Assets/Hyunwoo/CityMap/Prefabs";
        private const string OutPath       = OutDir + "/Map1_Filled.prefab";
        private const string FillerRoot    = "EndFillers";

        // Half the chunk length in world units (floor collider 150 * root scale 2.03 / 2).
        private const float Half = 151.875f;
        private const float Pad  = 0.3f;

        private enum Side { Left = -1, Right = 1 }

        // name of a building inside Map1, which side of the road it is taken from,
        // and where it goes: its near-z edge (zMin) or far-z edge (zMax) in world units.
        private struct Fill
        {
            public string name; public Side side; public float? zMin; public float? zMax;
            public Fill(string n, Side s, float? min = null, float? max = null) { name = n; side = s; zMin = min; zMax = max; }
        }

        private static readonly Fill[] Fills =
        {
            // chunk start (-z end)
            new Fill("SM_Bld_Apartment_Stack_01", Side.Left,  min: -Half + Pad),
            new Fill("SM_Bld_Apartment_Stack_02", Side.Left,  min: -Half + Pad + 10.4f),
            new Fill("SM_Bld_OfficeSquare_03",    Side.Left,  min: -Half + Pad),
            new Fill("SM_Bld_Station_02",         Side.Right, min: -Half + Pad),
            new Fill("SM_Bld_Apartment_Stack_02", Side.Right, min: -Half + Pad),
            new Fill("SM_Bld_Apartment_Stack_02 (1)", Side.Right, min: -Half + Pad + 10.6f),

            // chunk end (+z end)
            new Fill("SM_Bld_Apartment_Stack_03", Side.Left,  max: Half - Pad - 10.4f),
            new Fill("SM_Bld_Apartment_Stack_01", Side.Left,  max: Half - Pad),
            new Fill("SM_Bld_OfficeSquare_03",    Side.Left,  max: Half - Pad),
            new Fill("SM_Bld_Station_02",         Side.Right, max: Half - Pad),
            new Fill("SM_Bld_OfficeOld_Large_01 (2)", Side.Right, max: Half - Pad),
            new Fill("SM_Bld_OfficeSquare_01",    Side.Right, max: Half - Pad - 34f),
        };

        [MenuItem("Tools/City Map/Build Map1 End Fillers", priority = 0)]
        public static void BuildMenu()
        {
            var path = Build();
            if (path != null) EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }

        public static string Build()
        {
            var map1 = AssetDatabase.LoadAssetAtPath<GameObject>(Map1Path);
            if (map1 == null) { Debug.LogError($"[CityMap] Missing {Map1Path}"); return null; }

            if (!AssetDatabase.IsValidFolder("Assets/Hyunwoo/CityMap")) AssetDatabase.CreateFolder("Assets/Hyunwoo", "CityMap");
            if (!AssetDatabase.IsValidFolder(OutDir)) AssetDatabase.CreateFolder("Assets/Hyunwoo/CityMap", "Prefabs");

            var scene = EditorSceneManager.NewPreviewScene();
            string saved = null;
            try
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(map1, scene);
                root.transform.position = Vector3.zero;

                var fillers = new GameObject(FillerRoot).transform;
                fillers.SetParent(root.transform, false);

                foreach (var f in Fills)
                {
                    var src = FindSource(root.transform, f.name, f.side, fillers);
                    if (src == null) { Debug.LogWarning($"[CityMap] No {f.side} '{f.name}' in Map1"); continue; }

                    var copy = Object.Instantiate(src.gameObject, src.parent);
                    copy.name = $"{f.name}_{(f.zMin.HasValue ? "Start" : "End")}";
                    copy.transform.SetParent(fillers, true);

                    var b = WorldBounds(copy.transform);
                    float dz = f.zMin.HasValue ? f.zMin.Value - b.min.z : f.zMax.Value - b.max.z;
                    copy.transform.position += new Vector3(0f, 0f, dz);
                }

                saved = PrefabUtility.SaveAsPrefabAsset(root, OutPath) != null ? OutPath : null;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }

            if (saved != null) AssignToCityStage(AssetDatabase.LoadAssetAtPath<GameObject>(saved));
            Debug.Log($"[CityMap] Built {saved}");
            return saved;
        }

        private static Transform FindSource(Transform root, string name, Side side, Transform skip)
        {
            var stack = new Stack<Transform>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var t = stack.Pop();
                if (t == skip) continue;
                if (t.name == name && t.GetComponentInChildren<Renderer>() != null)
                {
                    float cx = WorldBounds(t).center.x;
                    if (Mathf.Sign(cx) == (float)side) return t;
                }
                for (int i = t.childCount - 1; i >= 0; i--) stack.Push(t.GetChild(i));
            }
            return null;
        }

        private static Bounds WorldBounds(Transform t)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static void AssignToCityStage(GameObject variant)
        {
            var stage = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CityStagePath);
            if (stage == null || variant == null) return;

            var so = new SerializedObject(stage);
            var list = so.FindProperty("chunkPrefabs");
            for (int i = 0; i < list.arraySize; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                var cur = e.objectReferenceValue;
                if (cur == null || AssetDatabase.GetAssetPath(cur) != Map1Path) continue;
                e.objectReferenceValue = cur is Component c ? variant.GetComponent(c.GetType()) : variant;
            }
            if (so.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssetIfDirty(stage);
        }
    }
}
