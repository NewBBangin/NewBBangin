using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Hyunwoo.WesternMapTools
{
    /// <summary>
    /// Builds Old-West road chunks (POLYGON Western pack) for the endless ChunkManager map.
    /// The road size is measured from the CityStage chunks, so the western stage can share one
    /// MapManager with the city stage (ChunkManager requires every chunk to have the same floor).
    /// A chunk is split into ~60 m blocks (desert, town edge, main street, saloon) laid end to end.
    /// Menu: Tools > Western Map
    /// </summary>
    public static class WesternMapBuilder
    {
        #region Paths
        private const string Pack             = "Assets/Insik/01.Asset/ImportedAsset/PolygonWestern";
        private const string Root             = "Assets/Hyunwoo/WesternMap";
        private const string MatDir           = Root + "/Materials";
        private const string MeshDir          = Root + "/Meshes";
        private const string ChunkDir         = Root + "/Chunks";
        private const string StagePath        = Root + "/WesternStage.asset";
        private const string HorizonPath      = Root + "/Western_Horizon.prefab";
        private const string SampleScenePath  = "Assets/Hyunwoo/6thMerge/SampleMapScene.unity";
        private const string ForeignScenePath = "Assets/Hyunwoo/5thMerge/CarScene_Foreign.unity";
        private const string ThemePath        = "Assets/sungwook/@Resources/Data/OldWest.asset";
        private const string OldWestStagePath = "Assets/sungwook/@Resources/Data/OldWestStage.asset";
        private const string CityStagePath    = "Assets/sungwook/@Resources/Data/StageData/CityStage.asset";
        #endregion

        #region Road spec
        // Layouts were drawn for a 24 m street; X() pushes roadside positions out to the real road width.
        private const float DesignRoadHalf = 12f;
        private const float TargetBlock    = 60f;
        private const float Margin         = 0.4f;  // keep scenery this far inside a block's ends

        private static Bounds floor;      // chunk floor in chunk space, identical to the city chunks
        private static float  roadHalf;   // half width of the drivable floor
        private static float  ground;     // floor top
        private static float  length;     // chunk length along Z
        private static float  frontLine;  // where shop decks meet the street
        private static float  backLine;   // front of the taller second row behind the shops
        private static float  railX;      // railway centre line (right side, runs through every chunk)
        private static float  cliffNear;  // nearest canyon wall centre
        private static float  shift;      // roadHalf - DesignRoadHalf

        private static float X(float designX) => designX + Mathf.Sign(designX) * shift;

        private static void ResolveSpec()
        {
            var city = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(CityStagePath);
            GameObject reference = city != null && city.chunkPrefabs != null ? city.chunkPrefabs.FirstOrDefault(p => p != null) : null;
            if (reference == null || !Chunk.TryMeasurePrefab(reference, out floor))
            {
                // CityStage chunk size at the time of writing (Map1: 30.38 x 2.03 x 303.76, top at y = 0)
                floor = new Bounds(new Vector3(0f, -1.015f, 0f), new Vector3(30.38f, 2.03f, 303.76f));
                Debug.LogWarning($"[WesternMap] Could not measure {CityStagePath}; using the stored road size.");
            }
            roadHalf  = Mathf.Min(-floor.min.x, floor.max.x);
            ground    = floor.max.y;
            length    = floor.size.z;
            frontLine = roadHalf + 2f;
            backLine  = roadHalf + 22f;
            railX     = roadHalf + 47f;
            cliffNear = roadHalf + 74f;
            shift     = roadHalf - DesignRoadHalf;
        }
        #endregion

        #region Asset names
        private const string Bld = "Buildings/";
        private const string Env = "Environments/";
        private const string Prp = "Props/";
        private const string Veh = "Vehicles/";

        private static readonly string[] Paints =
        {
            "PolygonWestern_Material_01_B", "PolygonWestern_Material_01_C",
            "PolygonWestern_Material_02_A", "PolygonWestern_Material_02_B", "PolygonWestern_Material_02_C",
            "PolygonWestern_Material_03_A", "PolygonWestern_Material_03_B", "PolygonWestern_Material_03_C",
            "PolygonWestern_Material_04_A", "PolygonWestern_Material_04_B", "PolygonWestern_Material_04_C",
        };

        private static readonly string[] Cacti =
        {
            Env + "SM_Env_Cactus_01", Env + "SM_Env_Cactus_02", Env + "SM_Env_Cactus_03", Env + "SM_Env_Cactus_05",
            Env + "SM_Env_Cactus_06", Env + "SM_Env_Cactus_07", Env + "SM_Env_Cactus_12", Env + "SM_Env_Cactus_14",
        };
        private static readonly string[] SmallCacti =
        {
            Env + "SM_Env_Cactus_04", Env + "SM_Env_Cactus_08", Env + "SM_Env_Cactus_09", Env + "SM_Env_Cactus_10",
            Env + "SM_Env_Cactus_11", Env + "SM_Env_Cactus_13",
        };
        private static readonly string[] Rocks =
        {
            Env + "SM_Env_Rock_01", Env + "SM_Env_Rock_02", Env + "SM_Env_Rock_Alt_01", Env + "SM_Env_Rock_Alt_02",
            Env + "SM_Env_Rock_Round_01", Env + "SM_Env_Rock_Round_02", Env + "SM_Env_Rock_Round_03",
        };
        private static readonly string[] Pebbles =
        {
            Env + "SM_Env_Rocks_01", Env + "SM_Env_Rocks_02", Env + "SM_Env_Rocks_03", Env + "SM_Env_Rocks_04",
        };
        private static readonly string[] Grass =
        {
            Env + "SM_Env_Grass_01", Env + "SM_Env_Grass_02", Env + "SM_Env_Grass_03", Prp + "SM_Prop_Bush_01",
        };
        private static readonly string[] DeadTrees =
        {
            Env + "SM_Env_TreeDead_01", Env + "SM_Env_TreeDead_02", Env + "SM_Env_TreeDead_03",
        };
        private static readonly string[] DustPiles =
        {
            Env + "SM_Env_DustPile_Large_02", Env + "SM_Env_DustPile_Large_03", Env + "SM_Env_DustPile_Long_01",
            Env + "SM_Env_DustPile_Long_02", Env + "SM_Env_DustPile_Small_01", Env + "SM_Env_DustPile_Small_02",
        };
        private static readonly string[] StreetProps =
        {
            Prp + "SM_Prop_Barrel_01", Prp + "SM_Prop_Barrel_01", Prp + "SM_Prop_Crate_01", Prp + "SM_Prop_WaterTrough_01",
            Prp + "SM_Prop_HitchingPost_01", Prp + "SM_Prop_HitchingPost_01", Prp + "SM_Prop_Barrel_Half_01",
            Prp + "SM_Prop_Hay_Bale_01", Prp + "SM_Prop_Sack_01", Prp + "SM_Prop_Sack_03",
        };
        private static readonly string[] YardProps =
        {
            Prp + "SM_Prop_Wood_Pile_01", Prp + "SM_Prop_Wood_Pile_02", Prp + "SM_Prop_Barrel_01", Prp + "SM_Prop_Barrel_Broken_01",
            Prp + "SM_Prop_Crate_01", Prp + "SM_Prop_Hay_Bale_01", Prp + "SM_Prop_CartWheel_01", Prp + "SM_Prop_Loghalf_01",
            Prp + "SM_Prop_Milk_Container_01", Bld + "SM_Bld_Outhouse_01", Prp + "SM_Prop_Barrel_02",
        };
        #endregion

        #region Chunk recipes
        private enum Block { Desert, TownEdge, MainStreet, Saloon }

        // Every chunk starts and ends outside the busiest part of town, so any order reads well.
        private static readonly (string name, int seed, Block[] blocks)[] Recipes =
        {
            ("Western_Town_A",    1100, new[] { Block.Desert,   Block.TownEdge, Block.MainStreet, Block.Saloon,     Block.Desert   }),
            ("Western_Town_B",    2200, new[] { Block.Desert,   Block.MainStreet, Block.Saloon,   Block.MainStreet, Block.TownEdge }),
            ("Western_Ranch_C",   3300, new[] { Block.TownEdge, Block.Desert,   Block.Desert,     Block.TownEdge,   Block.Desert   }),
            ("Western_Canyon_D",  4400, new[] { Block.Desert,   Block.Desert,   Block.Desert,     Block.Desert,     Block.Desert   }),
        };

        private static Action<Ctx> Layout(Block block) => block switch
        {
            Block.TownEdge   => TownEdge,
            Block.MainStreet => MainStreet,
            Block.Saloon     => SaloonBlock,
            _                => OpenDesert,
        };
        #endregion

        #region Menu
        [MenuItem("Tools/Western Map/Build All", priority = 0)]
        public static void BuildAll()
        {
            BuildMaterials();
            BuildChunks();
            BuildSampleScene();
            ApplyToForeignScene();
        }

        [MenuItem("Tools/Western Map/1. Build URP Materials", priority = 20)]
        public static void BuildMaterials()
        {
            EnsureFolder(MatDir);
            EnsureFolder(MeshDir);
            materialsByName.Clear();

            Shader lit   = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");

            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { Pack + "/Materials" }))
            {
                Material source = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (source == null || source.shader == null) continue;

                string shaderName = source.shader.name;
                if (shaderName.StartsWith("Legacy Shaders/Particles")) continue; // FX are not used in the chunks

                bool isUnlit    = shaderName.StartsWith("Unlit");
                Material target = GetOrCreateMaterial($"{MatDir}/URP_{source.name}.mat", isUnlit ? unlit : lit);
                ConvertMaterial(source, target, isUnlit);
                materialsByName[source.name] = target;
            }

            Material fallback = GetOrCreateMaterial($"{MatDir}/URP_Default.mat", lit);
            fallback.SetColor("_BaseColor", new Color(0.8f, 0.7f, 0.55f));
            materialsByName["Default-Material"] = fallback;

            Texture atlas = AssetDatabase.LoadAssetAtPath<Texture>(Pack + "/Textures/PolygonWestern_Texture_01_A.png");
            materialsByName["__Street"] = TintedAtlas($"{MatDir}/URP_Western_Street.mat", lit, atlas, new Color(0.93f, 0.88f, 0.82f));
            materialsByName["__Rut"]    = TintedAtlas($"{MatDir}/URP_Western_Rut.mat",    lit, atlas, new Color(0.8f, 0.72f, 0.64f));

            AssetDatabase.SaveAssets();
            Debug.Log($"[WesternMap] {materialsByName.Count} URP materials ready in {MatDir}");
        }

        [MenuItem("Tools/Western Map/2. Build Chunk Prefabs", priority = 21)]
        public static void BuildChunks()
        {
            EnsureMaterials();
            EnsureFolder(ChunkDir);
            ResolveSpec();
            boundsCache.Clear();
            BuildGroundMeshes();

            List<GameObject> prefabs;
            try
            {
                prefabs = Recipes.Select(r => BuildChunk(r.name, r.seed, r.blocks)).ToList();
                BuildHorizon();
            }
            finally { CloseWorkScene(); }

            // remove chunk prefabs from older builder versions
            var keep = new HashSet<string>(Recipes.Select(r => $"{ChunkDir}/{r.name}.prefab"));
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ChunkDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }

            BuildStage(prefabs);
            SaveOwnAssets(); // never a global SaveAssets(): it would also write the pack assets Unity touched while loading
            Debug.Log($"[WesternMap] Built {prefabs.Count} chunks ({roadHalf * 2f:F2} x {length:F2} m, top y = {ground:F2}) in {ChunkDir}");
        }

        [MenuItem("Tools/Western Map/3. Lay Out SampleMapScene (6thMerge)", priority = 22)]
        public static void BuildSampleScene()
        {
            EnsureMaterials();
            ResolveSpec();
            if (!OpenScene(SampleScenePath, out var scene)) return;

            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "Map2") go.SetActive(false); // old city sample, kept but hidden

            GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "WesternMap");
            if (old != null) Object.DestroyImmediate(old);

            var map = new GameObject("WesternMap");
            string[] order = { "Western_Town_A", "Western_Town_B" };
            for (int i = 0; i < order.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{ChunkDir}/{order[i]}.prefab");
                if (prefab == null) { Debug.LogError($"[WesternMap] Missing chunk {order[i]}. Run 'Build Chunk Prefabs' first."); continue; }
                var chunk = (GameObject)PrefabUtility.InstantiatePrefab(prefab, map.transform);
                chunk.transform.localPosition = new Vector3(0f, 0f, i * length);
            }

            // distant mesa silhouettes all around the town
            var cards = Load(Env + "SM_Env_BackgroundCards_Preset_01");
            if (cards != null)
            {
                var backdrop = (GameObject)PrefabUtility.InstantiatePrefab(cards, map.transform);
                backdrop.name = "Backdrop_MesaCards";
                backdrop.transform.localPosition = new Vector3(0f, ground - 25.5f, (order.Length - 1) * length * 0.5f);
                RemapMaterials(backdrop, null);
            }

            // frame the main street and saloon blocks of Town_A
            int blocks = BlockCount();
            float blockLen = length / blocks;
            float mainZ = floor.min.z + blockLen * (Mathf.Min(2, blocks - 1) + 0.5f);
            SetupAtmosphere(scene, new Vector3(-(34f + roadHalf), 34f, mainZ - 2f), new Vector3(6f, ground, mainZ + 76f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[WesternMap] SampleMapScene laid out and saved");
        }

        [MenuItem("Tools/Western Map/4. Apply To CarScene_Foreign (5thMerge)", priority = 23)]
        public static void ApplyToForeignScene()
        {
            if (!OpenScene(ForeignScenePath, out var scene)) return;
            // load after opening: opening a scene unloads assets that only a local variable holds
            var stage = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(StagePath);
            if (stage == null) { Debug.LogError("[WesternMap] WesternStage.asset is missing. Run 'Build Chunk Prefabs' first."); return; }

            MapManager manager = scene.GetRootGameObjects()
                                      .SelectMany(g => g.GetComponentsInChildren<MapManager>(true))
                                      .FirstOrDefault();
            if (manager == null) { Debug.LogError($"[WesternMap] No MapManager in {ForeignScenePath}"); return; }

            // the western stage takes the old-west slot after the city stage
            var stages = (manager.stages ?? Array.Empty<sungwook.StageDataSO>()).ToList();
            int slot = stages.FindIndex(s => s == stage || (s != null && s.name == "OldWestStage"));
            if (slot >= 0) stages[slot] = stage;
            else stages.Add(stage);

            Undo.RecordObject(manager, "Apply Western Stage");
            manager.stages = stages.ToArray();
            EditorUtility.SetDirty(manager);

            // long desert haze while the western stage is current (the city keeps the scene's own fog)
            var atmosphere = scene.GetRootGameObjects()
                                  .SelectMany(g => g.GetComponentsInChildren<Hyunwoo.WesternMap.StageAtmosphere>(true))
                                  .FirstOrDefault();
            if (atmosphere == null)
            {
                var go = new GameObject("WesternAtmosphere");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
                atmosphere = go.AddComponent<Hyunwoo.WesternMap.StageAtmosphere>();
            }
            var atmo = new SerializedObject(atmosphere);
            var list = atmo.FindProperty("stages");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = stage;
            atmo.FindProperty("horizonPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(HorizonPath);
            atmo.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[WesternMap] {ForeignScenePath}: stages = {string.Join(", ", manager.stages.Select(s => s != null ? s.name : "null"))}");
        }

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

        private static bool OpenScene(string path, out UnityEngine.SceneManagement.Scene scene)
        {
            scene = EditorSceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning($"[WesternMap] Leave Play Mode first: {path} can only be edited in Edit Mode.");
                return false;
            }
            if (scene.path == path) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            return scene.IsValid();
        }
        #endregion

        #region Materials
        private static readonly Dictionary<string, Material> materialsByName = new();

        private static void EnsureMaterials()
        {
            if (materialsByName.Count > 0 && materialsByName.Values.All(m => m != null)) return;
            materialsByName.Clear();
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MatDir }))
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null) continue;
                string key = m.name == "URP_Default" ? "Default-Material"
                           : m.name == "URP_Western_Street" ? "__Street"
                           : m.name == "URP_Western_Rut" ? "__Rut"
                           : m.name.StartsWith("URP_") ? m.name.Substring(4) : m.name;
                materialsByName[key] = m;
            }
            if (!materialsByName.ContainsKey("PolygonWestern_Material_01_A") || !materialsByName.ContainsKey("__Rut")) BuildMaterials();
        }

        private static Material TintedAtlas(string path, Shader lit, Texture atlas, Color tint)
        {
            Material m = GetOrCreateMaterial(path, lit);
            m.SetTexture("_BaseMap", atlas);
            m.SetTexture("_MainTex", atlas);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_Metallic", 0f);
            SetTransparent(m, false);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material GetOrCreateMaterial(string path, Shader shader)
        {
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (m.shader != shader)
            {
                m.shader = shader;
            }
            return m;
        }

        private static void ConvertMaterial(Material src, Material dst, bool unlit)
        {
            Texture main = src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null;
            Color color  = src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white;
            dst.SetTexture("_BaseMap", main);
            dst.SetTexture("_MainTex", main);
            dst.SetColor("_BaseColor", color);

            if (!unlit)
            {
                dst.SetFloat("_Smoothness", src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0f);
                dst.SetFloat("_Metallic", src.HasProperty("_Metallic") ? src.GetFloat("_Metallic") : 0f);

                Texture emissionMap = src.HasProperty("_EmissionMap") ? src.GetTexture("_EmissionMap") : null;
                Color emission = src.HasProperty("_EmissionColor") ? src.GetColor("_EmissionColor") : Color.black;
                bool emissive  = src.IsKeywordEnabled("_EMISSION") && emission.maxColorComponent > 0.01f;
                dst.SetTexture("_EmissionMap", emissive ? emissionMap : null);
                dst.SetColor("_EmissionColor", emissive ? emission : Color.black);
                if (emissive) dst.EnableKeyword("_EMISSION"); else dst.DisableKeyword("_EMISSION");
                dst.globalIlluminationFlags = emissive ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }

            float mode = src.HasProperty("_Mode") ? src.GetFloat("_Mode") : 0f;
            SetTransparent(dst, mode >= 2f);
            EditorUtility.SetDirty(dst);
        }

        private static void SetTransparent(Material m, bool transparent)
        {
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_SrcBlendAlpha", 1f);
            m.SetFloat("_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", transparent ? 0f : 1f);
            m.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            if (transparent) m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
        }

        private static bool IsPaint(string name) =>
            name.StartsWith("PolygonWestern_Material_") && name != "PolygonWestern_Material_01_A";

        private static Material Resolve(Material m, string paint)
        {
            if (m == null) return null;
            string name = m.name;
            if (paint != null && IsPaint(name)) name = paint;
            if (materialsByName.TryGetValue(name, out Material urp)) return urp;

            string shader = m.shader != null ? m.shader.name : "";
            bool legacy = shader == "Standard" || shader.StartsWith("Unlit/") || shader.StartsWith("Legacy");
            return legacy && materialsByName.TryGetValue("Default-Material", out Material d) ? d : m;
        }

        private static void RemapMaterials(GameObject go, string paint)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material resolved = Resolve(mats[i], paint);
                    if (resolved == mats[i]) continue;
                    mats[i] = resolved;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
        #endregion

        #region Ground
        private const float GroundHalfWidth = 600f; // the ground edge stays hidden in the long western fog

        private static Mesh groundMesh;
        private static Mesh streetMesh;
        private static Mesh rutMesh;

        private static int BlockCount() => Mathf.Max(1, Mathf.RoundToInt(length / TargetBlock));

        private static void BuildGroundMeshes()
        {
            int blocks    = BlockCount();
            Vector2 sand  = TopUv(Env + "SM_Env_Sand_Ground_01");
            groundMesh = BuildPlane($"{MeshDir}/Western_Ground.asset", -GroundHalfWidth, GroundHalfWidth, floor.min.z, floor.max.z, 28, 6 * blocks, sand);
            streetMesh = BuildPlane($"{MeshDir}/Western_Street.asset", floor.center.x - roadHalf - 0.5f, floor.center.x + roadHalf + 0.5f, floor.min.z, floor.max.z, 4, 6 * blocks, sand);
            rutMesh    = BuildRuts($"{MeshDir}/Western_WheelRuts.asset", sand, blocks);
        }

        // UV of the biggest upward facing triangle: lands on the flat colour the pack uses for that surface
        private static Vector2 TopUv(string rel)
        {
            GameObject prefab = Load(rel);
            MeshFilter mf = prefab != null ? prefab.GetComponentInChildren<MeshFilter>() : null;
            if (mf == null || mf.sharedMesh == null) return new Vector2(0.5f, 0.5f);

            Mesh mesh = mf.sharedMesh;
            Vector3[] v = mesh.vertices;
            Vector2[] uv = mesh.uv;
            int[] t = mesh.triangles;
            float best = -1f;
            Vector2 result = uv.Length > 0 ? uv[0] : Vector2.zero;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                float area = n.magnitude;
                if (area < 1e-5f || n.y / area < 0.95f || area <= best) continue;
                best = area;
                result = (uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f;
            }
            return result;
        }

        private static Mesh BuildPlane(string path, float xMin, float xMax, float zMin, float zMax, int nx, int nz, Vector2 uv)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            mesh.Clear();

            var verts = new List<Vector3>();
            var tris  = new List<int>();
            for (int iz = 0; iz <= nz; iz++)
            for (int ix = 0; ix <= nx; ix++)
                verts.Add(new Vector3(Mathf.Lerp(xMin, xMax, ix / (float)nx), 0f, Mathf.Lerp(zMin, zMax, iz / (float)nz)));
            for (int iz = 0; iz < nz; iz++)
            for (int ix = 0; ix < nx; ix++)
            {
                int i = iz * (nx + 1) + ix;
                tris.AddRange(new[] { i, i + nx + 1, i + 1, i + 1, i + nx + 1, i + nx + 2 });
            }
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
            mesh.SetUVs(0, Enumerable.Repeat(uv, verts.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // Wagon wheel ruts: wobbling strips whose wobble has a whole number of periods per chunk,
        // so the tracks line up with the next chunk whatever its type.
        private static Mesh BuildRuts(string path, Vector2 uv, int blocks)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = "Western_WheelRuts" };
            mesh.Clear();

            float k = roadHalf / DesignRoadHalf;
            var verts = new List<Vector3>();
            var tris  = new List<int>();
            (float x, float width, int periods, float phase)[] tracks =
            {
                (-7.3f, 0.45f, 1, 0.0f), (-5.5f, 0.45f, 1, 0.0f),
                (-1.0f, 0.35f, 2, 1.3f), ( 0.8f, 0.35f, 2, 1.3f),
                ( 5.4f, 0.45f, 1, 2.1f), ( 7.2f, 0.45f, 1, 2.1f),
            };
            int segments = 40 * blocks;
            foreach (var t in tracks)
            {
                int start = verts.Count;
                for (int i = 0; i <= segments; i++)
                {
                    float f  = i / (float)segments;
                    float z  = Mathf.Lerp(floor.min.z, floor.max.z, f);
                    float xo = floor.center.x + t.x * k + 0.35f * Mathf.Sin(2f * Mathf.PI * t.periods * blocks * f + t.phase);
                    verts.Add(new Vector3(xo - t.width * 0.5f, 0f, z));
                    verts.Add(new Vector3(xo + t.width * 0.5f, 0f, z));
                }
                for (int i = 0; i < segments; i++)
                {
                    int a = start + i * 2;
                    tris.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
            mesh.SetVertices(verts);
            mesh.SetNormals(Enumerable.Repeat(Vector3.up, verts.Count).ToList());
            mesh.SetUVs(0, Enumerable.Repeat(uv, verts.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void LayGround(Transform chunkRoot)
        {
            var group = new GameObject("Ground").transform;
            group.SetParent(chunkRoot, false);
            AddSurface(group, "SandGround", groundMesh, materialsByName["PolygonWestern_Material_01_A"], ground);
            AddSurface(group, "DirtStreet", streetMesh, materialsByName["__Street"], ground + 0.01f);
            AddSurface(group, "WheelRuts",  rutMesh,    materialsByName["__Rut"],    ground + 0.02f);
        }

        private static void AddSurface(Transform parent, string name, Mesh mesh, Material material, float y)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial    = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }
        #endregion

        #region Chunk assembly
        private sealed class Ctx
        {
            public readonly Transform Root;
            public readonly Transform Buildings, Street, Yards, Nature, Backdrop;
            public readonly float Half;
            public readonly List<Rect> Blocked = new();
            private readonly Random rng;

            public Ctx(Transform root, int seed, float half)
            {
                Root      = root;
                Half      = half;
                rng       = new Random(seed);
                Buildings = Group("Buildings");
                Street    = Group("StreetProps");
                Yards     = Group("Yards");
                Nature    = Group("Nature");
                Backdrop  = Group("Backdrop");
            }

            private Transform Group(string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(Root, false);
                return t;
            }

            public float Value                     => (float)rng.NextDouble();
            public float Range(float a, float b)   => a + (b - a) * Value;
            public int   Int(int min, int maxExcl) => rng.Next(min, maxExcl);
            public bool  Chance(float p)           => Value < p;
            public T     Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];
            public string Paint()                  => Pick(Paints);

            public void Block(Vector3 center, float sizeX, float sizeZ) =>
                Blocked.Add(new Rect(center.x - sizeX * 0.5f, center.z - sizeZ * 0.5f, sizeX, sizeZ));

            public bool IsFree(float x, float z, float radius)
            {
                var probe = new Rect(x - radius, z - radius, radius * 2f, radius * 2f);
                return Blocked.All(r => !r.Overlaps(probe));
            }

            // renderer bounds in this block's space
            public Bounds LocalBounds(GameObject go)
            {
                Bounds b = RendererBounds(go);
                b.center -= Root.position;
                return b;
            }
        }

        private static GameObject BuildChunk(string name, int seed, Block[] recipe)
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

                LayGround(root.transform);
                LayRailway(root.transform);
                LaySkyline(root.transform, seed);

                int blocks     = BlockCount();
                float blockLen = length / blocks;
                for (int i = 0; i < blocks; i++)
                {
                    Block type = recipe[i % recipe.Length];
                    var blockRoot = new GameObject($"Block{i}_{type}").transform;
                    blockRoot.SetParent(root.transform, false);
                    blockRoot.localPosition = new Vector3(floor.center.x, 0f, floor.min.z + blockLen * (i + 0.5f));

                    var ctx = new Ctx(blockRoot, seed + i * 17, blockLen * 0.5f);
                    ctx.Block(Vector3.zero, roadHalf * 2f + 1f, blockLen);          // never decorate the drivable road
                    ctx.Block(new Vector3(railX, 0f, 0f), 9f, blockLen);            // keep the railway clear
                    LayCanyon(ctx);
                    Layout(type)(ctx);
                    LayDesertScatter(ctx);
                }

                BuildGate(root);
                Finalise(root);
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
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); // some pack props ship with a dead script
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, (StaticEditorFlags)0); // chunks are pooled and moved at runtime
            }
        }

        private static readonly string[] TallBuildings =
        {
            Bld + "SM_Bld_Large_Preset_01", Bld + "SM_Bld_Large_Preset_02",
            Bld + "SM_Bld_Double_Preset_01", Bld + "SM_Bld_Double_Preset_02",
        };

        private static readonly string[] Outbuildings =
        {
            Bld + "SM_Bld_Single_Preset_01", Bld + "SM_Bld_Single_Preset_02", Bld + "SM_Bld_Shed_01",
            Bld + "SM_Bld_Double_Preset_01", Bld + "SM_Bld_Shed_01", Bld + "SM_Bld_Outhouse_01",
        };

        /// <summary>
        /// Second line of scaled-up buildings behind the shops, so the skyline steps up away from the street.
        /// Lots that would hit something already placed, or reach past maxX, are skipped.
        /// </summary>
        private static void BackRow(Ctx c, int side, float line, float maxX, float scaleMin, float scaleMax, IReadOnlyList<string> pool)
        {
            float yaw = FacingYaw(side);
            float z   = -c.Half + Margin + c.Range(0f, 2f);
            for (int guard = 0; guard < 40 && z < c.Half - Margin - 6f; guard++)
            {
                string rel = c.Pick(pool);
                float s    = c.Range(scaleMin, scaleMax);
                Bounds b   = Scaled(Measure(rel, yaw), s);
                if (z + b.size.z > c.Half - Margin) { z += 3f; continue; }
                if (line + b.size.x > maxX) { s *= (maxX - line) / b.size.x; b = Scaled(Measure(rel, yaw), s); }
                if (s < scaleMin * 0.85f) { z += 3f; continue; }

                float x  = side < 0 ? -line - b.max.x : line - b.min.x;
                var rect = new Rect(x + b.min.x - 0.4f, z - 0.4f, b.size.x + 0.8f, b.size.z + 0.8f);
                if (c.Blocked.Any(r => r.Overlaps(rect))) { z += 3f; continue; }

                Spawn(c.Buildings, rel, new Vector3(x, ground, z - b.min.z), yaw, s, c.Paint());
                c.Blocked.Add(rect);
                z += b.size.z + c.Range(0.6f, 3.5f);
            }
        }

        // Everything behind the shop rows of a town block, on both sides of the street.
        private static void TownBackdrop(Ctx c, int landmarksLeft, int landmarksRight)
        {
            BackRow(c, -1, backLine, backLine + 20f, 1.3f, 1.55f, TallBuildings);
            BackRow(c,  1, backLine, railX - 5f,     1.3f, 1.5f,  TallBuildings);
            Landmarks(c, -1, landmarksLeft,  backLine + 22f, cliffNear - 14f);
            Landmarks(c,  1, landmarksRight, railX + 5.5f,   cliffNear - 12f);
            BackLots(c, -1, 3, backLine + 22f, cliffNear - 14f);
            BackLots(c,  1, 2, railX + 5.5f,   cliffNear - 12f);
        }

        /// <summary>Drops a prefab at a random free spot with |x| in [xMin, xMax] (real metres) on one side.</summary>
        private static GameObject TryPlace(Ctx c, Transform parent, string rel, int side, float xMin, float xMax,
                                           float yaw, float scale = 1f, string paint = null, float pad = 1f, int tries = 30)
        {
            Bounds b = Scaled(Measure(rel, yaw), scale);
            for (int i = 0; i < tries; i++)
            {
                float x = side * c.Range(xMin, xMax);
                float z = c.Range(-c.Half + Margin - b.min.z, c.Half - Margin - b.max.z);
                var rect = new Rect(x + b.min.x - pad, z + b.min.z - pad, b.size.x + pad * 2f, b.size.z + pad * 2f);
                if (c.Blocked.Any(r => r.Overlaps(rect))) continue;
                c.Blocked.Add(rect);
                return Spawn(parent, rel, new Vector3(x, ground, z), yaw, scale, paint);
            }
            return null;
        }

        // Houses, sheds and outhouses scattered behind the tall row (x in real metres)
        private static void BackLots(Ctx c, int side, int count, float xMin, float xMax)
        {
            for (int i = 0; i < count; i++)
            {
                string rel = c.Pick(Outbuildings);
                TryPlace(c, c.Yards, rel, side, xMin, xMax, FacingYaw(side) + c.Range(-15f, 15f), c.Range(1f, 1.2f), c.Paint(), 1.2f, 12);
            }
        }

        // Tall things that break the skyline: water towers, windmills
        private static void Landmarks(Ctx c, int side, int count, float xMin, float xMax)
        {
            string[] pool = { Bld + "SM_Bld_Water_Tower_01", Bld + "SM_Bld_Windmill_01", Bld + "SM_Bld_Water_Tower_01" };
            for (int i = 0; i < count; i++)
                TryPlace(c, c.Yards, c.Pick(pool), side, xMin, xMax, c.Range(0f, 360f), c.Range(1.35f, 1.7f), null, 1.5f, 12);
        }

        // A flat-topped mesa (butte base with a butte on top) for the open stretches
        private static void Mesa(Ctx c, int side, float xMin, float xMax)
        {
            var mesa = TryPlace(c, c.Nature, Env + "SM_Env_Butte_Base_01", side, xMin, xMax, c.Range(0f, 360f), c.Range(0.45f, 0.6f), null, 0f, 10);
            if (mesa == null) return;
            Bounds mb = c.LocalBounds(mesa);
            var top = Spawn(c.Nature, c.Pick(new[] { Env + "SM_Env_Butte_01", Env + "SM_Env_Cliff_Cap_01", Env + "SM_Env_Butte_02" }),
                            new Vector3(mb.center.x + c.Range(-4f, 4f), mb.max.y - 1.5f, mb.center.z + c.Range(-4f, 4f)), c.Range(0f, 360f), c.Range(0.8f, 1.1f));
            if (top != null && top.name.Contains("Cliff_Cap")) top.transform.localScale = new Vector3(0.7f, 1.4f, 0.7f);
        }

        // Locomotive with its tender and cars standing on the line
        private static void ParkedTrain(Ctx c, float zStart, bool passenger)
        {
            string[] cars = passenger
                ? new[] { Veh + "SM_Veh_Train_01", Veh + "SM_Veh_Train_Coal_01", Veh + "SM_Veh_Train_Carriage_01", Veh + "SM_Veh_Train_Carriage_01" }
                : new[] { Veh + "SM_Veh_Train_01", Veh + "SM_Veh_Train_Coal_01", Veh + "SM_Veh_Train_Freight_01", Veh + "SM_Veh_Train_Freight_01", Veh + "SM_Veh_Train_Freight_01" };
            float z = zStart;
            foreach (string rel in cars)
            {
                Bounds b = Measure(rel, 180f);
                if (z + b.size.z > c.Half - Margin) break;
                Spawn(c.Yards, rel, new Vector3(railX, ground + 0.33f, z - b.min.z), 180f);
                z += b.size.z + 0.5f;
            }
        }

        private static Bounds Scaled(Bounds b, float s) => new(b.center * s, b.size * s);
        #endregion

        #region Chunk-wide scenery (railway, far mesas, clouds)
        private static readonly string[] Clouds = { Env + "SM_Env_Cloud_01", Env + "SM_Env_Cloud_02", Env + "SM_Env_Cloud_03" };
        private static readonly string[] Cards  = { Env + "SM_Env_BackgroundCard_01", Env + "SM_Env_BackgroundCard_02", Env + "SM_Env_BackgroundCard_03" };

        /// <summary>
        /// A wall of mesa cards that StageAtmosphere keeps a fixed distance ahead of the camera on the western
        /// stage, so the end of the straight road meets mountains instead of empty sky. Faces -Z (the player).
        /// </summary>
        private static void BuildHorizon()
        {
            var root = new GameObject("Western_Horizon");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, WorkScene);
            try
            {
                var rng = new Random(9090);
                float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
                for (int row = 0; row < 2; row++)
                {
                    for (float x = -720f + R(0f, 60f); x < 720f; x += R(95f, 130f))
                    {
                        var card = Spawn(root.transform, Cards[rng.Next(Cards.Length)], new Vector3(x, 0f, row * 70f), 180f + R(-8f, 8f));
                        if (card == null) continue;
                        float sx = R(10f, 15f);
                        card.transform.localScale = new Vector3(sx, R(10f, 16f), sx);
                        Bounds b  = RendererBounds(card);
                        float top = row == 0 ? R(34f, 52f) : R(58f, 82f);
                        card.transform.localPosition += new Vector3(0f, top - b.max.y, 0f);
                        foreach (var r in card.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
                Finalise(root);
                PrefabUtility.SaveAsPrefabAsset(root, HorizonPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
        private const float TrackPitch = 10f; // SM_Env_Train_Track_Straight_01 rails run z 0..10

        // One straight track down the whole chunk, a whole number of pieces long, so it joins the next chunk.
        private static void LayRailway(Transform chunkRoot)
        {
            var group = new GameObject("Railway").transform;
            group.SetParent(chunkRoot, false);
            int pieces    = Mathf.Max(1, Mathf.RoundToInt(length / TrackPitch));
            float stretch = length / (pieces * TrackPitch);
            for (int i = 0; i < pieces; i++)
            {
                var piece = Spawn(group, Env + "SM_Env_Train_Track_Straight_01", new Vector3(railX, ground, floor.min.z + i * TrackPitch * stretch));
                if (piece != null) piece.transform.localScale = new Vector3(1f, 1f, stretch);
            }
        }

        // Big mesa silhouettes far out on both sides and a few clouds: the layer that fills the horizon.
        private static void LaySkyline(Transform chunkRoot, int seed)
        {
            var rng   = new Random(seed * 31 + 7);
            float R(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var group = new GameObject("Skyline").transform;
            group.SetParent(chunkRoot, false);

            string[] cards = Cards;
            foreach (int side in new[] { -1, 1 })
            {
                // two staggered layers, so neighbouring cards never sit at the same depth
                for (int layer = 0; layer < 2; layer++)
                {
                    float step = layer == 0 ? 110f : 140f;
                    for (float z = floor.min.z + R(0f, step * 0.5f); z < floor.max.z; z += step)
                    {
                        float x   = side * (layer == 0 ? R(150f, 175f) : R(200f, 235f));
                        float sx  = R(9f, 13f);
                        var card  = Spawn(group, cards[rng.Next(cards.Length)], new Vector3(x, ground, z), FacingYaw(side) + R(-6f, 6f));
                        if (card == null) continue;
                        card.transform.localScale = new Vector3(sx, R(9f, 15f) * (layer == 0 ? 1f : 1.4f), sx);
                        Bounds b = RendererBounds(card);
                        float top = layer == 0 ? R(28f, 42f) : R(48f, 66f);
                        card.transform.localPosition += new Vector3(0f, ground + top - b.max.y, 0f);
                    }
                }
            }

            string[] clouds = Clouds;
            int count = 5 + rng.Next(3);
            for (int i = 0; i < count; i++)
            {
                float x = (rng.Next(2) == 0 ? -1f : 1f) * R(40f, 230f);
                var cloud = Spawn(group, clouds[rng.Next(clouds.Length)], new Vector3(x, ground + R(75f, 130f), R(floor.min.z, floor.max.z)), R(0f, 360f), R(9f, 16f));
                if (cloud != null) cloud.GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        #endregion

        #region Placement helpers
        private static readonly Dictionary<string, Bounds> boundsCache = new();

        private static GameObject Load(string rel) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Pack}/Prefabs/{rel}.prefab");

        private static Bounds Measure(string rel, float yaw)
        {
            string key = $"{rel}@{yaw:F1}";
            if (boundsCache.TryGetValue(key, out Bounds cached)) return cached;

            GameObject prefab = Load(rel);
            if (prefab == null) return new Bounds(Vector3.zero, Vector3.one);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, WorkScene);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, yaw, 0f));
            Bounds b = RendererBounds(go);
            Object.DestroyImmediate(go);
            boundsCache[key] = b;
            return b;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private static GameObject Spawn(Transform parent, string rel, Vector3 localPos, float yaw = 0f, float scale = 1f, string paint = null)
        {
            GameObject prefab = Load(rel);
            if (prefab == null)
            {
                Debug.LogWarning($"[WesternMap] Missing prefab {rel}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale    = Vector3.one * scale;
            RemapMaterials(go, paint);
            return go;
        }

        private static GameObject SpawnOnGround(Transform parent, string rel, float x, float z, float yaw = 0f, float scale = 1f, string paint = null) =>
            Spawn(parent, rel, new Vector3(x, ground, z), yaw, scale, paint);

        private static float FacingYaw(int side) => side < 0 ? 90f : -90f; // pack buildings face +Z

        private struct Lot
        {
            public readonly string Rel;
            public readonly string Paint;
            public readonly float  Scale;  // > 1 for the tall landmark lots
            public readonly bool   Clock;  // hang the tower clock on the street face

            public Lot(string rel, string paint = null, float scale = 1f, bool clock = false)
            {
                Rel   = rel;
                Paint = paint;
                Scale = scale;
                Clock = clock;
            }
        }

        // Tall landmarks standing right on the street, the focal points of each block.
        private static Lot WaterTowerLot(float scale = 2.1f) => new(Bld + "SM_Bld_Water_Tower_01", null, scale);
        private static Lot WindmillLot(float scale = 1.8f)   => new(Bld + "SM_Bld_Windmill_01", null, scale);
        private static Lot ClockTowerLot(float scale = 2.4f) => new(Bld + "SM_Bld_Tower_01", null, scale, true);
        private static Lot HotelLot(Ctx c)                   => new(c.Pick(new[] { Bld + "SM_Bld_Large_Preset_01", Bld + "SM_Bld_Large_Preset_02" }), c.Paint(), 1.45f);

        /// <summary>
        /// Packs buildings along one side of the street between z0 and z1, fronts on the boardwalk line.
        /// Returns the alleys (z ranges) left between buildings.
        /// </summary>
        private static List<Vector2> BuildRow(Ctx c, int side, float z0, float z1, IList<Lot> lots)
        {
            float yaw   = FacingYaw(side);
            var chosen  = new List<(Lot lot, Bounds b)>();
            float total = 0f;
            foreach (Lot lot in lots)
            {
                Bounds b = Scaled(Measure(lot.Rel, yaw), lot.Scale);
                if (total + b.size.z > z1 - z0) continue;
                chosen.Add((lot, b));
                total += b.size.z;
            }

            var alleys = new List<Vector2>();
            if (chosen.Count == 0) return alleys;
            float gap = (z1 - z0 - total) / chosen.Count;
            float z   = z0 + gap * 0.5f;
            alleys.Add(new Vector2(z0, z));
            foreach (var (lot, b) in chosen)
            {
                float x = side < 0 ? -frontLine - b.max.x : frontLine - b.min.x;
                var go  = Spawn(c.Buildings, lot.Rel, new Vector3(x, ground, z - b.min.z), yaw, lot.Scale, lot.Paint);
                c.Blocked.Add(new Rect(x + b.min.x - 0.3f, z - 0.3f, b.size.x + 0.6f, b.size.z + 0.6f));
                if (lot.Clock && go != null)
                {
                    Bounds tb   = c.LocalBounds(go);
                    float faceX = side < 0 ? tb.max.x + 0.02f : tb.min.x - 0.02f;
                    Spawn(c.Buildings, Bld + "SM_Bld_TowerClock_01", new Vector3(faceX, tb.min.y + tb.size.y * 0.72f, tb.center.z), yaw, lot.Scale);
                }
                z += b.size.z;
                alleys.Add(new Vector2(z, z + gap));
                z += gap;
            }
            alleys[^1] = new Vector2(alleys[^1].x, z1);
            return alleys;
        }

        // barrels, troughs and hitching posts on the strip between the road and the boardwalks
        private static void DressStreetEdge(Ctx c, int side, float density = 0.55f)
        {
            float x = side * (roadHalf + 1.0f);
            for (float z = -c.Half + 2f; z < c.Half - 2f; z += c.Range(3.5f, 6.5f))
            {
                if (!c.Chance(density)) continue;
                string rel = c.Pick(StreetProps);
                bool longProp = rel.Contains("HitchingPost") || rel.Contains("WaterTrough") || rel.Contains("Hay_Bale");
                float yaw = longProp ? 90f : c.Range(0f, 360f);
                SpawnOnGround(c.Street, rel, x + c.Range(-0.15f, 0.15f), z, yaw);
                if (!longProp && c.Chance(0.5f))
                    SpawnOnGround(c.Street, Prp + "SM_Prop_Barrel_01", x + c.Range(-0.2f, 0.2f), z + c.Range(0.9f, 1.2f), c.Range(0f, 360f));
            }
        }

        private static void DressAlleys(Ctx c, int side, List<Vector2> alleys)
        {
            string[] pool = { Prp + "SM_Prop_Barrel_01", Prp + "SM_Prop_Crate_01", Prp + "SM_Prop_Barrel_Broken_01", Prp + "SM_Prop_Wood_Pile_03", Prp + "SM_Prop_Sack_02" };
            foreach (Vector2 a in alleys)
            {
                float width = a.y - a.x;
                if (width < 1.4f) continue;
                float zc = (a.x + a.y) * 0.5f;
                int n = c.Int(1, 4);
                for (int i = 0; i < n; i++)
                {
                    float x = side * c.Range(frontLine + 1.5f, frontLine + 9f);
                    SpawnOnGround(c.Street, c.Pick(pool), x, zc + c.Range(-width * 0.3f, width * 0.3f), c.Range(0f, 360f));
                }
            }
        }

        // xMin / xMax are design distances from the centre line (for a 24 m street)
        private static void Scatter(Ctx c, Transform parent, IReadOnlyList<string> pool, int count, float xMin, float xMax,
                                    float scaleMin = 0.9f, float scaleMax = 1.2f, float radius = 1.2f)
        {
            int placed = 0;
            for (int tries = 0; tries < count * 12 && placed < count; tries++)
            {
                int side = c.Chance(0.5f) ? -1 : 1;
                float x = side * (c.Range(xMin, xMax) + shift);
                float z = c.Range(-c.Half + Margin + radius, c.Half - Margin - radius);
                if (!c.IsFree(x, z, radius)) continue;
                SpawnOnGround(parent, c.Pick(pool), x, z, c.Range(0f, 360f), c.Range(scaleMin, scaleMax));
                c.Block(new Vector3(x, 0f, z), radius * 1.4f, radius * 1.4f);
                placed++;
            }
        }

        private static void FenceLine(Transform parent, Vector3 start, float yaw, int panels)
        {
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            for (int i = 0; i < panels; i++)
            {
                Vector3 p = start + dir * (i * 3.1f);
                Spawn(parent, Bld + "SM_Bld_Fence_01", new Vector3(p.x, ground, p.z), yaw);
            }
            Vector3 end = start + dir * (panels * 3.1f);
            Spawn(parent, Bld + "SM_Bld_FencePost_01", new Vector3(end.x, ground, end.z), yaw);
        }

        private static void Corral(Ctx c, Vector3 corner, int alongX, int alongZ)
        {
            FenceLine(c.Yards, corner, 0f, alongX);
            FenceLine(c.Yards, corner + new Vector3(0f, 0f, alongZ * 3.1f), 0f, alongX);
            FenceLine(c.Yards, corner, -90f, alongZ);
            FenceLine(c.Yards, corner + new Vector3(alongX * 3.1f, 0f, 0f), -90f, alongZ);
            c.Blocked.Add(new Rect(corner.x - 0.5f, corner.z - 0.5f, alongX * 3.1f + 1f, alongZ * 3.1f + 1f));
        }
        #endregion

        #region Block layouts (block-local coordinates, z within +-c.Half)
        // busy main street, shops on both sides
        private static void MainStreet(Ctx c)
        {
            // landmarks: a tall hotel on the left, a giant water tower on the right
            var left = BuildRow(c, -1, -c.Half + Margin, c.Half - Margin, new[]
            {
                new Lot(Bld + "SM_Bld_Large_Preset_02", c.Paint()),
                new Lot(Bld + "SM_Bld_Single_Preset_01", c.Paint()),
                HotelLot(c),
                new Lot(Bld + "SM_Bld_Single_Preset_02", c.Paint()),
                new Lot(Bld + "SM_Bld_Double_Preset_01", c.Paint()),
                new Lot(Bld + "SM_Bld_Double_Preset_02", c.Paint()),
            });
            var right = BuildRow(c, 1, -c.Half + Margin, c.Half - Margin, new[]
            {
                new Lot(Bld + "SM_Bld_Double_Preset_02", c.Paint()),
                new Lot(Bld + "SM_Bld_Single_Preset_02", c.Paint()),
                WaterTowerLot(),
                new Lot(Bld + "SM_Bld_Large_Preset_01", c.Paint()),
                new Lot(Bld + "SM_Bld_Jail_01"),
                new Lot(Bld + "SM_Bld_Single_Preset_01", c.Paint()),
                new Lot(Bld + "SM_Bld_Large_Preset_02", c.Paint()),
            });
            DressStreetEdge(c, -1);
            DressStreetEdge(c, 1);
            DressAlleys(c, -1, left);
            DressAlleys(c, 1, right);

            // the skyline steps up: tall second row, then water towers / windmills and outbuildings
            TownBackdrop(c, 2, 1);
            Scatter(c, c.Yards, YardProps, 14, 26f, 70f, 1f, 1f, 1.5f);
        }

        // saloon, hotel and clock tower
        private static void SaloonBlock(Ctx c)
        {
            // landmarks: a big windmill beside the saloon, the clock tower on the right-hand street front
            var left = BuildRow(c, -1, -c.Half + Margin, c.Half - Margin, new[]
            {
                new Lot(Bld + "SM_Bld_Single_Preset_01", c.Paint()),
                new Lot(Bld + "SM_Bld_Saloon_01"),
                WindmillLot(),
                new Lot(Bld + "SM_Bld_Large_Preset_01", "PolygonWestern_Material_02_B", 1.3f),
                new Lot(Bld + "SM_Bld_Double_Preset_01", c.Paint()),
            });
            var right = BuildRow(c, 1, -c.Half + Margin, c.Half - Margin, new[]
            {
                new Lot(Bld + "SM_Bld_Large_Preset_02", "PolygonWestern_Material_04_B", 1.3f),
                new Lot(Bld + "SM_Bld_Single_Preset_02", c.Paint()),
                ClockTowerLot(),
                new Lot(Bld + "SM_Bld_Large_Preset_01", c.Paint()),
                new Lot(Bld + "SM_Bld_Double_Preset_02", c.Paint()),
                new Lot(Bld + "SM_Bld_Single_Preset_01", c.Paint()),
            });
            DressStreetEdge(c, -1, 0.7f);
            DressStreetEdge(c, 1, 0.7f);
            DressAlleys(c, -1, left);
            DressAlleys(c, 1, right);

            TownBackdrop(c, 1, 1);
            TryPlace(c, c.Yards, Veh + "SM_Veh_Stagecoach_01", -1, backLine + 22f, cliffNear - 14f, 175f);
            Scatter(c, c.Yards, YardProps, 12, 26f, 70f, 1f, 1f, 1.5f);
        }

        // edge of town: church + graveyard, water tower, windmill and corral
        private static void TownEdge(Ctx c)
        {
            // landmark: a big church whose bell tower stands over the street
            var church = SpawnOnGround(c.Buildings, Bld + "SM_Bld_Church_01", 0f, 0f, FacingYaw(-1), 1.4f);
            if (church != null)
            {
                Bounds cb = c.LocalBounds(church);
                church.transform.localPosition += new Vector3(-frontLine - 2f - cb.max.x, 0f, -17f - cb.center.z);
                cb = c.LocalBounds(church);
                c.Blocked.Add(new Rect(cb.min.x - 0.5f, cb.min.z - 0.5f, cb.size.x + 1f, cb.size.z + 1f));
            }

            // graveyard next to the church
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 4; col++)
            {
                if (c.Chance(0.15f)) continue;
                SpawnOnGround(c.Yards, Env + "SM_Env_Grave_01", X(-19f - row * 2.6f), -4f + col * 2.2f, FacingYaw(-1) + c.Range(-12f, 12f));
            }
            FenceLine(c.Yards, new Vector3(X(-15.5f), 0f, -6.5f), -90f, 4);
            FenceLine(c.Yards, new Vector3(X(-15.5f), 0f, -6.5f), 180f, 4);
            FenceLine(c.Yards, new Vector3(X(-15.5f), 0f, 5.9f), 180f, 4);
            SpawnOnGround(c.Yards, DeadTrees[0], X(-26f), 2f, 30f, 1.2f);
            c.Blocked.Add(new Rect(X(-28.5f), -7f, 13.5f, 13.5f));

            // a couple of houses further up the left side
            BuildRow(c, -1, 9f, c.Half - Margin, new[]
            {
                new Lot(Bld + "SM_Bld_Single_Preset_02", c.Paint()),
                new Lot(Bld + "SM_Bld_Single_Preset_01", c.Paint()),
            });

            // right side: corral, water tower, windmill
            Corral(c, new Vector3(X(15f), 0f, 4f), 4, 7);
            SpawnOnGround(c.Yards, Prp + "SM_Prop_Hay_Bale_01", X(20f), 12f, 15f);
            SpawnOnGround(c.Yards, Prp + "SM_Prop_Hay_Bale_01", X(21f), 13f, 70f);
            SpawnOnGround(c.Yards, Prp + "SM_Prop_WaterTrough_01", X(17.5f), 20f, 90f);
            // landmarks on the right: a giant water tower at the roadside and a tall windmill
            SpawnOnGround(c.Yards, Bld + "SM_Bld_Water_Tower_01", frontLine + 3.2f, -20f, 10f, 2.1f);
            c.Block(new Vector3(frontLine + 3.2f, 0f, -20f), 7f, 7f);
            SpawnOnGround(c.Yards, Bld + "SM_Bld_Windmill_01", X(27f), -8f, -100f, 1.8f);
            c.Block(new Vector3(X(27f), 0f, -8f), 10f, 10f);
            SpawnOnGround(c.Yards, Bld + "SM_Bld_Shed_01", X(33f), 12f, -90f);
            c.Block(new Vector3(X(33f), 0f, 12f), 8f, 7f);
            SpawnOnGround(c.Yards, Bld + "SM_Bld_Well_01", X(15.5f), -11f, 0f);
            c.Block(new Vector3(X(15.5f), 0f, -11f), 3f, 3f);
            SpawnOnGround(c.Yards, Veh + "SM_Veh_Cart_01", X(16f), -26f, 20f);
            c.Block(new Vector3(X(16f), 0f, -26f), 3f, 4f);

            // railway halt with a passenger train standing at it
            string station = Bld + "SM_Bld_TrainStation_01";
            Bounds sb = Measure(station, 90f);
            for (int i = 0; i < 12; i++)
            {
                float z  = c.Range(-c.Half + Margin - sb.min.z, c.Half - Margin - sb.max.z);
                float x  = railX - 5.2f - sb.max.x;
                var rect = new Rect(x + sb.min.x - 0.5f, z + sb.min.z - 0.5f, sb.size.x + 1f, sb.size.z + 1f);
                if (c.Blocked.Any(r => r.Overlaps(rect))) continue;
                Spawn(c.Buildings, station, new Vector3(x, ground, z), 90f);
                c.Blocked.Add(rect);
                break;
            }
            ParkedTrain(c, -c.Half + Margin + c.Range(0f, 5f), true);

            // fill behind the church and the corral
            BackRow(c, -1, backLine, backLine + 20f, 1.25f, 1.5f, TallBuildings);
            Landmarks(c, -1, 1, backLine + 22f, cliffNear - 14f);
            BackLots(c, -1, 3, backLine + 22f, cliffNear - 14f);
            BackLots(c, 1, 3, backLine, railX - 6f);
            Landmarks(c, 1, 1, railX + 5.5f, cliffNear - 12f);

            Scatter(c, c.Yards, YardProps, 10, 16f, 70f, 1f, 1f, 1.5f);
            Scatter(c, c.Nature, Cacti, 8, 15f, 70f, 0.9f, 1.4f, 1.5f);
            Scatter(c, c.Nature, Grass, 14, 14.5f, 70f);
        }

        // open desert between towns
        private static void OpenDesert(Ctx c)
        {
            // a roadside landmark so the open stretches have a focal point too
            if (c.Chance(0.65f))
            {
                string rel = c.Pick(new[] { Bld + "SM_Bld_Windmill_01", Bld + "SM_Bld_Water_Tower_01", Env + "SM_Env_Butte_03", Env + "SM_Env_Cliff_Pillar_02" });
                float scale = rel.Contains("Windmill") ? 1.8f : rel.Contains("Water_Tower") ? 2.0f : 1.5f;
                TryPlace(c, c.Yards, rel, c.Chance(0.5f) ? -1 : 1, roadHalf + 6f, roadHalf + 13f, c.Range(0f, 360f), scale, null, 1f, 15);
            }

            if (c.Chance(0.6f))
            {
                float sz = c.Range(-c.Half * 0.6f, c.Half * 0.6f);
                SpawnOnGround(c.Street, Prp + "SM_Prop_RoadSign_01", X(-13.6f), sz, 90f);
                c.Block(new Vector3(X(-13.6f), 0f, sz), 2f, 2f);
            }

            // abandoned camp
            if (c.Chance(0.5f))
            {
                int s = c.Chance(0.5f) ? 1 : -1;
                SpawnOnGround(c.Yards, Veh + "SM_Veh_Cart_01", s * X(20f), 10f, -35f * s);
                SpawnOnGround(c.Yards, Env + "SM_Env_CampFire_01", s * X(23.5f), 6.5f);
                SpawnOnGround(c.Yards, Prp + "SM_Prop_Loghalf_01", s * X(25.5f), 6f, 80f);
                SpawnOnGround(c.Yards, Prp + "SM_Prop_Loghalf_02", s * X(23f), 4f, 10f);
                c.Block(new Vector3(s * X(22f), 0f, 8f), 9f, 10f);
            }

            // broken fence line and skulls
            if (c.Chance(0.5f))
            {
                FenceLine(c.Yards, new Vector3(X(-17f), 0f, 6f), -90f, 6);
                c.Blocked.Add(new Rect(X(-17.5f), 5.5f, 1f, 19f));
            }
            SpawnOnGround(c.Nature, Prp + "SM_Prop_Cow_Skull_01", X(14.5f), -14f, 40f);
            SpawnOnGround(c.Nature, Env + "SM_Env_BonePile_Small_01", X(-15f), 20f, 120f);

            // close buttes, placed where they fit
            string[] buttes = { Env + "SM_Env_Butte_02", Env + "SM_Env_Butte_03", Env + "SM_Env_Butte_04", Env + "SM_Env_Cliff_Pillar_02" };
            for (int i = 0, placed = 0; i < 12 && placed < 3; i++)
            {
                string rel = c.Pick(buttes);
                int side   = c.Chance(0.5f) ? -1 : 1;
                float x    = side * (c.Range(24f, 40f) + shift);
                float z    = c.Range(-c.Half + 6f, c.Half - 6f);
                if (!c.IsFree(x, z, 6f)) continue;
                var b = SpawnOnGround(c.Nature, rel, x, z, c.Range(0f, 360f), c.Range(0.9f, 1.2f));
                if (b != null)
                {
                    Bounds bb = c.LocalBounds(b);
                    c.Blocked.Add(new Rect(bb.min.x, bb.min.z, bb.size.x, bb.size.z));
                }
                placed++;
            }

            // mesas and a lonely homestead fill the open ground
            if (c.Chance(0.8f)) Mesa(c, -1, 32f, cliffNear - 30f);
            if (c.Chance(0.5f)) Mesa(c, 1, 30f, railX - 22f);
            if (c.Chance(0.6f)) BackLots(c, c.Chance(0.5f) ? -1 : 1, 2, 28f, 56f);
            if (c.Chance(0.5f)) Landmarks(c, -1, 1, 30f, cliffNear - 14f);
            if (c.Chance(0.35f)) ParkedTrain(c, -c.Half + Margin + c.Range(0f, 8f), false);

            Scatter(c, c.Nature, DustPiles, 8, 15f, 65f, 0.8f, 1.2f, 3f);
            Scatter(c, c.Nature, DeadTrees, 5, 16f, 68f, 0.9f, 1.3f, 2.5f);
            Scatter(c, c.Nature, Cacti, 22, 14f, 70f, 0.9f, 1.6f, 1.2f);
            Scatter(c, c.Nature, new[] { Env + "SM_Env_Cactus_15" }, 3, 18f, 60f, 0.9f, 1.2f, 3f);
            Scatter(c, c.Nature, SmallCacti, 18, 13.2f, 70f, 0.9f, 1.4f, 0.8f);
            Scatter(c, c.Nature, Rocks, 24, 13.2f, 72f, 0.8f, 2f, 1f);
            Scatter(c, c.Nature, Grass, 18, 13.2f, 70f);
            Scatter(c, c.Nature, new[] { Prp + "SM_Prop_Tumbleweed_01", Prp + "SM_Prop_Tumbleweed_02" }, 6, 12.6f, 30f, 1.5f, 2.2f, 1f);
        }

        // every block: desert scatter behind the town
        private static void LayDesertScatter(Ctx c)
        {
            Scatter(c, c.Nature, Cacti, 12, 30f, 74f, 0.9f, 1.5f, 1.5f);
            Scatter(c, c.Nature, SmallCacti, 10, 30f, 74f, 1f, 1.5f, 1f);
            Scatter(c, c.Nature, Rocks, 16, 30f, 76f, 1f, 2.5f, 1.2f);
            Scatter(c, c.Nature, Pebbles, 12, 13.2f, 76f, 1f, 1.5f, 1f);
            Scatter(c, c.Nature, Grass, 12, 30f, 74f);
            Scatter(c, c.Nature, DeadTrees, 3, 32f, 72f, 1f, 1.4f, 2.5f);
        }

        // every block: cliff walls at the edges of the ground (placed first so props avoid them)
        private static void LayCanyon(Ctx c)
        {
            string[] walls   = { Env + "SM_Env_Cliff_Straight_01", Env + "SM_Env_Cliff_Straight_02", Env + "SM_Env_Cliff_Curve_01", Env + "SM_Env_Cliff_Curve_02" };
            string[] accents = { Env + "SM_Env_Butte_01", Env + "SM_Env_Butte_02", Env + "SM_Env_Cliff_Pillar_01", Env + "SM_Env_Cliff_Pillar_02", Env + "SM_Env_Butte_03" };
            string[] peaks   = { Env + "SM_Env_Cliff_Cap_01", Env + "SM_Env_Cliff_Cap_02", Env + "SM_Env_Cliff_Pillar_01", Env + "SM_Env_Butte_Base_02" };
            foreach (int side in new[] { -1, 1 })
            {
                // a high, unbroken canyon wall (20-30 m)
                for (int i = 0; i < 2; i++)
                {
                    float yaw = FacingYaw(side) + c.Range(-8f, 8f);
                    float z   = -c.Half * 0.5f + i * c.Half + c.Range(-2f, 2f);
                    float x   = side * (cliffNear + c.Range(0f, 6f));
                    float s   = c.Range(1.1f, 1.35f);
                    var go = Spawn(c.Backdrop, c.Pick(walls), new Vector3(x, ground - 0.5f, z), yaw);
                    if (go != null) go.transform.localScale = new Vector3(s, c.Range(2.0f, 3.0f), s);
                }

                // ragged higher peaks just behind the wall
                if (c.Chance(0.85f))
                {
                    float x = side * (cliffNear + c.Range(20f, 30f));
                    var peak = Spawn(c.Backdrop, c.Pick(peaks), new Vector3(x, ground - 0.5f, c.Range(-c.Half * 0.7f, c.Half * 0.7f)), c.Range(0f, 360f));
                    if (peak != null)
                    {
                        float s = c.Range(1.0f, 1.4f);
                        peak.transform.localScale = new Vector3(s, c.Range(2.6f, 3.6f), s);
                    }
                }
                c.Blocked.Add(new Rect(side < 0 ? -cliffNear - 60f : cliffNear - 12f, -c.Half - 5f, 72f, c.Half * 2f + 10f));

                // a butte or pillar in front of the wall for depth
                var acc = TryPlace(c, c.Backdrop, c.Pick(accents), side, cliffNear - 22f, cliffNear - 14f, c.Range(0f, 360f), c.Range(0.9f, 1.2f), null, 0f, 8);
                if (acc != null) acc.transform.localPosition += new Vector3(0f, -0.3f, 0f);
            }
        }
        #endregion

        #region Stage data
        private static void BuildStage(List<GameObject> chunks)
        {
            var stage = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(StagePath);
            if (stage == null)
            {
                stage = ScriptableObject.CreateInstance<sungwook.StageDataSO>();
                var template = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(OldWestStagePath);
                if (template != null)
                {
                    stage.desertGrip = template.desertGrip;
                    stage.spawnTime  = template.spawnTime;
                    stage.obstacles  = new List<sungwook.ObstacleDataSO>(template.obstacles);
                }
                stage.chunkCount = 5;
                AssetDatabase.CreateAsset(stage, StagePath);
            }
            // chunkCount (stage length) is left alone on rebuilds: set it in Tools > Stage Length or the stage Inspector
            stage.location     = Locations.Desert;
            stage.chunkPrefabs = chunks.Where(p => p != null).ToArray();
            EditorUtility.SetDirty(stage);
        }
        #endregion

        #region Scene atmosphere (SampleMapScene only)
        private static void SetupAtmosphere(UnityEngine.SceneManagement.Scene scene, Vector3 cameraPos, Vector3 cameraTarget)
        {
            Material sky = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Western_Sky.mat");
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, $"{MatDir}/Western_Sky.mat");
            }
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.75f);
            sky.SetColor("_SkyTint", new Color(0.55f, 0.66f, 0.82f));
            sky.SetColor("_GroundColor", new Color(0.82f, 0.68f, 0.5f));
            sky.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox              = sky;
            RenderSettings.ambientMode         = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor     = new Color(0.78f, 0.76f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.66f, 0.52f);
            RenderSettings.ambientGroundColor  = new Color(0.46f, 0.38f, 0.3f);
            RenderSettings.fog                 = true;
            RenderSettings.fogMode             = FogMode.Linear;
            RenderSettings.fogColor            = new Color(0.9f, 0.8f, 0.64f);
            RenderSettings.fogStartDistance    = 130f;
            RenderSettings.fogEndDistance      = 850f;

            Light sun = scene.GetRootGameObjects().Select(g => g.GetComponent<Light>()).FirstOrDefault(l => l != null && l.type == LightType.Directional);
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
                sun.color     = new Color(1f, 0.9f, 0.76f);
                sun.intensity = 1.35f;
                sun.shadows   = LightShadows.Soft;
                RenderSettings.sun = sun;
            }

            Camera cam = scene.GetRootGameObjects().Select(g => g.GetComponent<Camera>()).FirstOrDefault(cm => cm != null);
            if (cam != null)
            {
                cam.transform.position = cameraPos;
                cam.transform.rotation = Quaternion.LookRotation(cameraTarget - cameraPos);
                cam.fieldOfView  = 50f;
                cam.farClipPlane = 1500f;
                cam.clearFlags   = CameraClearFlags.Skybox;
            }
        }
        #endregion

        #region Stage gate
        private const string GateFontPath = "Assets/Hyunwoo/Assets/Fonts/Bithumb Gothic Basic SDF.asset";

        /// <summary>
        /// Entrance dressing that StageGate shows only on the first western chunk after another stage:
        /// a timber welcome arch over the road, and a sand apron under the end of the previous chunk, so the
        /// gaps beside the last city block show desert instead of the empty sky under the map.
        /// </summary>
        private static void BuildGate(GameObject root)
        {
            var entrance = new GameObject("Gate_Entrance").transform;
            entrance.SetParent(root.transform, false);

            Material atlas = materialsByName["PolygonWestern_Material_01_A"];
            Mesh apron = BuildPlane($"{MeshDir}/Western_GateApron.asset", -GroundHalfWidth, GroundHalfWidth,
                                    floor.min.z - 170f, floor.min.z + 0.5f, 28, 8, TopUv(Env + "SM_Env_Sand_Ground_01"));
            AddSurface(entrance, "SandApron", apron, atlas, ground - 0.4f);

            float z     = floor.min.z + 8f;
            float postX = roadHalf + 1.6f;
            var timber = new List<(Vector3, Vector3, Quaternion)>
            {
                (new Vector3(-postX, 9.5f, z), new Vector3(1.4f, 19f, 1.4f), Quaternion.identity),
                (new Vector3( postX, 9.5f, z), new Vector3(1.4f, 19f, 1.4f), Quaternion.identity),
                (new Vector3(0f, 18.4f, z),    new Vector3(postX * 2f + 6f, 1.4f, 1.8f), Quaternion.identity),
                (new Vector3(0f, 16.3f, z),    new Vector3(postX * 2f + 1.4f, 0.8f, 1.1f), Quaternion.identity),
            };
            foreach (int side in new[] { -1, 1 })
            {
                // knee braces between post and beam, and chains holding the sign
                timber.Add((new Vector3(side * (postX - 2.1f), 14.6f, z), new Vector3(0.6f, 5.2f, 0.7f), Quaternion.Euler(0f, 0f, side * 45f)));
                timber.Add((new Vector3(side * 7f, 15.45f, z), new Vector3(0.22f, 0.9f, 0.22f), Quaternion.identity));
            }
            AddSurface(entrance, "ArchTimber", BoxMesh($"{MeshDir}/Western_GateTimber.asset", timber, TopUv(Bld + "SM_Bld_FencePost_01")), atlas, 0f);

            var board = new List<(Vector3, Vector3, Quaternion)>
            {
                (new Vector3(0f, 12.4f, z), new Vector3(22f, 5.8f, 0.5f), Quaternion.identity),
            };
            AddSurface(entrance, "ArchBoard", BoxMesh($"{MeshDir}/Western_GateBoard.asset", board, TopUv(Prp + "SM_Prop_MessageBoard")), atlas, 0f);

            AddSignText(entrance, "<size=55%>WELCOME TO</size>\nDUST CREEK", new Vector3(0f, 12.4f, z - 0.3f), new Vector2(20.5f, 5.2f),
                        new Color(0.22f, 0.12f, 0.06f));

            foreach (int side in new[] { -1, 1 })
                Spawn(entrance, Prp + "SM_Prop_Lantern_01", new Vector3(side * postX, 12.5f, z - 1.1f), 0f, 2.2f);

            entrance.gameObject.SetActive(false);

            var gate = root.AddComponent<Hyunwoo.StageTools.StageGate>();
            var so   = new SerializedObject(gate);
            so.FindProperty("entrance").objectReferenceValue = entrance.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddSignText(Transform parent, string text, Vector3 localPos, Vector2 size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.font               = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(GateFontPath);
            tmp.text               = text;
            tmp.color              = color;
            tmp.alignment          = TMPro.TextAlignmentOptions.Center;
            tmp.enableAutoSizing   = true;
            tmp.fontSizeMin        = 4f;
            tmp.fontSizeMax        = 60f;
            tmp.rectTransform.sizeDelta = size;
            tmp.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // Boxes (centre, size, rotation) in one mesh, every vertex on the same atlas colour.
        private static Mesh BoxMesh(string path, IEnumerable<(Vector3 c, Vector3 s, Quaternion r)> boxes, Vector2 uv)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool create = mesh == null;
            if (create) mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            mesh.Clear();

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris  = new List<int>();
            Vector3[] axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var (c, s, r) in boxes)
            {
                foreach (Vector3 n in axes)
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 v = Vector3.Cross(n, u);
                    int start = verts.Count;
                    foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        Vector3 p = (n + u * a + v * b) * 0.5f;
                        verts.Add(c + r * Vector3.Scale(p, s));
                        norms.Add(r * n);
                    }
                    tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 }); // clockwise seen from outside
                }
            }
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, Enumerable.Repeat(uv, verts.Count).ToList());
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            if (create) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // Writes only what this builder owns (meshes, materials, stage asset under Root).
        private static void SaveOwnAssets()
        {
            foreach (string guid in AssetDatabase.FindAssets("", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                Object main = AssetDatabase.LoadMainAssetAtPath(path);
                if (main != null) AssetDatabase.SaveAssetIfDirty(main);
            }
        }
        #endregion

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
