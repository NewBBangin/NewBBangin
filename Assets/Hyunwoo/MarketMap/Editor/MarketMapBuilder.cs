using System;
using System.Collections.Generic;
using System.Linq;
using Hyunwoo.StageTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Hyunwoo.MarketMapTools
{
    /// <summary>
    /// Builds the furniture-store (map 3) chunks for MarketStage as Prefab Variants of GGW's warehouse
    /// chunk (GGWMarket.prefab is not modified). Each variant turns some rack blocks into showroom rooms
    /// (living room, bedroom, kitchen), and adds store dressing: yellow walkway lines and floor arrows,
    /// aisle number boards, section signs, ceiling lights and logo boards on the walls.
    /// Colours and logo follow the store's logo (Assets/MarketWallSign, a teammate's 3D letters, linked as a prefab).
    /// A store front facade (entrance) and a checkout + exit wall (exit) are added too; StageGate shows them
    /// only where the market stage starts / ends, so consecutive market chunks join into one long store.
    /// Furniture comes from the Market obstacle prefabs (stripped of physics), boxes are batched into one
    /// mesh per material. Menu: Tools > Market Map
    /// </summary>
    public static class MarketMapBuilder
    {
        #region Paths
        private const string BasePath    = "Assets/sungwook/@Resources/Prefabs/Map/Variants/GGWMarket.prefab";
        private const string Root        = "Assets/Hyunwoo/MarketMap";
        private const string MatDir      = Root + "/Materials";
        private const string MeshDir     = Root + "/Meshes";
        private const string ChunkDir    = Root + "/Chunks";
        private const string StagePath   = "Assets/sungwook/@Resources/Data/StageData/MarketStage.asset";
        private const string FontPath    = "Assets/Hyunwoo/Assets/Fonts/Bithumb Gothic Basic SDF.asset";
        private const string Furniture   = "Assets/Hyunwoo/StageObstacles/Prefabs/Market/";
        // The store logo as 3D letters, made by a teammate (app1ewine). Referenced, never modified: the mesh is
        // about 6 x 2.06 units, centred on its pivot, letters standing out toward -z from z = 0.
        private const string LogoPath    = "Assets/MarketWallSign/BuiltIn/MarketWallSign.prefab";
        private const float  LogoMeshW   = 6f;
        #endregion

        #region Layout spec (GGWMarket, chunk space)
        private const float H         = 3f;      // the warehouse is built about three times human size; furniture uses the same
        private const float RoadHalf  = 15.19f;  // drivable floor |x|
        private const float RoomFront = 17.2f;   // showroom platform starts here (|x|)
        private const float RoomBack  = 40.6f;   // back wall of a showroom (|x|)
        private const float WallIn    = 42f;     // inside face of the warehouse side walls (|x|)
        private const float Ceiling   = 23.6f;   // underside of the roof
        private const float ZStart    = -151.88f;
        private const float ZEnd      = 151.88f;
        private const float DoorHalf  = 17.5f;   // gate doorways are wider than the road
        private const float DoorTop   = 14f;

        // Rack blocks of GGW's layout along z (every block has an inner |x| 16..24 and outer |x| 30..38 rack)
        private static readonly (float z0, float z1)[] Blocks =
        {
            (-131.4f, -72.6f), (-65.6f, -22.5f), (-18.6f, 41.8f), (50.6f, 93.7f), (100.4f, 140.7f),
        };
        #endregion

        private enum Room { Living, Bedroom, Kitchen }

        // name, seed, rack blocks turned into showrooms, room types used in turn
        private static readonly (string name, int seed, int[] showBlocks, Room[] rooms)[] Recipes =
        {
            ("Market_Living_A",  7101, new[] { 0, 2 }, new[] { Room.Living, Room.Bedroom }),
            ("Market_Bedroom_B", 7202, new[] { 1, 3 }, new[] { Room.Bedroom, Room.Kitchen }),
            ("Market_Kitchen_C", 7303, new[] { 2, 4 }, new[] { Room.Kitchen, Room.Living }),
        };

        private static readonly Dictionary<Room, (string ko, string en)> RoomNames = new()
        {
            [Room.Living]  = ("거실", "LIVING ROOM"),
            [Room.Bedroom] = ("침실", "BEDROOM"),
            [Room.Kitchen] = ("주방", "KITCHEN"),
        };

        #region Menu
        [MenuItem("Tools/Market Map/Build Chunk Prefabs", priority = 0)]
        public static void BuildMenu() => Debug.Log(Build());

        public static string Build()
        {
            EnsureFolder(MatDir);
            EnsureFolder(MeshDir);
            EnsureFolder(ChunkDir);
            Mats.Load();

            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BasePath);
            if (basePrefab == null) return $"[MarketMap] Missing {BasePath}";

            var meshesWritten = new HashSet<string>();
            var prefabs = new List<GameObject>();
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (var recipe in Recipes)
                    prefabs.Add(BuildChunk(scene, basePrefab, recipe, meshesWritten));
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }

            // stale outputs from older versions
            var keep = new HashSet<string>(Recipes.Select(r => $"{ChunkDir}/{r.name}.prefab"));
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ChunkDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!keep.Contains(path)) AssetDatabase.DeleteAsset(path);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MeshDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!meshesWritten.Contains(path)) AssetDatabase.DeleteAsset(path);
            }

            var stage = AssetDatabase.LoadAssetAtPath<sungwook.StageDataSO>(StagePath);
            if (stage != null)
            {
                stage.chunkPrefabs = prefabs.Where(p => p != null).ToArray();
                EditorUtility.SetDirty(stage);
                AssetDatabase.SaveAssetIfDirty(stage);
            }
            SaveOwnAssets();
            return $"[MarketMap] Built {prefabs.Count} store chunks in {ChunkDir} -> {(stage != null ? StagePath : "no stage asset")}";
        }
        #endregion

        #region Chunk
        private sealed class Ctx
        {
            public readonly string Name;
            public readonly Transform Root, Dressing, Entrance, Exit, Furniture, Text;
            public readonly Boxes Boxes = new();
            private readonly Random rng;

            public Ctx(string name, Transform root, int seed)
            {
                Name     = name;
                Root     = root;
                rng      = new Random(seed);
                Dressing = Group(root, "Store_Dressing");
                Entrance = Group(root, "Gate_Entrance");
                Boxes.CastShadows.Add(Entrance); // the sunlit store front shades the floor behind it; the doorway lets the sun in
                Exit     = Group(root, "Gate_Exit");
                Furniture = Group(Dressing, "Showrooms");
                Text     = Group(Dressing, "Signs");
            }

            public float Range(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            public T Pick<T>(IReadOnlyList<T> list) => list[rng.Next(list.Count)];
            public int Int(int min, int maxExclusive) => rng.Next(min, maxExclusive);
        }

        private static GameObject BuildChunk(UnityEngine.SceneManagement.Scene scene, GameObject basePrefab,
                                             (string name, int seed, int[] showBlocks, Room[] rooms) recipe, HashSet<string> meshesWritten)
        {
            var root = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab, scene);
            root.name = recipe.name;
            try
            {
                var c = new Ctx(recipe.name, root.transform, recipe.seed);

                HideRacks(root.transform, recipe.showBlocks);
                StoreFloor(c);
                CeilingLights(c);
                WallBanners(c);

                int roomIndex = 0, aisle = c.Int(11, 40);
                for (int b = 0; b < Blocks.Length; b++)
                {
                    var (z0, z1) = Blocks[b];
                    if (recipe.showBlocks.Contains(b))
                    {
                        Room headline = recipe.rooms[roomIndex % recipe.rooms.Length];
                        SectionSign(c, z0 + 2f, headline);
                        int rooms = z1 - z0 > 50f ? 2 : 1;
                        float len = (z1 - z0) / rooms;
                        for (int i = 0; i < rooms; i++)
                        {
                            float a0 = z0 + len * i, a1 = a0 + len;
                            foreach (int side in new[] { -1, 1 })
                                Showroom(c, recipe.rooms[(roomIndex + i + (side > 0 ? 1 : 0)) % recipe.rooms.Length], side, a0 + 1f, a1 - 1f);
                        }
                        roomIndex++;
                    }
                    else
                    {
                        AisleSign(c, -1, z0, aisle);
                        AisleSign(c,  1, z0, aisle + 1);
                        aisle += 2;
                    }
                }

                Entrance(c);
                Exit(c);

                c.Boxes.Commit(c.Name, meshesWritten);
                c.Entrance.gameObject.SetActive(false);
                c.Exit.gameObject.SetActive(false);

                var gate = root.GetComponent<StageGate>();
                if (gate == null) gate = root.AddComponent<StageGate>();
                var so = new SerializedObject(gate);
                so.FindProperty("entrance").objectReferenceValue = c.Entrance.gameObject;
                so.FindProperty("exit").objectReferenceValue     = c.Exit.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();

                // the root of a GGWMarket instance saved to a new path becomes a Prefab Variant of it
                return PrefabUtility.SaveAsPrefabAsset(root, $"{ChunkDir}/{recipe.name}.prefab");
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // Turns off GGW's racks (both rows, both sides) in the given blocks; done as overrides in the variant.
        private static void HideRacks(Transform root, int[] blocks)
        {
            foreach (Transform wall in root.GetComponentsInChildren<Transform>(true).Where(t => t.name.EndsWith("- Wall")))
            foreach (Transform rack in wall)
            {
                Bounds b = RendererBounds(rack.gameObject);
                float z = b.center.z - root.position.z;
                for (int i = 0; i < Blocks.Length; i++)
                    if (blocks.Contains(i) && z > Blocks[i].z0 - 1f && z < Blocks[i].z1 + 1f)
                        rack.gameObject.SetActive(false);
            }
        }
        #endregion

        #region Store dressing
        // Yellow walkway lines beside the road and big arrows down its middle, like a store's guided route.
        private static void StoreFloor(Ctx c)
        {
            var g = c.Dressing;
            foreach (int side in new[] { -1, 1 })
                c.Boxes.Add(g, Mats.Yellow, new Vector3(side * (RoadHalf + 0.5f), 0.015f, 0f), new Vector3(0.5f, 0.03f, ZEnd - ZStart));

            for (float z = -125f; z < 140f; z += 50f)
            {
                c.Boxes.Add(g, Mats.Yellow, new Vector3(0f, 0.02f, z), new Vector3(1.6f, 0.03f, 7f));
                foreach (int side in new[] { -1, 1 })
                    c.Boxes.Add(g, Mats.Yellow, new Vector3(side * 1.25f, 0.02f, z + 3.6f), new Vector3(1.6f, 0.03f, 4.6f),
                                Quaternion.Euler(0f, side * -45f, 0f));
            }
        }

        private static void CeilingLights(Ctx c)
        {
            foreach (float x in new[] { -30f, -9f, 9f, 30f })
            for (float z = -140f; z <= 140f; z += 20f)
            {
                c.Boxes.Add(c.Dressing, Mats.Glow,  new Vector3(x, Ceiling - 1.2f, z), new Vector3(1.2f, 0.3f, 9f));
                c.Boxes.Add(c.Dressing, Mats.Steel, new Vector3(x, Ceiling - 0.95f, z), new Vector3(1.6f, 0.25f, 9.4f));
                c.Boxes.Add(c.Dressing, Mats.Steel, new Vector3(x, Ceiling - 0.4f, z), new Vector3(0.1f, 0.9f, 0.1f));
            }
        }

        // Logo boards high on the side walls, left and right in turn, so the store's name keeps coming past.
        // The logo is blue and yellow, so it sits on white; a thin blue rim keeps the board off the pale wall.
        private static void WallBanners(Ctx c)
        {
            int i = 0;
            for (float z = -120f; z < 140f; z += 30f, i++)
            {
                int side = i % 2 == 0 ? -1 : 1;
                c.Boxes.Add(c.Dressing, Mats.Blue, new Vector3(side * (WallIn - 0.15f), 17f, z), new Vector3(0.3f, 7.6f, 19.6f));
                c.Boxes.Add(c.Dressing, Mats.Sign, new Vector3(side * (WallIn - 0.45f), 17f, z), new Vector3(0.3f, 7f, 19f));
                Logo(c.Dressing, new Vector3(side * (WallIn - 0.6f), 17f, z), 16f, side * 90f, false);
            }
        }

        // Board hanging over the inner rack at the start of a rack block, facing the oncoming truck.
        private static void AisleSign(Ctx c, int side, float z, int number)
        {
            float x = side * 20f;
            c.Boxes.Add(c.Dressing, Mats.Yellow, new Vector3(x, 15f, z), new Vector3(7f, 3.4f, 0.3f));
            c.Boxes.Add(c.Dressing, Mats.Blue,   new Vector3(x, 15f, z + 0.05f), new Vector3(7.4f, 3.8f, 0.25f));
            foreach (int k in new[] { -1, 1 })
                c.Boxes.Add(c.Dressing, Mats.Steel, new Vector3(x + k * 2.8f, (16.9f + Ceiling) * 0.5f, z), new Vector3(0.12f, Ceiling - 16.9f, 0.12f));
            Text(c.Text, $"{number:00}", new Vector3(x, 15f, z - 0.2f), new Vector2(6.6f, 3f), Mats.BlueColor);
        }

        // Big board across the road where a showroom section begins.
        private static void SectionSign(Ctx c, float z, Room room)
        {
            c.Boxes.Add(c.Dressing, Mats.Blue,   new Vector3(0f, 18f, z), new Vector3(20f, 4.4f, 0.35f));
            c.Boxes.Add(c.Dressing, Mats.Yellow, new Vector3(0f, 15.6f, z), new Vector3(20f, 0.4f, 0.4f));
            foreach (int k in new[] { -1, 1 })
                c.Boxes.Add(c.Dressing, Mats.Steel, new Vector3(k * 8.5f, (20.2f + Ceiling) * 0.5f, z), new Vector3(0.14f, Ceiling - 20.2f, 0.14f));
            var (ko, en) = RoomNames[room];
            Text(c.Text, $"{ko}  <size=70%>{en}</size>", new Vector3(0f, 18f, z - 0.25f), new Vector2(19f, 3.8f), Mats.YellowColor);
        }
        #endregion

        #region Showrooms
        // A furnished room open to the road: platform, back wall, side partitions, rug, furniture and a price tag.
        // Room space: d = distance from the back wall toward the road, a = along z from the room centre.
        private static void Showroom(Ctx c, Room room, int side, float z0, float z1)
        {
            float zc = (z0 + z1) * 0.5f, half = (z1 - z0) * 0.5f;
            var g  = c.Dressing;
            Vector3 P(float d, float y, float a) => new(side * (RoomBack - d), y, zc + a);
            void Box(Material m, float d0, float d1, float y0, float y1, float a0, float a1) =>
                c.Boxes.Add(g, m, P((d0 + d1) * 0.5f, (y0 + y1) * 0.5f, (a0 + a1) * 0.5f), new Vector3(d1 - d0, y1 - y0, a1 - a0));

            const float top = 0.3f;                    // platform top
            float depth = RoomBack - RoomFront;
            Material wall  = c.Pick(new[] { Mats.Sage, Mats.Peach, Mats.Sky, Mats.Lavender, Mats.Cream });
            Material floor = room == Room.Kitchen ? Mats.Tile : Mats.WoodLight;
            Material rug   = c.Pick(new[] { Mats.Navy, Mats.Mustard, Mats.Rose, Mats.Grey });

            Box(floor, 0f, depth, 0f, top, -half, half);                          // platform
            Box(Mats.White, -0.5f, 0f, 0f, 9.5f, -half, half);                    // back wall
            Box(wall, 0f, 0.15f, top, 9.5f, -half + 0.3f, half - 0.3f);           // painted face
            foreach (int k in new[] { -1, 1 })
                Box(Mats.White, 0f, depth - 5f, 0f, 8f, k * half - 0.25f, k * half + 0.25f); // partitions

            // pictures on the back wall
            for (int i = 0; i < 3; i++)
            {
                float a = -half * 0.5f + i * half * 0.5f + c.Range(-1f, 1f);
                float w = c.Range(2f, 3.5f), h = c.Range(1.6f, 2.6f), y = c.Range(5.2f, 6.6f);
                Box(Mats.WoodDark, 0.15f, 0.3f, y - h * 0.5f, y + h * 0.5f, a - w * 0.5f, a + w * 0.5f);
                Box(c.Pick(new[] { Mats.Navy, Mats.Mustard, Mats.Rose, Mats.Sky, Mats.Sage }), 0.3f, 0.35f, y - h * 0.5f + 0.2f, y + h * 0.5f - 0.2f, a - w * 0.5f + 0.2f, a + w * 0.5f - 0.2f);
            }

            // Furniture is laid out in human metres (u = metres from the back wall, b = along the room, h = up
            // from the platform) and scaled by H, so the rooms read at the warehouse's size.
            float uMax = depth / H, bHalf = half / H;
            Vector3 Q(float u, float b) => P(u * H, top, b * H);
            void Item(Material m, float u0, float u1, float h0, float h1, float b0, float b1) =>
                Box(m, u0 * H, u1 * H, top + h0 * H, top + h1 * H, b0 * H, b1 * H);

            float face = side * 90f; // furniture prefabs face -z; this turns them toward the road
            switch (room)
            {
                case Room.Living:
                    Item(rug, 1.4f, 4.8f, 0f, 0.015f, -2.1f, 2.1f);
                    PlaceFurniture(c, "Mkt_Sofa",        Q(1.9f, 0f), face);
                    PlaceFurniture(c, "Mkt_Armchair",    Q(3.9f, -2.1f), face + side * 35f);
                    PlaceFurniture(c, "Mkt_Armchair",    Q(3.9f, 2.1f), face - side * 35f);
                    Item(Mats.WoodDark, 3.0f, 3.7f, 0f, 0.42f, -0.8f, 0.8f);               // coffee table
                    PlaceFurniture(c, "Mkt_FloorLamp",   Q(0.6f, -bHalf + 0.8f), face);
                    PlaceFurniture(c, "Mkt_Bookcase",    Q(0.3f, bHalf - 1.2f), face);
                    PlaceFurniture(c, "Mkt_PottedPlant", Q(0.6f, -bHalf + 1.9f), face);
                    Item(Mats.White, 0.05f, 0.45f, 0f, 0.5f, -1.2f, 1.2f);                 // TV bench
                    Item(Mats.Black, 0.15f, 0.22f, 0.75f, 1.45f, -0.65f, 0.65f);           // TV on the wall
                    break;

                case Room.Bedroom:
                    Item(rug, 0.9f, 4.4f, 0f, 0.015f, -1.8f, 1.8f);
                    PlaceFurniture(c, "Mkt_Bed", Q(1.15f, 0f), face + 90f);
                    foreach (int k in new[] { -1, 1 })
                    {
                        Item(Mats.White, 0.05f, 0.55f, 0f, 0.55f, k * 1.35f - 0.27f, k * 1.35f + 0.27f); // bedside tables
                        Item(Mats.Glow,  0.2f, 0.4f, 0.55f, 0.82f, k * 1.35f - 0.1f, k * 1.35f + 0.1f);
                    }
                    Item(Mats.White, 0.05f, 0.65f, 0f, 2.1f, bHalf - 2.5f, bHalf - 0.6f);  // wardrobe
                    Item(Mats.WoodDark, 0.65f, 0.67f, 0.1f, 2.0f, bHalf - 1.56f, bHalf - 1.54f);
                    PlaceFurniture(c, "Mkt_PottedPlant", Q(0.5f, -bHalf + 0.7f), face);
                    PlaceFurniture(c, "Mkt_FloorLamp",   Q(Mathf.Min(4f, uMax - 1.5f), bHalf - 0.8f), face);
                    break;

                case Room.Kitchen:
                    Item(Mats.White, 0f, 0.6f, 0f, 0.88f, -bHalf + 0.3f, 1.2f);            // base cabinets
                    Item(Mats.Stone, 0f, 0.65f, 0.88f, 0.94f, -bHalf + 0.3f, 1.2f);        // worktop
                    Item(Mats.White, 0f, 0.35f, 1.5f, 2.2f, -bHalf + 0.3f, 0.3f);          // wall cabinets
                    Item(Mats.Steel, 0f, 0.7f, 0f, 1.85f, 1.35f, 2.05f);                   // fridge
                    Item(Mats.White, 1.8f, 2.5f, 0f, 0.88f, -1.5f, 0.6f);                  // island
                    Item(Mats.WoodLight, 1.75f, 2.55f, 0.88f, 0.94f, -1.55f, 0.65f);
                    PlaceFurniture(c, "Mkt_DiningSet",   Q(Mathf.Min(4.4f, uMax - 1.6f), 0.4f), face);
                    PlaceFurniture(c, "Mkt_PottedPlant", Q(0.5f, bHalf - 0.7f), face);
                    break;
            }

            // price tag on a stand at the front corner of the room, facing the oncoming truck
            float tagA = -half + 2.5f;
            Box(Mats.Steel, depth - 1.6f, depth - 1.4f, top, top + 3.4f, tagA - 0.1f, tagA + 0.1f);
            Vector3 tag = P(depth - 1.5f, top + 4.4f, tagA);
            c.Boxes.Add(g, Mats.Yellow, tag, new Vector3(3.8f, 2.2f, 0.12f));
            int price = c.Pick(new[] { 49, 79, 99, 129, 199, 249, 399 }) * 1000 + 900;
            Text(c.Text, $"{price:N0}원", tag + new Vector3(0f, 0f, -0.1f), new Vector2(3.6f, 2f), Mats.BlueColor);
        }

        private static readonly Dictionary<string, GameObject> furnitureCache = new();

        // A Market obstacle prefab used as decoration: unpacked, no physics/scripts/FX, Default layer, fixed size.
        private static void PlaceFurniture(Ctx c, string name, Vector3 pos, float yaw)
        {
            if (!furnitureCache.TryGetValue(name, out GameObject prefab) || prefab == null)
                furnitureCache[name] = prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Furniture}{name}.prefab");
            if (prefab == null) { Debug.LogWarning($"[MarketMap] Missing {Furniture}{name}.prefab"); return; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, c.Furniture);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name.Replace("Mkt_", "");

            foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true)) // hit FX (topmost particle object)
                if (ps != null && (ps.transform.parent == null || ps.transform.parent.GetComponentInParent<ParticleSystem>(true) == null))
                    Object.DestroyImmediate(ps.gameObject);
            foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true))
                if (mb != null) Object.DestroyImmediate(mb);
            foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 0;
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
            }
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;

            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale    = Vector3.one * H;
        }
        #endregion

        #region Gates
        // Store front: a blue box with a roof cap, corner piers and a yellow band, the logo on a white light box
        // over the doorway, glass shop windows either side under one long canopy. Stands just before the chunk so
        // it hides the open end of the warehouse box when the store follows the desert. The canopy hangs off the
        // wall with no posts, because the end of the western chunk (rocks, a house) reaches right up to the wall.
        private static void Entrance(Ctx c)
        {
            var g = c.Entrance;
            const float z = ZStart - 0.9f, thick = 1.4f, w = 62f, h = 36f;
            const float face = z - thick * 0.5f; // street side of the wall
            WallWithDoor(c, g, Mats.Blue, z, thick, w, h);

            c.Boxes.Add(g, Mats.Blue,   new Vector3(0f, h + 0.6f, z - 0.8f), new Vector3(w * 2f + 2f, 1.2f, thick + 1.6f)); // roof cap
            c.Boxes.Add(g, Mats.Yellow, new Vector3(0f, h - 2.6f, face - 0.15f), new Vector3(w * 2f - 4.8f, 2.4f, 0.3f));
            foreach (int k in new[] { -1, 1 })
                c.Boxes.Add(g, Mats.Blue, new Vector3(k * (w - 1.2f), h * 0.5f, face - 0.6f), new Vector3(2.4f, h, 1.2f)); // corner piers

            const float signY = 23.6f;
            c.Boxes.Add(g, Mats.Sign, new Vector3(0f, signY, face - 0.6f), new Vector3(39f, 13.6f, 1.2f));
            Logo(g, new Vector3(0f, signY, face - 1.2f), 32f, 0f, true);

            // shop windows: dark glass with white mullions, a grey kick plate and a white head
            const float glassIn = DoorHalf + 2.5f, glassOut = w - 5f, glassTop = 11f, kick = 0.7f;
            foreach (int k in new[] { -1, 1 })
            {
                float cx = k * (glassIn + glassOut) * 0.5f, gw = glassOut - glassIn;
                c.Boxes.Add(g, Mats.Glass, new Vector3(cx, (kick + glassTop) * 0.5f, face - 0.05f), new Vector3(gw, glassTop - kick, 0.1f));
                c.Boxes.Add(g, Mats.Grey,  new Vector3(cx, kick * 0.5f, face - 0.15f), new Vector3(gw + 0.6f, kick, 0.3f));
                c.Boxes.Add(g, Mats.White, new Vector3(cx, glassTop + 0.2f, face - 0.15f), new Vector3(gw + 0.6f, 0.4f, 0.3f));
                const int panes = 8;
                for (int i = 0; i <= panes; i++)
                {
                    float x = k * (glassIn + gw * i / panes);
                    c.Boxes.Add(g, Mats.White, new Vector3(x, (kick + glassTop) * 0.5f, face - 0.15f), new Vector3(0.3f, glassTop - kick, 0.25f));
                }
            }

            // canopy over the windows and the doorway, blue fascia along its front edge with the way in
            const float canopyY = DoorTop + 0.6f, depth = 4.4f, canopyHalf = w - 3.6f;
            c.Boxes.Add(g, Mats.Yellow, new Vector3(0f, canopyY, face - depth * 0.5f), new Vector3(canopyHalf * 2f, 0.7f, depth));
            c.Boxes.Add(g, Mats.Blue,   new Vector3(0f, canopyY, face - depth - 0.15f), new Vector3(canopyHalf * 2f, 1.8f, 0.3f));
            Text(g, "입구  <size=80%>ENTRANCE</size>", new Vector3(0f, canopyY, face - depth - 0.35f), new Vector2(14f, 1.5f), Color.white);
        }

        // Back of the store: checkout counters in the gap after the last racks, then a wall with the exit doorway,
        // the logo on a light box over it.
        private static void Exit(Ctx c)
        {
            var g = c.Exit;
            const float z = ZEnd + 0.9f, thick = 1.4f;
            const float face = z - thick * 0.5f; // store side of the wall
            WallWithDoor(c, g, Mats.Blue, z, thick, 48f, 24.4f);
            c.Boxes.Add(g, Mats.Sign, new Vector3(0f, 19.4f, face - 0.4f), new Vector3(21f, 6.6f, 0.8f));
            Logo(g, new Vector3(0f, 19.4f, face - 0.8f), 14.5f, 0f, false);
            c.Boxes.Add(g, Mats.Green, new Vector3(0f, 15.25f, face - 0.2f), new Vector3(9f, 1.5f, 0.3f));
            Text(g, "출구  <size=80%>EXIT</size>", new Vector3(0f, 15.25f, face - 0.4f), new Vector2(8.4f, 1.3f), Color.white);

            int lane = 1;
            foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 5; i++, lane++)
            {
                float x = side * (19f + i * 4.6f), zc = 146f;
                c.Boxes.Add(g, Mats.White, new Vector3(x, 0.95f, zc), new Vector3(1.4f, 1.9f, 7f));
                c.Boxes.Add(g, Mats.Black, new Vector3(x, 1.95f, zc - 1f), new Vector3(1.2f, 0.1f, 4.6f));        // belt
                c.Boxes.Add(g, Mats.Grey,  new Vector3(x, 2.5f, zc + 2.3f), new Vector3(1f, 1f, 1f));             // register
                c.Boxes.Add(g, Mats.Steel, new Vector3(x + side * 0.8f, 3.5f, zc + 3.2f), new Vector3(0.15f, 7f, 0.15f));
                c.Boxes.Add(g, Mats.Yellow, new Vector3(x + side * 0.8f, 7.4f, zc + 3.2f), new Vector3(1.6f, 1.4f, 0.2f));
                Text(g, lane.ToString(), new Vector3(x + side * 0.8f, 7.4f, zc + 3.05f), new Vector2(1.4f, 1.2f), Mats.BlueColor);
            }
        }

        private static void WallWithDoor(Ctx c, Transform g, Material m, float z, float thick, float halfWidth, float height)
        {
            float side = halfWidth - DoorHalf;
            foreach (int k in new[] { -1, 1 })
                c.Boxes.Add(g, m, new Vector3(k * (DoorHalf + side * 0.5f), height * 0.5f, z), new Vector3(side, height, thick));
            c.Boxes.Add(g, m, new Vector3(0f, (DoorTop + height) * 0.5f, z), new Vector3(DoorHalf * 2f, height - DoorTop, thick));
            c.Boxes.Add(g, Mats.Yellow, new Vector3(0f, DoorTop + 0.2f, z - thick * 0.5f - 0.1f), new Vector3(DoorHalf * 2f + 1f, 0.4f, 0.25f));
        }
        #endregion

        #region Helpers
        private static GameObject logoPrefab;

        // The store logo, kept as a link to the teammate's prefab so a change to it reaches the map on the next build.
        // localPos is where the back of the letters touches the board; yaw 0 faces -z (toward the oncoming truck).
        private static void Logo(Transform parent, Vector3 localPos, float width, float yaw, bool shadows)
        {
            if (logoPrefab == null) logoPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(LogoPath);
            if (logoPrefab == null) { Debug.LogWarning($"[MarketMap] Missing {LogoPath}: the boards stay blank"); return; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(logoPrefab, parent);
            go.name = "Logo";
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale    = Vector3.one * (width / LogoMeshW);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private static TextMeshPro Text(Transform parent, string text, Vector3 localPos, Vector2 size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font             = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            tmp.text             = text;
            tmp.color            = color;
            tmp.alignment        = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin      = 2f;
            tmp.fontSizeMax      = 120f;
            tmp.rectTransform.sizeDelta = size;
            tmp.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return tmp;
        }

        private static Bounds RendererBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Boxes collected per (group, material) and written as one mesh asset each; only groups in CastShadows cast shadows.
        private sealed class Boxes
        {
            private readonly Dictionary<(Transform g, Material m), List<(Vector3 c, Vector3 s, Quaternion r)>> sets = new();
            public readonly HashSet<Transform> CastShadows = new();

            public void Add(Transform g, Material m, Vector3 centre, Vector3 size, Quaternion? rot = null)
            {
                if (!sets.TryGetValue((g, m), out var list)) sets[(g, m)] = list = new();
                list.Add((centre, size, rot ?? Quaternion.identity));
            }

            public void Commit(string chunk, HashSet<string> written)
            {
                foreach (var ((g, m), list) in sets)
                {
                    string path = $"{MeshDir}/{chunk}_{g.name}_{m.name}.asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    bool create = mesh == null;
                    if (create) mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                    Fill(mesh, list);
                    if (create) AssetDatabase.CreateAsset(mesh, path);
                    else EditorUtility.SetDirty(mesh);
                    written.Add(path);

                    var go = new GameObject($"{m.name.Replace("MKT_", "")}_Boxes", typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(g, false);
                    go.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.GetComponent<MeshRenderer>();
                    r.sharedMaterial    = m;
                    r.shadowCastingMode = CastShadows.Contains(g) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                sets.Clear();
            }

            private static void Fill(Mesh mesh, List<(Vector3 c, Vector3 s, Quaternion r)> boxes)
            {
                mesh.Clear();
                var verts = new List<Vector3>();
                var norms = new List<Vector3>();
                var uvs   = new List<Vector2>();
                var tris  = new List<int>();
                Vector3[] axes = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
                foreach (var (c, s, r) in boxes)
                foreach (Vector3 n in axes)
                {
                    Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                    Vector3 v = Vector3.Cross(n, u);
                    int start = verts.Count;
                    foreach (var (a, b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                    {
                        verts.Add(c + r * Vector3.Scale((n + u * a + v * b) * 0.5f, s));
                        norms.Add(r * n);
                        uvs.Add(new Vector2(a * 0.5f + 0.5f, b * 0.5f + 0.5f));
                    }
                    tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 }); // clockwise seen from outside
                }
                mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
            }
        }

        // Flat-colour URP Lit materials owned by this builder.
        private static class Mats
        {
            // the logo's own two colours (#3F48CC, #FFC90E), the same as the teammate's LogoBlue / LogoYellow
            public static readonly Color BlueColor   = new(0.247f, 0.282f, 0.8f);
            public static readonly Color YellowColor = new(1.0f, 0.788f, 0.055f);

            public static Material Blue, Yellow, White, Black, Grey, Steel, Stone, Green, Glow, Tile, Sign, Glass,
                                   WoodLight, WoodDark, Sage, Peach, Sky, Lavender, Cream, Navy, Mustard, Rose;

            public static void Load()
            {
                Blue      = Get("Blue",      BlueColor);
                Yellow    = Get("Yellow",    YellowColor);
                White     = Get("White",     new Color(0.93f, 0.93f, 0.91f));
                Sign      = Get("Sign",      new Color(0.97f, 0.97f, 0.96f), 0.3f, new Color(1f, 1f, 1f) * 0.45f); // light box face
                Glass     = Get("Glass",     new Color(0.13f, 0.18f, 0.24f), 0.9f);
                Black     = Get("Black",     new Color(0.08f, 0.08f, 0.09f));
                Grey      = Get("Grey",      new Color(0.45f, 0.46f, 0.48f));
                Steel     = Get("Steel",     new Color(0.68f, 0.70f, 0.73f), 0.5f);
                Stone     = Get("Stone",     new Color(0.30f, 0.30f, 0.32f), 0.4f);
                Green     = Get("Green",     new Color(0.05f, 0.55f, 0.25f));
                Tile      = Get("Tile",      new Color(0.86f, 0.86f, 0.84f), 0.35f);
                WoodLight = Get("WoodLight", new Color(0.80f, 0.64f, 0.44f));
                WoodDark  = Get("WoodDark",  new Color(0.42f, 0.28f, 0.17f));
                Sage      = Get("Sage",      new Color(0.66f, 0.75f, 0.64f));
                Peach     = Get("Peach",     new Color(0.94f, 0.76f, 0.66f));
                Sky       = Get("Sky",       new Color(0.67f, 0.80f, 0.91f));
                Lavender  = Get("Lavender",  new Color(0.77f, 0.72f, 0.87f));
                Cream     = Get("Cream",     new Color(0.96f, 0.91f, 0.78f));
                Navy      = Get("Navy",      new Color(0.17f, 0.23f, 0.42f));
                Mustard   = Get("Mustard",   new Color(0.86f, 0.64f, 0.20f));
                Rose      = Get("Rose",      new Color(0.83f, 0.55f, 0.58f));
                Glow      = Get("Glow",      new Color(1f, 0.98f, 0.92f), 0.2f, new Color(1f, 0.97f, 0.9f) * 1.6f);
            }

            private static Material Get(string name, Color color, float smoothness = 0.15f, Color? emission = null)
            {
                string path = $"{MatDir}/MKT_{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(m, path);
                }
                bool changed = false;
                void SetColor(string prop, Color v) { if (m.GetColor(prop) != v) { m.SetColor(prop, v); changed = true; } }
                void SetFloat(string prop, float v) { if (Mathf.Abs(m.GetFloat(prop) - v) > 1e-4f) { m.SetFloat(prop, v); changed = true; } }
                SetColor("_BaseColor", color);
                SetFloat("_Smoothness", smoothness);
                if (emission.HasValue)
                {
                    if (!m.IsKeywordEnabled("_EMISSION")) { m.EnableKeyword("_EMISSION"); changed = true; }
                    SetColor("_EmissionColor", emission.Value);
                    if (m.globalIlluminationFlags != MaterialGlobalIlluminationFlags.None) { m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; changed = true; }
                }
                if (changed) EditorUtility.SetDirty(m);
                return m;
            }
        }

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

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
        #endregion
    }
}
