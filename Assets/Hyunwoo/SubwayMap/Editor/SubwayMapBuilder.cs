using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Hyunwoo.SubwayMapTools
{
    /// <summary>
    /// Builds abandoned-metro road chunks (POLY Survival Subway pack) for the endless ChunkManager map.
    /// The road is the track bed of a double-track tunnel; the floor size is measured from the CityStage chunks,
    /// so the subway stage shares one MapManager with the other stages (ChunkManager needs one floor size).
    /// Every chunk is: tunnel, a wide hall (station / depot / survivor camp), tunnel. Both chunk ends are the same
    /// tunnel cross-section, and a portal wall around the tunnel mouth hides the outside of the tunnel when the
    /// neighbouring chunk belongs to another stage.
    /// Menu: Tools > Subway Map
    /// </summary>
    public static class SubwayMapBuilder
    {
        #region Paths
        private const string Pack          = "Assets/POLY-SurvivalSubway/Prefabs/";
        private const string PackMats      = "Assets/POLY-SurvivalSubway/Materirals/";
        private const string Root          = "Assets/Hyunwoo/SubwayMap";
        private const string MatDir        = Root + "/Materials";
        private const string MeshDir       = Root + "/Meshes";
        private const string ChunkDir      = Root + "/Chunks";
        private const string StagePath     = "Assets/sungwook/@Resources/Data/StageData/SubwayStage.asset";
        private const string CityStagePath = "Assets/sungwook/@Resources/Data/StageData/CityStage.asset";
        private const string ThemePath     = "Assets/sungwook/@Resources/Data/City.asset";
        private const string ScenePath     = "Assets/Hyunwoo/7thMerge/CarScene_Foreign.unity";
        #endregion

        #region Road spec
        // Pack metres -> world metres. Height and props use S; across the road the tunnel is stretched so its
        // inner walls stand just outside the drivable floor; along the road so whole 8 m pieces fill a chunk.
        private const float S         = 2.6f;
        private const float WallGap   = 0.6f;   // drivable edge -> tunnel inner wall
        private const float PackFloor = 0.2f;   // pack height that lands on the road top (track bed 0.1, rails 0.3)
        private const float PlatformDepth = 22f;
        private const int   TunnelEnds    = 3;  // tunnel pieces at each end of a chunk

        private static Bounds floor;
        private static float  roadHalf, ground, length, zMin, zMax;
        private static float  SW, SL, pieceLen;   // width / length scale of tunnel pieces, piece length
        private static int    pieces;
        private static float  W;                  // tunnel inner wall = platform face (x)
        private static float  outerHalf;          // tunnel outer wall (x)
        private static float  platformTop, hallCeil, tunnelTop, tunnelInnerTop;

        private static float Y(float packY) => ground + (packY - PackFloor) * S;
        private static float PieceY => ground - PackFloor * S;

        private static void ResolveSpec()
        {
            var city = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(CityStagePath);
            GameObject reference = city != null && city.chunkPrefabs != null ? city.chunkPrefabs.FirstOrDefault(p => p != null) : null;
            if (reference == null || !Chunk.TryMeasurePrefab(reference, out floor))
            {
                // CityStage chunk size at the time of writing (Map1: 30.38 x 2.03 x 303.76, top at y = 0)
                floor = new Bounds(new Vector3(0f, -1.015f, 0f), new Vector3(30.38f, 2.03f, 303.76f));
                Debug.LogWarning($"[SubwayMap] Could not measure {CityStagePath}; using the stored road size.");
            }
            roadHalf = Mathf.Min(-floor.min.x, floor.max.x);
            ground   = floor.max.y;
            length   = floor.size.z;
            zMin     = floor.min.z;
            zMax     = floor.max.z;

            W         = roadHalf + WallGap;
            SW        = W / 5.43f;                 // SM_Tunnel_B inner walls are at pack z = +-5.43
            outerHalf = 6f * SW;
            pieces    = Mathf.Max(TunnelEnds * 2 + 2, Mathf.RoundToInt(length / (8f * 2.7f)));
            SL        = length / (pieces * 8f);
            pieceLen  = 8f * SL;

            platformTop    = Y(1.16f);
            hallCeil       = platformTop + 5.07f * S;  // a dividing wall standing on the platform
            tunnelTop      = Y(5.17f);
            tunnelInnerTop = Y(4.38f);
        }
        #endregion

        #region Recipes
        private enum Hall { Station, Depot, Camp }

        private static readonly (string name, int seed, Hall hall)[] Recipes =
        {
            ("Subway_Station_A", 5100, Hall.Station),
            ("Subway_Depot_B",   5200, Hall.Depot),
            ("Subway_Camp_C",    5300, Hall.Camp),
        };
        #endregion

        #region Menu
        [MenuItem("Tools/Subway Map/Build All", priority = 0)]
        public static void BuildAllMenu() => Debug.Log(BuildAll());

        public static string BuildAll()
        {
            string report = BuildChunks();
            ApplyToScene();
            return report;
        }

        [MenuItem("Tools/Subway Map/1. Build Chunk Prefabs", priority = 20)]
        public static void BuildChunksMenu() => Debug.Log(BuildChunks());

        public static string BuildChunks()
        {
            EnsureFolder(MatDir);
            EnsureFolder(MeshDir);
            EnsureFolder(ChunkDir);
            ResolveSpec();
            boundsCache.Clear();
            touched.Clear();
            writtenMeshes.Clear();
            LoadMaterials();

            var prefabs = new List<GameObject>();
            try
            {
                foreach (var r in Recipes) prefabs.Add(BuildChunk(r.name, r.seed, r.hall));
            }
            finally { CloseWorkScene(); }

            // drop outputs of older builder versions
            var keep = new HashSet<string>(Recipes.Select(r => $"{ChunkDir}/{r.name}.prefab"));
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ChunkDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!writtenMeshes.Contains(path)) AssetDatabase.DeleteAsset(path);
            }

            var stage = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(StagePath);
            if (stage != null)
            {
                stage.chunkPrefabs = prefabs.ToArray();
                Touch(stage);
            }
            else Debug.LogError($"[SubwayMap] {StagePath} is missing");

            // Save only what this builder wrote (a global SaveAssets would also flush teammates' assets).
            foreach (Object asset in touched)
                if (asset != null) AssetDatabase.SaveAssetIfDirty(asset);
            touched.Clear();

            int renderers = prefabs.Sum(p => p.GetComponentsInChildren<Renderer>(true).Length) / Mathf.Max(1, prefabs.Count);
            return $"[SubwayMap] Built {prefabs.Count} chunks ({roadHalf * 2f:F2} x {length:F2} m, {pieces} pieces of {pieceLen:F2} m, ~{renderers} renderers each) -> {StagePath}";
        }

        [MenuItem("Tools/Subway Map/2. Apply Atmosphere To CarScene_Foreign (7thMerge)", priority = 21)]
        public static void ApplyToScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[SubwayMap] Leave Play Mode first."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            var stage = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(StagePath);

            // dark tunnel haze and a dimmer sun while the subway is the current stage
            var atmosphere = scene.GetRootGameObjects()
                                  .SelectMany(g => g.GetComponentsInChildren<Hyunwoo.WesternMap.StageAtmosphere>(true))
                                  .FirstOrDefault(a => a.gameObject.name == "SubwayAtmosphere");
            if (atmosphere == null)
            {
                var go = new GameObject("SubwayAtmosphere");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                atmosphere = go.AddComponent<Hyunwoo.WesternMap.StageAtmosphere>();
            }
            var so = new SerializedObject(atmosphere);
            var list = so.FindProperty("stages");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = stage;
            so.FindProperty("fogColor").colorValue    = new Color(0.035f, 0.04f, 0.05f);
            so.FindProperty("fogStart").floatValue    = 35f;
            so.FindProperty("fogEnd").floatValue      = 280f;
            so.FindProperty("blendSeconds").floatValue = 1.2f;
            so.FindProperty("horizonPrefab").objectReferenceValue = null;
            so.FindProperty("sunScale").floatValue     = 0.6f;
            so.FindProperty("ambientScale").floatValue = 0.55f;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SubwayMap] {ScenePath}: SubwayAtmosphere set for {(stage != null ? stage.name : "null")}");
        }
        #endregion

        #region Work scene
        // Chunks are assembled in a preview scene, so the scene open in the editor never gets dirty.
        private static UnityEngine.SceneManagement.Scene workScene;

        private static UnityEngine.SceneManagement.Scene WorkScene
        {
            get
            {
                if (!workScene.IsValid()) workScene = EditorSceneManager.NewPreviewScene();
                return workScene;
            }
        }

        private static void CloseWorkScene()
        {
            if (workScene.IsValid()) EditorSceneManager.ClosePreviewScene(workScene);
            workScene = default;
        }
        #endregion

        #region Materials
        private static Material matGlow, matConcrete, matConcreteDark, matTile, matFloor, matWallPlain;
        private static Material packLight;

        private static void LoadMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            matGlow = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/SUB_LampGlow.mat");
            if (matGlow == null)
            {
                matGlow = new Material(lit);
                AssetDatabase.CreateAsset(matGlow, $"{MatDir}/SUB_LampGlow.mat");
            }
            matGlow.shader = lit;
            matGlow.SetColor("_BaseColor", new Color(1f, 0.96f, 0.86f));
            matGlow.SetFloat("_Smoothness", 0.2f);
            matGlow.SetColor("_EmissionColor", new Color(2.6f, 2.35f, 1.9f));
            matGlow.EnableKeyword("_EMISSION");
            matGlow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Touch(matGlow);

            packLight       = PackMat("Others/Light");
            matConcrete     = PackMat("Walls_Floors/Concrete_B_01");
            matConcreteDark = PackMat("Walls_Floors/Concrete_C_01");
            matTile         = PackMat("Walls_Floors/Square_Tile_A_01");
            matFloor        = PackMat("Walls_Floors/Floor_A_01");
            matWallPlain    = PackMat("Walls_Floors/Wall_A_01");
        }

        private static Material PackMat(string rel)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{PackMats}{rel}.mat");
            if (m == null) throw new FileNotFoundException("Subway material not found", rel);
            return m;
        }

        // The pack's lamp "Light" material is a dull transparent glass; chunks use a glowing copy instead.
        private static void RemapMaterials(GameObject go)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != packLight) continue;
                    mats[i] = matGlow;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
        #endregion

        #region Chunk assembly
        private sealed class Ctx
        {
            public readonly Transform Root, Shell, Track, Platforms, Props, Lights, Signs, Trains, Portal;
            public readonly Slabs Slabs = new();
            private readonly Random rng;

            public Ctx(Transform root, int seed)
            {
                Root      = root;
                rng       = new Random(seed);
                Shell     = Group("Shell");
                Track     = Group("Track");
                Platforms = Group("Platforms");
                Props     = Group("Props");
                Lights    = Group("Lights");
                Signs     = Group("Signs");
                Trains    = Group("Trains");
                Portal    = Group("Portal");
            }

            private Transform Group(string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(Root, false);
                return t;
            }

            public float Value                         => (float)rng.NextDouble();
            public float Range(float a, float b)       => a + (b - a) * Value;
            public int   Int(int min, int maxExcl)     => rng.Next(min, maxExcl);
            public bool  Chance(float p)               => Value < p;
            public T     Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];
        }

        private static GameObject BuildChunk(string name, int seed, Hall hall)
        {
            var root = new GameObject(name);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, WorkScene);
            try
            {
                var floorCollider    = root.AddComponent<BoxCollider>();
                floorCollider.center = floor.center;
                floorCollider.size   = floor.size;

                var chunk = root.AddComponent<Chunk>();
                var so    = new SerializedObject(chunk);
                so.FindProperty("floorCollider").objectReferenceValue = floorCollider;
                var theme = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ThemePath);
                if (theme != null) so.FindProperty("theme").objectReferenceValue = theme;
                so.ApplyModifiedPropertiesWithoutUndo();

                var c = new Ctx(root.transform, seed);
                int hallStart = TunnelEnds, hallEnd = pieces - TunnelEnds;
                for (int i = 0; i < pieces; i++)
                {
                    float z = zMin + i * pieceLen;
                    if (i < hallStart || i >= hallEnd) TunnelPiece(c, i, z);
                    else TrackFloor(c, 0f, z);
                }
                BuildHall(c, hall, zMin + hallStart * pieceLen, zMin + hallEnd * pieceLen);
                PortalWall(c, zMin, -1);
                PortalWall(c, zMax, 1);

                c.Slabs.Flush(c.Shell, name);
                Finalise(root);
                foreach (Transform g in new[] { c.Shell, c.Track, c.Platforms, c.Portal })
                    foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
                foreach (Renderer r in c.Lights.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

                return PrefabUtility.SaveAsPrefabAsset(root, $"{ChunkDir}/{name}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // Chunks are self-contained: unpack the pack prefabs and keep only the road collider, like the city chunks.
        private static void Finalise(GameObject root)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child == null) continue;
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(child.gameObject))
                    PrefabUtility.UnpackPrefabInstance(child.gameObject, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            var floorCollider = root.GetComponent<BoxCollider>();
            foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
                if (c != floorCollider) Object.DestroyImmediate(c);
            foreach (Rigidbody rb in root.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (Animator a in root.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(a);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0); // chunks are pooled and moved at runtime
            }
        }
        #endregion

        #region Tunnel
        private static readonly string[] WallWires =
        {
            "Addons/Wires/SM_Wall_Wires_A", "Addons/Wires/SM_Wall_Wires_B", "Addons/Wires/SM_Wall_Wires_C",
            "Addons/Wires/SM_Wall_Wires_D", "Addons/Wires/SM_Wall_Wires_E",
        };

        // One double-track tunnel piece (its centre column removed so the road stays clear) with its lamps and cables.
        private static void TunnelPiece(Ctx c, int index, float z0)
        {
            var go = Spawn(c.Shell, "Tunnels/SM_Tunnel_B_8m", new Vector3(0f, PieceY, z0), new Vector3(0f, 90f, 0f), new Vector3(SL, S, SW));
            RemoveCentreColumn(go);
            float zc = z0 + pieceLen * 0.5f;

            foreach (int side in new[] { -1, 1 })
            {
                // caged bracket lamps, staggered between the two walls
                float lz = zc + side * pieceLen * 0.25f;
                Place(c.Lights, "Exteriors/SM_Lamp_B", new Vector3(side * W, Y(3.3f), lz), new Vector3(side, 1f, 0f), FaceCentre(side), Vector3.one * S);

                // cable runs and a thick pipe along the whole piece
                Vector3 wire = new(pieceLen / 2f, S, S);
                Place(c.Props, c.Pick(WallWires), new Vector3(side * (W - 0.03f), Y(2.75f), z0), new Vector3(side, 1f, -1f), -90f, wire);
                Place(c.Props, c.Pick(WallWires), new Vector3(side * (W - 0.03f), Y(2.45f), z0), new Vector3(side, 1f, -1f), -90f, wire);
                if ((index + (side > 0 ? 1 : 0)) % 2 == 0)
                    Place(c.Props, "Addons/Pipes/SM_Pipes_E", new Vector3(side * (W - 0.05f), Y(1.55f), z0), new Vector3(side, 0f, -1f),
                          new Vector3(90f, 0f, 0f), new Vector3(S * 0.9f, pieceLen / 2f, S * 0.9f));
            }

            // flush lamp on the ceiling centre line
            Place(c.Lights, "Exteriors/SM_Lamp_Big_A", new Vector3(0f, tunnelInnerTop, zc), new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * S);

            // occasional wall dressing
            int dressSide = index % 2 == 0 ? 1 : -1;
            string[] dressing = { "Addons/SM_Grid_1", "Addons/SM_Grid_2", "Exteriors/SM_Fire_Alarm_System", "Addons/SM_Direction_Indicator_04_A", "Exteriors/SM_Annunciator" };
            string pick = c.Pick(dressing);
            Place(c.Props, pick, new Vector3(dressSide * (W - 0.02f), Y(2.0f), z0 + pieceLen * c.Range(0.15f, 0.85f)), new Vector3(dressSide, 0f, 0f), FaceCentre(dressSide), Vector3.one * S);
        }

        private static void RemoveCentreColumn(GameObject tunnel)
        {
            foreach (MeshFilter mf in tunnel.GetComponentsInChildren<MeshFilter>(true).ToArray())
            {
                if (mf.transform == tunnel.transform || mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                if (Mathf.Abs(b.center.z) < 1.2f && b.size.z < 2f && b.max.y <= 4.4f) Object.DestroyImmediate(mf.gameObject);
            }
        }

        // Track bed only (two tracks): the floor of a tunnel piece with its walls removed.
        private static void TrackFloor(Ctx c, float centreX, float z0)
        {
            var go = Spawn(c.Track, "Tunnels/SM_Tunnel_B_8m", new Vector3(centreX, PieceY, z0), new Vector3(0f, 90f, 0f), new Vector3(SL, S, SW));
            foreach (Transform child in go.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        }
        #endregion

        #region Hall
        // A wide hall between z0 and z1: platforms or a train bay on each side, ceiling, end walls, lamps and props.
        private static void BuildHall(Ctx c, Hall hall, float z0, float z1)
        {
            float outerL = W + PlatformDepth, outerR = W + PlatformDepth;
            switch (hall)
            {
                case Hall.Station:
                    Platform(c, -1, z0, z1, StationBay);
                    Platform(c, 1, z0, z1, StationBay);
                    break;
                case Hall.Depot:
                    Platform(c, -1, z0, z1, StationBay);
                    outerR = TrainBay(c, 1, z0, z1);
                    break;
                case Hall.Camp:
                    Platform(c, -1, z0, z1, CampBay);
                    Platform(c, 1, z0, z1, CampBay);
                    break;
            }

            // ceiling slab and the walls that close the hall around the tunnel mouths
            c.Slabs.Box(matConcreteDark, new Vector3(-outerL - 1f, hallCeil, z0), new Vector3(outerR + 1f, hallCeil + 1f, z1));
            foreach ((float z, float dir) in new[] { (z0, -1f), (z1, 1f) })
            {
                float za = dir < 0 ? z - 1f : z, zb = dir < 0 ? z : z + 1f;
                c.Slabs.Box(matTile, new Vector3(-outerL - 1f, ground - 1f, za), new Vector3(-outerHalf, hallCeil + 0.5f, zb));
                c.Slabs.Box(matTile, new Vector3(outerHalf, ground - 1f, za), new Vector3(outerR + 1f, hallCeil + 0.5f, zb));
                c.Slabs.Box(matTile, new Vector3(-outerHalf, tunnelTop, za), new Vector3(outerHalf, hallCeil + 0.5f, zb));
            }

            // overhead trusses across the tracks, with pendant lamps over the track bed
            for (int i = 0; ; i++)
            {
                float zc = z0 + pieceLen * (i + 0.5f);
                if (zc > z1) break;
                Place(c.Shell, "Addons/SM_Balk_Big_B", new Vector3(0f, hallCeil, zc), new Vector3(0f, 1f, 0f), Vector3.zero,
                      new Vector3((2f * W + 2f) / 4.02f, S, S));
                foreach (int side in new[] { -1, 1 })
                    Place(c.Lights, "Exteriors/SM_Lamp_A", new Vector3(side * W * 0.5f, hallCeil, zc + pieceLen * 0.25f), new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one * S);
            }

            // signs on the walls above the tunnel mouths (seen when driving toward the far end)
            Place(c.Signs, "Addons/SM_Electronic_Scoreboard", new Vector3(0f, tunnelTop + 0.6f, z1 - 0.05f), new Vector3(0f, -1f, 1f), new Vector3(0f, 180f, 0f), Vector3.one * S * 1.6f);
            Place(c.Signs, "Addons/SM_Metro_Map_02", new Vector3(-outerHalf - 12f, platformTop + 3.5f * S, z1 - 0.05f), new Vector3(0f, 0f, 1f), new Vector3(0f, 180f, 0f), Vector3.one * S * 1.3f);
        }

        private delegate void BayLayout(Ctx c, int side, float zc, float outer);

        /// <summary>
        /// Platform along one side: edge stones, floor, tiled back wall, pillar row with trusses, lamps,
        /// wall dressing and one prop layout per bay (one bay per tunnel piece, a pillar in its middle).
        /// </summary>
        private static void Platform(Ctx c, int side, float z0, float z1, BayLayout bay)
        {
            float outer   = W + PlatformDepth;
            float edge    = 1.62f * S;
            float pillarX = W + 11f;
            int bays      = Mathf.RoundToInt((z1 - z0) / pieceLen);

            c.Slabs.Box(matFloor, new Vector3(side > 0 ? W + edge - 0.05f : -outer, ground - 1f, z0),
                                  new Vector3(side > 0 ? outer : -(W + edge - 0.05f), platformTop, z1), S * 4f);

            for (int i = 0; i < bays; i++)
            {
                float zs = z0 + i * pieceLen, zc = zs + pieceLen * 0.5f;

                // edge stones with the yellow line (their face looks toward the track)
                Place(c.Platforms, "Platform/SM_Platform_Stop_8m", new Vector3(side * W, PieceY, zs), new Vector3(-side, float.NaN, -1f),
                      new Vector3(0f, -90f * side, 0f), new Vector3(SL, S, S));
                // tiled back wall standing on the platform
                Place(c.Platforms, "Platform/SM_Dividing_Wall_8m", new Vector3(side * outer, platformTop - 0.1f * S, zs), new Vector3(-side, float.NaN, -1f),
                      new Vector3(0f, 90f * side, 0f), new Vector3(SL, S, S));

                // pillar, truss to the back wall, lamps
                Place(c.Shell, c.Pick(new[] { "Addons/SM_Pillar_Dawn_A", "Addons/SM_Pillar_Dawn_B" }), new Vector3(side * pillarX, platformTop, zc), new Vector3(0f, -1f, 0f),
                      Vector3.zero, new Vector3(S, (hallCeil - 0.83f * S - platformTop) / 4f, S)); // up to the truss
                Place(c.Shell, "Addons/SM_Balk_Big_A", new Vector3(side * (W + outer) * 0.5f, hallCeil, zc), new Vector3(0f, 1f, 0f), Vector3.zero,
                      new Vector3((outer - W) / 4.02f, S, S));
                Place(c.Shell, "Addons/SM_Balk_Big_A", new Vector3(side * pillarX, hallCeil, zc), new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f),
                      new Vector3(pieceLen / 4.02f, S * 0.8f, S));
                foreach (float f in new[] { 0.2f, 0.8f })
                    Place(c.Lights, "Exteriors/SM_Lamp_Single_B", new Vector3(side * (W + 6f), hallCeil - 0.2f, zs + pieceLen * f), new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * S);
                Place(c.Lights, "Exteriors/SM_Lamp_Single_B", new Vector3(side * (outer - 5f), hallCeil - 0.2f, zc), new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * S);

                // back wall dressing
                WallDressing(c, side, zs, outer);
                bay(c, side, zc, outer);
            }
        }

        // posters, maps and lamps on the tiled back wall
        private static void WallDressing(Ctx c, int side, float zs, float outer)
        {
            float wallX = side * (outer - 0.02f);
            float yaw   = FaceCentre(side); // posters show their local +z side
            string[] posters = { "Addons/SM_Banner_02", "Addons/SM_Banner_03", "Addons/SM_Metro_Map_02", "Addons/SM_Bulletin_Board", "Addons/SM_Banner_01" };
            float z = zs + c.Range(2f, 5f);
            for (int k = 0; k < 2; k++)
            {
                string rel = c.Pick(posters);
                Place(c.Signs, rel, new Vector3(wallX, platformTop + c.Range(2.2f, 2.8f) * S, z + 3f), new Vector3(side, 0f, -1f), new Vector3(0f, yaw, 0f), Vector3.one * S);
                z += pieceLen * 0.5f;
            }
            Place(c.Lights, "Exteriors/SM_Lamp_B", new Vector3(side * outer, platformTop + 4.1f * S, zs + pieceLen * 0.5f), new Vector3(side, 1f, 0f), FaceCentre(side), Vector3.one * S);
        }

        private static readonly string[] Benches = { "Interiors/SM_Bench" };

        // Ordinary station life: benches, bins, vending machines, maps, fare gates
        private static void StationBay(Ctx c, int side, float zc, float outer)
        {
            float face = FaceCentre(side);
            switch (c.Int(0, 5))
            {
                case 0: // benches around the pillar, a bin
                    FloorProp(c, side, "Interiors/SM_Bench", W + 7f, zc - 6.5f, face);
                    FloorProp(c, side, "Interiors/SM_Bench", W + 7f, zc + 6.5f, face);
                    FloorProp(c, side, c.Pick(new[] { "Exteriors/SM_Trash_Can_03", "Exteriors/SM_Trash_Can_04" }), W + 13.5f, zc + 2.5f, face);
                    break;
                case 1: // vending machines against the back wall
                    WallProp(c, side, "Exteriors/SM_Vending_Machine_Soda", outer, zc - 5f, face);
                    WallProp(c, side, "Exteriors/SM_Vending_Machine_Food", outer, zc - 1.2f, face);
                    WallProp(c, side, "Exteriors/SM_Vending_Machine_Soda", outer, zc + 2.6f, face);
                    FloorProp(c, side, "Interiors/SM_Bench", W + 7f, zc + 6f, face);
                    break;
                case 2: // a standing metro map and benches
                    FloorProp(c, side, "Addons/SM_Metro_Map_01", W + 7.5f, zc - 6f, 180f);
                    FloorProp(c, side, "Interiors/SM_Bench", W + 7f, zc + 6f, face);
                    WallProp(c, side, "Exteriors/SM_Payphone", outer, zc + 3f, face, 1.4f * S);
                    WallProp(c, side, "Exteriors/SM_Payphone", outer, zc + 5f, face, 1.4f * S);
                    break;
                case 3: // ticket machines and an ATM on the back wall
                    WallProp(c, side, "Exteriors/SM_ATM_Machne", outer, zc - 4f, face);
                    WallProp(c, side, "Exteriors/SM_Ticket_Vending_Machine", outer, zc + 1f, face, 1.1f * S);
                    WallProp(c, side, "Exteriors/SM_Ticket_Vending_Machine", outer, zc + 3.5f, face, 1.1f * S);
                    FloorProp(c, side, "Exteriors/SM_Trash_Can_03", W + 13.5f, zc - 2.5f, face);
                    break;
                default: // maintenance corner
                    WallProp(c, side, "Exteriors/SM_Electrical_Panel_01", outer, zc - 5f, face);
                    WallProp(c, side, "Exteriors/SM_Electrical_Panel_02", outer, zc - 2f, face);
                    FloorProp(c, side, "Props/SM_Stepladder", W + 15f, zc + 5f, face + 20f);
                    FloorProp(c, side, "Props/SM_Cone", W + 6.5f, zc - 3f, 0f);
                    FloorProp(c, side, "Props/SM_Cone", W + 6.8f, zc + 1f, 30f);
                    FloorProp(c, side, "Exteriors/SM_Fence", W + 8f, zc + 7f, face);
                    break;
            }

            // hanging signs over the platform edge, readable from the road
            if (c.Chance(0.6f))
            {
                string sign = c.Pick(new[] { "Addons/SM_Direction_Indicator_01", "Addons/SM_Direction_Indicator_02", "Addons/SM_Direction_Indicator_04_C", "Addons/SM_Electronic_Scoreboard" });
                Place(c.Signs, sign, new Vector3(side * (W + 4f), hallCeil - 2.3f, zc + pieceLen * 0.3f), new Vector3(0f, 1f, 0f), new Vector3(0f, 180f, 0f), Vector3.one * S);
            }
        }

        // Survivors have moved onto the platform: tents, fires, beds, barricades at the platform edge
        private static void CampBay(Ctx c, int side, float zc, float outer)
        {
            float face = FaceCentre(side);
            switch (c.Int(0, 5))
            {
                case 0: // tent around a fire
                    FloorProp(c, side, c.Pick(new[] { "Buildings/SM_Tent_02", "Buildings/SM_Tent_03" }), W + 16f, zc - 3f, face + c.Range(-15f, 15f));
                    FloorProp(c, side, "Props/SM_Fire", W + 9f, zc + 2f, 0f);
                    FloorProp(c, side, "Interiors/SM_Stool", W + 7f, zc + 0.5f, 0f);
                    FloorProp(c, side, "Interiors/SM_Stool", W + 11f, zc + 3.5f, 0f);
                    FloorProp(c, side, "Props/SM_Water_Barrel", W + 19.5f, zc + 6f, 0f);
                    FloorProp(c, side, "Props/SM_Propane_Barrel", W + 18f, zc + 7.5f, 0f);
                    break;
                case 1: // canopy over mattresses, a table and a lantern
                    FloorProp(c, side, "Buildings/SM_Canopy", W + 16f, zc, face);
                    FloorProp(c, side, "Interiors/SM_Mattress_02", W + 16.5f, zc - 2.5f, face + 90f);
                    FloorProp(c, side, "Interiors/SM_Mattress_03", W + 16.5f, zc + 2.5f, face + 85f);
                    FloorProp(c, side, "Interiors/SM_Improvised_Table_01", W + 9f, zc - 5f, face);
                    FloorProp(c, side, "Interiors/SM_Chair", W + 9f, zc - 1.5f, face + 180f);
                    break;
                case 2: // bunk beds and a clothesline
                    FloorProp(c, side, "Interiors/SM_Bunk_Bed", W + 18.5f, zc - 5f, face);
                    FloorProp(c, side, "Interiors/SM_Bunk_Bed", W + 18.5f, zc + 1.5f, face);
                    FloorProp(c, side, "Interiors/SM_Clothesline_01", W + 11f, zc, face);
                    FloorProp(c, side, "Props/SM_Suitcase_01", W + 8f, zc + 6f, c.Range(0f, 360f));
                    FloorProp(c, side, "Props/SM_Suitcase_02", W + 9f, zc + 7f, c.Range(0f, 360f));
                    break;
                case 3: // workshop
                    WallProp(c, side, "Interiors/SM_Workbench", outer, zc - 3f, face);
                    WallProp(c, side, "Interiors/SM_Shelf", outer, zc + 2.5f, face);
                    FloorProp(c, side, "Interiors/SM_Storage_Box", W + 12f, zc - 6f, face + 10f);
                    FloorProp(c, side, "Props/SM_Metal_Sheets", W + 9f, zc + 4f, face + 25f);
                    FloorProp(c, side, "Props/SM_Grocery_Cart", W + 7f, zc + 7f, face + 70f);
                    break;
                default: // rubbish corner
                    FloorProp(c, side, "Exteriors/SM_Garbage_Heaps_01", W + 13f, zc - 3f, c.Range(0f, 360f));
                    FloorProp(c, side, "Exteriors/SM_Garbage_Heaps_02", W + 9f, zc + 3f, c.Range(0f, 360f));
                    FloorProp(c, side, "Exteriors/SM_Trash_Bag_02", W + 17f, zc + 5f, c.Range(0f, 360f));
                    FloorProp(c, side, "Exteriors/SM_Trash_Bag_03", W + 18f, zc + 7f, c.Range(0f, 360f));
                    FloorProp(c, side, "Interiors/SM_Makershift_Toilet", W + 19f, zc - 7f, face);
                    break;
            }

            // barricade along the platform edge: fences with gaps, water-filled barriers in the gaps
            if (c.Chance(0.55f))
                FloorProp(c, side, c.Pick(new[] { "Addons/SM_Lattice_Fence_A_01", "Addons/SM_Lattice_Fence_A_02", "Addons/SM_Lattice_Fence_B" }), W + 4.6f, zc - 6f, face, 0.75f);
            else
                FloorProp(c, side, c.Pick(new[] { "Exteriors/SM_Bumb_Stop_01", "Exteriors/SM_Bumb_Stop_02" }), W + 4.8f, zc - 6f, face);
            if (c.Chance(0.5f))
                FloorProp(c, side, "Exteriors/SM_Fence", W + 4.8f, zc + 6f, face);

            // a string of improvised lights under the truss
            Place(c.Lights, "Interiors/SM_Improvised_Lantern_02", new Vector3(side * (W + 11f), hallCeil - 3.5f, zc + pieceLen * 0.25f), new Vector3(0f, 1f, 0f), new Vector3(0f, 90f, 0f), Vector3.one * S * 2f);
        }

        /// <summary>
        /// Second double track beside the road with abandoned armoured trains, behind a row of tunnel columns.
        /// Returns the bay's outer wall x.
        /// </summary>
        private static float TrainBay(Ctx c, int side, float z0, float z1)
        {
            float centre = side * 2f * outerHalf;
            float outer  = 3f * outerHalf;
            int bays     = Mathf.RoundToInt((z1 - z0) / pieceLen);
            for (int i = 0; i < bays; i++)
            {
                float zs = z0 + i * pieceLen;
                TrackFloor(c, centre, zs);
                // columns between the road and the bay, reaching the ceiling
                Place(c.Shell, "Platform/SM_Tunnel_Pillar_A", new Vector3(side * (W + 0.9f), PieceY + 0.1f * S, zs + pieceLen * 0.5f), new Vector3(0f, -1f, 0f),
                      Vector3.zero, new Vector3(S, (hallCeil - PieceY) / 5.07f, S));
                // outer wall
                Place(c.Platforms, "Platform/SM_Dividing_Wall_8m", new Vector3(side * outer, PieceY + 0.1f * S, zs), new Vector3(-side, float.NaN, -1f),
                      new Vector3(0f, 90f * side, 0f), new Vector3(SL, (hallCeil - PieceY) / 5.07f, S));
                Place(c.Lights, "Exteriors/SM_Lamp_B", new Vector3(side * outer, Y(4.2f), zs + pieceLen * 0.5f), new Vector3(side, 1f, 0f), FaceCentre(side), Vector3.one * S);
                Place(c.Lights, "Exteriors/SM_Lamp_A", new Vector3(centre, hallCeil - 0.2f, zs + pieceLen * 0.5f), new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one * S);
            }
            c.Slabs.Box(matConcrete, new Vector3(side > 0 ? outerHalf : -outer, ground - 1.5f, z0), new Vector3(side > 0 ? outer : -outerHalf, PieceY + 0.05f, z1));

            // trains on both tracks, nose to tail with small gaps
            string[] cars = { "Train/Train_Armor_A", "Train/Train_Armor_B", "Train/Train_Armor_C", "Train/Train_Armor_D", "Train/Train_B", "Train/Train_C" };
            foreach (float track in new[] { -3f, 3f })
            {
                float x = centre + track * SW;
                float z = z0 + c.Range(3f, 25f);
                int carsLeft = c.Int(2, 4);
                while (carsLeft-- > 0)
                {
                    var car = Place(c.Trains, c.Pick(cars), new Vector3(x, PieceY, z), new Vector3(0f, float.NaN, -1f), new Vector3(0f, -90f, 0f), new Vector3(S, S, SW));
                    if (car == null) break;
                    z += 18f * S + c.Range(1.5f, 4f);
                    if (z + 18f * S > z1 - 3f) break;
                }
            }

            // buffer stops at the bay ends
            foreach (float track in new[] { -3f, 3f })
            {
                Place(c.Props, "Addons/SM_Dead_End_Stop_A", new Vector3(centre + track * SW, PieceY + 0.1f * S, z0 + 1f), new Vector3(0f, -1f, -1f), Vector3.zero, new Vector3(SW, S, S));
                Place(c.Props, "Addons/SM_Dead_End_Stop_A", new Vector3(centre + track * SW, PieceY + 0.1f * S, z1 - 1f), new Vector3(0f, -1f, 1f), new Vector3(0f, 180f, 0f), new Vector3(SW, S, S));
            }
            return outer;
        }

        private static float FaceCentre(int side) => side > 0 ? -90f : 90f; // turns a prop's +z toward the road

        /// <summary>Stands a prop on the platform: dx is its distance from the platform face, z its centre.</summary>
        private static GameObject FloorProp(Ctx c, int side, string rel, float dx, float z, float yaw, float scale = 1f) =>
            Place(c.Props, rel, new Vector3(side * dx, platformTop, z), new Vector3(0f, -1f, 0f), new Vector3(0f, yaw, 0f), Vector3.one * S * scale);

        /// <summary>Puts a prop against the back wall; height &lt; 0 stands it on the floor, else centres it that high.</summary>
        private static GameObject WallProp(Ctx c, int side, string rel, float outer, float z, float yaw, float height = -1f) =>
            Place(c.Props, rel, new Vector3(side * (outer - 0.05f), height < 0f ? platformTop : platformTop + height, z),
                  new Vector3(side, height < 0f ? -1f : 0f, 0f), new Vector3(0f, yaw, 0f), Vector3.one * S);
        #endregion

        #region Portal
        // A tall concrete wall around the tunnel mouth at a chunk end, so a neighbouring stage sees a tunnel entrance.
        // It stays outside the tunnel's outer box, so two subway chunks in a row still join seamlessly inside.
        private static void PortalWall(Ctx c, float z, int dir)
        {
            const float Wide = 320f, High = 140f, Frame = 5f;
            float zf = z;                        // frame face, at the chunk boundary
            float zw = z - dir * 2f;             // wall face, recessed behind the frame
            float zb = z - dir * 8f;             // wall back
            Vector3 Lo(float x, float y, float za, float zb2) => new(x, y, Mathf.Min(za, zb2));
            Vector3 Hi(float x, float y, float za, float zb2) => new(x, y, Mathf.Max(za, zb2));

            // wall
            c.Slabs.Box(matConcrete, Lo(-Wide, ground - 4f, zw, zb), Hi(-outerHalf - Frame, High, zw, zb), 12f);
            c.Slabs.Box(matConcrete, Lo(outerHalf + Frame, ground - 4f, zw, zb), Hi(Wide, High, zw, zb), 12f);
            c.Slabs.Box(matConcrete, Lo(-outerHalf - Frame, tunnelTop + Frame, zw, zb), Hi(outerHalf + Frame, High, zw, zb), 12f);
            // frame around the mouth
            c.Slabs.Box(matConcreteDark, Lo(-outerHalf - Frame, ground - 4f, zf, zb), Hi(-outerHalf, tunnelTop + Frame, zf, zb), 6f);
            c.Slabs.Box(matConcreteDark, Lo(outerHalf, ground - 4f, zf, zb), Hi(outerHalf + Frame, tunnelTop + Frame, zf, zb), 6f);
            c.Slabs.Box(matConcreteDark, Lo(-outerHalf, tunnelTop, zf, zb), Hi(outerHalf, tunnelTop + Frame, zf, zb), 6f);

            // lamps and a big metro map / board above the mouth, on the outside face
            float yaw = dir < 0 ? 180f : 0f; // pack boards face +z
            Place(c.Portal, "Addons/SM_Metro_Map_02", new Vector3(0f, tunnelTop + Frame + 9f, zw + dir * 0.05f), new Vector3(0f, 0f, -dir), new Vector3(0f, yaw, 0f), Vector3.one * S * 3f);
            foreach (int side in new[] { -1, 1 })
            {
                Place(c.Portal, "Exteriors/SM_Lamp_B", new Vector3(side * (outerHalf + Frame * 0.5f), tunnelTop + Frame + 4f, zf + dir * 0.05f), new Vector3(0f, 1f, -dir),
                      new Vector3(0f, dir < 0 ? 180f : 0f, 0f), Vector3.one * S * 1.4f);
                Place(c.Portal, "Exteriors/SM_Bumb_Stop_01", new Vector3(side * (outerHalf + Frame + 4f), ground, zf + dir * 3f), new Vector3(0f, -1f, 0f), Vector3.zero, Vector3.one * S);
            }
        }
        #endregion

        #region Slabs (generated walls, floors and ceilings)
        private static readonly HashSet<string> writtenMeshes = new();

        private sealed class Slabs
        {
            private readonly Dictionary<Material, List<(Vector3 min, Vector3 max, float tile)>> boxes = new();

            public void Box(Material m, Vector3 min, Vector3 max, float tile = 10.4f)
            {
                if (!boxes.TryGetValue(m, out var list)) boxes[m] = list = new();
                list.Add((Vector3.Min(min, max), Vector3.Max(min, max), tile));
            }

            public void Flush(Transform parent, string chunkName)
            {
                foreach (var kv in boxes)
                {
                    string path = $"{MeshDir}/{chunkName}_{kv.Key.name}.asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    bool create = mesh == null;
                    if (create) mesh = new Mesh { name = Path.GetFileNameWithoutExtension(path) };
                    mesh.Clear();

                    var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                    foreach (var (min, max, tile) in kv.Value) AddBox(min, max, tile, v, n, uv, t);
                    mesh.indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(v);
                    mesh.SetNormals(n);
                    mesh.SetUVs(0, uv);
                    mesh.SetTriangles(t, 0);
                    mesh.RecalculateTangents();
                    mesh.RecalculateBounds();
                    if (create) AssetDatabase.CreateAsset(mesh, path);
                    Touch(mesh);
                    writtenMeshes.Add(path);

                    var go = new GameObject($"Slabs_{kv.Key.name}", typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(parent, false);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.GetComponent<MeshRenderer>();
                    r.sharedMaterial    = kv.Key;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }
                boxes.Clear();
            }

            private static void AddBox(Vector3 a, Vector3 b, float tile, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
            {
                // each face: normal, then its 4 corners counter-clockwise seen from outside
                Face(new Vector3(-1, 0, 0), new(a.x, a.y, b.z), new(a.x, b.y, b.z), new(a.x, b.y, a.z), new(a.x, a.y, a.z));
                Face(new Vector3(1, 0, 0),  new(b.x, a.y, a.z), new(b.x, b.y, a.z), new(b.x, b.y, b.z), new(b.x, a.y, b.z));
                Face(new Vector3(0, -1, 0), new(a.x, a.y, b.z), new(a.x, a.y, a.z), new(b.x, a.y, a.z), new(b.x, a.y, b.z));
                Face(new Vector3(0, 1, 0),  new(a.x, b.y, a.z), new(a.x, b.y, b.z), new(b.x, b.y, b.z), new(b.x, b.y, a.z));
                Face(new Vector3(0, 0, -1), new(a.x, a.y, a.z), new(a.x, b.y, a.z), new(b.x, b.y, a.z), new(b.x, a.y, a.z));
                Face(new Vector3(0, 0, 1),  new(b.x, a.y, b.z), new(b.x, b.y, b.z), new(a.x, b.y, b.z), new(a.x, a.y, b.z));

                void Face(Vector3 normal, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
                {
                    int i = v.Count;
                    foreach (Vector3 p in new[] { p0, p1, p2, p3 })
                    {
                        v.Add(p);
                        n.Add(normal);
                        Vector2 w = Mathf.Abs(normal.x) > 0.5f ? new Vector2(p.z, p.y) : Mathf.Abs(normal.y) > 0.5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
                        uv.Add(w / tile);
                    }
                    t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                }
            }
        }
        #endregion

        #region Placement helpers
        private static readonly Dictionary<string, Bounds> boundsCache = new();
        private static readonly HashSet<Object> touched = new();

        private static void Touch(Object asset)
        {
            EditorUtility.SetDirty(asset);
            touched.Add(asset);
        }

        private static GameObject Load(string rel) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}{rel}.prefab");

        private static GameObject Spawn(Transform parent, string rel, Vector3 pos, Vector3 euler, Vector3 scale)
        {
            GameObject prefab = Load(rel);
            if (prefab == null)
            {
                Debug.LogWarning($"[SubwayMap] Missing prefab {rel}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale    = scale;
            RemapMaterials(go);
            return go;
        }

        /// <summary>
        /// Spawns a pack prefab and moves it so its renderer bounds touch `at`: per axis anchor -1 puts the min there,
        /// +1 the max, 0 the centre, NaN uses the prefab's own pivot.
        /// </summary>
        private static GameObject Place(Transform parent, string rel, Vector3 at, Vector3 anchor, Vector3 euler, Vector3 scale)
        {
            Bounds b = Measure(rel, euler, scale);
            Vector3 pos = at;
            for (int a = 0; a < 3; a++)
            {
                if (float.IsNaN(anchor[a])) continue;
                float edge = anchor[a] < 0f ? b.min[a] : anchor[a] > 0f ? b.max[a] : b.center[a];
                pos[a] = at[a] - edge;
            }
            return Spawn(parent, rel, pos, euler, scale);
        }

        private static GameObject Place(Transform parent, string rel, Vector3 at, Vector3 anchor, float yaw, Vector3 scale) =>
            Place(parent, rel, at, anchor, new Vector3(0f, yaw, 0f), scale);

        private static Bounds Measure(string rel, Vector3 euler, Vector3 scale)
        {
            string key = $"{rel}@{euler}@{scale}";
            if (boundsCache.TryGetValue(key, out Bounds cached)) return cached;

            GameObject prefab = Load(rel);
            if (prefab == null) return new Bounds(Vector3.zero, Vector3.one);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, WorkScene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(euler));
            go.transform.localScale = scale;
            Renderer[] rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.zero);
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            Object.DestroyImmediate(go);
            boundsCache[key] = b;
            return b;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
        #endregion
    }
}
