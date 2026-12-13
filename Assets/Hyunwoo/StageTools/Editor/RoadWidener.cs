using System.Collections.Generic;

using System.Linq;
using System.Text;
using sungwook;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hyunwoo.StageTools
{
    /// <summary>
    /// 도로 폭 넓히기 (Tools > Stage Width (도로 폭)).
    ///
    /// City / Western / Market / Subway 스테이지의 청크 프리팹마다 "넓은 도로" 프리팹 변형(Variant)을 만들고,
    /// 그 변형을 쓰는 스테이지 사본(*_Wide.asset)을 만들어 7thMerge CarScene_Foreign이 그것을 쓰게 한다.
    /// 원본 청크 / 원본 스테이지 에셋(sungwook 씬, 5thMerge가 같이 씀)은 건드리지 않는다.
    ///
    /// 넓히는 방법 (청크 공간의 X = 도로 가로 방향):
    ///   x' = x * k            (|x| <= R, 원래 도로 안쪽: 비례로 벌어짐, k = (R + D) / R)
    ///   x' = x + sign(x) * D  (|x| >  R, 도로 밖: 양옆으로 D만큼 밀려남)
    /// - 도로 바깥에만 있는 덩어리(건물, 인도, 벽, 진열대...)는 통째로 ±D 이동
    /// - 도로를 가로지르는 넓은 면(도로 바닥, 천장, 지붕, 게이트 들보...)은 X로 늘림
    /// - 그 외 소품(가로등, 차선, 맨홀, 조명...)은 피벗 위치만 위 식대로 옮김 (모양은 그대로)
    /// - 도로 위 공중에 떠 있는 가운데 간판 묶음은 그대로 둠
    /// 청크 바닥 콜라이더(Chunk.floorCollider)도 같이 넓혀서 장애물 스폰 범위 / 픽업 배치가 넓어진 도로를 따른다.
    ///
    /// 원본 청크를 빌더로 다시 만들었다면 이 메뉴를 다시 실행하면 된다. 스테이지 사본의 chunkCount / spawnTime /
    /// desertGrip은 처음 만들 때만 원본에서 복사하고, 이후에는 사용자가 조절한 값을 유지한다 (obstacles 목록은 매번 원본을 따름).
    /// </summary>
    public static class RoadWidener
    {
        private const string OutDir    = "Assets/Hyunwoo/StageTools/WideRoad";
        private const string ChunkDir  = OutDir + "/Chunks";
        private const string StageDir  = OutDir + "/Stages";
        private const string MeshDirRoot = OutDir + "/Meshes";
        public  const string ScenePath = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        private const string PrefKey   = "Hyunwoo.RoadWidener.ExtraPerSide";
        public  const float  DefaultExtraPerSide = 8f;

        public static readonly string[] SourceStagePaths =
        {
            "Assets/sungwook/@Resources/Data/StageData/CityStage.asset",
            "Assets/Hyunwoo/WesternMap/WesternStage.asset",
            "Assets/sungwook/@Resources/Data/StageData/MarketStage.asset",
            "Assets/sungwook/@Resources/Data/StageData/SubwayStage.asset",
        };

        // classification thresholds (world metres)
        private const float Eps            = 0.05f;
        private const float SurfaceHeight  = 0.6f;  // thinner than this = lies on the ground (road strip, tile, marking)
        private const float SurfaceWidth   = 4f;    // ...and at least this wide across X = stretch it with the road
        private const float CompactWidth   = 5f;    // groups narrower than this move as one piece
        private const float OverheadClear  = 3f;    // geometry fully this far above the road counts as overhead

        public static float ExtraPerSide
        {
            get => EditorPrefs.GetFloat(PrefKey, DefaultExtraPerSide);
            set => EditorPrefs.SetFloat(PrefKey, Mathf.Max(0f, value));
        }

        [MenuItem("Tools/Stage Width (도로 폭)/Build Wide Road for 7thMerge (도로 넓히기)", priority = 10)]
        private static void BuildMenu()
        {
            string report = Build(ExtraPerSide);
            Debug.Log(report);
        }

        [MenuItem("Tools/Stage Width (도로 폭)/Use Original Road in 7thMerge (원래 폭으로)", priority = 11)]
        private static void RevertMenu()
        {
            Debug.Log(RepointScene(useWide: false));
        }

        /// <summary>Builds every wide chunk + wide stage, then points the open 7thMerge scene at them.</summary>
        public static string Build(float extraPerSide)
        {
            var log = new StringBuilder();
            EnsureFolder(ChunkDir);
            EnsureFolder(StageDir);
            RemapCache.Clear();

            foreach (string path in SourceStagePaths)
            {
                var src = AssetDatabase.LoadAssetAtPath<StageDataSO>(path);
                if (src == null) { log.AppendLine($"[RoadWidener] missing stage {path}"); continue; }

                var wideChunks = new List<GameObject>();
                foreach (GameObject chunk in src.chunkPrefabs)
                {
                    if (chunk == null) continue;
                    GameObject wide = WidenChunk(chunk, extraPerSide, $"{ChunkDir}/{chunk.name}_Wide.prefab", log);
                    if (wide != null) wideChunks.Add(wide);
                }
                WideStage(src, wideChunks.ToArray(), log);
            }

            log.Insert(0, $"[RoadWidener] road +{extraPerSide:0.#} m per side\n");
            log.AppendLine(RepointScene(useWide: true));
            return log.ToString();
        }

        public static StageDataSO WideStageFor(StageDataSO src) =>
            src == null ? null : AssetDatabase.LoadAssetAtPath<StageDataSO>($"{StageDir}/{src.name}_Wide.asset");

        #region Stage asset
        private static void WideStage(StageDataSO src, GameObject[] chunks, StringBuilder log)
        {
            string path = $"{StageDir}/{src.name}_Wide.asset";
            var dst = AssetDatabase.LoadAssetAtPath<StageDataSO>(path);
            if (dst == null)
            {
                dst = ScriptableObject.CreateInstance<StageDataSO>();
                dst.location   = src.location;
                dst.chunkCount = src.chunkCount;   // user-tuned afterwards (Tools > Stage Length): copied once only
                dst.desertGrip = src.desertGrip;
                dst.spawnTime  = src.spawnTime;
                AssetDatabase.CreateAsset(dst, path);
            }
            dst.chunkPrefabs = chunks;
            dst.obstacles = new List<ObstacleDataSO>(src.obstacles ?? new List<ObstacleDataSO>());
            EditorUtility.SetDirty(dst);
            AssetDatabase.SaveAssetIfDirty(dst);
            log.AppendLine($"  stage {dst.name}: {chunks.Length} chunks, {dst.obstacles.Count} obstacles, chunkCount {dst.chunkCount}, spawnTime {dst.spawnTime}");
        }

        /// <summary>Swaps every reference to the source stages in the open 7thMerge scene (MapManager, StageAtmosphere, ...).</summary>
        public static string RepointScene(bool useWide)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                return $"[RoadWidener] open {ScenePath} to switch its stages (active scene: {scene.path})";

            var map = new Dictionary<Object, Object>();
            foreach (string path in SourceStagePaths)
            {
                var src = AssetDatabase.LoadAssetAtPath<StageDataSO>(path);
                var wide = WideStageFor(src);
                if (src == null || wide == null) continue;
                if (useWide) map[src] = wide; else map[wide] = src;
            }

            int swapped = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                var so = new SerializedObject(mb);
                SerializedProperty it = so.GetIterator();
                bool changed = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    if (!map.TryGetValue(it.objectReferenceValue, out Object to)) continue;
                    it.objectReferenceValue = to;
                    changed = true;
                    swapped++;
                }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (swapped > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return $"[RoadWidener] {scene.name}: {swapped} stage references -> {(useWide ? "wide" : "original")}";
        }
        #endregion

        #region Chunk widening
        private sealed class Ctx
        {
            public float X0, R, D, K, Ground;
            public int Shifted, Moved, Stretched, Remapped, Kept, Mixed;
            public readonly List<string> Notes = new();
            public string MeshDir;                 // null = dry run (meshes are not saved)
            public readonly HashSet<string> WrittenMeshes = new();
            public readonly List<Mesh> TempMeshes = new();

            public float Map(float x)
            {
                float u = x - X0;
                return X0 + (Mathf.Abs(u) <= R ? u * K : u + Mathf.Sign(u) * D);
            }
        }

        /// <summary>Instantiates <paramref name="source"/>, widens it and saves it as a variant at <paramref name="outPath"/>.</summary>
        public static GameObject WidenChunk(GameObject source, float extraPerSide, string outPath, StringBuilder log, bool save = true)
        {
            if (!Chunk.TryMeasurePrefab(source, out Bounds floor))
            {
                log.AppendLine($"  {source.name}: no floor, skipped");
                return null;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                inst.transform.position = Vector3.zero;  // chunk space == world space from here on
                var c = new Ctx
                {
                    X0 = floor.center.x,
                    R = Mathf.Min(floor.center.x - floor.min.x, floor.max.x - floor.center.x),
                    D = extraPerSide,
                    Ground = floor.max.y,
                };
                c.K = (c.R + c.D) / c.R;
                if (save)
                {
                    c.MeshDir = $"{MeshDirRoot}/{source.name}";
                    EnsureFolder(c.MeshDir);
                }

                foreach (Transform child in inst.transform.Cast<Transform>().ToArray())
                    Process(child, c);

                WidenFloor(inst, c);

                GameObject saved = null;
                if (save)
                {
                    saved = PrefabUtility.SaveAsPrefabAsset(inst, outPath, out bool ok);
                    if (!ok) { log.AppendLine($"  {source.name}: save failed"); return null; }
                    DeleteStaleMeshes(c);
                    Chunk.TryMeasurePrefab(saved, out Bounds wide);
                    log.AppendLine($"  {source.name} -> {System.IO.Path.GetFileName(outPath)}: road {floor.size.x:0.##} -> {wide.size.x:0.##} m " +
                                   $"(shift {c.Shifted}, move {c.Moved}, stretch {c.Stretched}, remap {c.Remapped}, keep {c.Kept}, mixed {c.Mixed})");
                }
                else
                {
                    log.AppendLine($"  {source.name}: shift {c.Shifted}, move {c.Moved}, stretch {c.Stretched}, remap {c.Remapped}, keep {c.Kept}, mixed {c.Mixed}");
                }
                foreach (string n in c.Notes.Take(Verbose ? 400 : 40)) log.AppendLine("     " + n);
                foreach (Mesh m in c.TempMeshes) if (m != null) Object.DestroyImmediate(m);
                return saved;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        private static void Process(Transform t, Ctx c)
        {
            if (!SubtreeBounds(t, out Bounds b))
            {
                // empty marker: keep it where the road puts it
                MoveBy(t, c.Map(t.position.x) - t.position.x, c);
                return;
            }

            float a = b.min.x, z = b.max.x;

            // fully beyond the road edge on one side: everything there slides out by D
            if (a >= c.X0 + c.R - Eps) { Shift(t, +c.D, c); return; }
            if (z <= c.X0 - c.R + Eps) { Shift(t, -c.D, c); return; }

            // overhead sign / banner centred over the road and not reaching past it: leave as is
            if (b.min.y > c.Ground + OverheadClear && a >= c.X0 - c.R - 1.5f && z <= c.X0 + c.R + 1.5f && a < c.X0 && z > c.X0)
            {
                c.Kept++;
                return;
            }

            bool hasOwn = OwnBounds(t, out Bounds own, out bool ownIsPoint);
            Transform[] kids = t.Cast<Transform>().Where(k => SubtreeBounds(k, out _)).ToArray();

            if (kids.Length == 0)
            {
                Leaf(t, b, ownIsPoint, c);
                return;
            }

            // small group (car, lamp, bench, rack unit...): one piece
            if (b.size.x <= CompactWidth)
            {
                MoveRigid(t, b, c);
                return;
            }

            if (hasOwn && !ownIsPoint)
            {
                c.Mixed++;
                // a cross-section piece (tunnel segment...) whose own mesh spans the road: stretch it with its sub-meshes
                if (Spans(own, c) || (own.size.y < SurfaceHeight && own.size.x >= SurfaceWidth))
                {
                    if (Verbose) c.Notes.Add($"scale-all {PathOf(t)} x[{b.min.x:0.#},{b.max.x:0.#}]");
                    ScaleAboutCentre(t, b, c);
                    return;
                }
                // otherwise place the parent by its own mesh, then put each child where the road puts it
                c.Notes.Add($"mixed {PathOf(t)} own x[{own.min.x:0.#},{own.max.x:0.#}]");
                var before = kids.ToDictionary(k => k, k => k.position.x);
                MoveRigid(t, own, c);
                foreach (Transform k in kids)
                {
                    float parentMoved = k.position.x - before[k];
                    MoveBy(k, -parentMoved, c, count: false);  // undo, then place the child on its own
                    Process(k, c);
                }
                return;
            }

            foreach (Transform k in t.Cast<Transform>().ToArray()) Process(k, c);
        }

        private static void Leaf(Transform t, Bounds b, bool pointOnly, Ctx c)
        {
            if (pointOnly) { MoveBy(t, c.Map(t.position.x) - t.position.x, c); return; }

            bool flatWide = b.size.y < SurfaceHeight && b.size.x >= SurfaceWidth;
            if (flatWide || Spans(b, c))
            {
                bool inside = b.min.x >= c.X0 - c.R - Eps && b.max.x <= c.X0 + c.R + Eps;
                if (!inside && TryRemapMesh(t, c))
                {
                    if (Verbose) c.Notes.Add($"remap {PathOf(t)} x[{b.min.x:0.#},{b.max.x:0.#}] h{b.size.y:0.#}");
                    return;
                }
                if (Verbose) c.Notes.Add($"stretch {PathOf(t)} x[{b.min.x:0.#},{b.max.x:0.#}] h{b.size.y:0.#}");
                Stretch(t, b, c);
            }
            else
            {
                if (Verbose) c.Notes.Add($"move {PathOf(t)} x[{b.min.x:0.#},{b.max.x:0.#}] -> dx {c.Map(t.position.x) - t.position.x:0.#}");
                MoveRigid(t, b, c);
            }
        }

        // reaches across the middle half of the road (road strip, ceiling, roof, gate beam...)
        private static bool Spans(Bounds b, Ctx c) => b.min.x < c.X0 - c.R * 0.5f && b.max.x > c.X0 + c.R * 0.5f;

        /// <summary>Dry-run detail: list every stretched / moved piece in the log.</summary>
        public static bool Verbose;

        private static void Shift(Transform t, float dx, Ctx c)
        {
            t.position += new Vector3(dx, 0f, 0f);
            c.Shifted++;
        }

        private static void MoveBy(Transform t, float dx, Ctx c, bool count = true)
        {
            if (Mathf.Abs(dx) < 0.0005f) return;
            t.position += new Vector3(dx, 0f, 0f);
            if (count) c.Moved++;
        }

        // move by the pivot (props are authored with the pivot at their base), or the bounds centre if the pivot is odd
        private static void MoveRigid(Transform t, Bounds b, Ctx c)
        {
            float px = t.position.x;
            if (px < b.min.x - 1f || px > b.max.x + 1f) px = b.center.x;
            MoveBy(t, c.Map(px) - px, c);
        }

        private static void Stretch(Transform t, Bounds b, Ctx c)
        {
            float a = c.Map(b.min.x), z = c.Map(b.max.x);
            float target = z - a;
            if (b.size.x < 0.001f || target <= b.size.x + 0.001f) { MoveRigid(t, b, c); return; }

            // local axis that lines up best with the road's X
            int axis = 0;
            float best = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = t.TransformDirection(i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                float d = Mathf.Abs(dir.x);
                if (d > best) { best = d; axis = i; }
            }

            for (int iter = 0; iter < 3; iter++)
            {
                if (!SubtreeBounds(t, out Bounds now) || now.size.x < 0.001f) break;
                float s = target / now.size.x;
                if (Mathf.Abs(s - 1f) < 0.0005f) break;
                Vector3 ls = t.localScale;
                ls[axis] *= s;
                t.localScale = ls;
            }

            if (SubtreeBounds(t, out Bounds after)) t.position += new Vector3(a - after.min.x, 0f, 0f);
            c.Stretched++;
        }

        // Uniform X scale by K about the road centre: what is at the road edge lands on the new road edge.
        private static void ScaleAboutCentre(Transform t, Bounds b, Ctx c)
        {
            float wantCentre = c.X0 + (b.center.x - c.X0) * c.K;
            float target = b.size.x * c.K;
            int axis = AxisAlongX(t);
            for (int iter = 0; iter < 3; iter++)
            {
                if (!SubtreeBounds(t, out Bounds now) || now.size.x < 0.001f) break;
                float s = target / now.size.x;
                if (Mathf.Abs(s - 1f) < 0.0005f) break;
                Vector3 ls = t.localScale;
                ls[axis] *= s;
                t.localScale = ls;
            }
            if (SubtreeBounds(t, out Bounds after)) t.position += new Vector3(wantCentre - after.center.x, 0f, 0f);
            c.Stretched++;
        }

        private static int AxisAlongX(Transform t)
        {
            int axis = 0;
            float best = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = t.TransformDirection(i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                if (Mathf.Abs(dir.x) > best) { best = Mathf.Abs(dir.x); axis = i; }
            }
            return axis;
        }

        // Moves every vertex by the road map, so a combined mesh (boxes on both sides of the road in one mesh) keeps
        // its pieces' shapes and only the parts inside the road stretch. Writes a mesh copy; the source mesh is untouched.
        private static bool TryRemapMesh(Transform t, Ctx c)
        {
            if (!t.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null) return false;
            Mesh src = mf.sharedMesh;
            Mesh dst = RemapMesh(src, t, c);
            if (dst == null) return false;

            mf.sharedMesh = dst;
            foreach (MeshCollider mc in t.GetComponents<MeshCollider>())
            {
                if (mc.sharedMesh == src) mc.sharedMesh = dst;
                else if (mc.sharedMesh != null)
                {
                    Mesh m2 = RemapMesh(mc.sharedMesh, t, c);
                    if (m2 != null) mc.sharedMesh = m2;
                }
            }
            foreach (BoxCollider box in t.GetComponents<BoxCollider>()) RemapBox(box, c);
            c.Remapped++;
            return true;
        }

        // Pieces that differ only by their position along the road (Z) get the same remapped mesh: share it.
        private static readonly Dictionary<string, Mesh> RemapCache = new();

        private static string CacheKey(Mesh src, Matrix4x4 m)
        {
            var sb = new StringBuilder(src.GetInstanceID().ToString());
            for (int i = 0; i < 16; i++)
            {
                if (i == 14) continue;  // m23 = translation along Z (column-major index 14)
                sb.Append('|').Append(m[i].ToString("F4"));
            }
            return sb.ToString();
        }

        private static Mesh RemapMesh(Mesh src, Transform t, Ctx c)
        {
            string key = c.MeshDir != null ? CacheKey(src, t.localToWorldMatrix) : null;
            if (key != null && RemapCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            Mesh made = RemapMeshUncached(src, t, c);
            if (key != null && made != null) RemapCache[key] = made;
            return made;
        }

        private static Mesh RemapMeshUncached(Mesh src, Transform t, Ctx c)
        {
            Vector3[] verts;
            try { verts = src.vertices; }
            catch { return null; }
            if (verts == null || verts.Length == 0) return null;

            Matrix4x4 m = t.localToWorldMatrix, inv = t.worldToLocalMatrix;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 w = m.MultiplyPoint3x4(verts[i]);
                w.x = c.Map(w.x);
                verts[i] = inv.MultiplyPoint3x4(w);
            }

            Mesh dst = Object.Instantiate(src);
            dst.name = src.name + "_Wide";
            dst.vertices = verts;
            dst.RecalculateBounds();

            if (c.MeshDir == null) { c.TempMeshes.Add(dst); return dst; }  // dry run

            string file = $"{c.MeshDir}/{c.WrittenMeshes.Count:000}_{Sanitize(t.name)}.asset";
            c.WrittenMeshes.Add(file);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if (existing != null)
            {
                EditorUtility.CopySerialized(dst, existing);   // keep the asset's GUID across rebuilds
                existing.name = System.IO.Path.GetFileNameWithoutExtension(file);
                Object.DestroyImmediate(dst);
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssetIfDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(dst, file);
            return dst;
        }

        private static void RemapBox(BoxCollider box, Ctx c)
        {
            Transform t = box.transform;
            int axis = AxisAlongX(t);
            Vector3 lo = box.center, hi = box.center, zero = box.center;
            lo[axis] -= box.size[axis] * 0.5f;
            hi[axis] += box.size[axis] * 0.5f;
            zero[axis] = 0f;
            float x0 = t.TransformPoint(zero).x;
            float perUnit = t.TransformVector(axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward).x;
            if (Mathf.Abs(perUnit) < 0.0001f) return;

            float l0 = (c.Map(t.TransformPoint(lo).x) - x0) / perUnit;
            float l1 = (c.Map(t.TransformPoint(hi).x) - x0) / perUnit;
            Vector3 centre = box.center, size = box.size;
            centre[axis] = (l0 + l1) * 0.5f;
            size[axis] = Mathf.Abs(l1 - l0);
            box.center = centre;
            box.size = size;
        }

        private static void DeleteStaleMeshes(Ctx c)
        {
            if (c.MeshDir == null) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { c.MeshDir }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!c.WrittenMeshes.Contains(p)) AssetDatabase.DeleteAsset(p);
            }
        }

        private static string Sanitize(string name)
        {
            foreach (char ch in System.IO.Path.GetInvalidFileNameChars()) name = name.Replace(ch, '_');
            return name.Replace(' ', '_');
        }

        private static void WidenFloor(GameObject inst, Ctx c)
        {
            var chunk = inst.GetComponent<Chunk>();
            BoxCollider box = null;
            if (chunk != null)
                box = new SerializedObject(chunk).FindProperty("floorCollider").objectReferenceValue as BoxCollider;
            if (box == null) box = inst.GetComponent<BoxCollider>();
            if (box == null || box.transform != inst.transform) return;  // a child floor was stretched by Process

            Transform t = box.transform;
            int axis = 0;
            float best = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 dir = t.TransformDirection(i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward);
                if (Mathf.Abs(dir.x) > best) { best = Mathf.Abs(dir.x); axis = i; }
            }
            float scale = Mathf.Abs(t.lossyScale[axis]);
            Vector3 size = box.size;
            size[axis] += 2f * c.D / Mathf.Max(0.0001f, scale);
            box.size = size;
        }
        #endregion

        #region Bounds (mesh / collider data, so inactive objects count too)
        private static bool SubtreeBounds(Transform t, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (Transform x in t.GetComponentsInChildren<Transform>(true))
            {
                if (!OwnBounds(x, out Bounds own, out _)) continue;
                if (!any) { b = own; any = true; }
                else b.Encapsulate(own);
            }
            return any;
        }

        private static bool OwnBounds(Transform t, out Bounds b, out bool pointOnly)
        {
            Bounds acc = default;
            bool any = false;
            pointOnly = false;
            Matrix4x4 m = t.localToWorldMatrix;

            void Add(Bounds local)
            {
                Bounds w = TransformBounds(local, m);
                if (!any) { acc = w; any = true; }
                else acc.Encapsulate(w);
            }

            if (t.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null && t.TryGetComponent(out MeshRenderer _))
                Add(mf.sharedMesh.bounds);
            if (t.TryGetComponent(out SkinnedMeshRenderer smr) && smr.sharedMesh != null)
                Add(smr.sharedMesh.bounds);

            foreach (Collider col in t.GetComponents<Collider>())
            {
                switch (col)
                {
                    case BoxCollider box:     Add(new Bounds(box.center, box.size)); break;
                    case SphereCollider s:    Add(new Bounds(s.center, Vector3.one * s.radius * 2f)); break;
                    case CapsuleCollider cap: Add(new Bounds(cap.center, Vector3.one * Mathf.Max(cap.radius * 2f, cap.height))); break;
                    case MeshCollider mc when mc.sharedMesh != null: Add(mc.sharedMesh.bounds); break;
                }
            }
            b = acc;
            if (any) return true;

            // lights, particles, audio, TMP text...: a point at the pivot
            foreach (Component comp in t.GetComponents<Component>())
            {
                if (comp == null || comp is Transform) continue;
                b = new Bounds(t.position, Vector3.zero);
                pointOnly = true;
                return true;
            }
            return false;
        }

        private static Bounds TransformBounds(Bounds local, Matrix4x4 m)
        {
            var result = new Bounds(m.MultiplyPoint3x4(local.min), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(
                    (i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y,
                    (i & 4) == 0 ? local.min.z : local.max.z);
                result.Encapsulate(m.MultiplyPoint3x4(corner));
            }
            return result;
        }
        #endregion

        private static string PathOf(Transform t)
        {
            string s = t.name;
            while (t.parent != null && t.parent.parent != null) { t = t.parent; s = t.name + "/" + s; }
            return s;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }

    /// <summary>Tools > Stage Width (도로 폭) > Window: 한 쪽당 넓힐 폭을 정하고 빌드.</summary>
    public class RoadWidthWindow : EditorWindow
    {
        [MenuItem("Tools/Stage Width (도로 폭)/Window (도로 폭 설정)", priority = 0)]
        private static void Open() => GetWindow<RoadWidthWindow>("도로 폭");

        private void OnGUI()
        {
            var city = AssetDatabase.LoadAssetAtPath<StageDataSO>(RoadWidener.SourceStagePaths[0]);
            float baseWidth = city != null && city.chunkPrefabs.Length > 0 && Chunk.TryMeasurePrefab(city.chunkPrefabs[0], out Bounds f) ? f.size.x : 30.38f;

            EditorGUILayout.HelpBox(
                "7thMerge CarScene_Foreign 전용으로 도로를 넓힌 청크/스테이지 사본을 만듭니다.\n" +
                "원본 청크와 원본 스테이지 에셋(sungwook 씬, 5thMerge)은 그대로입니다.\n" +
                "맵 빌더로 원본 청크를 다시 만들었으면 여기서 다시 빌드하세요.", MessageType.Info);

            float extra = EditorGUILayout.Slider("한 쪽당 추가 폭 (m)", RoadWidener.ExtraPerSide, 0f, 20f);
            if (!Mathf.Approximately(extra, RoadWidener.ExtraPerSide)) RoadWidener.ExtraPerSide = extra;
            EditorGUILayout.LabelField("도로 폭", $"{baseWidth:0.##} m  →  {baseWidth + extra * 2f:0.##} m");

            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("넓은 도로 빌드 + 7thMerge 씬에 적용")) Debug.Log(RoadWidener.Build(RoadWidener.ExtraPerSide));
                if (GUILayout.Button("7thMerge 씬을 원래 도로로 되돌리기")) Debug.Log(RoadWidener.RepointScene(useWide: false));
            }
        }
    }
}
